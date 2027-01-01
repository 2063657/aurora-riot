using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
// Shared trajectories pin landings, contact effects and the performer to the
// same clock even on a frame that jumps over an impact.
static class LunarGround {
    public static float Slope(float x,float z)=>Max(0,.364f+.316f*x+.109f*z);
    public static float Ridge(LunaBeat b)=>b.B(.017f,.247f,.714f,.958f);
    public static float Run(LunaBeat b)=>
        .574f*b.E(.06f,.267f)-.666f*b.E(.318f,.513f)-.788f*b.E(.508f,.693f)+.88f*b.E(.794f,.99f);
    public static float Rim(LunaBeat b)=>b.B(.018f,.206f,.826f,.986f);
    public static float Skater(LunaBeat b){
        float t=b.t;
        if(t<.19f)return -1.006f*b.E(.012f,.19f);
        if(t<.422f)return -1.006f*Cos(PI*InverseLerp(.19f,.422f,t));
        return .503f*(1+Cos(PI*InverseLerp(.422f,.671f,t)));
    }
    public static Vector3 Skid(LunaBeat b){
        float x=Skater(b),front=b.E(.489f,.666f);
        float z=.28f-.948f*front;
        float r=Sqrt(x*x+z*z);
        float height=-.558f+.925f*SmoothStep(0,1,InverseLerp(.179f,1.17f,r));
        return new Vector3(x,height+.025f,z);
    }
    public static Vector3 KickStart=>new Vector3(.318f,.406f,-.698f);
    public static Vector3 Bounce1=>new Vector3(-1.462f,.869f,1.383f);
    public static Vector3 Bounce2=>new Vector3(1.503f,1.02f,1.64f);
    public static Vector3 StrikeBack=>new Vector3(.033f,.889f,.392f);
}

public sealed partial class Stage {
    void GeologyAudio(int id,float length){
        void Fx(float u,string clip,float volume,float bump=0)=>stings.Add((time+u*length,clip,volume,bump,false));
        void Say(float u,string clip)=>stings.Add((time+u*length,clip,.57f,0,true));
        switch(id){
        case 31:
            Fx(.015f,"Ground",.66f,.24f);Fx(.157f,"Rock",.63f,.46f);Say(.181f,"LookOut");
            Fx(.256f,"Snap",.58f,.51f);Fx(.319f,"Ground",.68f,.85f);
            Fx(.407f,"Rock",.7f,.79f);Say(.43f,"HangOn");Fx(.6f,"Ground",.72f,1.15f);
            Fx(.649f,"Whoosh",.39f);Fx(.794f,"Collision",.78f,.97f);Say(.815f,"Oof");break;
        case 2:
            Fx(.035f,"Rock",.53f,.32f);Fx(.105f,"Roll",.64f);Say(.14f,"OhNo");
            Fx(.263f,"Ground",.6f,.39f);Fx(.389f,"Rock",.58f,.51f);
            Fx(.486f,"Collision",.57f,.66f);Say(.503f,"Whoa");Fx(.613f,"Roll",.48f);
            Fx(.69f,"Collision",.76f,.86f);Say(.755f,"Muffled");break;
        case 41:
            Fx(.043f,"Ground",.57f,.68f);Fx(.165f,"Snap",.53f,.47f);
            Say(.213f,"Whoa");Fx(.282f,"Whoosh",.47f);Fx(.32f,"Roll",.46f,.54f);
            Fx(.483f,"Whoosh",.49f);Fx(.644f,"Latch",.52f,.43f);
            Say(.674f,"HangOn");Fx(.724f,"Snap",.56f);Fx(.783f,"Collision",.72f,.82f);
            Fx(.822f,"Heave",.6f);Fx(.914f,"Rock",.56f,.47f);break;
        case 30:
            Fx(.042f,"Roll",.39f);Fx(.22f,"Whoosh",.57f);Fx(.27f,"Clapper",.67f,.37f);
            Fx(.435f,"Rock",.67f,.47f);Fx(.591f,"Rock",.73f,.36f);
            Fx(.626f,"Whoosh",.52f);Fx(.714f,"Collision",.79f,.97f);Say(.73f,"Ouch");
            Fx(.868f,"Ground",.61f,.62f);break;
        }
    }
}

