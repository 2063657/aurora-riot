"""Santa Scramble local tracker. Only numeric pose and expression data leave this process."""
import argparse, json, math, os, socket, sys, tempfile, time, threading
from pathlib import Path
BASE=Path(__file__).resolve().parent
os.environ.setdefault("MPLCONFIGDIR",str(Path(tempfile.gettempdir())/"santa-scramble-mpl"))
os.environ["MPLBACKEND"]="Agg"
if sys.platform=="darwin" and sys.version_info[:2]==(3,13):
    sys.path.insert(0,str(BASE/".runtime"))
from concurrent.futures import ThreadPoolExecutor
from stable_arms import ArmFilter
from fingers import attach
import cv2, numpy as np, mediapipe as mp
vision=mp.tasks.vision
clamp=lambda v,lo,hi: min(hi,max(lo,v))

class Follow:
    def __init__(self):
        self.gates={}
        self.side=(12,11)
        self.reach={}
        self.lean=None;self.body_yaw=0.
    def present(self,idx,p):
        # Hysteresis on visibility; reject out-of-frame data before smoothing.
        was=self.gates.get(idx,False)
        conf=min(v for v in (p.visibility,p.presence,1) if v is not None)
        pad=.009 if was else .023
        valid=conf>(.43 if was else .63) and pad<p.x<1-pad and pad<p.y<1-pad
        self.gates[idx]=valid
        return valid
    def limb(self,ls,ws,shoulder,ratio=.75):
        a,b,c=shoulder,shoulder+2,shoulder+4
        ok=[self.present(i,ls[i]) for i in (a,b,c)]
        hidden=dict(visible=False,hand=False)
        def miss():
            self.reach.pop(a,None)
            return hidden
        if not ok[0]:return miss()
        def delta(f,g):
            return np.array([g.x-f.x,f.y-g.y,g.z-f.z],dtype=float)
        def unit(v):
            d=np.linalg.norm(v)
            return v/d if .061<d<.63 else None
        def packet(u,v):
            lower=[0.,0.,0.] if v is None else np.round(v,5).tolist()
            return dict(visible=True,hand=v is not None,**dict(zip(('ax','ay','az','bx','by','bz'),np.round(u,5).tolist()+lower)))
        upper=unit(delta(ws[a],ws[b])) if ok[1] else None
        if not ok[2]:
            self.reach.pop(a,None)
            return packet(upper,None) if upper is not None else hidden
        lower=unit(delta(ws[b],ws[c])) if ok[1] else None
        line=delta(ws[a],ws[c])
        length=np.linalg.norm(line)
        if not .085<length<.89:return miss()
        axis=line/length
        # Distances in the image plane in units of projected shoulder width.
        def uv(i):return np.array([ls[i].x,ls[i].y*ratio])
        span=np.linalg.norm(uv(11)-uv(12))
        last=self.reach.get(a,-1)
        now=time.monotonic()
        kept=now-last<.19
        relax=.07 if kept else 0
        if span>.095:
            u=(uv(b)-uv(a))/span
            v=(uv(c)-uv(a))/span
            spread=np.linalg.norm(v)
            off=np.linalg.norm(u-v*clamp(float(u@v)/(v@v+1.e-6),0,1))
            # A wrist approaching the lens may occlude the elbow. Require depth AND
            # projected overlap. Reject elbows outside the camera and folded arms.
            inframe=.009<ls[b].x<.991 and .009<ls[b].y<.991
            image_z=(ls[a].z-ls[c].z)/span
            deep=line[2]<-(.31-relax) and axis[2]<-(.72-relax)
            plausible=inframe and spread<.86+relax and off<.33+relax
            if upper is None or lower is None:
                plausible=plausible and off<.24+relax and (kept or (line[2]<-.395 and image_z>.65))
            else:
                plausible=plausible and float(upper@lower)>-.12-relax and upper[2]<-.13
            # End-on foreshortening can put the elbow outside the wrist/shoulder segment.
            if (inframe and spread<.68+relax and image_z>.58 and
                    line[2]<-.375+relax and axis[2]<-.79 and off<.56+relax and
                    (upper is None or upper[2]<-.16)):
                self.reach[a]=now
                return packet(axis,axis)
            if deep and plausible:
                self.reach[a]=now
                return packet(axis,axis)
            if upper is not None and lower is not None:
                # Long, collinear arm in the image: reduce spurious depth bends.
                if (spread>1.06 or (spread>.78 and length>.48 and abs(axis[2])<.32)) and off<.10 and upper@lower>.65 and length>.43:
                    return packet(axis,axis)
        if upper is None:return miss()
        return packet(upper,lower)
    def frame(self,pose,face,ratio):
        if not pose.pose_landmarks or not pose.pose_world_landmarks:
            self.gates.clear();self.reach.clear();self.lean=None;self.body_yaw=0.
            return dict(tracked=False)
        ls=pose.pose_landmarks[0];ws=pose.pose_world_landmarks[0]
        if abs(ls[11].x-ls[12].x)>.105 and abs(self.body_yaw)<55:
            self.side=(12,11) if ls[12].x<ls[11].x else (11,12)
        left,right=self.side
        target=clamp(((ls[left].x+ls[right].x)/2-.5)*3,-1,1)
        if self.lean is None:self.lean=target
        elif abs(target-self.lean)>.022:self.lean+=.55*(target-self.lean)
        dx=ws[right].x-ws[left].x
        dz=ws[right].z-ws[left].z
        conf=min(min(ls[k].visibility or 0,ls[k].presence or 0) for k in (11,12))
        if .16<math.hypot(dx,dz)<.68 and conf>.32:
            angle=-math.degrees(math.atan2(dz,max(.001,dx)))
            if abs(angle)<6:angle=0.
            if abs(angle)>78:angle=math.copysign(90,angle)
            self.body_yaw+=.33*(angle-self.body_yaw)
        else:self.body_yaw*=.94
        data=dict(tracked=True,torso=round(self.body_yaw,2),lean=round(self.lean,3),
                  l=self.limb(ls,ws,left,ratio),r=self.limb(ls,ws,right,ratio),face=False)
        if face and face.face_landmarks and face.face_blendshapes:
            mesh=face.face_landmarks[0]
            a,b=sorted((mesh[33],mesh[263]),key=lambda p:p.x)
            span=max(.025,b.x-a.x)
            nose=mesh[1]
            turn=clamp(((a.x+b.x)*.5-nose.x)/span*94,-52,52)
            roll=clamp(-math.degrees(math.atan2(b.y-a.y,span*ratio)),-37,37)
            nod=clamp((.425-(nose.y-.5*(a.y+b.y))/(span*ratio))*67,-27,29)
            values={c.category_name:c.score for c in face.face_blendshapes[0]}
            def score(name): return round(clamp((values.get(name,0)-.045)*1.36,0,1),3)
            data.update(face=True,turn=round(turn,2),tilt=round(roll,2),bow=round(nod,2),
                        left=score("eyeBlinkRight"),right=score("eyeBlinkLeft"),
                        open=score("jawOpen"),smile=.5*(score("mouthSmileLeft")+score("mouthSmileRight")),
                        round=score("mouthPucker"),brow=score("browInnerUp"))
            # Model L/R is screen-space, so remap anatomical sides.
            channels=['mouthSmile', 'mouthFrown', 'mouthDimple', 'browOuterUp', 'browDown', 'cheekSquint', 'noseSneer', 'mouthUpperUp', 'mouth', 'jaw', 'eyeWide', 'eyeSquint']
            data["expression"]=[score(key+side) for side in ("Right","Left") for key in channels]
            def avg(k):return (score(k+"Left")+score(k+"Right"))*.5
            data["expression"] += [score("browInnerUp"),score("cheekPuff"),avg("mouthStretch"),score("mouthShrugLower"),avg("mouthPress"),score("mouthFunnel")]
        return data

