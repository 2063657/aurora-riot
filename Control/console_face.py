"""Local director. No external connection, storage or platform credentials."""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer as HTTPServer
from pathlib import Path
import threading, argparse, base64, json, socket, webbrowser, time, subprocess, sys, plistlib
from urllib.request import urlopen
from urllib.parse import urlparse, parse_qs

HOST='127.0.0.1'
WEB_PORT=15182
URL=f'http://{HOST}:{WEB_PORT}'
PANEL=Path(__file__).with_name('director.html')
PORT=15222
def find_app(root):
    name='圣诞老人手忙脚乱.app'
    settings=root/'ProjectSettings'/'ProjectSettings.asset'
    candidates=[]
    if settings.is_file():
        with settings.open(encoding='utf-8') as lines:
            version=next((line.split(':',1)[1].strip() for line in lines
                          if line.strip().startswith('bundleVersion:')), '')
        if version:
            candidates.append(root/'Build'/f'圣诞老人手忙脚乱-v{version}'/name)
        candidates.append(root/'Build'/name)
    candidates.append(root/name)
    for path in candidates:
        if (path/'Contents/Info.plist').is_file():
            return path
    sys.exit('未找到游戏程序，请检查试玩包是否完整。预期位置为 '+str(candidates[0]))

APP=find_app(PANEL.resolve().parent.parent)
with (APP/'Contents/Info.plist').open('rb') as info:
    VERSION='v'+plistlib.load(info)['CFBundleShortVersionString']
EDITION=('winter/'+VERSION).encode()
last_open=-100.
def game():
    try:return ask(b'panel:status').decode().partition('|')[0]
    except (OSError,UnicodeError):return ''
launch_lock=threading.Lock()
def launch():
    with launch_lock:return launch_once()
def launch_once():
    global last_open
    active=game()
    if active and active!=VERSION:return 409,b'other version'
    if time.monotonic()-last_open<3:return 202,b'pending'
    # The application is fixed relative to this script. Never accept a path from a client.
    if not APP.is_dir():return 404,b'missing'
    code=subprocess.run(['/usr/bin/open',str(APP)] if active else ['/usr/bin/open','-n',str(APP)],timeout=6,check=False).returncode
    if code:return 503,b'failed'
    last_open=time.monotonic()
    return 202,b'starting'

def ask(data):
    with socket.socket(socket.AF_INET,socket.SOCK_DGRAM) as sock:
        sock.settimeout(.65)
        sock.connect((HOST,PORT))
        sock.send(data)
        return sock.recv(16384)
def send(event):
    if event.get("type")=="control":
        cmd=event.get("key")
        if cmd not in ("T","C","M","D","J","G","F","P","V","L","Tab","K","R","H","plaza","moon","ocean","mars","ancient","basalt","airship"):raise ValueError
        return ask(("panel:"+cmd).encode())
    if event.get('type') not in ('gift','chat','like'): raise ValueError
    obj={'type':event['type'],'spell':str(event.get('spell',''))[:10],
         'name':str(event.get('name','')).strip()[:14],
         'message':str(event.get('message',''))[:15],
         'count':int(event.get('count',1))}
    if obj['type']=='like' and not 1<=obj['count']<=(10 if obj['name'] else 50): raise ValueError()
    photo=event.get('avatar')
    if photo:
        png=base64.b64decode(photo,validate=True)
        if not png.startswith(b'\x89PNG\r\n\x1a\n') or len(png)>32000: raise ValueError
        obj['avatar']=photo
    data=json.dumps(obj,ensure_ascii=False).encode()
    return ask(data)

class Director(BaseHTTPRequestHandler):
    def reply(self,code,content=b''):
        self.send_response(code)
        self.send_header('Content-Type','text/html; charset=utf-8')
        self.send_header('Content-Length',str(len(content)))
        self.send_header('Cache-Control','no-store')
        self.end_headers()
        self.wfile.write(content)
    def do_GET(self):
        if self.headers.get('Host')!=urlparse(URL).netloc:return self.reply(404)
        if self.path=='/edition':return self.reply(200,EDITION)
        if self.path=='/lunar':
            try:return self.reply(200,ask(b'panel:catalog'))
            except OSError:return self.reply(503)
        if self.path=='/status':
            self.server.last_browser=time.monotonic()
            try:return self.reply(200,ask(b'panel:status'))
            except OSError:return self.reply(503)
        if urlparse(self.path).path=='/progress':
            name=parse_qs(urlparse(self.path).query).get("name",[""])[0].strip().lstrip("@")[:14]
            try:return self.reply(200,ask(("panel:progress/"+name).encode()))
            except OSError:return self.reply(503)
        if self.path!='/':return self.reply(404)
        self.reply(200,PANEL.read_bytes())
    def do_POST(self):
        if self.path not in ('/event','/launch') or self.headers.get('Origin')!=URL or self.headers.get("Host")!=urlparse(URL).netloc:return self.reply(403)
        try:
            if self.path=='/launch':return self.reply(*launch())
            if game()!=VERSION:return self.reply(503)
            n=int(self.headers.get('Content-Length','0'))
            if not 1<=n<=46000:raise ValueError()
            accepted=send(json.loads(self.rfile.read(n)))
            self.reply(200 if accepted==b'accepted' else 409,accepted)
        except OSError:self.reply(503)
        except (ValueError,AttributeError,TypeError,OSError):self.reply(400)
    def log_message(self,*_):pass

def connected():
    try:
        with urlopen(URL+'/edition',timeout=.95) as r:return r.read(80)==EDITION
    except OSError:return False

def ensure(start_game):
    if not connected():
        subprocess.Popen([sys.executable,'-B','-S',str(PANEL.with_name('console_face.py')),'--headless'],
            start_new_session=True,stdin=subprocess.DEVNULL,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
        for _ in range(36):
            time.sleep(.16)
            if connected():break
        else:sys.exit(f'操控台无法连接 {URL}，请检查固定端口是否已被其他程序占用。')
    if start_game and launch()[0]!=202:sys.exit("启动未成功。请检查是否有其他版本在运行。")
    subprocess.run(['/usr/bin/open',URL+'/'],check=True)

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('--headless',action='store_true')
    p.add_argument('--game',action='store_true')
    args=p.parse_args()
    if not args.headless:
        ensure(args.game)
        sys.exit()
    if connected():sys.exit()
    try:
        http=HTTPServer((HOST,WEB_PORT),Director)
    except OSError as exc:
        if connected():sys.exit()
        sys.exit(f'无法启动固定地址 {URL}，{exc}')
    with http:
        # Browser and game own independent leases. A tab can always restart the
        # player, and the port is released when both have been closed for a while.
        http.timeout=.5
        http.last_browser=checked=last_active=time.monotonic()
        while time.monotonic()-max(http.last_browser,last_active)<1800:
            http.handle_request()
            if time.monotonic()-checked>=3:
                checked=time.monotonic()
                if game()==VERSION:last_active=checked