sealed partial class Nicholas {
    static void GeologyPose(ref LunarPose p,int id,LunaBeat b){
        float u=b.t;
        float E(float x,float y)=>b.E(x,y);
        float A(float x,float y)=>b.A(x,y);
        float B(float x,float y,float z,float w)=>b.B(x,y,z,w);
        switch(id){
        case 31:{
            float shock=B(.092f,.251f,.613f,.717f),split=B(.277f,.489f,.561f,.634f);
            float tossed=A(.603f,.794f),sit=B(.744f,.795f,.89f,.992f);
            float shake=Sin(54*u)+.51f*Cos(89*u);
            p.duck=.73f*split+.42f*A(.237f,.369f);
            p.turn=-39*A(.046f,.296f)+27*A(.303f,.544f);
            p.bank=shock*(8*shake-11*split)+36*tossed;
            p.twist=18*shock*Sin(u*37);p.look=47*A(.033f,.198f)-34*A(.197f,.364f);
            p.nod=-23*shock+29*tossed;p.tilt=13*shake*shock;
            p.x=.105f*shake*shock+.278f*B(.58f,.757f,.856f,.987f);
            p.y=shock*(.12f+.072f*Abs(shake))+.929f*tossed;
            p.leftFoot=V(-.252f,.093f+.039f*shake,.03f)*split;
            p.rightFoot=V(.262f,-.049f,-.031f)*split;p.wide=.97f*split;
            p.Hands(.992f,.622f+.217f*shake,-.147f,shock);p.left.y-=.437f*shake*shock;
            p.flight=p.flail=Clamp01(tossed*2);p.sit=sit;p.shiver=shock+.32f*sit;
            p.fear=B(.146f,.275f,.75f,.824f);p.grit=.95f*B(.38f,.787f,.93f,.99f);
            p.Stagger(.794f,.944f,b,-1);p.right=Vector3.Lerp(p.right,V(.195f,1.162f,-.39f),A(.819f,.979f));
            break;}
        case 2:{
            float run=B(.101f,.222f,.452f,.521f),toss=A(.486f,.69f),prone=B(.611f,.69f,.787f,.913f);
            p.x=LunarGround.Run(b);p.y=LunarGround.Ridge(b)*LunarGround.Slope(p.x,p.z)+.57f*toss-.319f*prone;
            p.turn=-73*B(.034f,.177f,.778f,.968f);p.phase=u*85;p.stride=run+.69f*A(.79f,.993f);
            p.nod=16*run-18*prone;p.look=-37*A(.02f,.23f);
            p.bend=-28*run+22*A(.81f,.946f);
            // A slab takes the boots out from under him. He rolls once and
            // stays face down before levering himself upright on both hands.
            p.flip=360*E(.484f,.688f)-84*prone;p.bank=11*Sin(55*u)*run+23*toss;
            p.flight=toss;p.flail=Clamp01(2*toss);p.fear=run+toss;
            p.leftFoot=V(0,.291f,-.263f)*A(.45f,.546f);p.shiver=.28f*run;
            p.holdL=p.holdR=B(.655f,.7f,.815f,.917f);
            p.gripL=V(-.249f,.101f,-.303f);p.gripR=V(-.241f,.09f,.35f);
            p.grit=1.47f*B(.457f,.718f,.925f,.998f);p.stun=A(.659f,.818f);
            p.tilt=22*b.Ring(.69f);break;}
        case 41:{
            float start=E(0,.192f),flat=B(.164f,.256f,.54f,.648f);
            float near=B(.538f,.646f,.715f,.779f),drop=B(.714f,.783f,.791f,.842f);
            float jump=A(.791f,.914f),exit=E(.861f,.992f);
            var path=LunarGround.Skid(b);
            p.x=path.x+.135f*jump;p.z=Lerp(p.z,path.z,start*(1-exit));
            p.y=path.y*start*(1-exit)+.37f*A(.357f,.488f)-.837f*drop+.612f*jump;
            p.turn=-62*B(.194f,.263f,.386f,.505f)+42*A(.426f,.623f);
            p.bank=-18*A(.121f,.222f)+39*A(.31f,.475f)-31*A(.474f,.587f)+16*b.Ring(.721f);
            p.stride=.79f*A(.012f,.192f);p.phase=49*u;
            p.sit=flat+B(.867f,.914f,.954f,.999f);p.flight=jump;
            p.Hands(.83f,.936f,-.391f,flat);p.flail=.82f*A(.275f,.441f)+jump;
            p.holdL=near;p.holdR=B(.533f,.644f,.663f,.707f);
            p.gripL=V(-.351f,.352f,-1.032f);p.gripR=V(.343f,.355f,-1.02f);
            p.bend=-29*near;p.nod=34*near;p.tilt=19*A(.651f,.771f);
            p.fear=B(.13f,.226f,.728f,.842f);p.grit=1.37f*B(.573f,.817f,.948f,1);
            p.Stagger(.913f,.999f,b,1);break;}
        case 30:{
            float load=A(.122f,.254f),kick=B(.218f,.27f,.283f,.401f);
            float smug=B(.357f,.453f,.59f,.708f),hit=A(.714f,.869f);
            p.x=-.198f*load-.115f*kick-.251f*B(.712f,.837f,.913f,.999f);
            p.y=.603f*hit;p.z-=.42f*B(.711f,.836f,.918f,.996f);
            p.rightFoot=V(.063f,.272f*kick+.17f*load,.317f*load-.648f*kick);
            p.nod=-29*A(.04f,.329f)+24*smug;p.bend=19*kick-41*hit;
            p.bank=13*load+12*kick-31*hit;p.turn=33*smug;
            p.right=Vector3.Lerp(p.right,V(.628f,.997f+.138f*Sin(73*u),-.251f),smug);
            p.left=Vector3.Lerp(p.left,V(-.83f,.669f,-.353f),kick);
            p.look=31*smug-65*A(.587f,.713f);p.fear=B(.638f,.71f,.832f,.88f);
            p.flail=p.flight=hit;p.sit=B(.819f,.866f,.918f,1);
            p.grit=.926f*B(.732f,.873f,.914f,.992f);
            p.Stagger(.868f,.972f,b,-1);break;}
        }
    }
}


