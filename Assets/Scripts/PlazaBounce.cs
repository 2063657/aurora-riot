using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
// The actor, followers, medals and impacts all sample the gift's local clock.
// The airborne intervals return to the same pose before gravity is restored.
static class PlazaArc {
    public const float Roof=1.66f,Left=2.59f,Right=3.8f,Drop=5.04f;
    public const float Gold=1.02f,Pad=1.54f,Silver=2.06f,Bronze=3.07f,Seat=4.36f;
    public static readonly float Tangent=Tan(46.25f*Deg2Rad*.5f);
    static float Ease(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static float Square(float x)=>x*x;
    static float In(float t,float a,float b)=>Square(InverseLerp(a,b,t));
    static float Out(float t,float a,float b)=>1-Square(1-InverseLerp(a,b,t));
    static float Bow(float t,float a,float b){
        float u=InverseLerp(a,b,t);
        return 4*u*(1-u);
    }
    // A shared field in viewport space. Once the field pivots, the whole
    // tableau accelerates along the same axis, with short rebounds at contact.
    public static float Side(float t){
        return -In(t,1.83f,Left)+.12f*Bow(t,Left,2.81f)
            +2*In(t,2.81f,Right)-.14f*Bow(t,Right,4.01f)-Out(t,4.01f,4.35f);
    }
    public static float Rise(float t){
        float height=In(t,.04f,Roof)-.09f*Bow(t,Roof,1.89f)
            -.39f*Ease(t,1.86f,Left)-.13f*Ease(t,2.84f,Right);
        return height*(1-In(t,4.51f,Drop));
    }
    public static Vector3 Gravity(float t,float aspect){
        float wall=Max(.22f,Tangent*6*aspect-.66f);
        float dip=.275f*Bow(t,Drop,5.32f)+.087f*Bow(t,5.32f,5.54f);
        return new Vector3(wall*Side(t),.826f+2.02f*Rise(t)-dip,.056f);
    }

    // The 80% scoreboard transform is about y=480 in Hud's 1920-high canvas.
    // Reuse its recoil to keep the cap in contact during the initial deflection.
    public static Vector3 Knock(float t,int k){
        float a=t-(k==0?Gold:k==1?Silver:Bronze);
        if(k>2||a<0||a>.81f)return Vector3.zero;
        float r=Sin(a*24)*Exp(-5.7f*a);
        if(k==2){
            // The bronze medal is caught, dragged down and then flicks free.
            float tug=Ease(a,.04f,.24f)-Ease(a,.29f,.47f);
            return new Vector3(54,118,24)*r+new Vector3(-48,-106,-19)*tug;
        }
        return k==0?new Vector3(13,142,18)*r:new Vector3(-55,133,-25)*r;
    }
    public static Vector3 Board(float t,int k,float aspect){
        Vector3 recoil=Knock(t,k);
        float x=(k==0?0:(k==1?-1:1)*(aspect>1?350:296))+recoil.x;
        float y=(k==0?275:296)-recoil.y;
        float scale=2*Tangent*6.14f/1920;
        return new Vector3(.8f*x*scale,1.55f+(864-.8f*y)*scale,.14f);
    }
    public static Vector3 Spring(float t,float aspect){
        float gold=InverseLerp(.38f,Gold,t)-In(t,1.13f,Pad);
        float silver=Out(t,1.62f,Silver)-In(t,2.14f,2.56f);
        float bronze=Out(t,2.56f,Bronze)-In(t,3.56f,Seat);
        float seat=Ease(t,3.73f,Seat)-Ease(t,5.19f,5.74f);
        float air=Out(t,.20f,.38f)-In(t,1.13f,Pad)+Out(t,1.62f,Silver)
            -In(t,2.14f,2.56f)+Out(t,2.56f,Bronze)-In(t,3.56f,Seat);
        float y=.826f+.55f*air-.493f*seat-.209f*Bow(t,.01f,.20f);
        y+=.712f*gold+1.12f*silver+.76f*bronze-.15f*Bow(t,Pad,1.62f)-.15f*Bow(t,2.49f,2.63f);
        y+=.152f*Bow(t,Seat,4.66f)+.048f*Bow(t,4.66f,4.85f);
        float x=Board(Silver,1,aspect).x*(Ease(t,1.13f,Silver)-Ease(t,2.14f,2.56f))
              +Board(t,2,aspect).x*(Ease(t,2.56f,Bronze)-Ease(t,3.56f,Seat));
        return new Vector3(x,y,.056f);
    }
}

sealed partial class Hud {
    public float springAge=-1;
}

public sealed partial class Stage {
    bool PlazaBounceTick(float dt){
        int id=plaza.Theme!="plaza"||life[3]>0?-1:life[0]>0?0:life[2]>0?2:-1;
        santa.plazaBounceId=id;
        hud.springAge=id==2?duration[2]-life[2]:-1;
        if(id<0)return false;
        float t=santa.plazaBounceTime=duration[id]-life[id];
        float aspect=santa.plazaBounceAspect=cam.aspect;
        var origin=santa.plazaBouncePoint=id==0?PlazaArc.Gravity(t,aspect):PlazaArc.Spring(t,aspect);
        jumps=0;dropPower=tilt=tiltV=stagger=staggerV=0;
        float height=Max(0,origin.y-.826f);
        velocity=Clamp((height-lift)/Max(.001f,dt),-7,7);
        lift=height;impact*=Exp(-7*dt);shake*=Exp(-6*dt);
        bool Passed(float beat)=>t>=beat&&t-dt<beat;
        void Contact(Vector3 p,Color c,float power){
            shake=Max(shake,power);
            plaza.Burst(p,c,41,2.86f);
            chimes.Cue("Collision",.26f+.33f*power);
        }
        if(id==0){
            bool left=Passed(PlazaArc.Left);
            if(left||Passed(PlazaArc.Right))
                Contact(new Vector3((left?-1:1)*(6*PlazaArc.Tangent*aspect-.09f),origin.y+.22f,0),Ice,.86f);
            if(Passed(PlazaArc.Roof))Contact(new Vector3(0,4.04f,0),Ice,.97f);
            fly*=SmoothStep(1,0,InverseLerp(4.47f,PlazaArc.Drop,t));
        }else{
            if(Passed(PlazaArc.Gold))Contact(PlazaArc.Board(t,0,aspect),Amber,.65f);
            if(Passed(PlazaArc.Silver))Contact(PlazaArc.Board(t,1,aspect),Ice,.76f);
            if(Passed(PlazaArc.Pad)||Passed(2.56f)){
                plaza.Burst(new Vector3(-.32f,.1f,0),Rose,34,2.4f);
                chimes.Cue("Pop",.45f);
            }
            if(Passed(PlazaArc.Bronze))Contact(PlazaArc.Board(t,2,aspect),Rose,.82f);
            spring*=SmoothStep(1,0,InverseLerp(2.65f,2.94f,t));
        }
        if(Passed(id==0?PlazaArc.Drop:PlazaArc.Seat)){
            lastBounce=time;impact=1;plaza.Landing(time);
            Strike(id==0?1.32f:1.05f,Vector3.zero);
            chimes.Cue("Ground",.63f);
            if(chimes.CanSpeak)chimes.Say("Oof");
        }
        return true;
    }
}

sealed partial class Plaza {
    void ParcelFlight(int i,float t,float seed,float r,FloorItem item,out Vector3 target,out Vector3 drift){
        // Preserve the layout of the gifts through lift-off. A different
        // distance to each wall, not an orbit, creates the depth of the group.
        float lag=.023f+.036f*seed+.053f*(1-item.mobility);
        float local=t-lag,side=PlazaArc.Side(local),up=PlazaArc.Rise(local);
        Vector3 pos=item.Position;
        float z=Lerp(pos.z,.43f+1.83f*r,StepAt(local,.08f,1.55f));
        float top=(6+z)*PlazaArc.Tangent;
        float wall=top*cam.aspect-item.radius;
        float x=Lerp(pos.x,Sign(side)*wall,Abs(side));
        float y=Lerp(item.pivot,1.55f+top-item.radius-.17f*seed,up);
        target=new Vector3(x,y,z);
        drift=new Vector3(.72f*Sign(pos.x)*seed,-3.2f-r,-.86f*r);
    }
}

sealed partial class Nicholas {
    public int plazaBounceId=-1;
    public float plazaBounceTime,plazaBounceAspect;
    public Vector3 plazaBouncePoint;
    void PlazaBouncePose(float t,ref float w,ref Vector3 origin,ref Quaternion turn,
        ref Vector3 back,ref Vector3 neck,ref Vector3 hips,ref Limbs left,ref Limbs right,
        ref float fluff,ref float drag,ref Vector3 focus,ref float focusWeight){
        float B(float a,float b,float c,float d)=>Beat(t,a,b,c,d);
        float A(float a,float b)=>Arc(t,a,b);
        float end=Stage.EffectTime(plazaBounceId);
        w=B(0,.115f,end-.28f,end);
        origin=plazaBouncePoint;
        if(plazaBounceId==0){
            float air=B(.09f,1.31f,4.61f,5.03f);
            float side=-PlazaArc.Side(t);
            float wall=B(2.50f,2.59f,2.68f,2.95f)-B(3.68f,3.83f,3.92f,4.14f);
            float crown=B(1.50f,1.66f,1.76f,1.98f),fall=B(4.41f,4.81f,5.03f,5.21f);
            float shock=Abs(wall)+B(1.63f,1.68f,1.76f,1.94f)+B(5,5.06f,5.18f,5.41f);
            float land=B(4.99f,5.14f,5.31f,5.73f);
            float phase=2*PI*(Ease(t,.05f,1.54f)+2*Ease(t,1.54f,4.35f));
            float sweep=Sin(phase)*air,kick=Sin(2*phase+.64f)*air;
            float tumble=23*A(1.89f,2.55f)-31*A(2.81f,3.78f)+18*A(3.92f,4.35f);
            turn=Quaternion.Euler(7*sweep,17*sweep-9*wall,24*side+tumble-6*wall);
            back=V(11*air-27*shock-38*land+19*fall,13*kick-11*land,13*side-12*sweep+16*land);
            neck=V(-12*air+17*crown+24*land,17*side-11*kick,-18*wall-9*land);
            fluff=19*sweep-28*fall+21*shock;
            drag=37*side-21*wall-24*kick;
            for(int s=-1;s<=1;s+=2){
                var limb=s<0?left:right;
                float pedal=Max(0,s*kick),brace=Max(0,-s*wall);
                limb.Legs(s*(.32f+.14f*air),-.66f+.19f*air+.29f*pedal,
                    .014f-.23f*air-.26f*pedal,16*air+25*pedal,-8*s);
                limb.palm=V(s*(.63f+.14f*air),.32f+.36f*air+.41f*s*sweep,-.31f-.18f*s*kick);
                limb.palm=Vector3.Lerp(limb.palm,V(s*.53f,.64f,-.11f),brace);
                limb.palm=Vector3.Lerp(limb.palm,V(s*.51f,1.07f,-.12f),crown);
                limb.palm=Vector3.Lerp(limb.palm,V(s*.43f,1.14f,-.15f),fall);
                limb.palm=Vector3.Lerp(limb.palm,V(s*.55f,-.18f,-.42f),land);
                if(s<0)left=limb;else right=limb;
            }
            focusWeight=crown;
            focus=V(-.055f,3.56f+.047f*shock,.035f);
            Feel(air+.7f*fall,shock,.5f*land,.62f*land);
            comicFace[2]=.4f*fall+.21f*air;
            return;
        }

        float gold=B(.81f,1.02f,1.11f,1.29f),silver=B(1.86f,2.06f,2.16f,2.36f);
        float catchBar=B(2.86f,3.07f,3.48f,3.69f);
        float hit=B(.99f,1.04f,1.13f,1.32f)+B(2.03f,2.09f,2.16f,2.34f)+B(3.05f,3.09f,3.18f,3.32f);
        float launch=B(.18f,.38f,1.22f,1.54f)+B(1.62f,1.93f,2.18f,2.56f)+B(2.56f,2.87f,3.84f,4.34f);
        float compress=A(.01f,.20f)+B(1.39f,1.56f,1.63f,1.84f)+B(2.4f,2.56f,2.61f,2.78f);
        float bank=A(.38f,.98f)-A(1.13f,1.54f)-A(2.56f,3.04f);
        float flip=Ease(t,1.63f,2.04f)+Ease(t,2.15f,2.56f);
        float springBack=A(3.43f,4.32f);
        float seat=B(3.85f,4.34f,5.18f,5.71f),rock=B(4.34f,4.56f,4.62f,5.02f);
        float push=B(5.03f,5.27f,5.36f,5.68f),thump=B(4.31f,4.38f,4.55f,4.76f);
        float flail=Sin(15*(t-.38f))*B(.38f,.62f,3.56f,3.84f);
        turn=Quaternion.Euler(0,19*bank+13*springBack,-33*bank+29*springBack-180*flip);
        hips.x=17*rock;
        back=V(-29*compress-18*hit+32*springBack+46*rock-38*push,
               8*bank-9*push,7*bank+6*rock);
        neck=V(15*compress+14*hit+14*catchBar-17*springBack-25*rock+16*push,-8*bank,6*silver-5*rock);
        fluff=27*bank-19*gold+32*springBack-23*thump;
        drag=28*flail-33*springBack;
        for(int s=-1;s<=1;s+=2){
            var limb=s<0?left:right;
            float pedal=Max(0,s*flail);
            limb.Legs(s*(.32f+.093f*launch),-.661f+.18f*launch+.26f*pedal+.19f*hit,
                .014f-.23f*launch-.228f*pedal,14*launch,-8*s);
            limb.foot=Vector3.Lerp(limb.foot,V(s*.37f,-.52f,-.39f),silver);
            limb.palm=V(s*(.63f+.11f*launch),.32f+.36f*launch+.43f*s*flail,-.31f-.15f*launch);
            limb.palm=Vector3.Lerp(limb.palm,V(s*.49f,.99f,-.24f),gold);
            limb.palm=Vector3.Lerp(limb.palm,V(s*.63f,.22f,.13f),compress);
            var reach=PlazaArc.Board(t,2,plazaBounceAspect)-origin;
            limb.palm=Vector3.Lerp(limb.palm,reach+V(.132f*s,0,-.12f),catchBar);
            limb.foot=Vector3.Lerp(limb.foot,V(s*.453f,-.134f+(.36f+.084f*s)*rock,-.535f+.092f*rock),seat);
            limb.toe.x=Lerp(limb.toe.x,53+29*rock,seat);
            limb.palm=Vector3.Lerp(limb.palm,V(s*.63f,-.21f+.22f*rock,.14f+.19f*rock),seat);
            limb.palm=Vector3.Lerp(limb.palm,V(s*.56f,-.22f,-.37f),push);
            if(s<0)left=limb;else right=limb;
        }
        if(gold>0){
            var head=turn*Quaternion.Euler(back)*Quaternion.Euler(neck);
            focus=PlazaArc.Board(t,0,plazaBounceAspect)-head*V(.055f,.51f,.087f);
            focusWeight=gold;
        }
        origin+=Vector3.up*(PlazaArc.Knock(t,1).y*silver+PlazaArc.Knock(t,2).y*catchBar)*.00218f;
        Feel(launch,hit+thump,push,.71f*seat);
        comicFace[2]=.46f*springBack+.14f*seat;
    }
}
}
