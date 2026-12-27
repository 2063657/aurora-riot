using UnityEngine;
using System.Runtime.InteropServices;

namespace Northlight {
sealed class MotionCamera {
    // macOS requests camera access only after the operator explicitly presses C.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
    [DllImport("NorthCamera")] static extern int NC_Permission(int ask);
    [DllImport("NorthCamera")] static extern int NC_Running();
    [DllImport("NorthCamera")] static extern int NC_Launch(int test);
    [DllImport("NorthCamera")] static extern void NC_Stop(int hard);
#else
    static int NC_Permission(int ask)=>1;
    static int NC_Running()=>0;
    static int NC_Launch(int test)=>5;
    static void NC_Stop(int hard){}
#endif
    enum Mode { Off, Permission, Opening, Online, Closing, Error }
    Mode state;
    readonly Bridge bridge;
    readonly bool offlineTest;
    float since,signal;
    bool owned;
    int error;
    public MotionCamera(Bridge value,bool test){bridge=value;offlineTest=test;}
    public bool Lit=>state==Mode.Online||state==Mode.Opening||state==Mode.Closing;
    public string Label(bool en){
        switch(state){
            case Mode.Permission:return en?"C   Cancel request":"C   等待授权 · 取消";
            case Mode.Opening:return en?"C   Starting · Cancel":"C   启动中 · 取消";
            case Mode.Online:return en?"C   Camera off":"C   关闭摄像头";
            case Mode.Closing:return en?"Stopping camera…":"正在关闭摄像头…";
            case Mode.Error:return en?"C   Retry camera":"C   重试摄像头";
            default:return en?"C   Start camera":"C   开启摄像头";
        }
    }
    public string Hint(bool en){
        if(state==Mode.Online && Time.unscaledTime-signal>.9f)return en?"Waiting for signal":"正在等待动捕信号";
        if(state!=Mode.Error)return "";
        switch(error){
            case 1:return en?"Allow camera in Privacy & Security":"请在系统设置的隐私与安全性中允许摄像头";
            case 2:return en?"Python 3.13 not found":"未找到本机 Python 3.13";
            case 3:return en?"Check Control next to the game":"请将 Control 文件夹放在游戏旁边";
            case 5:return en?"Open the Mac game":"请打开 Mac 独立游戏";
            case 6:return en?"Quit the other game first":"动捕端口占用，请先退出旧游戏再重试";
            case 7:return en?"Check camera access and device":"请检查摄像头权限及设备连接";
            case 8:return en?"Close the camera launcher":"请在动捕启动器中停止摄像头";
            default:return en?"Camera could not start":"动捕启动失败，请重试";
        }
    }
    void Set(Mode next,int code=0){
        state=next;since=Time.unscaledTime;error=code;
        Debug.Log("NORTH CAMERA "+state+" "+code+(offlineTest?" offline":""));
    }
    public void Toggle(){
        if(state==Mode.Closing)return;
        if(state==Mode.Permission){Set(Mode.Off);return;}
        if(owned||bridge.CameraActive){
            Set(Mode.Closing);
            if(bridge.CameraActive)bridge.StopCamera();
            else if(owned)NC_Stop(0);
            return;
        }
        if(!bridge.EnsureMotion()){Set(Mode.Error,6);return;}
        try{
            int status=offlineTest?1:NC_Permission(1);
            if(status<0)Set(Mode.Error,1);
            else if(status==0)Set(Mode.Permission);
            else Start();
        }catch(System.Exception e){Debug.LogError(e.Message);Set(Mode.Error,4);}
    }
    void Start(){
        int code=NC_Launch(offlineTest?1:0);
        if(code!=0){Set(Mode.Error,code);return;}
        owned=true;
        Set(Mode.Opening);
    }
    public void Tick(){
        float age=Time.unscaledTime-since;
        if(state==Mode.Permission){
            int status=NC_Permission(0);
            if(status>0)Start();
            else if(status<0)Set(Mode.Error,1);
            return;
        }
        if(owned&&NC_Running()==0){
            owned=false;
            if(state!=Mode.Closing){bridge.ForgetCamera();Set(Mode.Error,7);return;}
        }
        if(state==Mode.Closing){
            if(owned&&age>1.25f)NC_Stop(1);
            if(!owned&&!bridge.CameraActive)Set(Mode.Off);
            else if(age>3)Set(Mode.Error,8);
            return;
        }
        if(bridge.CameraActive){
            signal=Time.unscaledTime;
            if(state!=Mode.Online && !(state==Mode.Error&&error==8))Set(Mode.Online);
        }else if(state==Mode.Online&&!owned)Set(Mode.Off);
        else if(owned&&((state==Mode.Opening&&age>18)||(state==Mode.Online&&Time.unscaledTime-signal>8))){
            NC_Stop(1);owned=false;Set(Mode.Error,7);
        }
    }
    public void Close(){
        if(owned){NC_Stop(0);owned=false;}
        else if(bridge.CameraActive)bridge.StopCamera();
    }
}
}