sealed partial class Plaza {
    Mesh faultField;
    readonly Mesh[] breccia=new Mesh[4];
    Material rockSlate,slopeSlate;
    static readonly int geoParams=Shader.PropertyToID("_Geo");

    // Rocks have individually cleaved faces, pock marks, asymmetric lobes
    // and veins fixed to their local surface so the texture rolls with them.
    void PrepareGeology(){
        if(faultField)return;
        slopeSlate=Mat("MoonBedrock",Color.white);slopeSlate.mainTexture=storm.mainTexture;
        rockSlate=new Material(slopeSlate);rockSlate.SetVector(geoParams,new Vector4(2,0,1,0));
        faultField=Surface(196,194,(x,z)=>P(6.4f*(x-.5f),.004f,8.52f*z-2.73f));
        faultField.bounds=new Bounds(P(0,.4f,1.5f),P(6.5f,4,8.7f));
        for(int k=0;k<breccia.Length;k++){
            float seed=k+1;
            var face=P(.72f,Sin(11*seed),Cos(12*seed)).normalized;
            breccia[k]=Surface(28,17,(u,v)=>{
                float a=PI*2*u,b=PI*v;
                var d=P(Cos(a)*Sin(b),Cos(b),Sin(a)*Sin(b));
                float r=.87f+.23f*(PerlinNoise(5*seed+3*d.x+d.y,7+2*d.z)-.5f)
                         +.069f*Sin(8*d.z+2*seed)*Cos(5*d.y)+.047f*Sin(13*d.x+6*d.y);
                var rock=Vector3.Scale(d*r,P(1,.871f+.099f*Sin(seed),.89f));
                rock-=face*Max(0,Vector3.Dot(rock,face)-.518f);
                return rock;
            });
        }
    }
    void RockfallStone(int index,Vector3 pos,Quaternion turn,Vector3 size){
        if(size.x<.004f)return;
        Graphics.DrawMesh(breccia[index%4],Matrix4x4.TRS(pos,turn,size),rockSlate,0,cam);
    }
    void Bed(float kind,float u,float weight){
        if(weight<.004f)return;
        slopeSlate.SetVector(geoParams,new Vector4(kind,u,weight,0));
        Graphics.DrawMesh(faultField,Matrix4x4.identity,slopeSlate,0,cam);
    }
    void Geology(int id,LunaBeat b,float previous,Nicholas a){
        PrepareGeology();
        float u=b.t;
        bool At(float f)=>previous<f&&u>=f;
        var up=Vector3.up;
        switch(id){
        case 31:{
            float rumble=b.B(.033f,.172f,.601f,.779f);
            float width=b.B(.105f,.419f,.841f,.993f);
            float surge=b.A(.54f,.714f);
            Bed(0,u,width*(.889f+.087f*Sin(45*u)+.248f*surge));
            antenna.localRotation*=Quaternion.Euler(21*rumble*Sin(u*61),0,14*rumble*Cos(u*81));
            for(int j=0;j<3;j++){
                var car=horizonCars[j].chassis;
                float hop=Max(0,Sin(59*u+j*1.43f))*rumble+1.32f*surge;
                car.position+=up*(hop*car.lossyScale.x*.338f);
                car.localRotation*=Quaternion.Euler(5*hop,0,(j==1?-12:15)*hop);
            }
            // Dust rolls from the base in the distance to the front of the lens.
            for(int j=0;j<169;j++){
                float z=4.29f-6.63f*SeedFx(j+361);
                float f=(u-.121f-(4-z)*.048f-.041f*SeedFx(100+j))/.329f;
                if(f<=0||f>=1)continue;
                float angle=(j%3)-1,fan=Max(0,1.75f-z);
                float x=.55f*angle*fan+.14f*Signed(281+j);
                var pos=P(x+.32f*f*Signed(98+j),.09f+f*(1-f)*(1.51f+2.87f*SeedFx(195+j)),z);
                if(j%4==0)Prop(Kit.Stone,pos,(.047f+.071f*SeedFx(15+j))*Sin(PI*f),SpinPart(3*f,j));
                else Dust(pos,.126f+f*1.346f,(.37f+.33f*SeedFx(176+j))*Sin(f*PI),j,.736f);
            }
            for(int j=0;j<74;j++){
                float f=Repeat(j*.618f+u*3.4f,1);
                float x=Signed(j+150)*2.75f;
                Dust(P(x+.45f*f,.037f+f*.64f,4.77f+Signed(43+j)),.336f+1.632f*f,rumble*.396f*(1-f),j,.579f);
            }
            if(At(.254f))GroundHit(P(.531f,0,1.117f),.85f);
            if(At(.361f))GroundHit(P(-.739f,0,.19f),.91f);
            if(At(.603f))GroundHit(P(0,0,-.49f),1);
            if(At(.794f))GroundHit(P(.273f,0,0),.76f);
            Eject(P(-.67f,.09f,.136f),(u-.337f)/.29f,1.42f,1.378f,96);
            Eject(P(.18f,.072f,-.271f),(u-.603f)/.337f,2.59f,2.31f,193,233);
            Eject(P(.23f,.147f,0),(u-.794f)/.206f,1.61f,.99f,109,41);break;}
        case 2:{
            float ridge=LunarGround.Ridge(b);
            Bed(1,u,ridge);
            // The leading edge is made of rounded scree, with a broken slab
            // reaching the boots exactly when the runner loses their footing.
            for(int j=0;j<106;j++){
                float seed=SeedFx(j+46);
                float start=j==0?.25f:.081f+.505f*SeedFx(131+j);
                float life=j==0?.472f:.252f+.155f*SeedFx(71+j);
                float f=(u-start)/life;
                if(f<=0||f>=1)continue;
                float speed=f*(.61f+.39f*f);
                float x=j==0?2.475f-5.073f*f:3.29f-6.33f*speed;
                float z=j==0?.113f:1.484f+2.36f*Signed(21+j)-.766f*f;
                float size=j==0?.331f:(.042f+.273f*seed*seed)*(z<-.424f?.645f:1);
                float ground=LunarGround.Slope(x,z)*ridge*StepAt(z,-1.44f,.01f);
                float hop=Abs(Sin(11*f+42*seed))*(.125f+.471f*seed)*(1-f);
                var p=P(x,ground+size*.7f+hop,z);
                var q=Quaternion.Euler(39*Sin(7*f+102*j),j*101-90*f,301*speed/size+j*56);
                RockfallStone(j,p,q,P(1,j==0?.799f:1,1)*size);
                for(int n=0;n<3;n++){
                    var trail=P(x+n*.169f,ground+.087f+.152f*n,z+.11f*n);
                    Dust(trail,.083f+size*(1.83f+1.59f*n),(.159f+.227f*seed)*(1-.22f*n),8*j+n);
                }
            }
            if(At(.262f))GroundHit(P(1.14f,0,.38f),.8f);
            if(At(.486f))GroundHit(P(-.052f,0,.12f),.88f);
            if(At(.69f))GroundHit(P(-.87f,0,.09f),.87f);
            Scuff(a.BootR,b.B(.162f,.24f,.478f,.518f),-.88f);
            Eject(P(-.068f,.441f,.12f),(u-.486f)/.263f,1.71f,1.18f,124);
            Eject(P(-.87f,.088f,0),(u-.69f)/.257f,1.57f,1.23f,143);break;}
        case 41:{
            float rim=LunarGround.Rim(b);
            Pit(P(0,.004f,0),1.941f*rim,2.49f*rim);
            var slide=LunarGround.Skid(b);
            float ride=b.B(.18f,.227f,.596f,.648f);
            Scuff(slide,ride,u<.422f?-1:1);
            if(At(.094f))GroundHit(P(0,0,0),.91f);
            if(At(.323f))GroundHit(P(.31f,0,.07f),.574f);
            if(At(.783f))GroundHit(P(.08f,0,-.62f),.931f);
            if(At(.914f))GroundHit(P(.09f,0,-.41f),.81f);
            Eject(P(0,.095f,0),(u-.049f)/.247f,2.06f,.861f,107);
            Eject(P(.19f,.31f,-1.035f),(u-.707f)/.179f,.517f,.447f,48);
            Eject(P(.06f,.052f,-.499f),(u-.782f)/.192f,1.647f,1.618f,194);break;}
        case 30:{
            var start=LunarGround.KickStart;
            var west=LunarGround.Bounce1;
            var east=LunarGround.Bounce2;
            var hit=LunarGround.StrikeBack;
            // Both impacts chip the same pair of outcrops. They frame the
            // shot without covering the foreground or popping up underfoot.
            for(int i=0;i<2;i++){
                var bank=i==0?west:east;
                float f=b.B(.003f,.119f,.861f,.991f);
                for(int j=0;j<8;j++){
                    float scale=.357f+.48f*SeedFx(19*i+j);
                    var pos=bank+P((i==0?-1:1)*(.407f+.337f*Signed(j)),.135f+.374f*Signed(97+j)-1.1f*(1-f),j*.231f);
                    pos.y-=.656f;
                    RockfallStone(j+i,pos,Quaternion.Euler(117*j,39*j,23*i-19*j),P(.843f,1.31f,.915f)*scale);
                }
            }
            var t=u<.27f?Vector3.Lerp(P(1.845f,.168f,-.361f),start-up*.218f,b.E(.007f,.176f))+up*.218f*b.E(.236f,.27f)
                :u<.435f?Vector3.Lerp(start,west,InverseLerp(.27f,.435f,u))+up*(1.19f*b.A(.27f,.435f))
                :u<.591f?Vector3.Lerp(west,east,InverseLerp(.435f,.591f,u))+up*(2.184f*b.A(.435f,.591f))
                :u<.714f?Vector3.Lerp(east,hit,InverseLerp(.591f,.714f,u))+up*(.455f*b.A(.591f,.714f))
                :Vector3.Lerp(hit,P(-2.17f,.193f,1.381f),InverseLerp(.714f,.96f,u))+up*.721f*b.A(.714f,.896f);
            RockfallStone(3,t,Quaternion.Euler(567*u,417*u,1146*u),P(.26f,.226f,.243f));
            if(At(.27f))GroundHit(start,.47f);
            if(At(.435f))GroundHit(west,.72f);
            if(At(.591f))GroundHit(east,.68f);
            if(At(.868f))GroundHit(P(-.317f,0,-.495f),.859f);
            Eject(start,(u-.27f)/.136f,.726f,.417f,39);
            Eject(west,(u-.435f)/.194f,1.227f,.817f,81);
            Eject(east,(u-.591f)/.183f,1.269f,.72f,77);
            Eject(hit,(u-.714f)/.137f,1.057f,.953f,71);
            Eject(P(-.271f,.07f,-.422f),(u-.868f)/.132f,1.264f,.78f,96);
            break;}
        }
    }
}
}

