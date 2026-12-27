using UnityEngine;
using static UnityEngine.Mathf;
namespace Northlight {
sealed partial class Nicholas {
    // Pose on the local action clock. Leg targets remain in the actor frame
    // until the final shared hinge and outsole solve.
    void DirectBeat(int action,float t,ref Vector3 p,ref Quaternion q,ref Vector3 spine,
                    ref Vector3 head,ref Limbs l,ref Limbs r,ref bool submerged){
        float E(float a,float b)=>Ease(t,a,b);
        float B(float a,float b,float c,float d)=>Beat(t,a,b,c,d);
        float A(float a,float b)=>Arc(t,a,b);
        switch(action){
        case 12:{
            // Conserve lateral momentum after missing the deer. Heels rise
            // first, then the rump makes contact, then the shoulders roll.
            float miss=E(1.07f,1.31f),rise=E(1.87f,2.117f);
            float slip=B(1.15f,1.35f,1.51f,1.685f);
            float slam=B(1.30f,1.56f,1.88f,2.114f),roll=B(1.51f,1.69f,1.74f,1.97f);
            float pedal=Sin(25*t)*roll;
            float x=.58f-.97f*E(1.28f,1.79f);
            p=Vector3.Lerp(p,V(x*(1-rise),.826f+.34f*A(1.20f,1.55f)-.51f*slam+.124f*A(1.56f,1.756f),.05f-.41f*slam),miss);
            q=Quaternion.Slerp(q,Quaternion.Euler(0,27*slam-19*slip,0),miss);
            spine=Vector3.Lerp(spine,V(51*slip+21*slam+63*roll-18*rise,0,-26*slip+9*pedal),miss);
            head=Vector3.Lerp(head,V(-26*slip-21*roll,23*roll,12*slip),miss);
            l.foot=Vector3.Lerp(l.foot,V(-.33f-.09f*slip,-.66f+.60f*slip+.524f*slam+.33f*roll+.13f*pedal,-.51f*Max(slip,slam)),miss);
            r.foot=Vector3.Lerp(r.foot,V(.33f+.12f*slip,-.66f+.43f*slip+.52f*slam+.44f*roll-.13f*pedal,-.54f*Max(slip,slam)),miss);
            l.palm=Vector3.Lerp(l.palm,V(-.68f+.13f*slam,.44f+.79f*slip-.61f*slam,-.27f+.51f*slam+.27f*roll),miss);
            r.palm=Vector3.Lerp(r.palm,V(.74f-.17f*slam,.42f+.69f*slip-.53f*slam+.42f*roll,-.32f+.61f*slam+.15f*roll),miss);
            break;
        }
        case 31:{
            // A moment of suspension, then actual free fall into the fissure.
            float drop=Clamp01((t-.91f)/.388f),outOfPit=E(1.49f,1.88f);
            float hang=E(.79f,.949f)*(1-outOfPit);
            float plunge=drop*drop*(1-outOfPit);
            if(t<=.79f)return;
            p=Vector3.Lerp(p,V(.045f*Sin(19*t),.315f,.13f),hang);
            p.y-=2.84f*plunge;
            p.y+=.56f*A(1.79f,2.064f);
            submerged=t>.95f&&outOfPit<.98f;
            float fold=E(.95f,1.107f)*(1-outOfPit);
            float gather=E(.802f,.958f)*(1-outOfPit);
            l.foot.x=Lerp(l.foot.x,-.291f,gather);r.foot.x=Lerp(r.foot.x,.298f,gather);
            spine=Vector3.Lerp(spine,V(13,-12,8*Sin(t*20)),fold);
            head=Vector3.Lerp(head,V(24,8,4),fold);
            l.foot=Vector3.Lerp(l.foot,V(-.291f,-.59f,-.11f),fold);
            r.foot=Vector3.Lerp(r.foot,V(.298f,-.61f,.04f),fold);
            l.palm=Vector3.Lerp(l.palm,V(-.358f,.99f+.19f*Sin(t*33),-.18f),fold);
            r.palm=Vector3.Lerp(r.palm,V(.358f,1.02f-.18f*Sin(t*33),-.18f),fold);
            break;
        }
        case 10:{
            float coil=B(.014f,.146f,.164f,.256f),air=A(.16f,.83f);
            float windmill=Sin(t*31)*B(.21f,.32f,.61f,.81f);
            p.y+=3.84f*air-.33f*coil+.25f*A(.83f,1.08f);
            p.z+=10.8f*air;
            p.x+=1.32f*air*Sin(9.4f*t);
            spine.x-=36*coil;
            l.foot.y+=.33f*coil;r.foot.y+=.33f*coil;
            l.palm+=V(.14f*windmill,.44f*windmill,.21f*air);
            r.palm+=V(.14f*windmill,-.44f*windmill,-.21f*air);
            break;
        }
        case 36:{
            float tug=B(.14f,.4f,.91f,1.16f);
            float yaw=Sin((t-.22f)*9.2f);
            q=Quaternion.Euler(0,16*tug,44*yaw*tug)*q;
            p.x+=.32f*tug*yaw;
            p.y+=.44f*tug+.21f*A(1.39f,1.697f);
            float grip=B(.5f,.61f,.865f,1.07f);
            l.palm=Vector3.Lerp(l.palm,V(-.16f,.24f,-.39f),grip);
            r.palm=Vector3.Lerp(r.palm,V(.16f,.24f,-.39f),grip);
            head.z-=21*yaw*tug;
            break;
        }
        case 16:{
            float dazed=B(1.35f,1.5f,1.68f,1.84f);
            spine.z+=18*Sin(t*17)*dazed;
            head.z-=25*Sin(t*17+.62f)*dazed;
            head.x+=16*dazed;
            l.palm=Vector3.Lerp(l.palm,V(-.254f,1.036f,-.165f),dazed);
            break;
        }
        }
    }
}
}
