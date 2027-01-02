using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
// Only the spring uses a scripted path. Free flight uses Stage.PhysicsTick.
static class PlazaArc {
    public const float Gold=1.02f,Pad=1.62f,Heel=2.97f,Seat=4.1f;
    static readonly float Tangent=Tan(46.25f*Deg2Rad*.5f);
    static float Ease(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static float Square(float x)=>x*x;
    static float In(float t,float a,float b)=>Square(InverseLerp(a,b,t));
    static float Out(float t,float a,float b)=>1-Square(1-InverseLerp(a,b,t));
    static float Bow(float t,float a,float b){
        float u=InverseLerp(a,b,t);
        return 4*u*(1-u);
    }
    // Only the first, tallest bounce can touch the centre plaque.
    public static Vector3 Knock(float t,int k){
        float a=t-Gold;
        if(k!=0||a<0||a>.81f)return Vector3.zero;
        return new Vector3(18,145,16)*(Sin(a*24)*Exp(-5.7f*a));
    }
    public static Vector3 Board(float t){
        Vector3 recoil=Knock(t,0);
        // Hud scales the podium by 80% about y=480 on its 1920-high canvas.
        float scale=2*Tangent*6.14f/1920;
        return new Vector3(.8f*recoil.x*scale,1.55f+(864-.8f*(275-recoil.y))*scale,.14f);
    }
    public static float SpringHeight(float t){
        float wind=Ease(t,0,.08f)*(.19f-.156f*Ease(t,.08f,.2f));
        float launch=Bow(t,.2f,.58f)+Bow(t,Pad,1.99f)+Bow(t,Heel,3.41f);
        float rest=Ease(t,.28f,.56f)-Ease(t,3.27f,3.68f);
        float compress=Bow(t,1.49f,1.74f)+Bow(t,2.82f,3.12f);
        return (wind+rest*(.145f-.134f*compress)+.31f*launch)*(1-Ease(t,3.32f,3.68f));
    }
    public static Vector3 Spring(float t,float aspect){
        // First rebound loses height. The second catches only one heel,
        // buckles the coil and throws him sideways onto his seat.
        float high=Out(t,.2f,1.06f)-In(t,1.06f,Pad);
        float low=Bow(t,Pad,Heel);
        float throwUp=Bow(t,Heel,Seat);
        float press=.146f*Bow(t,.01f,.26f)+.17f*Bow(t,1.5f,1.75f)+.19f*Bow(t,2.83f,3.12f);
        float seat=Ease(t,3.52f,Seat)-Ease(t,5.03f,5.67f);
        float y=.826f+1.14f*high+.711f*low+.635f*throwUp-.493f*seat-press;
        y+=.192f*Bow(t,Seat,4.41f)+.065f*Bow(t,4.41f,4.63f);
        float x=-.34f*Ease(t,Pad,Heel)+.657f*Out(t,Heel,Seat)+.084f*Ease(t,Seat,4.54f);
        return new Vector3(x*(1-Ease(t,5.03f,5.69f))*Min(1,aspect/.5f),y,.056f);
    }
}

sealed partial class Hud {
    public float springAge=-1;
}

public sealed partial class Stage {
    bool PlazaBounceTick(float dt){
        bool active=plaza.Theme=="plaza"&&life[3]<=0&&life[2]>0;
        float t=santa.plazaBounceTime=hud.springAge=active?duration[2]-life[2]:-1;
        if(!active)return false;
        var origin=santa.plazaBouncePoint=PlazaArc.Spring(t,cam.aspect);
        jumps=0;dropPower=tilt=tiltV=stagger=staggerV=0;
        float height=Max(0,origin.y-.826f);
        velocity=Clamp((height-lift)/Max(.001f,dt),-7,7);
        lift=height;impact*=Exp(-7*dt);shake*=Exp(-6*dt);
        bool Passed(float beat)=>t>=beat&&t-dt<beat;
        if(Passed(PlazaArc.Gold)){
            shake=Max(shake,.74f);
            plaza.Burst(PlazaArc.Board(t),Amber,41,2.86f);
            chimes.Cue("Collision",.26f+.33f*.74f);
        }
        if(Passed(PlazaArc.Pad)||Passed(PlazaArc.Heel)){
            bool slip=t>=PlazaArc.Heel;
            var foot=new Vector3(slip?-.71f:0,.1f,0);
            plaza.Burst(foot,Rose,slip?43:28,2.2f);
            chimes.Cue(slip?"Squeak":"Pop",.48f);
            shake=Max(shake,slip?.48f:.27f);
        }
        if(Passed(3.17f))chimes.Cue("Whoosh",.35f);
        if(Passed(4.41f))chimes.Cue("Collision",.32f);
        spring*=SmoothStep(1,0,InverseLerp(3.38f,3.72f,t));
        if(Passed(PlazaArc.Seat)){
            lastBounce=time;impact=1;plaza.Landing(time);
            Strike(1.05f,origin);
            chimes.Cue("Ground",.63f);
            if(chimes.CanSpeak)chimes.Say("Oof");
        }
        return true;
    }
}

sealed partial class Nicholas {
    public float plazaBounceTime=-1;
    public Vector3 plazaBouncePoint;
    void PlazaBouncePose(float t,ref float w,ref Vector3 origin,ref Quaternion turn,
        ref Vector3 back,ref Vector3 neck,ref Vector3 hips,ref Limbs left,ref Limbs right,
        ref float fluff,ref float drag,ref Vector3 focus,ref float focusWeight){
        float B(float a,float b,float c,float d)=>Beat(t,a,b,c,d);
        float A(float a,float b)=>Arc(t,a,b);
        float end=Stage.EffectTime(2);
        w=B(0,.115f,end-.28f,end);
        origin=plazaBouncePoint;
        float gold=B(.84f,1.02f,1.09f,1.27f);
        float hit=B(1,1.05f,1.12f,1.33f);
        float press=A(.01f,.26f)+A(1.5f,1.75f)+A(2.83f,3.12f);
        float first=A(.2f,PlazaArc.Pad),second=A(PlazaArc.Pad,PlazaArc.Heel);
        float kickBack=B(1.66f,1.96f,2.27f,2.76f);
        float heel=B(2.56f,2.9f,3.06f,3.28f);
        float spill=A(PlazaArc.Heel,PlazaArc.Seat);
        float seat=B(3.52f,PlazaArc.Seat,5.03f,5.67f);
        float rock=A(4.08f,4.53f)+.32f*A(4.53f,4.78f);
        float push=B(4.89f,5.14f,5.27f,5.57f),thump=B(4.04f,4.12f,4.24f,4.41f);
        float flail=Sin(14*t)*(first+second+spill);
        float shield=B(1.12f,1.39f,2.24f,2.64f);
        float check=B(4.42f,4.75f,4.91f,5.19f);
        turn=Quaternion.Euler(0,12*first-36*second+28*spill,
                -11*first+9*hit+22*second+9*heel-32*spill);
        hips.x=21*rock;
        back=V(-31*press-21*hit+25*kickBack+28*spill+46*rock-34*push,
               -14*heel+12*spill,8*first-13*heel+9*rock);
        neck=V(13*press+19*hit-17*kickBack-19*spill-29*rock+20*push+11*check,
                28*heel-12*check,8*shield-8*rock);
        fluff=21*first-18*gold+26*spill-19*thump;
        drag=22*flail-31*spill;
        for(int s=-1;s<=1;s+=2){
            var limb=s<0?left:right;
            float pedal=Max(0,s*flail);
            float air=first+second+spill;
            limb.Legs(s*(.32f+.076f*air),-.661f+.16f*air+.19f*pedal+.16f*press,
                .014f-.21f*air-.2f*pedal,16*air,-8*s);
            limb.foot=Vector3.Lerp(limb.foot,V(.34f*s,-.18f+.12f*s,-.53f),kickBack);
            limb.foot=Vector3.Lerp(limb.foot,s<0?V(-.405f,-.51f,-.11f):V(.43f,-.15f,-.54f),heel);
            limb.palm=V(s*(.63f+.11f*air),.32f+.31f*air+.41f*s*flail,-.31f-.14f*air);
            limb.palm=Vector3.Lerp(limb.palm,V(s*.52f,.85f,-.17f),gold);
            limb.palm=Vector3.Lerp(limb.palm,V(s*.33f,1.08f,-.18f),shield);
            limb.palm=Vector3.Lerp(limb.palm,V(.79f*s,.48f-.42f*s,-.23f),heel);
            limb.foot=Vector3.Lerp(limb.foot,V(s*.45f,-.134f+(.37f+.09f*s)*rock,-.535f+.092f*rock),seat);
            limb.toe.x=Lerp(limb.toe.x,53+29*rock,seat);
            limb.palm=Vector3.Lerp(limb.palm,V(s*.6f,-.21f+.22f*rock,.14f+.19f*rock),seat);
            if(s<0)limb.palm=Vector3.Lerp(limb.palm,V(-.29f,1.12f,-.1f),check);
            limb.palm=Vector3.Lerp(limb.palm,V(s*.56f,-.22f,-.37f),push);
            if(s<0)left=limb;else right=limb;
        }
        if(gold>0){
            var head=turn*Quaternion.Euler(back)*Quaternion.Euler(neck);
            focus=PlazaArc.Board(t)-head*V(.055f,.51f,.087f);
            focusWeight=gold;
        }
        Feel(first+second+spill,hit+thump,check+push,.71f*seat);
        comicFace[2]=.46f*spill+.14f*seat;
    }
}
}
