using UnityEngine;
using static UnityEngine.Mathf;

namespace Northlight {
public sealed partial class Stage {
    void StartMoonChat(int id){
        float length=LunarCue.BeatLength(id);
        bodyAct=id;freeAfter=time+length;save=life[3]=0;
        if(Isolated){plaza.ClearMoonCues();stings.Clear();}
        plaza.BeginMoonCue(id,time);
        santa.ClearSpill();santa.Stunt(-1,time);santa.React(-1,time);
        santa.StartMoonPose(id,time);
        void S(float u,string clip,float gain=.46f,float kick=0)=>stings.Add((time+length*u,clip,gain,kick,false));
        void V(float u,string clip)=>stings.Add((time+length*u,clip,.51f,0,true));
        if(id==1){
            S(.02f,"Whoosh");V(.103f,"LookOut");
            for(int j=0;j<ShowerTimes.Length;j++){
                float hit=ShowerTimes[j];
                S(hit-.068f,"Whoosh",.29f);
                S(hit,j==3?"Collision":"Rock",.46f+.08f*j,j==3?1:.51f);
            }
            V(.521f,"Yikes");S(.71f,"Ground",.7f,.71f);
            S(.83f,"Clapper",.62f,.43f);V(.853f,"Ouch");
        }else if(id==0){
            S(.024f,"Frost");S(.198f,"Latch");S(.331f,"Honk");V(.369f,"Hey");
            S(.459f,"Whoosh");S(.624f,"Collision",.68f,.61f);V(.839f,"Seriously");
        }else GeologyAudio(id,length);
    }
    internal static readonly float[] ShowerTimes={.19f,.301f,.411f,.508f};
}

sealed partial class Nicholas {
    static void ChatPerformance(ref LunarPose p,int id,LunaBeat b){
        float u=b.t;
        if(id==1){
            float flee=b.B(.152f,.32f,.442f,.591f),hit=b.A(.506f,.71f);
            p.look=42*Sin(u*25)*flee;p.nod=29*(1-b.E(.22f,.43f));
            p.x=-.497f*flee+.62f*b.B(.507f,.699f,.787f,.972f);
            p.z-=.36f*hit;p.phase=u*58;p.stride=flee;
            p.duck=b.A(.303f,.492f);p.Shield(b.B(.205f,.321f,.5f,.537f));
            p.y=.836f*hit;p.flight=p.flail=Clamp01(1.78f*hit);p.bank=-56*hit;
            p.fear=b.B(.093f,.216f,.674f,.723f);p.turn=181*hit;
            p.sit=b.B(.66f,.709f,.884f,.999f);p.grit=1.52f*b.E(.501f,.574f);
            p.Stagger(.711f,.82f,b,-1);p.soot=.42f*b.E(.51f,.582f);
            p.nod-=43*b.A(.824f,.889f);p.tilt=26*b.Ring(.829f);
            p.right=Vector3.Lerp(p.right,V(.221f,1.235f,-.29f),b.B(.847f,.897f,.944f,1));
        }else if(id==0){
            // Each headlight produces a shadow in a different direction.
            float peek=b.B(.142f,.258f,.413f,.491f),jolt=b.A(.318f,.473f);
            float jump=b.A(.475f,.625f),wave=b.B(.652f,.749f,.85f,.958f);
            p.turn=126*peek-87*jump+66*wave;p.look=53*peek-43*jump;
            p.x=-.418f*jolt+.41f*b.B(.478f,.613f,.815f,.991f);
            p.y=.48f*jolt+.78f*jump;p.flight=Max(jump,jolt);
            p.nod=31*b.A(0,.255f);p.bank=19*jolt-36*jump;
            p.flail=p.flight;p.fear=b.B(.203f,.336f,.595f,.73f);
            p.sit=b.B(.585f,.625f,.805f,.973f);p.Stagger(.628f,.741f,b,1);
            p.left=Vector3.Lerp(p.left,V(-.43f+.21f*Sin(u*73),1.054f,-.255f),wave);
            p.tilt=-21*wave;p.duck=b.A(.846f,.95f);
        }else GeologyPose(ref p,id,b);
    }
}
}
