using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Northlight {
[System.Serializable]
public sealed class HandFrame {
    public float[] curl;
    public float spread,dx,dy,dz,tx,ty,tz;
    public int pose;
    public bool Valid=>curl!=null&&curl.Length==15;
}

sealed class FingerRig {
    static readonly string[] names={"Thumb","Index","Middle","Ring","Pinky"};
    static readonly float[] fan={0,14,4,-6,-17};
    static readonly float[] flex={81,95,63};
    readonly int sign;
    readonly Transform[] bones=new Transform[15];
    readonly Quaternion[] rest=new Quaternion[15];
    readonly float[] bend=new float[15];
    float seen=-100,spread,thumbUp;
    HandFrame cached;
    Quaternion palm;
    bool initialized;
    public int Pose{get;private set;}
    public FingerRig(int s,Dictionary<string,Transform> joints,Dictionary<string,Quaternion> bind){
        sign=s;
        for(int i=0;i<15;i++){
            string key=names[i/3]+(i%3+1)+(s<0?"L":"R");
            bones[i]=joints[key];rest[i]=bind[key];
        }
    }
    public static string Label(int gesture,bool en){
        switch(gesture){
            case 1:return en?"Open":"张掌";
            case 2:return en?"Fist":"握拳";
            case 3:return en?"Thumbs up":"点赞";
            case 4:return en?"Tracking":"跟随";
            case 5:return en?"Point":"指向";
            default:return "—";
        }
    }
    public void Drive(HandFrame data,int preset,bool studio,Transform glove,Quaternion bind,Quaternion natural,float dt){
        bool demo=preset>0;
        if(!demo&&data!=null&&data.Valid){cached=data;seen=Time.unscaledTime;}
        bool live=!demo&&cached!=null&&Time.unscaledTime-seen<.16f;
        Pose=demo?preset:live?cached.pose:0;
        float follow=1-Exp(-dt*(demo?11:live?22:10));
        float open=demo?(preset==1?1:0):live?cached.spread:0;
        thumbUp=Lerp(thumbUp,Pose==3?1:0,follow);
        spread=Lerp(spread,Clamp01(open),follow);
        Quaternion target=natural;
        if(studio){
            // Inspection view: park both wrists in front of the chest.
            Quaternion display=Quaternion.AngleAxis(sign*13,Vector3.up)*Quaternion.AngleAxis(sign*87,Vector3.forward);
            if(Pose==3)display=Quaternion.AngleAxis(sign*85,Vector3.up)*Quaternion.AngleAxis(sign*23,Vector3.forward);
            if(Pose==2)display=Quaternion.AngleAxis(-sign*32,Vector3.up)*Quaternion.AngleAxis(sign*68,Vector3.forward);
            target=display;
        }else if(live){
            Vector3 longAxis=new Vector3(cached.dx,cached.dy,cached.dz)*sign;
            Vector3 across=new Vector3(cached.tx,cached.ty,cached.tz);
            Vector3 normal=Vector3.Cross(longAxis,across);
            if(normal.sqrMagnitude>.15f){
                Quaternion hand=Quaternion.LookRotation(normal,Vector3.Cross(normal,longAxis));
                Vector3 basis=Vector3.right*sign;
                Vector3 old=natural*basis;
                Vector3 corrected=Vector3.RotateTowards(old,hand*basis,1.32f,0);
                target=Quaternion.FromToRotation(hand*basis,corrected)*hand;
            }
        }
        if(!initialized){palm=target;initialized=true;}
        palm=Quaternion.Slerp(palm,target,follow);
        glove.rotation=palm*bind;
        for(int f=0;f<5;f++){
            Quaternion rotation=palm;
            for(int k=0;k<3;k++){
                int i=f*3+k;
                float desired=live?cached.curl[i]:.10f;
                if(demo)desired=preset==1||preset==3&&f==0||preset==5&&f==1?0:1;
                if(studio&&Pose==0)desired=.04f;
                bend[i]=Lerp(bend[i],Clamp01(desired),follow);
                float u=bend[i];
                if(f==0){
                    float up=thumbUp;
                    float pitch=k==0?(12*up-36*u):k==1?(8*up-42*u):(-21*u);
                    float turn=k==0?(-8-8*up+23*u):k==1?(14*u-11*up):26*u;
                    rotation*=Quaternion.AngleAxis(sign*pitch,Vector3.forward)*Quaternion.AngleAxis(sign*turn,Vector3.up);
                }else{
                    if(k==0)rotation*=Quaternion.AngleAxis(sign*fan[f]*spread*(1-u),Vector3.forward);
                    rotation*=Quaternion.AngleAxis(sign*flex[k]*u,Vector3.up);
                }
                bones[i].rotation=rotation*rest[i];
            }
        }
    }
}
}
