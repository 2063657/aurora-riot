using UnityEngine;
using static UnityEngine.Mathf;

namespace Northlight {
public sealed partial class Stage {
    int moonAct=-1;
    float moonAt,moonLast;
    // The gift reserves the usual slot. Nothing is started on the winter actor.
    bool StartMoonGift(int i){
        if(plaza.Theme!="moon"||i<0||i>=duration.Length||i==3)return false;
        moonAct=i;moonAt=time;moonLast=-1;
        protectUntil=time+LunarCue.FilmLength(i);
        System.Array.Clear(life,0,life.Length);
        jumps=fastLanding=0;dropPower=fly=spring=wind=save=lift=velocity=stagger=staggerV=tilt=tiltV=impact=0;
        santa.StopMoonChat();santa.Stunt(-1,time);santa.ClearSpill();santa.React(-1,time);
        void S(float u,string clip,float gain=.53f,float kick=0)=>stings.Add((time+LunarCue.FilmLength(i)*u,clip,gain,kick,false));
        void V(float u,string clip)=>stings.Add((time+LunarCue.FilmLength(i)*u,clip,.62f,0,true));
        switch(i){
            case 1:
                S(.01f,"Ground");V(.093f,"LookOut");S(.114f,"Gale",.67f,.24f);
                S(.263f,"GaleHit",.8f,.574f);V(.29f,"HangOn");
                S(.41f,"Whoosh",.6f);S(.46f,"Gale",.62f);V(.526f,"Whoa");
                S(.595f,"Collision",.87f,.92f);S(.701f,"Ground",.78f,1.09f);
                V(.753f,"Muffled");S(.887f,"Frost",.28f);V(.911f,"Oof");break;
            case 2:RallyCues();break;
            case 6:
                V(.045f,"LookOut");
                for(int k=0;k<Salvo.Length;k++){
                    var t=Salvo[k];bool heavy=k==5||k==10;
                    S(t-.061f,"Whoosh",heavy?.64f:.28f);
                    S(t,heavy?"PulseBlast":k%2==0?"Rock":"Ground",heavy?.89f:.55f,heavy?1.23f:.48f);
                }
                V(.28f,"Whoa");S(.427f,"Collision",.63f,.84f);V(.453f,"Oof");
                V(.609f,"Yikes");S(.756f,"Collision",.76f,1.07f);V(.803f,"Muffled");
                S(.895f,"Clapper",.61f,.36f);V(.91f,"Seriously");break;
            case 10:HareCues();break;
        }
        return true;
    }
    void CancelMoonGift(){
        if(moonAct<0)return;
        moonAct=santa.LunarAct=-1;
        plaza.EndLunarProps();
    }
    internal static readonly float[] Salvo={.114f,.163f,.211f,.241f,.273f,.313f,.46f,.509f,.545f,.565f,.598f,.687f,.737f};
    void MoonGiftStep(){
        if(moonAct<0)return;
        float u=(time-moonAt)/LunarCue.FilmLength(moonAct);
        if(u>=1||time>=protectUntil){CancelMoonGift();return;}
        santa.LunarAct=moonAct;santa.LunarAge=u;
        // First frame past each impact, including when the renderer skips a frame.
        void Hit(float when,float strength,float x=0,float z=0){
            if(moonLast<when&&u>=when)plaza.GroundHit(new Vector3(x,0,z),strength);
        }
        switch(moonAct){
            case 1:Hit(.26f,.58f);Hit(.47f,.82f);Hit(.595f,.91f,-.42f);Hit(.701f,1,.59f);break;
            case 2:Hit(.172f,.93f,.12f);Hit(.406f,.47f,.67f);Hit(.655f,.65f,-.55f);Hit(.771f,1f,-.42f);Hit(.904f,.43f,-.33f);break;
            case 6:Hit(.427f,.7f);Hit(.756f,1);break;
            case 10:Hit(.219f,.98f,-.81f,.18f);Hit(.344f,.77f,.39f);Hit(.565f,.97f,-.35f);Hit(.733f,1,.83f);Hit(.81f,.87f);break;
        }
        moonLast=u;
    }
}

sealed partial class Nicholas {
    static void GiftPerformance(ref LunarPose p,int id,LunaBeat b){
        float u=b.t;
        float E(float a,float c)=>b.E(a,c);
        float A(float a,float c)=>b.A(a,c);
        float B(float a,float c,float d,float e)=>b.B(a,c,d,e);
        switch(id){
        case 1:{
            float brace=B(.038f,.149f,.39f,.455f),turn=A(.263f,.41f);
            float roll=A(.447f,.595f),bounce=A(.595f,.702f),buried=B(.642f,.702f,.79f,.923f);
            p.x=.641f*turn-.73f*B(.389f,.574f,.591f,.698f)+.476f*B(.621f,.706f,.85f,.999f);
            p.z+=.673f*brace-.44f*roll;
            p.turn=132*brace-68*roll;p.stride=brace;p.phase=u*75;
            p.duck=brace;p.bend=-37*brace;p.shiver=brace;p.Shield(brace);
            p.y=.928f*roll+.394f*bounce;p.bank=-27*turn+360*E(.445f,.589f)+63*bounce;
            if(u>.592f)p.bank-=360;
            p.flight=Clamp01(1.46f*(roll+bounce));p.flail=p.flight;
            p.sit=B(.654f,.702f,.844f,.963f);p.bend-=59*buried;p.tilt=17*buried;
            p.Stagger(.705f,.775f,b,1);p.fear=B(.038f,.19f,.6f,.709f);
            p.grit=1.78f*E(.21f,.547f);p.soot=.43f*E(.62f,.723f);
            p.right=Vector3.Lerp(p.right,V(.26f,1.28f,-.315f),B(.734f,.79f,.912f,.954f));
            p.nod=31*A(.808f,.893f)-39*A(.893f,.968f);break;}
        case 2:RallyPose(ref p,b);break;
        case 6:{
            float run=B(.087f,.147f,.278f,.329f),leap=A(.306f,.427f),blast=A(.596f,.756f);
            p.phase=u*101;p.stride=run;
            p.x=.604f*run*Sin(u*32)-.55f*B(.309f,.414f,.573f,.688f)+.441f*blast;
            p.z+=.63f*blast-.4f*leap;
            p.duck=A(.204f,.305f);p.Shield(B(.138f,.244f,.295f,.335f));
            p.look=44*Sin(33*u)*run;p.nod=31*A(.017f,.206f);
            p.y=.914f*leap+1.56f*blast;p.bank=64*leap-43*blast;
            p.flip=360*E(.599f,.754f);p.turn=146*leap;
            p.flight=p.flail=Clamp01((leap+blast)*1.5f);p.fear=B(.079f,.169f,.737f,.8f);
            p.sit=B(.409f,.431f,.462f,.55f)+B(.726f,.756f,.881f,1);
            p.bend=-35*A(.447f,.573f)-41*A(.763f,.865f);
            p.shiver=.85f*p.sit;p.grit=1.4f*E(.225f,.321f);p.soot=.54f*E(.308f,.343f)+.77f*E(.593f,.634f);
            p.Stagger(.433f,.51f,b,-1);p.Stagger(.758f,.868f,b,1);
            p.Hands(.481f,-.084f,-.36f,p.sit);
            p.right=Vector3.Lerp(p.right,V(.21f,1.236f,-.24f),A(.897f,.994f));
            p.nod-=44*A(.893f,.941f);p.tilt=27*b.Ring(.895f);break;}
        case 10:HarePose(ref p,b);break;
        }
    }
}
}
