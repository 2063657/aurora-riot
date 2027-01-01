using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
// Vehicle and actor are sampled from a single clock. The cab meets the hips
// at .172, then the rail passes beneath the gloves on the descending arc.
readonly struct RallyDrive {
    const float wheelbase=1.616f;
    public const float Scale=1.18f;
    public readonly Vector3 center;
    public readonly Quaternion frame;
    public readonly float brake,skid,pitch,heading,spin;
    public RallyDrive(LunaBeat b){
        float u=b.t;
        float x;
        if(u<.172f) x=1.528f+(.172f-u)*18.4f;
        else if(u<.309f){
            float h=u-.172f;
            x=1.528f-18.4f*h+39*h*h;
        }else if(u<.398f){
            float h=u-.309f;
            x=-.26081f-7.714f*h+11*h*h;
        }else if(u<.628f){
            float h=u-.398f;
            x=-.86031f-5.756f*h-1.52f*h*h;
        }else{
            float h=Min(.05f,u-.628f);
            x=-2.2646f-6.4552f*h+64.552f*h*h-2.614f*Pow(b.E(.865f,.998f),2);
        }
        brake=b.B(.622f,.656f,.671f,.73f);
        skid=b.B(.357f,.416f,.606f,.668f);
        // Left-facing chassis. At the stop the front struts compress; the rear
        // suspension tops out and unloads the hands just before release.
        pitch=3.3f*brake-3.1f*b.Ring(.666f,135,36)+1.34f*b.Ring(.173f,132,32);
        heading=-10*b.B(.052f,.149f,.212f,.39f)+7.7f*b.B(.546f,.654f,.749f,.891f);
        frame=Quaternion.Euler(0,heading,pitch);
        float hop=b.A(.177f,.232f)*.058f;
        center=new Vector3(x,hop+.5f*Scale*wheelbase*Abs(Sin(pitch*Deg2Rad)),.187f-.104f*b.E(.476f,.633f));
        spin=-x-.127f*brake+1.61f*b.E(.83f,.932f);
    }
    public Vector3 At(float x,float y,float z)=>center+frame*(new Vector3(x,y,z)*Scale);
}

public sealed partial class Stage {
    void RallyCues(){
        float span=LunarCue.FilmLength(2);
        void S(float u,string sound,float loud=.51f,float shake=0)=>stings.Add((time+u*span,sound,loud,shake,false));
        void V(float u,string voice)=>stings.Add((time+u*span,voice,.62f,0,true));
        S(.013f,"Honk",.55f);V(.039f,"Brakes");S(.066f,"Roll");S(.132f,"Whoosh",.59f);
        S(.172f,"Collision",.82f,1.34f);S(.194f,"Rock",.53f);V(.201f,"Whoa");
        S(.332f,"Lift",.46f);S(.404f,"Latch",.74f,.49f);V(.431f,"HangOn");
        S(.468f,"Roll",.69f,.21f);S(.528f,"Rock",.39f,.33f);S(.566f,"Snap",.43f);
        S(.609f,"Squeak",.55f);S(.655f,"Clapper",.61f,.72f);V(.666f,"Yikes");
        S(.769f,"Collision",.74f,1.34f);V(.789f,"Muffled");S(.85f,"Honk",.44f);
        S(.863f,"Roll",.65f);S(.9f,"GaleHit",.66f,.51f);V(.919f,"Beard");
    }
}

