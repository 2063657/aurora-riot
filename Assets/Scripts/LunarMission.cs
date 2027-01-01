using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Plaza {
    static Quaternion SpinPart(float t,int j)=>Quaternion.Euler(t*247+j*13,j*48-t*312,176*t+j*57);
    void MoonChatFrame(float now,Nicholas a){
        float alarm=0;
        for(int k=0;k<running.Length;k++){
            if(!running[k])continue;
            float u=MoonAge(k);
            if(u<0){running[k]=false;continue;}
            if(k==31||k==2)alarm=Max(alarm,Sin(PI*u));
            Mission(k,new LunaBeat(u),lastFrame[k],a);
            lastFrame[k]=u;
        }
        // A free-form chat only gets a brief radio acknowledgement.
        float reply=(time-replyAt)/.76f;
        if(reply>=0&&reply<1){
            var source=antenna.position;
            Flash(source,Mint,.73f*Sin(PI*reply),1.4f);
            for(int i=0;i<11;i++){
                float k=Clamp01((reply-i*.023f)*1.31f);
                var pos=Vector3.Lerp(a.Right,source,k)+Vector3.up*(.61f*Sin(PI*k));
                stars.Dot(pos,.138f,Tint(Mint,(1-i*.074f)*Sin(k*PI)),k*3);
            }
        }
        Shader.SetGlobalFloat("_StationAlert",alarm);
    }
    void Mission(int id,LunaBeat b,float previous,Nicholas a){
        float u=b.t;
        bool Hit(float q)=>previous<q&&u>=q;
        float E(float q,float r)=>b.E(q,r);
        float B(float q,float r,float s,float end)=>b.B(q,r,s,end);
        float show=B(.01f,.127f,.796f,.97f);
        switch(id){
        case 1:
            MeteorShower(b);
            for(int k=0;k<Stage.ShowerTimes.Length;k++){
                float at=Stage.ShowerTimes[k];
                RainImpact(k,at,u,Hit(at),false);
            }
            if(u>.712f&&u<.833f){
                float height=2.95f*(1-b.R(.712f,.833f));
                Prop(Kit.Stone,a.HatTop+P(height*.22f,height+.08f,0),.128f,SpinPart(u*4,22));
            }
            Eject(a.HatTop,(u-.833f)/.115f,.52f,.35f,47);
            break;
        case 0:Eclipse(b,a);break;
        case 31:case 2:case 41:case 30:Geology(id,b,previous,a);break;
        case 3:{
            // Triangulate a return beacon on the suit, then sweep down to the boot prints.
            float lockOn=E(.04f,.35f),sweep=E(.322f,.842f);
            var aim=Vector3.Lerp(a.Belt,a.HatTop,lockOn)*(1-sweep)+P(a.Belt.x,.05f,a.Belt.z)*sweep;
            var feed=Vector3.Lerp(antenna.position,aim,lockOn);
            float power=B(.007f,.17f,.41f,.58f);
            PlasmaLine(antenna.position,feed,Mint,.044f,power);
            Flash(feed,Mint,power,1.16f);
            Flash(a.Belt,Color.white,b.A(.23f,.493f),1.62f);
            float radius=.374f+.32f*Sin(PI*sweep)+.47f*E(.789f,.991f);
            for(int k=0;k<44;k++){
                float angle=2*PI*k/44+3.4f*u;
                Vector3 Ring(float r)=>aim+P(Cos(r),0,Sin(r))*radius;
                if(k%11<9)PlasmaLine(Ring(angle),Ring(angle+.131f),Ice,.024f,B(.251f,.363f,.786f,.982f));
                if(k%11==0)Flash(Ring(angle),Mint,.52f*show,.239f);
            }
            break;}
        }
    }
}
}
