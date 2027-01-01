using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    Material hareMaterial;
    Material HareMaterial=>hareMaterial?hareMaterial:hareMaterial=Mat("LunarPelt",Color.white);

    // The contour carries real tapered guard hairs. Their normals follow the
    // underlying skin so a tuft can turn through the light without flashing.
    static Mesh CarveHare(Kit part){
        var m=new Mould();
        var fibers=new List<(Vector3 p,Vector3 n,Vector3 grow,float length,Color c)>();
        Color silver=new Color(.745f,.708f,.654f,.10f),cream=new Color(.995f,.962f,.866f,.10f),
              sable=new Color(.46f,.412f,.368f,.10f),coal=new Color(.122f,.096f,.088f,.10f),
              blush=new Color(.811f,.501f,.448f,.47f),nose=new Color(.38f,.229f,.182f,.61f),
              whisker=new Color(.835f,.794f,.729f,.611f),lip=new Color(.151f,.073f,.067f,.611f);
        void Shell(Color c,Vector3 at,Vector3 axes,int rows,int hairs=0,float length=.065f,
                   float angle=0,float taper=0,float tilt=0){
            var q=Quaternion.Euler(tilt,0,angle);
            Vector3 Skin(Vector3 n){
                float r=1+n.y*taper;
                // Full lower cheeks, tapering crown and soft, asymmetric guard hairs.
                return at+q*P(axes.x*n.x*r,axes.y*n.y,axes.z*n.z*r);
            }
            m.work.Patch(rows*2,rows,c,(u,v)=>{
                float a=u*PI*2,b=PI*v;
                return Skin(P(Sin(b)*Cos(a),Cos(b),Sin(b)*Sin(a)));
            });
            for(int i=0;i<hairs;i++){
                float y=2*(i+.5f)/hairs-1,r=Sqrt(Max(0,1-y*y)),angle0=2.39996323f*i;
                Vector3 n=P(r*Cos(angle0),y,r*Sin(angle0));
                Vector3 normal=q*P(n.x/axes.x,(n.y-taper)/axes.y,n.z/axes.z).normalized;
                float seed=SeedFx(i+303);
                Vector3 groom=q*P(.48f*n.x,part==Kit.HareEar?.78f:-.8f,.59f);
                if(part==Kit.HareHead)groom=P(.68f*n.x,-.49f+.46f*n.y,.95f);
                if(part==Kit.HareTail)groom=normal;
                Vector3 dir=normal*.79f+Vector3.ProjectOnPlane(groom,normal)
                    +P(Signed(i+21),Signed(i+131),Signed(i+156))*.22f;
                fibers.Add((Skin(n),normal,dir.normalized,length*(.59f+.77f*seed),c));
            }
        }
        switch(part){
        case Kit.HareHead:
            Shell(silver,P(0,.066f,.012f),P(.889f,.852f,.862f),27,2520,.077f,0,-.144f);
            Shell(silver,P(0,-.118f,-.452f),P(.587f,.562f,.64f),21,1090,.041f,0,-.14f);
            // Narrow white blaze and a dark waterline wrapping around each eye.
            Shell(cream,P(0,.02f,-.874f),P(.128f,.477f,.212f),15,257,.043f,0,-.28f,23);
            for(int s=-1;s<=1;s+=2){
                Shell(silver,P(.57f*s,-.245f,-.384f),P(.411f,.415f,.411f),17,842,.103f,19*s);
                Shell(cream,P(.226f*s,-.298f,-.906f),P(.295f,.241f,.254f),17,510,.046f,22*s);
                Shell(cream,P(.541f*s,.16f,-.672f),P(.232f,.232f,.112f),16,290,.039f,21*s);
                Shell(sable,P(.538f*s,.211f,-.719f),P(.217f,.213f,.097f),15,120,.038f);
                Shell(coal,P(.545f*s,.164f,-.726f),P(.193f,.193f,.098f),15);
                for(int i=0;i<7;i++){
                    float a=(i-3)*.118f;
                    m.work.Pipe(9,.0049f+.0004f*(i%3),whisker,f=>
                        P((.349f+(.619f+.106f*(i%3))*f)*s,-.288f+.024f*(i-3)+(a+.16f)*f-.219f*f*f,-1.13f+.207f*f*f));
                }
                for(int j=0;j<5;j++)m.Bead(sable,(.17f+j*.049f)*s,-.23f-.067f*(j%2),-1.151f+.007f*j,.012f);
                m.work.Pipe(10,.013f,lip,t=>P(s*.187f*t,-.389f-.047f*Sin(PI*t),-1.118f-.027f*t));
            }
            break;
        case Kit.HareJaw:
            Shell(nose,Vector3.zero,P(.14f,.086f,.073f),15,0,0,0,.42f);
            for(int s=-1;s<=1;s+=2)
                Shell(lip,P(.058f*s,.009f,-.059f),P(.052f,.016f,.022f),9,0,0,23*s);
            m.work.Pipe(6,.009f,lip,t=>P(0,-.064f-.131f*t,-.01f+.083f*t));
            break;
        case Kit.HareEar:
            Shell(sable,P(0,.815f,0),P(.284f,.999f,.151f),22,690,.046f,0,.115f);
            Shell(silver,P(0,.754f,-.045f),P(.275f,.903f,.152f),21,810,.051f,0,.111f);
            Shell(blush,P(0,.776f,-.113f),P(.204f,.774f,.116f),21,0,0,0,.194f);
            for(int s=-1;s<=1;s+=2)
                m.work.Pipe(21,.021f,cream,f=>P(.201f*Sin(f*PI)*s*(.88f+.19f*f),.012f+1.531f*f,-.158f-.015f*Sin(PI*f)));
            break;
        case Kit.HareEye:
            Shell(new Color(.046f,.018f,.012f,.73f),Vector3.zero,P(.167f,.17f,.131f),17);
            Shell(new Color(.387f,.174f,.041f,.79f),P(0,-.007f,-.062f),P(.146f,.145f,.084f),17);
            Shell(new Color(.011f,.012f,.021f,.89f),P(0,.007f,-.101f),P(.118f,.131f,.065f),17);
            m.Bead(Color.white,.044f,.059f,-.151f,.024f);
            m.Bead(Color.white,.078f,.03f,-.141f,.009f);
            break;
        case Kit.HareChest:
            Shell(silver,P(0,.005f,.22f),P(.956f,.96f,1.373f),24,3200,.119f,0,-.068f,17);
            Shell(cream,P(0,.086f,-.589f),P(.826f,.927f,.595f),20,2080,.108f,0,.182f);
            break;
        case Kit.HareLeg:
            Shell(silver,Vector3.zero,P(1,1,1),14,450,.112f,0,.19f);
            break;
        case Kit.HareTail:
            Shell(cream,Vector3.zero,P(.396f,.449f,.433f),13,1180,.111f);
            break;
        case Kit.HarePaw:
            Shell(silver,P(0,.012f,.193f),P(.363f,.233f,.571f),15,600,.055f);
            for(int j=-1;j<=1;j++){
                float z=-.26f+.061f*Abs(j);
                Shell(cream,P(j*.213f,-.024f,z),P(.176f,.188f,.308f),12,240,.044f);
                Shell(sable,P(j*.211f,-.117f,z-.235f),P(.043f,.042f,.081f),7);
            }
            break;
        }
        var mesh=m.work.Finish(part.ToString());
        if(fibers.Count==0)return mesh;
        var pts=new List<Vector3>(mesh.vertices);
        var normals=new List<Vector3>(mesh.normals);
        var uv=new List<Vector2>(mesh.uv);
        var color=new List<Color>(mesh.colors);
        var indices=new List<int>(mesh.triangles);
        foreach(var f in fibers){
            int k=pts.Count;
            var width=Vector3.Cross(f.n,f.grow).normalized*(.217f*f.length);
            var stem=f.p-f.n*(f.length*.133f);
            pts.Add(stem+width);pts.Add(stem-width);pts.Add(stem+f.grow*f.length);
            var root=f.c;root.a=.20f;
            var tip=f.c;tip.a=.353f;
            color.Add(root);color.Add(root);color.Add(tip);
            normals.Add(f.n);normals.Add(f.n);normals.Add(f.n);
            uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.up);
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);
        }
        mesh.Clear();
        mesh.SetVertices(pts);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
        mesh.SetColors(color);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
        return mesh;
    }


    void MoonVisitor(LunaBeat b,Nicholas santa){
        float u=b.t;
        float first=b.E(.01f,.096f);
        float bound=b.A(.109f,.219f);
        float step=b.E(.096f,.219f);
        float crouch=b.A(.218f,.286f);
        float pivot=b.E(.381f,.505f);
        float leave=b.E(.565f,.722f);
        float kick=b.B(.506f,.567f,.593f,.716f);
        float sniff=b.B(.293f,.332f,.375f,.431f);
        float scale=1.488f;
        const float impact=.219f;
        Vector3 footprint=P(-.906f,0,.259f);
        float pit=b.B(impact,.253f,.892f,.992f);
        if(u<.736f){
            // Two ballistic bounds followed by a turn on the planted forelimbs.
            // The second takeoff straightens the hock nearest the viewer.
            float floor=8.3f*(1-first)+1.36f*bound+.67f*b.A(.381f,.504f)+1.889f*b.A(.562f,.758f);
            float yaw=18*(1-step)+97*pivot;
            Vector3 root=P(1.831f*(1-step)-2.095f*pivot-5.41f*leave,floor,
                1.94f+8.2f*(1-step)-.27f*pivot+.14f*leave);
            Quaternion axis=Quaternion.Euler(0,yaw,0);
            Vector3 At(float x,float y,float z)=>root+axis*P(x,y,z)*scale;
            float settle=1-.142f*crouch-.078f*b.A(.095f,.117f)-.22f*sniff-.27f*b.A(.448f,.56f);
            float hug=1-b.E(.378f,.48f);
            var torso=At(0,1.151f*settle,.16f);
            Prop(Kit.HareChest,torso,scale,axis*Quaternion.Euler(7*bound-16*kick,0,0));
            Prop(Kit.HareTail,At(0,1.292f*settle+.16f+.079f*Sin(72*u),1.647f),scale,axis);
            var skull=At(.082f*Sin(23*u),2.19f*settle+.043f*Sin(58*u),-.438f-.092f*sniff);
            var turn=axis*Quaternion.Euler(-4-8*sniff+17*kick,-13*hug+15*Sin(u*22)*sniff-49*pivot,
                    8*Sin(26*u)*hug-14*sniff);
            Vector3 Spot(float x,float y,float z)=>skull+turn*P(x,y,z)*scale;
            Prop(Kit.HareHead,skull,scale,turn);
            float twitch=.021f*Sin(116*u);
            Prop(Kit.HareJaw,Spot(0,-.186f+twitch,-1.135f+twitch),scale,turn);
            for(int s=-1;s<=1;s+=2){
                float flick=13*Sin(47*u+s)*b.A(.236f,.398f)+22*b.Ring(.219f,125,12);
                var ears=turn*Quaternion.Euler(-16-26*bound-18*kick,9*s,
                    -s*(19+flick+16*sniff+6*Sin(34*u+s)));
                Prop(Kit.HareEar,Spot(.398f*s,.554f,.031f),scale,ears);
                float blink=Max(b.A(.207f,.234f),b.A(.349f,.37f));
                var eye=Prop(Kit.HareEye,Spot(.545f*s-.045f*sniff,.165f-.017f*sniff,-.763f),scale,
                    turn*Quaternion.Euler(-5,-11*s+9*sniff,0));
                eye.localScale=P(1,1-.955f*blink,1)*scale;
                // Each limb is joined at the knee. The boot-side hind paw
                // extends in world space so its toes actually cross Santa's hip.
                float spread=.24f*bound+.11f*kick;
                var shoulder=At(.528f*s,1.104f*settle,-.482f);
                var front=At((.612f+spread)*s,.224f+.188f*bound+.09f*kick,
                    (s<0?-1.127f:-.85f)-.233f*bound);
                var elbow=Vector3.Lerp(shoulder,front,.554f)+axis*P(s*.051f,0,.21f+.08f*crouch);
                Leg(shoulder,elbow,.414f,.449f);
                Leg(elbow,front,.258f,.309f);
                Prop(Kit.HarePaw,front,scale,axis*Quaternion.Euler(27*bound,-s*13,-s*6*kick));
                var hip=At(.476f*s,1.182f*settle,.887f);
                var hock=At(.73f*s,.421f+.507f*kick,.936f+1.17f*kick);
                var knee=At(.698f*s,.786f*settle+.215f*kick,.346f+1.087f*kick);
                var paw=At(.714f*s,.246f+.211f*bound+.747f*kick,.759f+1.798f*kick);
                var pawQ=axis*Quaternion.Euler(31*bound,-s*12,0);
                if(s>0){
                    float tuck=b.A(.448f,.523f);
                    hock.y+=.633f*tuck;paw.y+=.74f*tuck;
                    paw=Vector3.Lerp(paw,P(-.675f+1.518f*leave,.879f+.31f*leave,.207f),kick*(1-b.E(.583f,.694f)));
                    hock=Vector3.Lerp(hock,paw+P(-.418f,.156f,.163f),kick);
                    knee=Vector3.Lerp(knee,Vector3.Lerp(hip,hock,.63f)+P(.017f,.21f,.011f),kick);
                }
                pawQ=Quaternion.Slerp(pawQ,Quaternion.Euler(18,-74,12),kick);
                Leg(hip,knee,.579f,.658f);
                Leg(knee,hock,.288f,.358f);
                Leg(hock,paw,.256f,.296f);
                Prop(Kit.HarePaw,paw,scale*(1.087f+.184f*kick),pawQ);
            }
        }
        void Leg(Vector3 top,Vector3 bottom,float radial,float extension){
            Vector3 d=top-bottom;
            var joint=Prop(Kit.HareLeg,(top+bottom)*.5f,1,Quaternion.FromToRotation(Vector3.up,d));
            joint.localScale=P(radial,d.magnitude*.5f+extension,radial);
        }
        Pit(footprint,1.318f*pit,1.59f*pit);
        Eject(P(1.79f,0,9.38f),(u-.094f)/.153f,3.62f,2.2f,110);
        Eject(footprint,(u-impact)/.234f,2.77f,2.27f,232);
        Eject(P(.918f,0,.71f),(u-.226f)/.154f,1.61f,1.23f,117,14);
        Eject(P(.47f,0,-.334f),(u-.344f)/.153f,1.08f,.73f,57,7);
        Eject(P(-1.011f,.087f,.707f),(u-.517f)/.182f,1.93f,1.18f,119);
        var strike=P(.151f,.951f,-.109f);
        Flash(strike,new Color(1,.887f,.659f),b.A(.558f,.593f),1.861f);
        Eject(strike,(u-.565f)/.134f,1.999f,1.367f,122,28);
        Eject(P(.794f,.096f,-.447f),(u-.733f)/.176f,1.517f,.882f,114);
        Eject(P(-.228f,.064f,-.231f),(u-.81f)/.127f,1.139f,.608f,65,33);
        float pulse=b.B(.219f,.239f,.338f,.456f);
        if(pulse>0){
            float age=(u-impact)/.237f;
            for(int j=0;j<68;j++){
                float a=j*2.4f,r=.76f+age*(1.47f+2.2f*SeedFx(j));
                Dust(footprint+P(Cos(a)*r,.32f*Sin(PI*age)+.082f,Sin(a)*r),
                    .387f+.577f*age,.503f*pulse,j,.612f);
            }
        }
        float shake=b.B(.835f,.864f,.884f,.937f);
        if(shake>0)for(int j=0;j<32;j++){
            float f=Repeat((u-.83f)*12+.417f*j,1);
            Dust(santa.Face+P(Signed(j)*f*.415f,.04f-.537f*f*f,-.29f),
                 .062f+.085f*f,shake*(1-f)*.711f,j);
        }
    }
}