sealed partial class Nicholas {
    static void RallyPose(ref LunarPose p,LunaBeat b){
        float t=b.t;
        float warning=b.B(.024f,.093f,.159f,.213f);
        float arc=b.A(.172f,.411f),air=b.B(.17f,.205f,.361f,.423f);
        float skid=b.B(.366f,.405f,.622f,.686f);
        float swing=b.A(.651f,.771f),slam=b.B(.694f,.766f,.792f,.863f);
        float sit=b.B(.794f,.867f,.939f,.998f),dust=b.B(.895f,.917f,.96f,1);
        var d=new RallyDrive(b);
        float h=b.E(.172f,.412f);
        float x= -.132f*warning-.254f*b.A(.172f,.291f)+.87f*h;
        float rake=Sin(t*74)*skid;
        var grip=d.At(1.104f,1.021f,-.12f);
        x=Lerp(x,grip.x+.644f+.074f*rake,b.E(.327f,.41f));
        p.x=Lerp(x,.018f-.272f*b.E(.771f,.867f),b.E(.645f,.762f))*(1-b.E(.921f,.998f));
        p.z+=-.277f*b.B(.278f,.414f,.631f,.707f)-.55f*b.B(.641f,.756f,.818f,.965f);
        p.y=1.449f*arc+.093f*b.A(.416f,.49f)+.056f*Abs(rake)+.53f*swing-.363f*slam+.108f*b.A(.77f,.817f);
        p.turn=-36*warning+51*skid+12*b.A(.836f,.924f);
        p.bank=-356*b.E(.177f,.382f)+28*skid+4*rake-29*swing-10*slam+15*dust;
        p.flip=-85*b.E(.666f,.763f)+85*b.E(.794f,.863f);
        p.look=-39*warning+22*skid+45*b.A(.832f,.906f);
        p.tilt=12*warning-15*arc+19*skid-18*dust;
        p.nod=-16*warning+9*arc+28*b.A(.78f,.831f)-28*slam+23*dust;
        p.duck=.94f*warning+skid*.41f;
        p.bend=-18*skid+11*slam-22*b.A(.811f,.861f);
        p.fear=Clamp01(warning+arc+skid+swing+sit);
        p.wide=skid;p.flight=Clamp01(air+swing+.61f*slam);
        p.flail=Clamp01(air+1.57f*b.A(.645f,.737f));
        p.leftFoot=V(0,.164f*b.A(.414f,.478f),-.19f*skid);
        p.rightFoot=V(0,.171f*b.A(.482f,.555f),.22f*skid);
        p.shiver=.799f*skid+.31f*sit;
        p.sit=sit;p.stun=.8f*slam+dust;
        p.Shield(warning);
        p.gripL=grip;p.holdL=b.B(.317f,.398f,.644f,.668f);
        p.gripR=d.At(1.104f,.904f,-.475f);p.holdR=b.B(.332f,.41f,.546f,.586f);
        p.right=Vector3.Lerp(p.right,V(.724f,.861f,-.189f),b.B(.538f,.596f,.627f,.701f));
        p.Hands(.552f,.696f,-.415f,b.B(.703f,.75f,.803f,.871f));
        p.Hands(.574f,-.22f,-.3f,sit);
        p.grit=.659f*b.E(.423f,.593f)+.752f*b.E(.77f,.795f)+.54f*dust;
        p.soot=.091f*skid+.391f*b.E(.894f,.92f);
        p.Stagger(.904f,.989f,b,-1);
        p.right=Vector3.Lerp(p.right,V(-.128f,1.09f,-.475f),b.A(.925f,.995f));
    }
}

sealed partial class Plaza {
    void Rally(LunaBeat b,Nicholas a){
        var d=new RallyDrive(b);
        float u=b.t;
        Dispatch(Rig.Hauler,d.center,RallyDrive.Scale,d.spin,d.heading,.061f*d.brake,d.pitch);
        var car=actionCars[(int)Rig.Hauler];
        // Front lamps illuminate the oncoming bumper; brake lamps pick out
        // the wheel spray after the cab has passed the camera.
        float approach=b.B(.067f,.145f,.257f,.396f);
        for(int s=-1;s<=1;s+=2){
            Flash(d.At(-1.147f,.652f,.33f*s),Ice,.59f*approach,.549f);
            Flash(d.At(1.127f,.492f,.385f*s),new Color(1,.088f,.014f),.78f*d.brake,.32f);
        }
        float run=b.B(.06f,.154f,.626f,.739f);
        for(int k=0;k<3;k++){
            var boot=car.wheels[k].position;
            boot.y=.027f;
            Scuff(boot,(.86f-.17f*k)*run,1.16f);
        }
        if(d.skid>0){
            for(int j=0;j<2;j++){
                var p=j==0?a.BootL:a.BootR;
                float load=Clamp01((.455f-p.y)*4)*d.skid;
                if(load<=.01f)continue;
                p.y=.027f;
                Scuff(p,load,1.32f);
                MarkGround(p,Vector3.forward*.104f,Vector3.right*.078f,true,.88f*load);
            }
        }
        Eject(P(.163f,.191f,-.148f),(u-.172f)/.15f,1.55f,1.82f,105,33);
        Eject(P(-.66f,.052f,-.48f),(u-.644f)/.147f,1.136f,1.05f,78,88);
        Eject(P(.1f,.041f,-.891f),(u-.768f)/.228f,1.735f,1.371f,167,118);
        // Wheel spin on the restart throws two ballistic fans from the actual
        // rear tread. Sample the hub at emission, so ejecta don't follow the car.
        if(u>.822f){
            for(int j=0;j<196;j++){
                float seed=SeedFx(j+11),start=.823f+.063f*seed;
                float f=(u-start)/(.084f+SeedFx(41+j)*.057f);
                if(f<=0||f>=1)continue;
                var wheel=new RallyDrive(new LunaBeat(start)).At(.985f,.122f,-.601f);
                var at=wheel+P(f*(1.812f+SeedFx(j+93)*1.086f),
                    4*f*(1-f)*(.411f+SeedFx(j+52)*1.286f),
                    f*(.152f+Signed(j+123)*.754f));
                if(j%3==0)sparks.Dot(at,.016f+.037f*seed,Tint(chalkDust,.949f*(1-f)));
                else Dust(at,.138f+.637f*f,.81f*(1-f),j+172,.793f);
            }
            Dust(a.Face,.97f,.824f*b.A(.889f,.962f),31);
        }
    }
}
}
