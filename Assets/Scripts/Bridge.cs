using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace Northlight {
[Serializable] public class Limb {
    public bool visible,hand;
    public float ax,ay,az, bx,by,bz;
    public Vector3 Upper => new Vector3(ax,ay,az);
    public Vector3 Lower => new Vector3(bx,by,bz);
}
[Serializable] public class Body {
    public bool tracked,face,cameraSource;
    public float[] expression;
    public float torso,lean,tilt,turn,bow,open,left,right,smile,brow,round;
    public Limb l,r;
    public HandFrame fingersL,fingersR;
}
[Serializable] public class Visitor {
    public string type,name,avatar,message,spell;
    public int count=1,icon=-1;
    [NonSerialized] public int effect,series,tier;
    [NonSerialized] public bool launched,echo,steadyTag;
    [NonSerialized] public Visitor[] credits;
    public Visitor SingleGift(){
        var next=(Visitor)MemberwiseClone();next.count=1;next.photo=null;return next;
    }
    [NonSerialized] public float start; [NonSerialized] public bool combo,team; [NonSerialized] public int personal;
    [NonSerialized] public Texture2D photo;
    [NonSerialized] public float lunarDuration,relayDuration;
    public float ShowFor=>relayDuration>0?relayDuration:lunarDuration>0?lunarDuration:type=="gift"?Stage.EffectTime(effect):combo?2.35f:type=="chat"&&effect>=0?Mathf.Max(2.08f,WinterAct.Get(effect).length):2.08f;
    public bool Map() {
        if(type!="gift"&&type!="like"&&type!="chat")return false;
        name=Trim(name,14).TrimStart('@');
        message=Trim(message,15);
        if(type=="like")effect=3;
        else if(type=="gift"){
            switch(spell){
            case "fly":effect=0;break;
            case "storm":effect=1;break;
            case "spring":effect=2;break;
            case "save":effect=3;break;
            case "rocket":effect=4;break;
            case "ice":effect=5;break;
            case "bauble":case "meteor":effect=6;break;
            case "volcano":effect=7;break;
            case "void":effect=8;break;
            case "duel":effect=9;break;
            case "giant":effect=10;break;
            case "pulse":effect=11;break;
            case "armor":effect=12;break;
            case "blocks":effect=13;break;
            default:return false;
            }
        }
        else effect=WinterAct.Map(message);
        return true;
    }
    static string Trim(string s,int n){
        if(string.IsNullOrEmpty(s))return "";
        s=s.Replace("\n"," ").Replace("\r"," ").Trim();
        if(s.Length<=n)return s;
        return s.Substring(0,char.IsHighSurrogate(s[n-1])?n-1:n);
    }
}

// Loopback only. Bounded nonblocking work per frame even when many viewers arrive.
sealed class Bridge : IDisposable {
    Socket body, chat;
    EndPoint sender=new IPEndPoint(IPAddress.Loopback,0);
    EndPoint camera;
    readonly byte[] stop=Encoding.ASCII.GetBytes("northlight-stop");
    readonly int motionPort;
    public bool EnsureMotion(){
        if(body==null)body=Bind(motionPort);
        return body!=null;
    }
    public bool CameraActive=>Connected && pose!=null && pose.cameraSource;
    public void ForgetCamera(){
        if(pose!=null&&pose.cameraSource){pose=null;last=-100;camera=null;}
    }
    public void StopCamera(){
        if(camera==null||body==null)return;
        try{body.SendTo(stop,camera);}catch(SocketException){}
    }
    readonly byte[] buffer=new byte[65536];
    public Body pose; public float last=-100;
    public bool Live=>pose!=null && pose.tracked && Time.unscaledTime-last<.36f;
    public bool FeedOk=>chat!=null;
    public bool Connected=>Time.unscaledTime-last<.65f;
    public Bridge(int port=15105){motionPort=port;body=Bind(port);chat=Bind(port+1);}
    static Socket Bind(int port){
        Socket s=null;
        try{
            s=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
            s.Blocking=false;s.Bind(new IPEndPoint(IPAddress.Loopback,port));return s;
        }catch(Exception e){s?.Close();Debug.LogWarning("UDP "+port+" "+e.Message);return null;}
    }
    public void Read(Func<Visitor,bool> act,Func<string,string> command){
        for(int j=0;j<2;j++){
            var s=j==0?body:chat;if(s==null)continue;
            for(int i=0;i<12;i++){
                try{
                    if(!s.Poll(0,SelectMode.SelectRead))break;
                    int n=s.ReceiveFrom(buffer,ref sender);
                    if(n<3||n>48000)continue;
                    var text=Encoding.UTF8.GetString(buffer,0,n);
                    if(j==0){
                        pose=JsonUtility.FromJson<Body>(text);last=Time.unscaledTime;
                        if(pose!=null&&pose.cameraSource)camera=sender;
                    }
                    else{
                        string reply="denied";
                        if(text.StartsWith("panel:"))reply=command(text.Substring(6));
                        else {var v=JsonUtility.FromJson<Visitor>(text);if(v!=null&&v.Map()&&act(v))reply="accepted";}
                        s.SendTo(Encoding.UTF8.GetBytes(reply),sender);
                    }
                }catch(SocketException){break;}catch(ArgumentException){}
            }
        }
    }
    public void Dispose(){body?.Close();chat?.Close();}
}
}