sealed partial class Nicholas {
    static void HarePose(ref LunarPose p,LunaBeat b){
        float u=b.t;
        float warning=b.A(.042f,.186f);
        float lift=b.A(.221f,.344f),land=b.B(.309f,.343f,.381f,.435f);
        float creep=b.B(.364f,.423f,.503f,.55f);
        float kick=b.A(.565f,.733f),roll=b.A(.733f,.81f);
        float ragdoll=b.B(.562f,.595f,.683f,.732f);
        float wipe=b.A(.846f,.937f),recover=b.A(.932f,.987f);
        p.x=.48f*b.E(.222f,.337f)-.17f*b.E(.379f,.481f)+.493f*b.E(.565f,.702f)
              -1.04f*b.E(.716f,.824f)+.237f*b.E(.864f,.987f);
        p.y=1.069f*lift+1.29f*kick+.364f*roll+.09f*recover;
        p.z+=-.463f*b.B(.212f,.297f,.346f,.506f)-.433f*b.B(.561f,.682f,.735f,.896f);
        p.bank=-26*lift+11*creep-32*kick+360*b.E(.731f,.806f);
        p.flip=-360*b.E(.564f,.723f);
        p.turn=46*warning+51*creep-36*kick;
        p.sit=land+b.B(.793f,.81f,.922f,.971f);
        p.bend=-21*creep+33*land-31*wipe;p.twist=-21*warning;
        p.look=32*b.B(.02f,.081f,.469f,.562f)-23*b.A(.842f,.961f);
        p.nod=35*warning+22*creep-36*land-23*wipe+16*recover;
        p.tilt=23*land-17*p.sit+20*Sin(111*u)*wipe;
        p.fear=b.B(.109f,.169f,.331f,.375f)+b.B(.482f,.512f,.709f,.778f);
        p.duck=b.A(.183f,.221f)+.57f*creep+.389f*b.A(.538f,.568f);
        p.shiver=creep*.53f+.599f*wipe;
        p.flight=Clamp01(1.872f*lift+ragdoll+1.814f*roll);
        p.Shield(b.B(.142f,.206f,.235f,.32f));
        p.left=Vector3.Lerp(p.left,V(-.67f,.931f,-.356f),creep);
        p.flail=Clamp01(lift+1.41f*kick+roll);
        p.grit=1.22f*b.B(.564f,.583f,.871f,.986f)+.72f*b.B(.22f,.294f,.396f,.572f);
        p.soot=.49f*b.B(.737f,.803f,.876f,.971f);
        p.Stagger(.344f,.414f,b,-1);p.Stagger(.81f,.891f,b,1);
        p.stun=Max(p.stun,b.A(.564f,.601f));
        p.right=Vector3.Lerp(p.right,V(.036f+.27f*Sin(u*74),.953f,-.426f),wipe);
        p.leftFoot.y+=.229f*recover;
    }
}

