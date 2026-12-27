using UnityEngine;
using static UnityEngine.Mathf;
namespace Northlight {
sealed partial class Nicholas {
    public static float MagnetSwing(float t)=>Beat(t,.073f,.268f,.561f,.78f)*Sin(14*(t-.107f));
    public static float MagnetThrow(float t)=>Beat(t,.58f,.782f,.853f,1.04f)-.27f*Beat(t,.942f,1.039f,1.085f,1.246f);
    public Vector3 Belt=>joints["Spine"].position+new Vector3(0,-.017f,0);
    public Vector3 HatTop=>joints["Head"].position+FaceRot*new Vector3(.055f,.525f,.087f);
    public bool AtGlass {get;private set;}
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static float Ease(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static float Arc(float t,float a,float b){
        float u=InverseLerp(a,b,t);
        return 4*u*(1-u);
    }
    public static float Slide(float age){
        float u=InverseLerp(1.98f,2.32f,age);
        return u*u*(1.7f-.7f*u);
    }
    public static Vector3 RollCenter(float age){
        float a=Ease(age,.42f,.80f),b=Ease(age,.8f,1.23f),c=Ease(age,1.23f,1.44f);
        return V(.38f*a-.73f*b+.14f*c,1+.067f*Arc(age,.42f,1.03f)+.105f*Max(0,-Cos(RollAngle(age)*Deg2Rad)),
                 -.42f+.12f*a+.13f*b-.04f*c);
    }
    public static float RollAngle(float age)=>-729*Ease(age,.42f,1.41f)+9*Ease(age,1.41f,1.48f);

    // IK targets are expressed relative to the pelvis, before the whole-body
    // turn. A separate wrist frame lets fingers stay attached during a roll.
    struct Limbs {
        public Vector3 palm,foot,toe;
        public float glass;
        public void Legs(float x,float y,float z,float pitch=0,float turn=0,float roll=0){
            foot=V(x,y,z);toe=V(pitch,turn,roll);
        }
    }
    readonly float[] comicFace=new float[41];
    float specialFace,press,charge;
    bool belowStage;
    void Feel(float surprise=0,float shut=0,float grumpy=0,float worried=0,float grinAmount=0){
        shut=Clamp01(shut);
        float scale=(1-shut)/Max(1,surprise+grumpy+worried+grinAmount);
        comicFace[37]=surprise*scale;comicFace[38]=grumpy*scale;
        comicFace[39]=worried*scale;comicFace[36]=grinAmount*scale;
        comicFace[0]=comicFace[1]=shut;
        comicFace[10]=comicFace[22]=.7f*shut;
        comicFace[11]=comicFace[23]=.57f*shut;
        comicFace[34]=.48f*shut;
    }
    void BlendJoint(string name,Quaternion q,float w){
        Transform bone=joints[name];
        bone.rotation=Quaternion.Slerp(bone.rotation,q*bind[name],w);
    }
    // Use measured link lengths. Project the elbow or the knee into the
    // intersection circle of the two reach spheres, even on a moving slab.
    static void Reach(Transform upper,Transform lower,Transform end,Vector3 target,Vector3 pole,float amount){
        Vector3 a=lower.position-upper.position,b=end.position-lower.position;
        Vector3 d=target-upper.position;
        if(d.sqrMagnitude<.0001f)return;
        float l=Clamp(d.magnitude,Abs(a.magnitude-b.magnitude)+.002f,a.magnitude+b.magnitude-.001f);
        d.Normalize();
        float x=(l*l+a.sqrMagnitude-b.sqrMagnitude)/(2*l);
        Vector3 bend=Vector3.ProjectOnPlane(pole,d);
        if(bend.sqrMagnitude<.0001f)bend=Vector3.Cross(d,Abs(d.y)<.9f?Vector3.up:Vector3.right);
        Vector3 knee=d*x+bend.normalized*Sqrt(Max(0,a.sqrMagnitude-x*x));
        Quaternion r1=Quaternion.FromToRotation(a,knee),r2=Quaternion.FromToRotation(b,d*l-knee);
        Quaternion old=lower.rotation;
        upper.rotation=Quaternion.Slerp(Quaternion.identity,r1,amount)*upper.rotation;
        lower.rotation=Quaternion.Slerp(old,r2*old,amount);
    }
    void PhysicalComedy(float age,float lift,float sinceEvent,float sinceLand,float wind,float sky){
        press=specialFace=charge=0;
        belowStage=AtGlass=false;
        if(age<0||HandStudio||Preview>=0)return;
        // Independent air poses must yield to both early rescue and the
        // damped landing. A new event can be cast without changing the stunt id.
        bool drifting=stunt<0&&(eventKind==0||eventKind==1);
        if(!drifting && (stunt!=2 && (stunt<4||stunt==9||stunt>16&&stunt<30||stunt>42)))return;
        float duration=drifting?10.5f:stunt==2?5.85f:stunt==4?6.05f:stunt==5?6.15f:
            stunt==6?5.7f:stunt==8?3.15f:WinterAct.Get(stunt>=30?stunt:stunt==7?1:stunt-3).span;
        float t=drifting?sinceEvent:age;
        if(t<0||t>=duration)return;
        float B(float a,float b,float c,float d)=>Beat(t,a,b,c,d);
        float E(float a,float b)=>Ease(t,a,b);
        float A(float a,float b)=>Arc(t,a,b);
        float w=B(0,.115f,duration-(stunt==42?.27f:.23f),duration);

        System.Array.Clear(comicFace,0,comicFace.Length);
        Vector3 origin=V(0,.826f,.056f),back=Vector3.zero,neck=Vector3.zero,hips=Vector3.zero;
        Quaternion turn=Quaternion.identity;
        Vector3 focus=Vector3.zero;
        float focusWeight=0,fluff=0,drag=0;
        Limbs left=new Limbs(),right=new Limbs();
        left.Legs(-.323f,-.661f,.014f,0,8);
        right.Legs(.323f,-.661f,.014f,0,-8);
        left.palm=V(-.62f,.32f,-.32f);right.palm=V(.62f,.32f,-.32f);
        void Sit(float f){
            origin.y-=.493f*f;
            left.foot=Vector3.Lerp(left.foot,V(-.45f,-.138f,-.54f),f);
            right.foot=Vector3.Lerp(right.foot,V(.49f,-.138f,-.53f),f);
            left.toe.x=right.toe.x=53*f;
        }
        void Flounder(float mix,float swing,float height){
            left.palm=Vector3.Lerp(left.palm,V(-.8f+.18f*swing,height+.45f*swing,-.28f-.25f*swing),mix);
            right.palm=Vector3.Lerp(right.palm,V(.8f+.18f*swing,height-.45f*swing,-.28f+.25f*swing),mix);
            left.foot.y+=.28f*mix*Max(0,swing);
            right.foot.y+=.28f*mix*Max(0,-swing);
        }
        // Fall in the sagittal plane. Lead with the seat, then the shoulders,
        // let the feet swing up, and catch the body with a delayed elbow plant.
        void Backfall(float seat,float roll,float kick){
            Sit(seat);
            float pedal=Sin(t*19)*kick;
            back.x+=73*roll;hips.x+=39*roll;neck.x-=34*roll;
            left.foot+=V(.15f*roll,.51f*roll+.16f*pedal,.13f*roll);
            right.foot+=V(-.14f*roll,.58f*roll-.16f*pedal,.18f*roll);
            left.toe.x+=33*roll;right.toe.x+=38*roll;
            left.palm=Vector3.Lerp(left.palm,V(-.69f,-.19f+.51f*roll+.24f*pedal,.24f*roll),seat);
            right.palm=Vector3.Lerp(right.palm,V(.66f,-.17f+.45f*roll-.26f*pedal,.31f*roll),seat);
        }
        switch(stunt){
        case -1:{
            // Weightlessness: reaching for purchase, inversion, then a failed
            // breaststroke. In a vortex the boots lead and his torso trails.
            float current=Clamp01(wind+sky);
            float aloft=SmoothStep(0,1,InverseLerp(.18f,.64f,lift))*current;
            float down=Beat(sinceLand,0,.24f,.96f,1.38f)*(1-current);
            w*=Max(aloft,down);
            if(down>aloft){
                float collapse=Beat(sinceLand,.09f,.31f,.50f,.93f);
                if(eventKind==1){
                    Sit(.94f);
                    origin.x=-.18f*collapse;
                    back=V(-29,26,74*collapse+11*Sin(16*t));
                    neck=V(12,-17,-28*collapse);
                    left.palm=V(-.71f,-.17f,-.35f);
                    right.palm=V(.46f-.41f*collapse,.94f-.3f*collapse,-.31f);
                    drag=-31*collapse;
                }else{
                    Backfall(1,collapse,collapse);
                    back.z=-13*Sin(18*t)*collapse;
                }
                Feel(0,collapse,0,1-collapse);
            }else{
                bool storm=wind>.3f;
                float spin=B(1.34f,1.87f,2.31f,3.14f)+B(4.13f,4.59f,4.93f,5.78f);
                float twist=Sin(4.5f*t),thresh=Sin(12*t),kick=Sin(8*t),dip=A(2.58f,3.04f)+A(5.26f,5.72f);
                float bank=storm?72*twist+38*thresh:24*Sin(2.76f*t);
                // Complete turns around the body centre, without breaking the
                // bind pose or projecting a leg through the skating surface.
                float rolls=storm?E(.9f,1.72f)-E(3.04f,3.83f)+E(4.84f,5.67f):
                                  .5f*(E(1.34f,1.87f)+E(2.31f,3.14f)+E(4.13f,4.59f)+E(4.93f,5.78f));
                turn=Quaternion.Euler(0,storm?32*Cos(4.5f*t):21*twist,bank+360*rolls);
                origin=joints["Pelvis"].position+V(.07f*twist,.18f,-.07f*dip)-turn*Vector3.up*.18f;
                back=V(-31*dip+9*thresh,9*twist,-14*thresh);
                neck=V(14*dip+7*thresh,-19*kick,12*twist);
                left.Legs(-.4f,-.39f+.24f*kick,-.24f-.35f*kick,16);
                right.Legs(.37f,-.33f-.26f*kick,-.24f+.33f*kick,21);
                left.palm=V(-.69f+.26f*kick,.61f+.52f*thresh,-.38f+.25f*thresh);
                right.palm=V(.61f+.27f*kick,.72f-.52f*thresh,-.38f-.25f*thresh);
                float guard=storm?B(1.74f,2.02f,2.54f,2.76f)+B(4.1f,4.28f,4.65f,4.93f):0;
                left.palm=Vector3.Lerp(left.palm,V(-.12f,.98f,-.42f),guard);
                right.palm=Vector3.Lerp(right.palm,V(.19f,1.12f,-.24f),guard);
                float clutch=B(2.63f,2.93f,3.45f,3.82f),reachOut=B(3.56f,3.91f,4.29f,4.67f);
                back.x-=57*clutch;back.z+=42*reachOut;
                left.foot=Vector3.Lerp(left.foot,V(-.26f,.06f,-.43f),clutch);
                right.foot=Vector3.Lerp(right.foot,V(.29f,.08f,-.44f),clutch);
                left.palm=Vector3.Lerp(left.palm,left.foot,clutch);
                right.palm=Vector3.Lerp(right.palm,right.foot,clutch);
                Flounder(reachOut,Sin(23*t),storm?1.19f:.33f);
                origin.x+=reachOut*(storm?-.52f:.41f);
                drag=41*twist;fluff=31*kick;
                Feel(1-spin,Max(guard,.78f*dip),0,spin);
                comicFace[2]=.35f*Abs(thresh);
            }
            break;
        }
        case 2:{
            // Each bounce folds in a different direction. Preserve Stage's
            // actual arc and stagger, taking over at the seat of the last fall.
            float wave=Sin(8*t),slip=t<1?1:t<2?-1:1;
            float fly=Ease(lift,.04f,.62f),tuck=fly*Max(0,Cos(t*6.9f));
            if(t<3.91f){
                w*=.82f*fly;
                origin=joints["Pelvis"].position;
                turn=Quaternion.Euler(0,29*wave,slip*(54+33*wave));
                back.x=-58*tuck+31*wave;
                neck.x=20*tuck;
                left.Legs(-.42f,-.32f+.32f*wave,-.36f);
                right.Legs(.43f,-.32f-.32f*wave,-.35f);
                Flounder(1,Sin(15*t),.81f);
                Feel(1-tuck,tuck,0,tuck);
            }else{
                float rollBack=Beat(sinceLand,.13f,.49f,.66f,1.16f);
                float seat=Beat(sinceLand,.015f,.24f,1.14f,1.74f);
                w*=seat*(1-fly);
                Backfall(1,rollBack,rollBack);
                back.z=16*wave;neck.z=-9*wave;
                Feel(.18f,rollBack,.37f,1-rollBack);
            }
            break;
        }
        case 4:{
            // First double somersault is ballistic. The last spark catches him
            // as he checks his trousers, launching a second, sideways cartwheel.
            float rub=B(2.66f,3.08f,4.11f,4.23f),burst=B(4.11f,4.19f,4.75f,4.96f);
            float flip=E(4.16f,4.79f),sit=B(4.75f,4.93f,5.46f,5.95f);
            w*=Clamp01(rub+burst+sit);
            origin+=V(.21f*Sin(4*PI*flip)*burst,lift+.15f*burst-.34f*rub,0);
            Sit(sit);
            turn=Quaternion.Euler(0,-59* rub,360*flip);
            back=V(-41*rub+22*burst,0,37*Sin(16*t)*rub-27*sit);
            neck=V(15*rub,71*rub,-12*burst+17*sit);
            left.foot.y+=.34f*rub;right.foot.y+=.34f*rub;
            left.palm=V(-.37f-.1f*Sin(18*t),.16f-.15f*rub,.29f*rub-.22f);
            right.palm=V(.59f,.47f+.36f*rub,-.41f);
            Flounder(burst,Sin(21*t),1.04f);
            Feel(burst,B(4.74f,4.83f,4.98f,5.23f),rub,sit);break;
        }
        case 5:{
            float chatter=B(2.33f,2.76f,3.35f,3.76f),skid=B(3.31f,3.56f,3.82f,4.02f);
            float splat=B(3.58f,3.96f,4.33f,4.83f),brace=B(3.92f,4.16f,5.32f,5.95f);
            float twitch=chatter*Sin(32*t),kick=Sin(t*14)*splat;
            w*=B(2.33f,2.76f,5.41f,6.06f);
            Sit(Clamp01(splat+.92f*brace));
            origin+=V(.49f*skid-.34f*splat+.04f*twitch,.24f*A(3.56f,3.96f)+.086f*A(3.96f,4.23f),0);
            back=V(-29*chatter-29*brace+36*splat,41*skid,8*twitch+91*splat+18*brace);
            hips.z=41*splat;neck=V(11*chatter-8*twitch+19*brace,-11*skid,-18*splat);
            left.foot.y+=.19f*splat+.12f*kick;right.foot.y+=.53f*splat-.14f*kick;
            left.palm=V(-.16f-.61f*brace,.52f-.74f*brace,-.41f);
            right.palm=V(.13f-.27f*splat+.5f*brace,.64f+.17f*twitch-.39f*brace,-.37f);
            Flounder(skid,Sin(16*t),.77f);
            Feel(skid,B(3.83f,3.94f,4.09f,4.67f),.6f*chatter,brace);
            comicFace[2]=.21f+.25f*twitch;break;
        }
        case 6:{
            float stumble=B(2.55f,2.78f,2.95f,3.24f),fall=B(2.81f,3.15f,3.56f,4.23f);
            float sit=B(3.56f,4.21f,4.59f,5.19f),stride=Sin((t-2.58f)*24);
            float home=E(2.53f,3.19f);
            w*=B(2.52f,2.83f,5.08f,5.6f);
            Sit(sit);
            origin+=V(-.17f*fall,.08f*stumble*Abs(stride)-.48f*fall+.11f*A(3.15f,3.46f),1.44f*(1-home)-.41f*fall);
            back=V(-78*fall+22*sit,-7*sit,14*stride*stumble-18*fall);
            hips.x=-67*fall;neck=V(31*fall,-12*fall,17*Sin(9*t)*sit);
            // To get from prone to seated the boots must travel around
            // the hips rather than straight through the hip sockets.
            float sweep=4*fall*sit;
            origin.y+=.16f*sweep;
            left.foot+=V(0,.48f*fall,.59f*fall)+V(-.22f,-.185f,-.04f)*sweep;
            right.foot+=V(0,.65f*fall,.52f*fall)+V(.22f,-.185f,-.04f)*sweep;
            left.palm=V(-.49f,.32f-.49f*fall,-.27f-.76f*fall);
            right.palm=V(.49f,.36f-.53f*fall+.52f*sit,-.26f-.75f*fall);
            Flounder(stumble,stride,.83f);
            Feel(stumble,B(3.08f,3.16f,3.51f,3.92f),sit,fall);
            comicFace[0]=Max(comicFace[0],.41f*sit);break;
        }
        case 7:{
            // He has just shielded his eyes. The snow runs down the collar,
            // he hunches, shakes it out and brushes snow from opposite shoulders.
            float cringe=B(.42f,.64f,.74f,.94f),shake=B(.69f,.81f,1.02f,1.21f);
            float toss=Sin(24*t)*shake,sweep=B(.99f,1.12f,1.28f,1.46f);
            w*=E(.39f,.64f);
            origin.y-=.24f*cringe+.17f*shake;
            back=V(-36*cringe-15*shake,19*toss-21*sweep,-13*cringe+21*toss-14*sweep);
            neck=V(5*cringe+14*shake,-31*toss+32*sweep,11*toss);
            left.palm=V(-.21f-.51f*shake,1.02f-.62f*shake-.63f*sweep,-.49f);
            right.palm=V(.68f-.8f*sweep,.68f+.24f*toss-.17f*sweep,-.53f);
            left.foot.y+=.25f*cringe+.16f*shake;right.foot.y+=.25f*cringe+.16f*shake;
            fluff=29*toss;drag=18*toss;
            Feel(.12f,cringe+.51f*shake,sweep);break;
        }
        case 8:{
            // The floor gives way under him twice, with the boot heels catching
            // on the second edge. His palms arrest the fall before standing.
            float drop=B(1.19f,1.64f,2.35f,2.96f),rock=B(1.49f,1.81f,1.98f,2.4f);
            float springback=A(1.64f,1.91f),brace=B(2.16f,2.39f,2.60f,3.08f);
            float stagger=A(1.06f,1.64f);
            w*=E(.86f,1.13f);
            Backfall(drop,rock,rock);
            origin+=V(-.23f*stagger+.12f*brace,.36f*springback-.28f*(1-drop)*(1-E(1.07f,1.26f)),.27f*drop);
            back+=V(-46*(1-E(1.09f,1.46f))-46*brace,31*stagger,42*rock-45*brace);
            neck+=V(28*brace+22*(1-drop),-15*rock,9*rock);
            Flounder(stagger,Sin(16*t),.76f);
            left.palm=Vector3.Lerp(left.palm,V(-.51f,-.17f,-.29f),brace);
            right.palm=Vector3.Lerp(right.palm,V(.7f,.36f,-.29f),brace);
            Feel(stagger,B(1.58f,1.64f,1.87f,2.1f),brace,rock);break;
        }
        case 11:{
            // Snowball streaks past. He ducks sideways, then reaches out to
            // inspect the hole before another piece of glass breaks free.
            float duck=B(.02f,.25f,.41f,.6f),reach=B(.86f,1.018f,1.09f,1.19f);
            float dodge=B(.51f,.708f,.803f,.956f);
            origin+=V(-.59f*duck+.21f*reach+.52f*dodge,-.34f*duck-.38f*dodge,-.71f*reach);
            back=V(-31*duck-18*reach-41*dodge,-30*duck+29*dodge,38*duck-24*reach-29*dodge);
            neck=V(23*duck+28*reach+25*dodge,-7*duck+15*reach-19*dodge,-13*duck+9*reach);
            left.palm=V(-.6f+.31f*duck,.66f+.47f*duck-.31f*reach,-.36f-.32f*duck);
            right.palm=V(.64f-.50f*duck-.29f*reach,.82f+.22f*duck+.31f*reach,-.41f-.46f*reach);
            left.foot.y+=.42f*duck+.28f*dodge;right.foot.y+=.41f*duck+.28f*dodge;
            Feel(reach,B(.31f,.37f,.47f,.64f)+dodge,0,duck);
            comicFace[1]=Max(comicFace[1],.89f*reach);break;
        }
        case 13:{
            // Pie sticks to the muzzle. First wipe merely pushes the cream to
            // the other side; the second wipe ends with a disgusted hand flick.
            float hit=A(.28f,.59f),wipe=B(.44f,.54f,.87f,1.01f);
            float flick=B(.86f,.97f,1.02f,1.19f),sideSwipe=Sin((t-.53f)*14)*wipe;
            float sit=B(.32f,.56f,.75f,1.12f);
            Sit(.9f*sit);origin.z+=.36f*hit+.32f*sit;
            back=V(53*hit-19*wipe,-25*sideSwipe,-17*hit+9*sideSwipe-27*flick);
            neck=V(-15*hit+7*wipe,14*sideSwipe,9*flick);
            left.palm=V(-.61f-.18f*hit,.31f+.65f*hit-.41f*sit,-.29f);
            right.palm=V(.61f+.17f*hit,.43f+.46f*hit+.33f*flick,-.37f);
            right.palm=Vector3.Lerp(right.palm,V(.13f-.27f*sideSwipe,.97f+.09f*Cos(18*t),-.39f),wipe);
            Flounder(flick,.54f,.55f);
            Feel(B(.08f,.19f,.28f,.33f),B(.28f,.32f,.55f,.67f),wipe,.84f*flick);
            comicFace[12]=comicFace[24]=.8f*flick;break;
        }
        case 14:{
            // The first strike stiffens him. He checks a glove and promptly gets
            // hit on the opposite side. Hold the coiled silhouette for one beat.
            float first=A(.15f,.53f),second=A(.766f,1.05f),shock=first+second;
            float check=B(.48f,.61f,.73f,.80f),fall=B(.98f,1.08f,1.16f,1.28f);
            float rattle=Sin(59*t)*shock;
            w=B(.01f,.139f,1.12f,1.28f);
            Sit(.93f*fall);
            origin+=V(.21f*first-.29f*second+.05f*rattle,.52f*first+.81f*second+.068f*rattle,.13f*second);
            turn=Quaternion.Euler(0,-23*shock-29*check,31*first-62*second+12*rattle);
            back=V(17*shock-39*fall+9*rattle,8*rattle,-12*check-21*fall);
            neck=V(19*shock-21*check,8*rattle,-15*shock+21*fall);
            left.palm=V(-.55f-.48f*shock+.32f*check,.33f+.41f*first+.71f*second+.23f*rattle+.52f*check,-.32f-.25f*check);
            right.palm=V(.55f+.49f*shock,.32f+.79f*first+.26f*second-.28f*rattle-.37f*fall,-.31f);
            left.foot+=V(-.17f*shock,.41f*first,.34f*first);right.foot+=V(.13f*shock,.51f*second,-.33f*second);
            charge=shock;drag=18*rattle;fluff=21*shock;
            Feel(shock,B(.15f,.19f,.25f,.29f)+B(.991f,1.05f,1.11f,1.26f),0,check);
            comicFace[2]=.43f*shock;break;
        }
        case 15:{
            // He leans into the gust, is flattened by it and then, after the
            // wind cuts, rolls over the hand he used as an anchor.
            float push=B(.05f,.19f,.35f,.48f),sail=B(.22f,.49f,.76f,.94f),fight=Sin(32*t)*sail;
            float dip=B(.83f,.96f,1.08f,1.24f);
            origin+=V(-.14f*push+.36f*sail+.17f*dip,.89f*sail+.18f*fight-.47f*dip,.17f*dip);
            turn=Quaternion.Euler(0,9*push,-107*sail);
            hips.z=-31*dip;back=V(-24*push+14*sail,-18*push,32*push-69*dip+8*fight);
            neck=V(8*push,-12*sail,21*dip+10*fight);
            left.palm=V(-.65f+.55f*push-.24f*sail,.53f+.51f*push+.59f*sail,-.42f);
            right.palm=V(.69f-.11f*sail,.34f-.48f*dip+.21f*fight,-.37f);
            left.foot+=V(-.21f*sail,.11f*sail+.52f*dip+.12f*fight,-.21f*dip);
            right.foot+=V(.17f*sail,.36f*sail+.56f*dip-.18f*fight,-.53f*dip);
            // Only reach down once the coat has settled on the snow.
            float bend=B(1.17f,1.41f,1.48f,1.71f);
            float thread=B(1.435f,1.581f,1.61f,1.687f);
            float hem=B(1.591f,1.733f,1.896f,2.042f),tug=A(1.738f,1.941f);
            origin+=V(-.23f*bend,-.34f*bend-.058f*tug,-.045f*bend);
            left.foot+=V(.12f*bend,.34f*bend+.058f*tug,.16f*bend);
            right.foot+=V(.12f*bend,.34f*bend+.058f*tug,.27f*bend);
            back+=V(-59*bend-12*hem,14*bend-9*hem,-9*bend+6*tug);
            neck+=V(-12*bend-9*hem,16*bend,7*tug);
            left.palm=Vector3.Lerp(left.palm,V(-.38f,-.327f,-.604f),bend);
            right.palm=Vector3.Lerp(right.palm,V(.18f,-.294f,-.622f),bend);
            left.palm=Vector3.Lerp(left.palm,V(-.43f,.71f,-.53f),thread);
            right.palm=Vector3.Lerp(right.palm,V(.21f,.66f,-.61f),thread);
            left.palm=Vector3.Lerp(left.palm,V(-.34f-.102f*tug,.161f-.18f*tug,-.37f),hem);
            right.palm=Vector3.Lerp(right.palm,V(.34f+.102f*tug,.161f-.18f*tug,-.37f),hem);
            drag=-73*sail+9*fight;
            Feel(.91f*sail,.73f*push+dip,push,0);
            comicFace[31]=.96f*sail;break;
        }
        case 36:{
            // The clasp reverses first. The rest of the body overshoots it.
            float grip=B(.08f,.31f,1.172f,1.404f);
            float swing=MagnetSwing(t-.063f),lag=MagnetSwing(t-.141f);
            float cast=MagnetThrow(t-.056f),trail=MagnetThrow(t-.158f)-cast;
            float landing=B(1.278f,1.429f,1.572f,1.889f);
            float kick=Sin(28*t)*grip;
            origin+=V(.86f*swing+.077f*kick,.63f*grip+.34f*cast+.092f*Abs(kick)-.49f*landing+.17f*A(1.446f,1.647f),1.79f*cast-.51f*landing);
            turn=Quaternion.Euler(0,28*lag,-36*swing+24*lag);
            hips=V(21*trail-59*landing,0,0);
            back=V(-21*grip-76*landing+48*trail,-16*lag,27*(lag-swing));
            neck=V(26*grip+42*landing-21*trail,11*kick,13*lag);
            left.Legs(-.30f,-.66f+.29f*Max(0,kick)+.55f*landing,.54f*trail+.21f*kick+.54f*landing,-32*landing);
            right.Legs(.31f,-.66f+.27f*Max(0,-kick)+.61f*landing,.54f*trail-.24f*kick+.49f*landing,-32*landing);
            left.palm=V(-.61f+.26f*(lag-swing),.37f+.46f*grip+.33f*kick-.56f*landing,-.24f+.57f*trail-.8f*landing);
            right.palm=V(.61f+.26f*(lag-swing),.37f+.49f*grip-.33f*kick-.56f*landing,-.24f+.57f*trail-.8f*landing);
            Feel(grip,landing,grip,.38f*landing);break;
        }
        case 10:{
            // Catapult turns his entire body sideways. He plants his outer
            // hand as the feet overtake him, then rolls off the raised slab.
            float fling=B(.15f,.34f,.56f,.85f),crash=E(.58f,.83f),rise=E(1.11f,1.42f);
            float brace=crash*(1-rise),flight=A(.16f,.83f),bounce=A(.83f,1.08f);
            origin+=V(-.47f*E(.16f,.76f)*(1-rise)+.21f*bounce,1.52f*flight-.46f*brace+.22f*bounce,-.29f*flight-.13f*brace);
            turn=Quaternion.Euler(0,31*fling,98*fling+720*E(.177f,.82f));
            back=V(-19*brace,-8*fling,19*fling+64*brace);
            hips.z=26*brace;neck.z=-21*brace;
            left.Legs(-.28f+.41f*brace,-.66f+.21f*fling+.5f*brace,-.25f*fling-.35f*brace,19*fling);
            right.Legs(.3f+.21f*brace,-.66f+.48f*fling+.57f*brace+.23f*bounce,-.17f*brace,16*brace);
            left.palm=V(-.54f-.33f*fling-.19f*brace,.3f+.37f*fling-.53f*brace,-.22f);
            right.palm=V(.55f-.38f*fling-.44f*brace,.36f+.73f*fling+.076f*brace,-.4f-.108f*brace);
            Feel(fling,B(.74f,.81f,.95f,1.09f),0,brace);break;
        }
        case 12:{
            float skate=B(.13f,.26f,1.18f,1.32f);
            float spin=E(.28f,1.22f),latch=E(1.09f,1.36f),hop=A(.25f,.57f)+A(.57f,.94f)+A(.94f,1.27f);
            float step=Sin(24*t)*skate*(1-latch),brake=A(1.31f,1.65f),slump=B(1.52f,1.75f,1.83f,2.06f);
            // His heels try to keep up, cross, and splay. The hands remain
            // planted on the deer while the seat slides out from underneath.
            origin+=V(skate*.54f*Sin(6*t)+.273f*latch+.11f*brake-.13f*slump,.139f*hop-.36f*latch-.093f*brake-.117f*slump,.225f*skate);
            turn=Quaternion.Euler(0,720*spin-32*latch,0);
            hips.z=16*step;back=V(23*skate-22*latch,0,32*skate*Cos(9*t)-13*latch-16*slump);
            neck=V(-15*skate+11*latch,18*latch,13*latch+19*slump);
            left.Legs(-.31f-.19f*skate-.104f*slump,-.66f+.29f*Max(0,step)+.38f*latch+.22f*slump,.23f*step-.53f*slump-.07f*latch,13*skate+46*slump);
            right.Legs(.31f+.19f*skate+.136f*slump,-.66f+.29f*Max(0,-step)+.38f*latch+.17f*slump,-.23f*step-.48f*slump-.07f*latch,14*skate+43*slump);
            left.palm=V(-.67f-.19f*skate,.53f+skate*(.26f+.42f*Sin(23*t)),-.27f);
            right.palm=V(.67f+.19f*skate,.53f+skate*(.26f-.42f*Sin(23*t)),-.27f);
            left.palm=Vector3.Lerp(left.palm,Quaternion.Inverse(turn)*(V(.86f,.78f,-.42f)-origin),latch);
            right.palm=Vector3.Lerp(right.palm,Quaternion.Inverse(turn)*(V(1.07f,.87f,-.30f)-origin),latch);
            Feel(skate,B(1.25f,1.34f,1.47f,1.61f)+.53f*slump,0,latch);break;
        }
        case 16:{
            float squash=E(.28f,.44f),kick=B(.39f,.54f,1.02f,1.24f),peek=B(1.08f,1.23f,1.42f,1.57f);
            float wobble=kick*Sin(23*t),stand=E(1.19f,1.43f);
            float shove=A(.58f,.81f)+A(.84f,1.12f),dizzy=B(1.39f,1.54f,1.66f,1.84f);
            Sit(squash*(1-stand));
            origin.x=.069f*wobble+.018f*peek+.11f*dizzy*Sin(21*t);
            float misstep=B(1.354f,1.527f,1.638f,1.842f);
            origin.x-=.345f*misstep;
            left.foot.x-=.24f*A(1.356f,1.641f);
            left.foot.y+=.225f*A(1.356f,1.62f);
            right.foot.y+=.218f*A(1.62f,1.844f);
            origin.y+=.14f*shove-.14f*misstep;
            origin.z+=.084f*squash*(1-stand);
            back=V(-8*squash*(1-stand),0,-9*wobble-5*peek+17*dizzy*Sin(21*t));
            neck=V(15*peek,16*peek+29*dizzy*Cos(21*t),21*peek);
            left.foot.y+=kick*.26f+.29f*wobble;right.foot.y+=kick*.26f-.29f*wobble;
            left.foot.z-=.17f*kick;right.foot.z-=.16f*kick;
            left.foot.x+=.07f*kick;right.foot.x-=.08f*kick;
            left.palm=V(-.42f,.48f+.68f*peek+.35f*shove,-.34f);
            right.palm=V(.42f-.09f*peek,.49f+.67f*peek+.35f*shove,-.34f);
            Flounder(dizzy,Sin(21*t),.63f);
            Feel(peek,B(.26f,.31f,.48f,.64f),kick,.83f*dizzy);
            comicFace[0]=Max(comicFace[0],.78f*dizzy);comicFace[15]=dizzy*.67f;break;
        }
        case 30:{
            float cover=B(.05f,.2f,2.12f,2.27f),peek=B(2.05f,2.22f,2.35f,2.48f);
            float duck=B(.83f,1.01f,1.18f,1.38f),dodge=A(1.42f,1.91f);
            float thud=E(2.34f,2.57f),rattle=.5f+.5f*Cos(31*t),up=E(2.92f,3.26f);
            float scramble=Sin(15*t)*cover*(1-duck),slip=B(2.17f,2.32f,2.41f,2.55f);
            float topple=B(2.46f,2.71f,2.8f,3.07f);
            Backfall(thud*(1-up),topple,topple);
            origin+=V(-.53f*scramble+.41f*peek-.09f*thud,-cover*(.2f+.09f*rattle)+.39f*slip+.24f*A(2.56f,2.83f),.18f*thud);
            origin+=V(-.36f*duck+.35f*dodge,-.18f*duck+.54f*dodge,0);
            back+=V(-21*duck,0,27*duck-28*dodge);
            back+=V(-28*cover,13*scramble,-34*peek+cover*22*Sin(18*t)+18*thud*(1-up));
            neck+=V(-11*cover+29*peek,18*peek,9*scramble);
            left.foot.y+=.29f*cover+.19f*scramble;right.foot.y+=.29f*cover-.19f*scramble;
            left.foot.z+=.28f*scramble-.54f*slip;right.foot.z-=.32f*scramble;
            left.palm=Vector3.Lerp(V(-.24f,1.04f,-.48f),left.palm,thud);
            right.palm=Vector3.Lerp(V(.24f+.31f*peek,1.03f-.23f*peek,-.49f),right.palm,thud);
            Flounder(slip,Sin(23*t),.73f);
            Feel(peek,.81f*cover+B(2.32f,2.4f,2.61f,2.8f),0,thud);break;
        }
        case 31:{
            if(t>=1.55f){
                // Dust closes across the empty pit. Cut to a supported sitting
                // pose instead of interpolating the actor up through the street.
                float seat=1-E(2.36f,2.706f),brace=B(2.255f,2.36f,2.48f,2.706f);
                float cough=B(1.898f,1.976f,1.993f,2.097f)+.89f*B(2.137f,2.205f,2.226f,2.32f);
                float inhale=A(1.761f,1.901f)+A(2.014f,2.14f);
                float sleeve=B(1.726f,1.907f,2.217f,2.352f);
                Sit(seat);
                origin+=V(-.075f*seat,-.034f*cough+.026f*inhale,.057f*seat-.138f*brace);
                back=V(-6*seat+16*inhale-27*cough-34*brace,9*sleeve,-7*seat+11*cough+9*brace);
                neck=V(-11*seat-12*cough+15*inhale+23*brace,-21*sleeve,8*seat);
                left.palm=Vector3.Lerp(left.palm,V(-.635f,-.202f,.09f-.34f*brace),seat);
                right.palm=Vector3.Lerp(right.palm,V(.593f,-.164f,-.196f),seat);
                right.palm=Vector3.Lerp(right.palm,V(.086f,.716f-.144f*cough,-.56f-.194f*cough),sleeve);
                Feel(.18f*inhale,.81f*cough+.52f*(1-E(1.686f,1.829f)),.29f*seat,.48f*seat);
                comicFace[31]=.84f*cough;
                break;
            }
            float split=E(.18f,.86f),shake=E(.03f,.18f);
            float gap=.323f+.605f*split,heel=Sin(18*t);
            float jitter=Sin(32*t)*shake;
            origin=V(.08f*heel*shake,.84f-.55f*split*split+.025f*jitter,.054f);
            left.Legs(-gap-origin.x,.175f-origin.y,.01f,0,9+31*split);
            right.Legs(gap-origin.x,.175f-origin.y,.01f,0,-9-31*split);
            back=V(-53*split,19*heel*split,14*jitter);
            neck=V(43*split,30*split*Sin(8*t),0);
            float braceFall=E(.45f,.79f);
            left.palm=V(-.78f+.15f*braceFall,.73f-.93f*braceFall+.18f*heel,-.37f-.34f*braceFall);
            right.palm=V(.78f-.15f*braceFall,.73f-.93f*braceFall-.18f*heel,-.37f-.34f*braceFall);
            Feel(shake,B(.75f,.84f,.97f,1.08f),0,split);break;
        }
        case 32:{
            float plunge=B(.48f,.79f,1.24f,1.58f),rear=B(.36f,.51f,.62f,.81f);
            float shake=B(1.41f,1.58f,1.94f,2.22f),flutter=shake*Sin(t*32);
            float struggle=A(.86f,1.16f),blast=A(1.31f,1.74f),slump=B(1.68f,1.79f,1.88f,2.21f);
            belowStage=plunge>.001f;
            origin+=V(-.27f*rear+.17f*flutter+.17f*struggle,.43f*blast+.12f*struggle-1.19f*plunge-.38f*slump,.23f*rear-.31f*blast);
            back=V(31*rear-19*shake-26*slump,13*flutter,-27*rear+17*flutter);
            neck=V(11*shake,26*flutter,13*flutter);drag=flutter*36;
            left.palm=V(-.76f+.37f*struggle,1.15f*rear+.49f*shake+.24f*flutter+1.22f*struggle,-.4f);
            right.palm=V(.76f,.87f*rear+.47f*shake-.24f*flutter+.34f*struggle,-.4f);
            left.foot.y+=.38f*slump;right.foot.y+=.38f*slump;
            Flounder(blast,Sin(t*13),.91f);
            Feel(B(.18f,.31f,.43f,.55f),B(.43f,.52f,1.39f,1.54f)+.49f*shake,shake);break;
        }
        case 33:{
            float touch=B(.04f,.26f,.3f,.46f),rub=B(.59f,.77f,.95f,1.12f);
            float hit=A(.28f,.61f)+A(1.04f,1.38f);
            float tremor=Sin(44*t)*(hit+.55f*rub),fall=B(1.27f,1.39f,1.49f,1.62f);
            charge=B(.28f,.38f,.7f,.85f)+B(1.05f,1.13f,1.37f,1.64f);
            Sit(.89f*fall);
            origin+=V(.06f*touch-.18f*hit+.072f*tremor,.34f*hit+.21f*A(1.04f,1.38f),0);
            back=V(29*hit-13*rub-39*fall,-14*touch,23*hit+16*tremor-26*fall);
            neck=V(-23*charge,-15*touch+14*hit,17*Sin(25*t)*charge);
            float sweep=E(.74f,.98f);
            right.palm=Vector3.Lerp(V(.61f+.19f*charge,.35f+.72f*charge,-.36f),V(.73f,1.50f,-.36f)-origin,touch);
            right.palm=Vector3.Lerp(right.palm,V(.15f,1.01f-.24f*sweep,-.31f),rub);
            left.palm=Vector3.Lerp(V(-.57f-.36f*charge,.31f+.56f*charge,-.36f),V(-.15f,1.01f-.24f*sweep,-.31f),rub);
            Flounder(hit,tremor,.92f);
            left.foot.x-=.24f*hit;right.foot.x+=.26f*hit;
            drag=tremor*16;
            Feel(charge,B(.28f,.32f,.38f,.47f)+B(1.05f,1.09f,1.14f,1.21f),rub,fall);break;
        }
        case 34:{
            float watch=B(.03f,.23f,.42f,.53f),recoil=B(.43f,.57f,.68f,.98f),scoop=B(.56f,.76f,1.57f,1.9f);
            float swat=Sin(18*t)*scoop,swamped=B(.76f,1.02f,1.54f,1.71f),surge=A(1.54f,1.89f);
            Sit(swamped);
            origin+=V(.24f*swat*(1-swamped),-.29f*recoil+.72f*surge,.22f*recoil);
            back=V(39*recoil-32*scoop-26*swamped+23*surge,17*swat,-38*recoil+26*swat+39*surge);
            neck=V(32*watch-14*recoil-12*scoop+30*swamped,-29*swat,9*swat);
            left.palm=V(-.334f-.28f*recoil+.17f*swat,.35f+.65f*recoil+scoop*.23f+.41f*swat,-.4f-.09f*scoop);
            right.palm=V(.334f+.28f*recoil+.17f*swat,.35f+.65f*recoil+scoop*.23f-.41f*swat,-.4f-.09f*scoop);
            Flounder(surge,swat,.95f);
            Feel(recoil,B(.38f,.45f,.63f,.78f)+scoop*.51f,scoop);break;
        }
        case 35:{
            float watch=B(.02f,.24f,.4f,.56f),roll=B(.39f,.54f,1.414f,1.56f),land=E(1.36f,1.54f);
            float seat=land*(1-E(1.8f,2.09f)),kick=B(1.5f,1.65f,1.75f,1.98f);
            Backfall(seat,kick,kick);
            turn=Quaternion.Euler(0,0,RollAngle(t));
            origin=Vector3.Lerp(origin,RollCenter(t)+Vector3.back*.58f-turn*Vector3.up*.18f,roll);
            origin+=V(-.26f*seat,.19f*A(1.54f,1.76f),-.38f*seat);
            back+=V(-29*roll,19*watch,23*land-21*watch);
            neck+=V(-13*roll,23*watch,15*land*Sin(15*t));
            left.foot=Vector3.Lerp(left.foot,V(-.39f,-.13f,-.38f),roll);
            right.foot=Vector3.Lerp(right.foot,V(.36f,-.09f,-.45f),roll);
            left.palm=Vector3.Lerp(V(-.73f+.31f*roll,.53f+.41f*watch-.29f*roll-.31f*land,-.41f),left.palm,kick);
            right.palm=Vector3.Lerp(V(.68f-.29f*roll,.43f-.22f*roll-.26f*land,-.39f),right.palm,kick);
            Feel(watch,roll*.89f+B(1.36f,1.46f,1.57f,1.69f),0,land);break;
        }
        case 37:{
            float inhale=B(.06f,.31f,.35f,.48f)+B(.46f,.72f,.77f,.94f);
            float exhale=A(.35f,.53f)+A(.77f,.97f);
            float blast=B(.98f,1.085f,1.14f,1.28f),knock=B(1.07f,1.28f,1.36f,1.62f);
            float sit=B(1.23f,1.47f,1.61f,1.88f);
            float wipeNose=B(1.5f,1.68f,1.76f,1.88f);
            Sit(sit);
            origin+=V(-.113f*inhale,.089f*inhale+.32f*A(1.05f,1.43f),.81f*knock-.16f*blast);
            back=V(24*inhale-17*exhale-59*blast+49*knock-21*wipeNose,-12*inhale,17*knock);
            neck=V(14*inhale-18*exhale+21*blast-18*knock+14*sit+23*wipeNose,0,-13*inhale);
            left.palm=V(-.45f+.29f*inhale-.38f*knock,.65f+.34f*inhale-.46f*sit,-.36f-.32f*blast);
            right.palm=V(.45f-.31f*inhale+.38f*knock,.67f+.27f*inhale-.46f*sit,-.36f-.32f*blast);
            left.palm=Vector3.Lerp(left.palm,V(-.36f,.66f,-.38f),wipeNose);
            right.palm=Vector3.Lerp(right.palm,V(.27f-.43f*Ease(t,1.53f,1.76f),1.01f,-.43f),wipeNose);
            left.foot.y+=.43f*knock;right.foot.y+=.28f*knock;
            Feel(knock,Clamp01(.72f*inhale+blast+B(1.32f,1.4f,1.48f,1.58f)),0,sit);
            comicFace[2]=.65f*inhale+blast;comicFace[31]=.67f*exhale;comicFace[35]=.5f*inhale;
            fluff=31*blast-22*knock;break;
        }
        case 38:{
            float pull=B(.43f,.62f,1.36f,1.61f),u=InverseLerp(.45f,1.4f,t);
            float dragAlong=u*(1.42f-.42f*u),release=B(1.32f,1.49f,1.62f,1.84f),rut=Sin(t*36)*pull;
            float launch=A(.44f,.77f),getUp=E(1.63f,1.88f),bounce=A(1.46f,1.71f);
            float whip=B(.51f,.66f,1.23f,1.43f);
            float sweep=6*PI*E(.5f,1.4f);
            turn=Quaternion.Euler(0,0,sweep*Rad2Deg);
            origin+=V(.49f*Sin(sweep)*whip+.47f*A(1.34f,1.55f)-.31f*A(1.55f,1.81f),whip*(1.03f-.41f*Cos(sweep)),0);
            float x=1.46f*dragAlong-.56f*E(.1f,.45f)+.13f*bounce;
            origin+=V(x*(1-getUp),-.34f*pull+.061f*rut-.48f*release*(1-pull)+.34f*launch+.16f*bounce,1.24f*dragAlong*(1-getUp));
            hips=V(10*pull,-21*pull,33*release);
            back=V(18*pull-19*release,-36*pull,35*pull+71*release-23*pull*release+7*rut);
            neck=V(-11*pull,-14*pull,11*pull-19*release);
            left.Legs(-.31f-.17f*pull+.37f*release,-.66f+.35f*pull+.49f*release,-.39f*pull,23*pull,12);
            right.Legs(.31f-.28f*pull+.14f*release,-.66f+.35f*pull+.69f*release,-.51f*pull,19*pull,-9);
            left.palm=V(-.69f-.23f*pull,.41f+.39f*pull+.16f*rut-.69f*release,-.32f);
            right.palm=V(.62f-.32f*pull,.49f+.11f*pull-.12f*rut,-.4f);
            Flounder(launch,Sin(16*t),.81f);
            Feel(B(.29f,.44f,.72f,.86f),B(1.33f,1.41f,1.58f,1.69f),.38f*pull,.76f*pull);
            break;
        }
        case 39:{
            float load=E(.1f,1.32f),waver=(.21f+.79f*load)*Sin(10*t+.34f)*(1-E(1.32f,1.54f));
            float sag=0;
            for(int i=0;i<6;i++)sag+=A(.211f+i*.179f,.381f+i*.179f);
            float topple=E(1.38f,1.68f),peek=E(1.78f,2.02f),flung=A(1.91f,2.22f);
            float scramble=B(1.49f,1.68f,1.86f,2.03f),pedal=Sin(24*t)*scramble;
            Sit(topple*(1-.82f*peek));
            origin+=V(-.14f*waver-.19f*topple,-.112f*sag+.094f*A(1.68f,1.86f)+.49f*flung,0);
            back=V(8*load-22*peek,-5*waver,34*waver+83*topple-71*peek);
            neck=V(17*load-14*topple,8*waver,-7*waver-17*peek);
            left.palm=V(-.37f-.22f*waver-.39f*topple,.35f-.14f*waver-.28f*topple,-.41f);
            right.palm=V(.37f-.22f*waver-.66f*topple,.35f+.14f*waver-.16f*topple,-.42f);
            left.foot.y+=.31f*scramble+.25f*pedal;right.foot.y+=.53f*scramble-.23f*pedal;
            left.foot.x+=.32f*scramble;right.foot.x+=.21f*scramble;
            Flounder(flung,Sin(14*t),.93f);
            Feel(B(1.2f,1.39f,1.54f,1.65f),B(1.54f,1.66f,1.84f,1.98f),.67f*sag,load);
            break;
        }
        case 40:{
            float leftTry=B(.09f,.22f,.29f,.42f)+B(.68f,.78f,.82f,.91f);
            float rightTry=B(.37f,.51f,.58f,.73f)+B(.84f,.95f,.99f,1.09f);
            float sway=leftTry-rightTry,pull=leftTry+rightTry;
            float freed=E(1.08f,1.19f),flight=A(1.1f,1.53f),stand=E(2.48f,2.757f);
            float shift=freed*(1-stand),seat=E(1.31f,1.53f)*(1-stand);
            float overshoot=A(1.53f,1.69f),slump=B(1.33f,1.51f,1.6f,1.81f);
            // Glance from the socks to the abandoned boots. Plant the palms
            // beside his hips twice to shuffle along the paving on his seat.
            float look=B(1.64f,1.815f,2.392f,2.63f);
            float one=E(1.835f,1.989f),two=E(2.029f,2.181f);
            float lean1=A(1.812f,2.005f),lean2=A(2.014f,2.197f);
            float rock=lean1-lean2,shove=lean1+lean2;
            float stride=1.44f*E(1.1f,1.53f)-.426f*one-.48f*two;
            float gather=B(2.38f,2.49f,2.571f,2.75f);
            origin+=V(.121f*sway-.3f*shift+.132f*seat+.168f*two*(1-stand)+.104f*rock,
                      .091f*pull+.79f*flight-.48f*seat+.103f*overshoot+.068f*shove,
                      stride*(1-E(2.453f,2.693f)));
            back=V(-31*pull+39*flight+57*slump-24*overshoot-14*look+18*shove-39*gather,
                   -14*sway+15*rock,-24*sway+29*flight+18*slump-21*rock);
            neck=V(-14*pull-17*flight-31*slump-19*look+13*gather,12*sway+21*look*Cos(16*(t-1.81f)),-15*slump);
            hips.z=18*flight+13*slump-9*rock;
            void FetchBoot(ref Limbs leg,int side,float tryHard,float opposite){
                float delay=side<0?0:.165f;
                float put=E(2.087f+delay,2.221f+delay);
                float step=A(2.081f+delay,2.297f+delay);
                leg.foot+=V(-.121f*sway,-.091f*opposite,0);
                leg.toe.x=-17*tryHard;
                var extended=V(side*(.357f+.09f*slump)+.109f*slump,
                             -.122f+(.41f-.09f*side)*flight+(.35f-.08f*side)*slump+.089f*shove,
                             -.52f-.075f*shove);
                leg.foot=Vector3.Lerp(leg.foot,extended,shift);
                leg.toe.x+=(39-4*side)*shift;
                // The boot cuff remains fixed in world space as he stands.
                leg.foot=Vector3.Lerp(leg.foot,V(side*.323f,.165f,.07f)-origin,put);
                leg.foot.y+=.22f*step;
                leg.toe.x*=1-put;
                float brace=B(1.585f,1.813f,2.15f,2.333f);
                leg.palm=Vector3.Lerp(leg.palm,V(side*(.565f+.038f*shove)-.081f*rock,
                        .109f-origin.y+.061f*Max(0,side*rock),-.176f+.372f*(one+two-E(1.966f,2.042f))),brace);
                float reach=B(2.118f+delay,2.245f+delay,2.53f,2.753f);
                leg.palm=Vector3.Lerp(leg.palm,V(.359f*side,.13f-.208f*gather,-.602f),reach);
            }
            left.palm=V(-.67f+.26f*rightTry-.17f*shift,.34f+.54f*leftTry+.62f*flight-.56f*seat,-.31f);
            right.palm=V(.67f-.25f*leftTry-.55f*slump,.34f+.54f*rightTry+.65f*flight-.43f*seat,-.39f);
            FetchBoot(ref left,-1,leftTry,rightTry);FetchBoot(ref right,1,rightTry,leftTry);
            Feel(flight+.54f*look,B(1.44f,1.52f,1.65f,1.78f)+.56f*gather,pull+.6f*shove,seat);
            break;
        }
        case 41:{
            float inflate=B(.04f,.36f,.9f,.98f),burst=B(.95f,1.04f,1.09f,1.23f);
            float floatUp=1.49f*E(.13f,.97f)*(1-Pow(InverseLerp(.98f,1.46f,t),2));
            float pry=B(1.13f,1.26f,1.69f,1.94f),stretch=E(1.25f,1.59f);
            float thump=B(1.35f,1.46f,1.54f,1.76f);
            float kick=Sin(17*t)*inflate,recoil=A(1.57f,1.88f);
            Sit(.91f*thump);
            origin+=V(-.197f*inflate+.12f*kick,floatUp+.17f*recoil,-.11f*inflate);
            back=V(16*inflate+31*burst-11*thump+24*recoil,0,35*inflate-68*burst+17*thump);
            neck=V(17*inflate-8*pry,6*pry,-5*pry);
            left.foot.z+=.39f*kick;right.foot.z-=.37f*kick;
            left.foot.y+=.18f*inflate+.17f*kick;right.foot.y+=.21f*inflate-.21f*kick;
            left.palm=V(-.52f-.22f*inflate,.32f+.17f*inflate+.42f*burst,-.35f);
            right.palm=V(.52f+.22f*inflate,.32f+.21f*inflate+.51f*burst,-.35f);
            Vector3 hand=V(.126f+.46f*stretch+.21f*recoil,1.01f-.17f*stretch,-.306f-.16f*stretch);
            right.palm=Vector3.Lerp(right.palm,hand,pry);
            hand.x=-hand.x;left.palm=Vector3.Lerp(left.palm,hand,pry);
            Feel(stretch*pry,B(.95f,1.02f,1.30f,1.49f)+.7f*recoil,.4f*pry);
            comicFace[31]=inflate;comicFace[35]=.93f*inflate;comicFace[5]=.32f*inflate;
            break;
        }
        case 42:{
            if(t>=2.62f){
                // Cut from the glass to the plaza with the belly already
                // grounded. Lift the head first, push off one hand, rub
                // the temple with the other, then bring the boots under him.
                float flat=1-E(2.732f,3.146f),low=1-E(2.961f,3.354f);
                float look=B(2.701f,2.863f,3.061f,3.272f);
                float rub=B(2.87f,3.017f,3.233f,3.432f);
                float jiggle=Sin((t-3.017f)*46)*rub;
                float strain=B(2.852f,3.041f,3.162f,3.362f);
                float lean=-73*flat-16*low;
                float yaw=-31*low+4*jiggle;
                turn=Quaternion.Euler(0,yaw,0);
                origin=V(-.192f*low,.826f-.464f*low,.056f+.24f*flat);
                hips=V(-65*flat-9*low,0,-4*strain);
                back=V(lean,0,-7*strain);
                neck=V(15*flat+24*look+5*jiggle,24*flat+12*rub,-11*rub);
                // Targets stay in the horizontal yaw frame while the hip folds.
                left.Legs(-.323f-.076f*low,-.661f+.521f*low+.18f*flat,.014f+.662f*flat,-81*flat,8);
                right.Legs(.323f+.078f*low,-.661f+.546f*low+.125f*flat,.014f+.642f*flat,-79*flat,-8);
                left.palm=Vector3.Lerp(left.palm,V(-.642f,-.269f,-.352f-.288f*flat),low);
                right.palm=Vector3.Lerp(right.palm,V(.648f,-.259f,-.324f-.526f*flat),low);
                Vector3 temple=Quaternion.Euler(lean,0,-7*strain)*V(.24f+.05f*jiggle,1.063f+.071f*jiggle,-.218f);
                right.palm=Vector3.Lerp(right.palm,temple,rub);
                Feel(.16f*look,Clamp01(1-E(2.719f,2.878f)+.69f*rub),.4f*rub,.33f*low);
                break;
            }
            // The cuts between far rooftops and the near stair use perspective
            // rather than scaling the actor. Each return leaves a wider trail.
            float a=E(.045f,.26f),b=E(.26f,.51f),c=E(.52f,.745f),d=E(.78f,.998f),e=E(1.0f,1.224f);
            float race=B(.03f,.12f,1.14f,1.34f),dash=InverseLerp(1.205f,1.5f,t);
            float slide=Slide(t),peel=E(2.32f,2.41f),hit=A(1.50f,1.65f);
            press=B(1.468f,1.501f,2.28f,2.34f);
            AtGlass=t>1.21f;
            belowStage=slide>0;
            float ready=B(1.18f,1.39f,2.32f,2.41f);
            origin=Vector3.Lerp(origin,V(-2.1f,2.26f,6.71f),a);
            origin=Vector3.Lerp(origin,V(2.72f,3.32f,9.6f),b);
            origin=Vector3.Lerp(origin,V(.31f,.96f,-1.41f),c);
            origin=Vector3.Lerp(origin,V(-1.78f,1.82f,4.78f),d);
            origin=Vector3.Lerp(origin,V(.88f,3.21f,9.81f),e);
            float bank=Sin(12.73f*t+1.59f)*race;
            float swoop=E(.51f,.741f)+E(.803f,1.18f);
            turn=Quaternion.Euler(0,0,360*swoop);
            back=V(-32*race-53*ready,44*bank,61*bank);
            neck=V(21*race+53*ready,-21*bank,11*bank-4*slide);
            hips.x=-30*ready;
            // Keep the slide on the same glass plane until the camera cuts.
            w=E(0,.071f);
            focus=V(.018f*Sin(17*t)*slide,1.324f-.034f*hit-1.38f*slide-2.51f*peel,-4.765f-.022f*hit);
            focusWeight=dash*(1.34f-.34f*dash)*w;
            float pump=Sin(25*t)*race;
            left.Legs(-.31f,-.48f+.15f*pump+.12f*ready,.31f+.16f*pump+.16f*ready,-14);
            right.Legs(.31f,-.48f-.15f*pump+.12f*ready,.31f-.16f*pump+.16f*ready,-14);
            left.palm=V(-.81f,.55f+.45f*pump,-.43f);
            right.palm=V(.81f,.55f-.45f*pump,-.43f);
            left.glass=right.glass=ready;
            // Flutter and wince in stages, see the glass, try to smile and
            // slowly lose the grip. Keep the eyes open during the last skid.
            float blink=B(1.48f,1.51f,1.572f,1.63f)+B(1.71f,1.75f,1.77f,1.82f);
            float alarm=B(1.601f,1.699f,1.815f,1.925f),sag=B(1.78f,1.91f,2.23f,2.32f);
            Feel(race+.41f*alarm,blink,0,.59f*sag);
            comicFace[31]=press*(.84f+.15f*hit);
            comicFace[32]=.41f*press;comicFace[34]=.47f*press;
            comicFace[9]=.86f*press;comicFace[21]=.46f*press;
            comicFace[16]=comicFace[28]=(1-blink)*press*.78f;
            comicFace[27]=.55f*press*E(1.64f,1.85f);
            comicFace[2]=.34f*sag;comicFace[30]=.55f*sag;
            break;
        }
        }
        DirectBeat(stunt,t,ref origin,ref turn,ref back,ref neck,ref left,ref right,ref belowStage);
        if(w<=.001f)return;
        specialFace=w;
        Transform pelvis=joints["Pelvis"];
        pelvis.position=Vector3.Lerp(pelvis.position,origin,w);
        Quaternion body=turn*Quaternion.Euler(back),head=body*Quaternion.Euler(neck);
        BlendJoint("Pelvis",turn*Quaternion.Euler(hips),w);
        BlendJoint("Spine",body,w);
        BlendJoint("Chest",body,w);
        BlendJoint("Head",head,w);
        BlendJoint("Beard",Quaternion.Slerp(body,head,.8f)*Quaternion.Euler(fluff,0,drag),w);
        BlendJoint("Plume",head*Quaternion.Euler(-fluff*.57f,0,-drag*.65f+6*Sin(11*t)),w);
        if(focusWeight>0)pelvis.position+=(focus-joints["Head"].position)*focusWeight;
        for(int j=0;j<2;j++){
            Arm r=arms[j];
            int s=r.s;
            Limbs limb=s<0?left:right;
            // Blend authored targets. The final ground pass solves both legs
            // together, after the seated and upper-body clearances are known.
            r.ankle=Vector3.Lerp(r.ankle,turn*limb.foot,w);
            r.toe=Quaternion.Slerp(r.toe,turn*Quaternion.Euler(limb.toe),w);
            BlendJoint(r.clav,body,w);
            Vector3 target=pelvis.position+turn*limb.palm;
            if(limb.glass>0){
                float resist=B(1.977f,2.099f,s<0?2.181f:2.131f,2.278f);
                Vector3 palm=joints["Head"].position+V(s*(.164f+.004f*Sin(5*t)),.005f+.019f*s+.117f*resist,-.265f);
                target=Vector3.Lerp(target,palm,limb.glass);
            }
            BlendJoint(r.upper,body,w);BlendJoint(r.fore,body,w);
            Transform fore=joints[r.fore],handJoint=joints[r.glove];
            Reach(joints[r.upper],fore,handJoint,target,turn*V(s*.93f,-.65f,.21f),w);
            Quaternion handAim=Quaternion.FromToRotation(r.lowerAxis,handJoint.position-fore.position);
            if(limb.glass>0)handAim=Quaternion.Slerp(handAim,
                Quaternion.AngleAxis(88*s,Vector3.forward),limb.glass);
            BlendJoint(r.glove,handAim,w);
            if(limb.glass>.01f){
                // Finger rig normally follows live curls. Keep a splayed palm
                // on the contact plane only during the short impact.
                for(int f=0;f<5;f++){
                    Quaternion open=handAim*Quaternion.Euler(0,0,s*fanAngles[f]);
                    for(int n=0;n<3;n++)BlendJoint(fingerNames[j*15+f*3+n],open,w*limb.glass);
                }
            }
        }
        // During a broadside impact the outer cuff, nose or cap can be the
        // first contact. Preserve those limits before planting either foot.
        if(!belowStage && !AtGlass){
            float clearance=Min(Face.y-.116f,HatTop.y-.059f);
            clearance=Min(clearance,Min(Left.y,Right.y)-.066f);
            if(clearance<0)pelvis.position-=Vector3.up*clearance;
        }
    }
    static readonly string[] fingerNames=FingerNames();
    static string[] FingerNames(){
        var keys=new string[30];int i=0;
        foreach(string side in new[]{"L","R"})
            foreach(string digit in new[]{"Thumb","Index","Middle","Ring","Pinky"})
                for(int n=1;n<=3;n++)keys[i++]=digit+n+side;
        return keys;
    }
    static readonly float[] fanAngles={-4,9,3,-5,-11};
}
}