def test_math():
    from types import SimpleNamespace as Pt
    tracking=Follow()
    p=[Pt(x=.5,y=.5,z=0,visibility=.9,presence=.95) for _ in range(33)]
    p[14].y=.29;p[16].y=.07
    a=tracking.limb(p,p,12)
    assert a['hand'] and a['ay']==a['by']==1
    p[14].x=-.02
    assert not tracking.limb(p,p,12)['visible']
    p[14].x=.48;p[14].visibility=.5
    assert not tracking.limb(p,p,12)['visible']
    p[14].visibility=.9;p[16].presence=.1
    assert not tracking.limb(p,p,12)['hand']

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--check',action='store_true',help='Offline test, never opens a camera')
    parser.add_argument('--game-pid',type=int)
    parser.add_argument('--loopback-test',action='store_true',help='Exercise the game switch with blank frames only')
    parser.add_argument('--camera',type=int,default=0)
    parser.add_argument('--no-face',action='store_true')
    parser.add_argument('--no-hands',action='store_true')
    parser.add_argument('--serial', action='store_true')
    parser.add_argument('--compare', action='store_true')
    args=parser.parse_args()
    if args.game_pid is not None:
        if os.getppid()!=args.game_pid:raise SystemExit('游戏已退出。')
        def watch_parent():
            while os.getppid()==args.game_pid:time.sleep(.4)
            os._exit(0)  # Also release the camera if Unity crashes during a blocking read.
        threading.Thread(target=watch_parent,daemon=True).start()
    if not args.check and sys.platform=='darwin':
        import fcntl
        guard=open(__file__,'r')
        try:fcntl.flock(guard,fcntl.LOCK_EX|fcntl.LOCK_NB)
        except BlockingIOError:raise SystemExit('新版动捕已在运行，无需重复启动。')
    test_math()
    stabilizer=ArmFilter()
    def model(name):
        return mp.tasks.BaseOptions(model_asset_path=str(BASE/name))
    opts=vision.PoseLandmarkerOptions(base_options=model("pose_landmarker_full.task"),
             running_mode=vision.RunningMode.VIDEO,num_poses=1,min_pose_detection_confidence=.51)
    fopts=vision.FaceLandmarkerOptions(base_options=model("face_landmarker.task"),running_mode=vision.RunningMode.VIDEO,num_faces=1,output_face_blendshapes=True)
    track=Follow()
    pose=vision.PoseLandmarker.create_from_options(opts)
    face=None;cap=None
    # No capture queue: skip busy hand frames rather than delaying the face and body.
    pool=ThreadPoolExecutor(max_workers=2)
    hands=job=None
    next_hand=0.
    latest={};hand_time=-1.;sample_ts=-1.;hand_count=0
    hits=[0,0]
    sock=socket.socket(socket.AF_INET,socket.SOCK_DGRAM)
    target=('127.0.0.1',15201)
    if not args.check:sock.bind(('127.0.0.1',0))
    sock.setblocking(False)
    try:
        if not args.no_face:face=vision.FaceLandmarker.create_from_options(fopts)
        if not args.no_hands:
            hands=vision.HandLandmarker.create_from_options(vision.HandLandmarkerOptions(
                base_options=model("hand_landmarker.task"),running_mode=vision.RunningMode.VIDEO,
                num_hands=2,min_hand_detection_confidence=.50,min_hand_presence_confidence=.50,
                min_tracking_confidence=.5))
        if not args.check and not args.loopback_test:
            cap=cv2.VideoCapture(args.camera)
            if not cap.isOpened():raise SystemExit("摄像头不可用，请检查授权和设备编号。")
            cap.set(cv2.CAP_PROP_FRAME_WIDTH,640);cap.set(cv2.CAP_PROP_FRAME_HEIGHT,480)
            print("已启动本机动捕，不显示或保存视频。按 Control + C 关闭。",flush=True)
        n=0;last=0;begin=time.monotonic()
        stage=0;start=begin;both=0;read_ms=infer_ms=0;arms=[0,0]
        if cap is not None:print("相机报告 %.1f 帧/秒"%cap.get(cv2.CAP_PROP_FPS),flush=True)
        while True:
            t0=time.monotonic()
            if args.check or args.loopback_test:frame=np.zeros((480,640,3),np.uint8)
            else:
                ok,frame=cap.read()
                if not ok:break
            if frame.shape[1]>760:frame=cv2.resize(frame,(640,round(640*frame.shape[0]/frame.shape[1])))
            img=mp.Image(image_format=mp.ImageFormat.SRGB,data=cv2.cvtColor(cv2.flip(frame,1),cv2.COLOR_BGR2RGB))
            ts=max(last+1,int((time.monotonic()-begin)*1000));last=ts
            t1=time.monotonic()
            parallel=not args.serial and face is not None and (not args.compare or stage%2==1)
            future=pool.submit(face.detect_for_video,img,ts) if parallel else None
            if hands and job is not None and job.done():
                result=job.result();latest={};job=None
                attach(latest,result,hand_pose,hand_side,hand_ratio)
                hand_time=sample_ts;hand_count+=1
                for i,k in enumerate(('fingersL','fingersR')):hits[i]+=int(k in latest)
            if hands and job is None and t1>=next_hand:
                job=pool.submit(hands.detect_for_video,img,ts)
                sample_ts=t1;next_hand=t1+.042
            body_result=pose.detect_for_video(img,ts)
            face_result=future.result() if future else (face.detect_for_video(img,ts) if face else None)
            packet=track.frame(body_result,face_result,frame.shape[1]/frame.shape[0])
            if hands and sample_ts==t1:
                hand_pose=body_result;hand_side=track.side;hand_ratio=frame.shape[0]/frame.shape[1]
                if args.check: assert not job.result().hand_landmarks
            if latest and time.monotonic()-hand_time<.16:
                packet.update(latest)
                # Close hand demonstrations work even when the pose model loses the torso.
                packet['tracked']=True
            read_ms+=1000*(t1-t0)
            infer_ms+=1000*(time.monotonic()-t1)
            both+=int(packet.get('face',False))
            if args.check:
                assert not packet['tracked']
                print("离线自检通过：抬手、丢肘、手腕越界、姿态及面部模型。未调用摄像头。")
                break
            stabilizer.apply(packet)
            for i,k in enumerate(('l','r')):
                arms[i]+=int(packet.get(k,{}).get('visible',False))
            packet['cameraSource']=True
            sock.sendto(json.dumps(packet,allow_nan=False,separators=(',',':')).encode(),target)
            try:
                command,sender=sock.recvfrom(48)
                if sender==target and command==b'northlight-stop':break
            except BlockingIOError:pass
            if args.loopback_test:time.sleep(.025)
            n+=1
            now=time.monotonic()
            if now-start>= (5 if args.compare else 6):
                before,after,count=stabilizer.quiet
                if count>15:print("小幅动作方向变化均值 %.2f° → %.2f°，样本 %d"%(57.3*before/count,57.3*after/count,count),flush=True)
                stabilizer.quiet=[0.,0.,0]
                print("%s 动捕 %.1f 帧/秒，身体与脸同时识别 %d/%d，读取 %.1f 毫秒，计算 %.1f 毫秒"%("并行" if parallel else "串行",n/(now-start),both,n,read_ms/n,infer_ms/n),flush=True)
                print("左右手臂有效帧 %d / %d（共 %d）"%(arms[0],arms[1],n),flush=True)
                if hands:
                    print("左右手指有效帧 %d / %d（共 %d）"%(hits[0],hits[1],hand_count),flush=True)
                    hits=[0,0];hand_count=0
                arms=[0,0]
                stage+=1;start=now;n=both=0;read_ms=infer_ms=0
                if args.compare and stage==4:break
    except KeyboardInterrupt:pass
    finally:
        pool.shutdown(wait=True)
        if cap is not None:cap.release()
        sock.close();pose.close()
        if face is not None:face.close()
        if hands is not None:hands.close()
if __name__=='__main__':main()