public sealed partial class Stage {
    void HareCues(){
        void Hit(float at,string clip,float gain,float shake=0)=>
            stings.Add((time+LunarCue.FilmLength(10)*at,clip,gain,shake,false));
        void Santa(float at,string clip)=>
            stings.Add((time+LunarCue.FilmLength(10)*at,clip,.61f,0,true));
        Hit(.01f,"Whoosh",.39f);Hit(.096f,"Ground",.58f,.372f);
        Santa(.118f,"Eek");Hit(.154f,"Whoosh",.581f);
        Hit(.219f,"Ground",.809f,1.135f);Hit(.227f,"Rock",.672f,.57f);
        Santa(.254f,"Whoa");Hit(.344f,"Collision",.548f,.61f);
        Hit(.379f,"Roll",.34f);Hit(.473f,"Rock",.46f,.29f);
        Santa(.501f,"Yikes");Hit(.531f,"Whoosh",.545f);
        Hit(.565f,"GaleHit",.829f,1.184f);Hit(.579f,"Whoosh",.724f);
        Hit(.733f,"Collision",.61f,.86f);Hit(.752f,"Roll",.52f);
        Hit(.81f,"Rock",.62f,.641f);Santa(.825f,"Oof");
        Santa(.921f,"Seriously");
    }
}
}
