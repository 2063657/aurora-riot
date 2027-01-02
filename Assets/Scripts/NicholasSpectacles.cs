using UnityEngine;
using static UnityEngine.Mathf;

namespace Northlight {
// The weather fronts sweep across the actor in plaza space. Skin, attached
// flames and the puddle must use the same crossing and solidification times.
readonly struct ThermalDuel {
    public readonly float strength,front,drain,freeze;
    public float Liquid=>drain*(1-freeze);
    public Vector4 Uniform=>new Vector4(strength,front,drain,freeze);
    public ThermalDuel(float t){
        float Rise(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
        strength=Rise(.13f,.67f)*(1-Rise(6.44f,6.78f));
        // At first the entire leftward dive ices over, then the returning
        // heat wave engulfs him. Only the standoff splits him down the middle.
        front=1.63f*(1-2*Rise(1.26f,1.73f)+Rise(2.24f,2.78f));
        drain=Rise(4.31f,5.29f);
        freeze=Rise(5.57f,6.43f);
    }
}

sealed partial class Nicholas {
    float stageSize=1;
    public float StageSize=>stageSize;
    bool giantRig;
    public void MakeGiant(Transform parent){
        giantRig=true;
        root.SetParent(parent,false);
        skin.gameObject.layer=0;
        suit.SetFloat("_Giant",1);
    }
    public void GiantFrame(float t,float dt){
        // Keep all IK in metres, then transform the solved, separate skeleton.
        if(t<=dt||stunt!=60)Stunt(60,0);
        Tick(t,Clamp(dt,.001f,.071f),null,false,0,0,0,0,0,0,0,0,0,0);
    }
    // Alternate fixed left/right ankle contacts in plaza space. The first
    // two marks are the stance at entry. The rest reach beyond the lens.
    const float GiantScale=5.86f;
    public static readonly float[] Footfalls={.58f,1.26f,1.94f,2.62f,3.30f,4.53f,5.30f,5.98f,6.66f,7.34f,8.02f};
    static readonly Vector3[] track={
        V(-5.08f,0,21.82f),V(-1.93f,0,18.64f),
        V(-4.28f,0,15.42f),V(-.81f,0,12.32f),
        V(-3.58f,0,9.07f),V(-.32f,0,6.09f),
        V(-2.84f,0,3.17f),V(-.16f,0,.46f),
        V(-1.69f,0,-1.72f),V(1.21f,0,-3.95f),
        V(-1.21f,0,-6.19f),V(1.24f,0,-8.41f),V(-1.21f,0,-10.63f)
    };
    public static Vector3 PrintAt(int index)=>track[index+2]+V(index%2==0?-.15f:.15f,0,-.41f);
    Vector3 march;
    void March(float t,ref Vector3 p,ref Vector3 spine,ref Vector3 head,
               ref Limbs l,ref Limbs r,ref float fluff){
        int k=0;
        while(k<Footfalls.Length-1&&t>=Footfalls[k])k++;
        float a=k==0?-.10f:Footfalls[k-1],b=Footfalls[k];
        float u=InverseLerp(a,b,t),swing=Ease(u,.055f,.952f);
        bool stamp=k==5;
        float side=k%2==0?-1:1;
        float heave=stamp?Beat(u,.04f,.61f,.82f,1):Arc(u,.035f,1);
        float lift=stamp?.69f*heave:.224f*heave;
        var planted=track[k+1];
        var moving=Vector3.Lerp(track[k],track[k+2],swing);
        march=.5f*(moving+planted);
        // Keep the weight over the supporting hip on a high step.
        march.x-=side*(stamp?.49f:.203f)*heave;
        float recoil=Arc(t,a,a+.27f);
        float dip=.089f-.062f*heave+recoil*(k==6?.116f:.049f);
        p.y-=dip;
        float pelvisZ=p.z;
        Vector3 Target(Vector3 mark,float high){
            var offset=(mark-march)/GiantScale;
            return V(offset.x,-.661f+dip+high,offset.z-pelvisZ);
        }
        l.foot=side<0?Target(moving,lift):Target(planted,0);
        r.foot=side>0?Target(moving,lift):Target(planted,0);
        float roll=(stamp?-17:-8)*heave+11*Arc(u,.05f,.44f);
        l.toe.x=side<0?roll:0;r.toe.x=side>0?roll:0;
        r.foot.y+=bootLift;r.toe.x-=31*bootLift;
        float twist=side*(1-2*swing),aim=Beat(t,1.4f,3.61f,4.54f,5.15f);
        spine=V(-9-8*aim-13*recoil,14*twist,5*side*heave);
        head=V(-12-16*aim+6*recoil,-7*twist,-3*side*heave);
        l.palm=V(-.63f-.18f*aim,.03f+.21f*Max(0,twist)+.41f*aim,-.15f-.48f*twist);
        r.palm=V(.63f+.18f*aim,.03f+.21f*Max(0,-twist)+.41f*aim,-.15f+.48f*twist);
        fluff=13*recoil+7*twist;
        Feel(0,recoil,aim,0);
    }
    void StageScale(float t){
        stageSize=1;
        if(giantRig){
            stageSize=GiantScale;
            root.localScale=Vector3.one*stageSize;
            root.position=march;

        }else if(stunt==58){
            float fall=Ease(t,2.26f,3.69f)*(1-Ease(t,4.16f,5.12f));
            stageSize=1-.998f*fall;
            Vector3 p=joints["Pelvis"].position;
            root.position=p*(1-stageSize);
            root.localScale=Vector3.one*stageSize;
        }else if(stunt==60){
            float pancake=Beat(t,4.379f,4.53f,7.43f,7.67f);
            // Between stomps he can only heave part-way out. The final
            // recovery goes through the same contact pose as the last stamp.
            if(stampBeat>1&&t<4.53f){
                float heave=Beat(t,3.35f,3.94f,4.19f,4.53f);
                pancake=Max(pancake,1-(stampBeat==2?.37f:.145f)*heave);
            }
            float wiggle=.093f*Arc(t,6.02f,6.47f)+.154f*Arc(t,6.62f,7.20f);
            // Before the boot leaves he stays jammed in the print. Once
            // clear, the cap and gloves wriggle above its rim in two tries.
            wiggle+=.077f*Beat(t,5.50f,5.93f,7.43f,7.63f);
            if(stampBeat>1){
                float depth=stampBeat-2+Ease(t,4.4f,4.53f);
                root.position+=Vector3.down*(.029f*depth*(1-Ease(t,7.4f,7.68f)));
                wiggle*=1-.19f*depth;
            }
            float pop=Arc(t,7.52f,7.91f),bounce=Arc(t,8.12f,8.39f);
            root.localScale=V(1+.29f*pancake-.109f*pop+.1f*bounce,
                1-.924f*pancake+wiggle+.245f*pop-.142f*bounce,
                1+.31f*pancake-.07f*pop);
        }
        // Cut only the covered cloth, using bind-space coordinates so an
        // unrelated hand passing in front of the mask remains visible.
        var coverage=Vector4.zero;
        if(stunt==62){
            coverage.x=Max(Beat(t,2.91f,2.99f,6.6f,6.71f),Beat(t,7.93f,7.99f,8.31f,8.39f));
            coverage.y=Beat(t,1.12f,1.18f,6.54f,6.61f);
            coverage.z=Beat(t,2.24f,2.31f,6.01f,6.08f);
            coverage.w=Beat(t,2.38f,2.45f,6.105f,6.175f);
        }
        suit.SetVector("_ArmorFit",coverage);
        suit.SetVector("_Spectacle",stunt==59?new ThermalDuel(t).Uniform:Vector4.zero);
    }
    public static float CatchAt(int i)=>3.25f+.47f*i;
    void ShowPose(int id,float t,ref float w,ref Vector3 p,ref Quaternion q,ref Vector3 spine,
                  ref Vector3 head,ref Vector3 hips,ref Limbs l,ref Limbs r,ref float fluff){
        float E(float a,float b)=>Ease(t,a,b);
        float A(float a,float b)=>Arc(t,a,b);
        float B(float a,float b,float c,float d)=>Beat(t,a,b,c,d);
        float seat=0;
        switch(id){
        case 61:PulsePose(id,t,ref w,ref p,ref q,ref spine,ref head,ref hips,ref l,ref r,ref fluff);break;
        case 62:ArmorPose(id,t,ref w,ref p,ref q,ref spine,ref head,ref hips,ref l,ref r,ref fluff);break;
        case 63:BlocksPose(id,t,ref w,ref p,ref q,ref spine,ref head,ref hips,ref l,ref r,ref fluff);break;
        case 57:{
            // Pivot towards the summit on alternating feet, then dodge
            // each large bomb to the clear side of its landing point.
            float watch=B(.14f,.89f,1.94f,2.64f),turn=B(.33f,1.12f,2.42f,3.14f);
            float pivot=A(.31f,.78f)-A(.78f,1.19f),unwind=A(2.48f,2.86f)-A(2.86f,3.22f);
            float left=B(1.77f,2.31f,2.48f,2.97f)+B(4.76f,5.38f,5.64f,6.26f);
            float right=B(2.49f,3.00f,3.22f,3.89f)+B(5.72f,6.35f,6.53f,7.08f);
            float dodge=right-left;
            float hop=A(1.83f,2.43f)+A(2.49f,3.09f)+A(4.82f,5.46f)+A(5.78f,6.46f);
            float duck=B(3.41f,3.85f,4.63f,4.96f);
            float brace=A(2.43f,2.65f)+A(3.09f,3.37f)+A(5.46f,5.74f);
            float shock=A(6.48f,6.88f),shake=Sin(t*29)*(duck+B(6.51f,6.62f,7.11f,7.52f));
            seat=B(6.54f,6.92f,7.73f,8.51f);
            float dip=.29f*duck+.082f*brace;
            p+=V(.62f*dodge+.25f*seat,.41f*hop-dip+.30f*shock,.13f*duck-.19f*hop+.25f*seat);
            q=Quaternion.Euler(0,157*turn-19*dodge+34*duck,9*dodge+22*shock);
            spine=V(8*watch-39*duck-14*brace+28*seat,13*watch,17*dodge+7*shake);
            head=V(27*watch+17*hop-14*duck,31*(watch-turn)-37*dodge,9*shake);
            l.palm=V(-.72f+.41f*duck,.44f+.38f*hop+.52f*duck+.52f*shock,-.26f);
            r.palm=V(.75f-.44f*duck,.48f+.39f*hop+.46f*duck+.47f*shock,-.32f);
            float step=pivot+unwind;
            l.foot+=V(-.08f*hop,dip+.28f*hop+.15f*Max(0,step),.21f*dodge-.13f*step);
            r.foot+=V(.11f*hop,dip+.19f*hop+.15f*Max(0,-step),-.21f*dodge+.13f*step);
            fluff=12*shake;Feel(hop+watch+shock,duck+seat,0,1-watch);break;
        }
        case 58:{
            float grab=B(.22f,.79f,1.39f,2.37f),tug=B(.58f,1.54f,2.52f,2.97f);
            float u=InverseLerp(4.10f,5.13f,t);
            float pull=E(1.94f,3.64f),eject=.12f*u+.88f*u*u*u,air=pull-eject;
            float tumble=E(5.13f,5.83f);
            float fly=B(1.92f,2.73f,4.63f,5.19f);
            seat=B(4.94f,5.13f,5.95f,6.64f);
            float heel=Sin(19*t)*tug,slide=B(5.06f,5.7f,5.87f,6.98f);
            float spin=PI*(3.4f*pull+2.6f*eject),orbit=1.04f*Sin(PI*air)*(1-eject);
            p+=V(-.37f*grab+orbit*Cos(spin)+.47f*slide-.44f*A(4.99f,5.42f),
                 -.29f*grab+.78f*air+.74f*Sin(PI*eject)+.57f*A(5.13f,5.83f)+.41f*A(6.08f,6.84f)+.5f*orbit*Sin(spin),
                 7.82f*air*Lerp(air,1,u)-.32f*seat+.14f*tug-.33f*B(6.19f,6.73f,6.74f,7.12f));
            q=Quaternion.Euler(0,47*grab+360*air,551*pull+169*eject-360*tumble-32*tug+14*heel);
            spine=V(-51*grab+39*seat,11*grab,21*tug+14*seat);head=V(21*grab-12*seat,-39*tug,7*heel);
            l.palm=V(-.62f-.28f*fly,-.46f*grab+.41f*(1-grab)+.48f*fly-.29f*heel,-.69f-.21f*heel);
            r.palm=V(.63f+.31f*fly,-.46f*grab+.38f*(1-grab)+.29f*fly+.31f*heel,-.68f+.21f*heel);
            l.foot+=V(-.11f*tug,.33f*grab+.22f*tug+.17f*heel,.32f*tug);
            r.foot+=V(.13f*tug,.33f*grab+.24f*tug-.19f*heel,.4f*tug);
            Feel(fly+B(.11f,.31f,1.12f,1.63f),B(5.07f,5.13f,5.31f,5.56f),0,tug+seat);
            float shout=B(.09f,.19f,.98f,1.23f)+B(1.42f,1.51f,2.23f,2.31f)+B(2.53f,2.68f,3.19f,3.32f)+B(4.18f,4.34f,4.83f,4.99f);
            comicFace[2]=shout*(.52f+.28f*Sin(21*t));comicFace[29]=shout*.82f;
            break;
        }
        case 59:{
            float ice=B(.13f,.66f,1.19f,1.85f),fire=B(1.19f,1.85f,2.23f,2.92f);
            float skid=A(.13f,.64f),leap=A(1.24f,1.82f),brake=A(1.82f,2.08f);
            float recoil=A(2.27f,2.92f),hop=A(3.61f,4.31f),crunch=A(4.31f,4.57f);
            float lockIn=B(2.4f,2.92f,3.48f,3.74f);
            float relax=Sin(38*t)*lockIn,flip=E(3.6f,4.31f);
            float shell=B(4.05f,4.42f,6.49f,6.76f);
            float flick=Sin(24*t)*B(1.76f,1.93f,2.25f,2.51f);
            float rigid=Sin(54*t)*B(.5f,.66f,1.16f,1.39f);
            float shakeOff=B(6.5f,6.61f,6.84f,7.19f),shudder=Sin(t*34)*shakeOff;
            float bend=.16f*lockIn+.106f*brake+.123f*crunch+.079f*A(6.92f,7.14f);
            p+=V(-.53f*ice+.53f*fire+.04f*relax+.014f*rigid,
                 .15f*skid+.38f*leap+.17f*recoil+1.27f*hop-bend+.22f*A(6.51f,6.92f),.21f*lockIn);
            q=Quaternion.Euler(0,360*flip,0);
            spine=V(-24*lockIn-7*shell+14*shakeOff-14*crunch,23*(ice-fire),
                    15*ice-17*fire+5*relax+9*shudder+6*flick);
            head=V(15*lockIn-9*shell+11*leap,48*(fire-ice)-12*shell,6*rigid-12*shudder);
            l.palm=V(-.74f+.25f*ice,.37f+.54f*ice+.43f*fire+.22f*lockIn+.46f*shell+.16f*shudder+.27f*flick,-.37f);
            r.palm=V(.74f-.24f*fire,.47f+.49f*fire+.17f*lockIn-.24f*shell-.15f*shudder-.27f*flick,-.38f);
            l.foot.y+=.31f*skid+.28f*leap+bend+.14f*hop;
            r.foot.y+=.22f*ice+.33f*recoil+bend+.23f*hop;
            fluff=19*leap-24*brake+14*shudder;
            Feel(ice+fire+shell,B(3.53f,3.61f,3.94f,4.33f)+crunch,shakeOff,lockIn);break;
        }
        case 60:{
            if(giantRig){
                March(t,ref p,ref spine,ref head,ref l,ref r,ref fluff);
            }else{
                float watch=B(.19f,.92f,3.57f,4.23f),pivot=B(.37f,1.25f,2.79f,3.73f);
                float turnStep=A(.37f,.79f)-A(.79f,1.25f)+A(2.8f,3.22f)-A(3.22f,3.72f);
                float fear=B(2.69f,3.44f,4.23f,4.54f),duck=B(4.02f,4.41f,7.39f,7.64f);
                float shock=A(1.26f,1.64f)+A(2.62f,3.14f)+A(3.3f,3.72f);
                float trapped=stampBeat>1?B(3.35f,3.78f,4.16f,4.51f):0;
                float squirm=B(5.65f,6.02f,7.32f,7.56f)+trapped,twitch=Sin(16*t)*squirm;
                if(stampBeat>1){watch=pivot=fear=shock=turnStep=0;duck=1-E(7.39f,7.64f);}
                float pop=A(7.54f,8.12f),land=A(8.12f,8.39f),check=B(8.15f,8.35f,8.56f,8.85f);
                float bend=.19f*duck+.098f*land;
                p+=V(.19f*pivot+.045f*fear*Sin(21*t)+.052f*twitch,
                     .157f*shock+.061f*fear*Abs(Sin(21*t))-bend+.52f*pop,0);
                q=Quaternion.Euler(0,137*pivot-13*twitch,7*pop);
                spine=V(15*watch-24*duck-21*land+9*pop,17*watch,8*shock+11*twitch);
                head=V(29*watch-18*duck-25*check,-29*check-7*twitch,8*shock+4*twitch);
                l.palm=V(-.73f+.31f*duck-.48f*squirm,.35f+.51f*duck+.59f*fear+.46f*pop,-.32f);
                r.palm=V(.73f-.31f*duck+.48f*squirm,.38f+.51f*duck+.69f*fear+.39f*pop,-.36f);
                l.foot.y+=bend+.14f*Max(0,turnStep)+.22f*fear*Max(0,Sin(t*21))+.14f*pop;
                r.foot.y+=bend+.14f*Max(0,-turnStep)+.22f*fear*Max(0,-Sin(t*21));
                l.palm.y+=.37f*twitch;r.palm.y-=.39f*twitch;
                fluff=19*pop-21*land+16*twitch;
                Feel(watch+pop,duck+land,0,fear+check);
            }
            break;
        }
        default:{
            w*=E(1.07f,1.65f);
            float recoil=A(1.58f,2.02f),jump=A(2.04f,3.26f);
            float load=0,jolt=0,side=0;
            for(int i=0;i<6;i++){
                float a=CatchAt(i);
                load+=E(a-.04f,a+.12f)/6;float catchDip=A(a-.05f,a+.24f);
                jolt+=catchDip;side+=(i%2==0?-1:1)*catchDip;
            }
            load*=1-E(5.87f,6.32f);
            float slip=B(5.62f,6.09f,6.35f,6.78f),peek=B(6.64f,7.26f,7.94f,8.47f);
            float step=Sin((t-4.72f)*14)*B(4.72f,5.47f,5.92f,6.28f);
            seat=B(5.97f,6.36f,7.61f,8.65f);
            float bend=.16f*recoil+.15f*load+.102f*jolt;
            float buried=B(6.17f,6.42f,6.82f,7.32f);
            p+=V(.12f*step+.25f*slip-.21f*peek,1.24f*jump-bend+.29f*A(5.91f,6.36f)+.11f*A(6.36f,6.62f),.22f*jump+.52f*slip);
            spine=V(-32*recoil+16*jump+25*load+41*slip-22*seat+26*peek-39*buried,-26*peek,14*side-19*slip+7*step);
            head=V(21*recoil+19*jump-17*load-14*slip-19*buried,28*Sin(5*t)*peek,11*peek);
            float hands=.62f-.29f*load-.17f*jolt+.45f*jump;
            l.palm=V(-.39f-.42f*(jump+slip),hands+.086f*side+.25f*peek,-.66f);
            r.palm=V(.39f+.42f*(jump+slip),hands-.086f*side+.31f*peek,-.66f);
            l.foot.y+=bend+.33f*jump+.19f*Max(0,step);r.foot.y+=bend+.17f*jump+.19f*Max(0,-step);
            fluff=14*side+21*slip;Feel(jump+slip,A(6.32f,6.72f)+recoil,0,load,peek);break;
        }
        }
        if(seat>0){
            p.y-=.49f*seat;
            l.foot=Vector3.Lerp(l.foot,V(-.41f,-.14f,-.54f),seat);
            r.foot=Vector3.Lerp(r.foot,V(.44f,-.14f,-.51f),seat);
            l.toe.x=r.toe.x=49*seat;
        }
    }
}
}
