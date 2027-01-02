using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
// Local action seconds, shared by the actor, parcel contacts and sounds.
static class PileBeat {
    public const float Gather=2.23f,Drive=2.415f,Release=2.535f,Plant=3.075f;
}
sealed partial class Plaza {
    // Props use the animated joints from the same frame as the skin. The few
    // points that leave the actor are latched at impact, in world space.
    readonly Transform[] antics=new Transform[6];
    Transform runner,gallopShade,antlerTie,pool,gumball,film,pane,powder;
    readonly Transform[] furrows=new Transform[2],boxes=new Transform[6],groundings=new Transform[6];
    readonly Vector3[] boxScales=new Vector3[6],lastParcel=new Vector3[6];
    readonly Quaternion[] lastTurn=new Quaternion[6];
    readonly Vector3[] rutStart=new Vector3[2];
    readonly Transform[] gumBits=new Transform[21],syrupBits=new Transform[25];
    readonly Mesh[] threads=new Mesh[10];
    readonly Vector3[] tendril=new Vector3[11*17];
    readonly Mesh[] gumStrands=new Mesh[6];
    readonly Vector3[] gumStrip=new Vector3[9*21];
    Transform gumTrails;
    Material gallopCoat,glazeFilm,glassFog,snowDust,sticky;
    Vector3 sneezeOrigin,deerOrigin,burstOrigin,hitPrint;
    bool sneezed,cutLoose,crashed,gumBurst,prints,tracksSet,prankLanded,parcelsTossed;
    int swiftCount;
    readonly Vector3[] swiftPath=new Vector3[14];
    readonly float[] swiftTime=new float[14];
    static Material SurfacePaint(Color ink,int finish){
        var m=Mat("FestivalGlaze",ink);
        m.SetFloat("_Finish",finish);
        return m;
    }
    static float EaseFx(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static Material Candy(Color c,int mode){
        var m=Mat("PrankSugar",c);m.SetFloat("_Candy",mode);return m;
    }
    Transform GlassLayer(string label,Material ink,Transform group){
        var card=Quad(label,ink);card.SetParent(group,false);
        card.localPosition=Vector3.forward*.175f;
        return card;
    }
    void FitGlass(Transform tr){
        float h=NoelHeight(.175f);
        tr.localScale=new Vector3(h*cam.aspect,h,1);
    }
    void SetupAntics(){
        string[] labels={"Sneeze","Runaway reindeer","Balancing gifts","Maple syrup","Bubblegum","Window prints"};
        for(int i=0;i<6;i++)antics[i]=Sprig(labels[i],i==5?cam.transform:null);
        var foil=Mat("NoelFoil",Color.white);
        var shade=Mat("Shade",new Color(.014f,.013f,.067f,.91f));shade.mainTexture=Glow(12);
        snowDust=Mat("BreathGlass",Color.white);snowDust.SetFloat("_Powder",1);
        veil=Mat("Spindrift",Color.white);
        veil.mainTexture=storm.mainTexture;
        curtain=GlassLayer("Foreground drift",veil,cam.transform);
        curtain.gameObject.SetActive(false);
        powder=GlassLayer("Powder flecks",snowDust,cam.transform);
        glassFog=Mat("BreathGlass",Color.white);
        pane=GlassLayer("Condensation and hand prints",glassFog,antics[5]);
        runner=Sprig("Galloping harness",antics[1]);
        var deerModel=Model("Reindeer",1);deerModel.SetParent(runner,false);
        gallopCoat=Mat("NoelTeam",Color.white);
        gallopCoat.mainTexture=Resources.Load<Texture2D>("Reindeer_albedo");
        var skins=deerModel.GetComponentsInChildren<Renderer>();var old=skins[0].sharedMaterial;
        foreach(var r in skins)r.sharedMaterial=gallopCoat;
        Object.Destroy(old);
        gallopShade=Quad("Hoof shadows",shade);gallopShade.SetParent(antics[1],false);
        var m=new NoelCraft();
        m.Pipe(32,.015f,NoelCraft.dark,f=>new Vector3(.028f*Sin(f*2*PI),f,0));
        m.Pipe(84,.006f,NoelCraft.braid,f=>new Vector3(.028f*Sin(f*2*PI)+.014f*Sin(f*24*PI),f,.014f*Cos(f*24*PI)));
        m.Pipe(36,.011f,NoelCraft.gold,f=>CircleXY(PI*2*f)*.044f+Vector3.up);
        antlerTie=Show("Belt catch",m.Finish("Gilt leather"),foil,antics[1]);
        var scrape=Mat("Shade",Color.white);
        scrape.mainTexture=Tex(128,256,(u,v)=>{
            float x=Abs(u-.5f)+.06f*(PerlinNoise(u*7,v*9)-.5f);
            float a=EaseFx(0,.19f,v)*EaseFx(1,.92f,v);
            float tread=PerlinNoise(48*u,v*7);
            return Tint(Color.Lerp(new Color(.036f,.082f,.16f),new Color(.83f,.94f,1),
                EaseFx(.22f,.33f,x)*(.64f+.62f*tread)),a*(.55f+.45f*tread)*EaseFx(.48f,.34f,x));
        });
        for(int i=0;i<2;i++){
            furrows[i]=Quad("Snow furrow",scrape);furrows[i].SetParent(antics[1],false);
        }

        Color[] paper={new Color(.86f,.052f,.089f),new Color(.028f,.53f,.43f),new Color(.28f,.18f,.66f),
            new Color(.065f,.41f,.76f),new Color(.88f,.087f,.25f),new Color(.16f,.62f,.4f)};
        var bowTex=Resources.Load<Texture2D>("GiftBox_albedo");
        for(int i=0;i<boxes.Length;i++){
            var tr=boxes[i]=Model("GiftBox",1);
            tr.SetParent(antics[2],false);
            var dye=SurfacePaint(paper[i],0);dye.mainTexture=bowTex;
            var rr=tr.GetComponentsInChildren<Renderer>();
            var original=rr[0].sharedMaterial;foreach(var r in rr)r.sharedMaterial=dye;
            Object.Destroy(original);
            var size=rr[0].bounds;
            foreach(var r in rr)size.Encapsulate(r.bounds);
            float fit=1-.047f*i;
            boxScales[i]=Vector3.Scale(tr.localScale,new Vector3(.75f/size.size.x,.536f,.53f/size.size.z))*fit;
            groundings[i]=Quad("Gift contact",shade);
            groundings[i].SetParent(antics[2],false);
            groundings[i].localRotation=Quaternion.Euler(90,0,0);
        }
        var liquidColor=new Color(1,.49f,.034f);
        sticky=Candy(liquidColor,2);
        // Lopsided footprint with a raised meniscus and thin satellite lobes.
        Vector3 PoolPoint(float u,float v){
            float a=u*PI*2;
            float r=1+.11f*Sin(a*5)+.093f*Cos(a*7)+.071f*Sin(a*11)+.033f*Sin(a*17);
            float y=.004f+.025f*SmoothStep(1,0,Pow(v,10))+.018f*Exp(-720*(v-.914f)*(v-.914f));
            return new Vector3(.91f*v*r*Cos(a),y+.004f*v*Sin(a*8),.562f*v*r*Sin(a));
        }
        pool=Show("Maple pool",Surface(144,26,PoolPoint),sticky,antics[3]);
        for(int j=0;j<threads.Length;j++){
            var mesh=threads[j]=Surface(10,16,(u,v)=>RadFx(PI*2*u)+Vector3.up*v);
            mesh.MarkDynamic();
            Show("Viscous strand",mesh,sticky,antics[3]);
        }
        var orb=Surface(24,14,(u,v)=>RadFx(PI*2*u)*Sin(v*PI)-Vector3.up*Cos(v*PI));
        for(int j=0;j<syrupBits.Length;j++)syrupBits[j]=Show("Caramel bead",orb,sticky,antics[3]);
        var pink=new Color(1,.196f,.488f);
        gumball=Show("Bubble",Surface(72,48,(u,v)=>RadFx(PI*2*u)*Sin(v*PI)-Vector3.up*Cos(v*PI)),
            Candy(pink,0),antics[4]);
        glazeFilm=Candy(pink,1);
        Vector3 Mask(float u,float v){
            float a=2*PI*u,k=v*(1+.062f*Sin(5*a)+.08f*Sin(9*a)+.04f*Cos(13*a));
            float x=.194f*Cos(a)*k,y=.152f*Sin(a)*k;
            float drip=.069f*Pow(v,5)*Max(0,-Sin(a))*Pow(.5f+.5f*Sin(8*a),3);
            float z=-.083f+.098f*v*v-.025f*Exp(-1300*(x*x+y*y))+.008f*v*Sin(11*a);
            return new Vector3(x,.022f+y-drip,z);
        }
        film=Show("Burst membrane",Surface(120,36,Mask),glazeFilm,antics[4]);
        var gumStretch=Candy(new Color(1,.246f,.55f),0);
        gumTrails=Sprig("Pull and release",antics[4]);
        for(int i=0;i<gumStrands.Length;i++){
            var strip=Surface(8,20,(u,v)=>CircleXY(u*2*PI)+Vector3.up*v);
            strip.MarkDynamic();gumStrands[i]=strip;
            Show("Stretching gum",strip,gumStretch,gumTrails);
        }
        var gum=Candy(pink,0);
        for(int i=0;i<gumBits.Length;i++)gumBits[i]=Show("Burst bead",orb,gum,antics[4]);
    }
    void ResetAntic(int kind){
        switch(kind){
        case 37:sneezed=false;break;
        case 38:
            cutLoose=tracksSet=false;
            deer.gameObject.SetActive(false);deerContact.gameObject.SetActive(false);
            break;
        case 39:parcelsTossed=false;crashed=false;prankLanded=false;break;
        case 40:prankLanded=false;break;
        case 41:gumBurst=false;System.Array.Clear(gumPush,0,3);break;
        case 42:prints=false;swiftCount=0;break;
        }
    }
    void AnticFrame(int i,float t,Nicholas santa){
        bool live=t<WinterAct.Get(i+30).span;
        antics[i-7].gameObject.SetActive(live);
        if(!live){
            // A queued skating gag can take over on the very frame the
            // rush expires. Its own reindeer stays on stage until the hug.
            if(i==8&&winterId!=9){deer.gameObject.SetActive(true);deerContact.gameObject.SetActive(true);}
            return;
        }
        switch(i){
            case 7:SneezeCloud(t,santa);break;
            case 8:
                Antlers(t,santa);
                SurfaceSpray(new Vector3(santa.Belt.x,0,santa.Belt.z),t-1.43f,1.03f);
                break;
            case 9:Stack(t,santa);break;
            case 10:Toffee(t,santa);break;
            case 11:Gum(t,santa);break;
            case 12:Pane(t,santa);break;
        }
    }
    void SneezeCloud(float t,Nicholas santa){
        var nose=santa.Face+santa.FaceRot*new Vector3(0,.045f,-.067f);
        float s=t-1.06f;
        if(!sneezed)sneezeOrigin=nose;
        if(s>0){
            if(!sneezed){
                int n=0;
                foreach(var item in stock){
                    float dx=item.offset.x;
                    // Inject once, then leave friction, collisions and roll to GroundStep.
                    item.velocity+=new Vector3(Sign(dx)*(1.4f+SeedFx(n)*2.1f),
                        4.6f+2.13f*SeedFx(n+17),1.71f+1.32f*Sin(n*7))*item.mobility;
                    n++;
                }
            }
            float launch=Clamp01(s/.68f),walkBack=StepAt(s,.91f,1.65f);
            float fly=4*launch*(1-launch),stagger=GateAt(s,.65f,.74f,.88f,1.14f);
            float step=GateAt(s,.85f,.99f,1.44f,1.65f)*Sin(24*s);
            var drift=new Vector3(.81f*launch+.078f*stagger,0,1.37f*launch)*(1-walkBack);
            deer.position+=drift+Vector3.up*(1.48f*fly+.071f*Abs(step));
            deer.Rotate(-34*fly+19*stagger,33*stagger,-25*fly+12*stagger*Sin(27*s)+6*step);
            deerContact.position+=drift;deerContact.localScale*=1-fly;
        }
        if(s<0){
            // Two short inhales pull loose frost toward the moustache.
            float intake=GateAt(t,.078f,.16f,.294f,.36f)+GateAt(t,.48f,.61f,.71f,.815f);
            if(intake<=0)return;
            for(int k=0;k<54;k++){
                float a=k*2.4f,r=1-Repeat(SeedFx(k)+3.48f*t,1);
                float side=Sign(Cos(a));
                var edge=new Vector3(side*(.72f+.28f*Sin(9*a)),.49f*Sin(a),-.49f);
                var p=nose+edge*r+new Vector3(.01f,-.18f*Sin(PI*r),-.102f);
                lines.Line(p,p+edge*.109f,.014f,Tint(Color.white,Sin(r*PI)*intake*.79f));
                sparks.Dot(p,.041f,Tint(Ice,intake*Sin(PI*r)));
            }
            return;
        }
        if(!sneezed){sneezed=true;GroundHit(sneezeOrigin,.79f);}
        for(int j=0;j<304;j++){
            float age=s-.119f*SeedFx(j);if(age<=0||age>.56f)continue;
            float z=SeedFx(j+45),r=age*(.91f+3.42f*SeedFx(j+14));
            var dir=CircleXY(j*2.4f);
            var p=sneezeOrigin+dir*r+new Vector3(0,-4*age*age,-age*(5.49f+5*z));
            float fall=EaseFx(.56f,.13f,age);
            if(j%4==0)haze.Dot(p,.32f+age*1.28f,Tint(Color.white,.2f*fall));
            else sparks.Dot(p,.018f+.048f*z,Tint(Color.white,.89f*fall));
            if(j%9==0)lines.Line(p,p-.227f*dir,.022f,Tint(Ice,fall));
        }
        float cloud=GateAt(s,.138f,.294f,.41f,.723f);
        for(int k=0;k<68;k++){
            var edge=CircleXY(2.4f*k);
            var p=nose+edge*(.478f+.36f*SeedFx(k))+Vector3.back*.38f;
            p.y+=s*.21f;
            haze.Dot(p,.52f,Tint(Color.white,.149f*cloud));
        }
    }
    void Antlers(float t,Nicholas santa){
        if(deer.gameObject.activeSelf){deer.gameObject.SetActive(false);deerContact.gameObject.SetActive(false);}
        float run=Max(0,t-1.38f),into=Clamp01(t/.45f);
        float stridePhase=t*29.5f;
        var buckle=santa.Belt+new Vector3(.31f,0,-.045f);
        // The near antler is offset toward the viewer on this FBX. Keep the
        // hooves down while allowing a few centimetres of give in the strap.
        if(!cutLoose){
            deerOrigin=new Vector3(buckle.x+.221f,0,buckle.z+.337f);
            cutLoose=t>=1.38f;
        }
        var p=deerOrigin+new Vector3(-3.16f*(1-into)+4.81f*run,.027f*(1+Sin(stridePhase*2)),
            .29f*(1-into)+.32f*run);
        var rot=Quaternion.Euler(-4+4*Sin(stridePhase),97+29*EaseFx(.29f,.57f,t)-26*EaseFx(1.36f,1.65f,t),0);
        runner.SetPositionAndRotation(p,rot);
        runner.localScale=Vector3.one*1.27f;
        gallopCoat.SetFloat("_Gallop",stridePhase);
        gallopCoat.SetMatrix("_ToDeer",runner.worldToLocalMatrix);
        gallopCoat.SetMatrix("_FromDeer",runner.localToWorldMatrix);
        gallopShade.SetPositionAndRotation(new Vector3(p.x,.008f,p.z),Quaternion.Euler(90,0,-18));
        gallopShade.localScale=new Vector3(1.77f,1,1);
        var hook=runner.TransformPoint(new Vector3(.197f,.811f+.012f*Sin(stridePhase),.103f));
        var tie=buckle-hook;
        antlerTie.gameObject.SetActive(t>.424f&&t<1.577f);
        antlerTie.SetPositionAndRotation(hook,Quaternion.FromToRotation(Vector3.up,tie));
        antlerTie.localScale=new Vector3(1,tie.magnitude,1);
        float kick=EaseFx(.45f,.57f,t)*EaseFx(1.58f,1.35f,t);
        float collision=Abs(t-.45f);
        if(collision<.12f)stars.Dot(hook,.57f,Tint(Amber,1-collision/.12f),t*9);
        for(int i=0;i<2;i++){
            var sole=(i==0?santa.BootL:santa.BootR)+Vector3.back*.17f;
            sole.y=.012f;
            if(!tracksSet)rutStart[i]=sole;
            var track=furrows[i];
            if(t<=1.38f){
                var delta=sole-rutStart[i];
                if(delta.sqrMagnitude>.0001f)
                    track.SetPositionAndRotation((rutStart[i]+sole)*.5f,Quaternion.LookRotation(delta)*Quaternion.Euler(90,0,0));
                track.localScale=new Vector3(.292f,delta.magnitude+.154f,1);
            }
            track.gameObject.SetActive(t>.485f);
            if(t>1.38f)track.localScale=new Vector3(.292f*EaseFx(1.85f,1.42f,t),track.localScale.y,1);
            if(kick>.001f)for(int j=0;j<87;j++){
                float u=Repeat(t*2.8f+j*.618f,1),r=SeedFx(j+i*329);
                var at=sole+new Vector3(-u*(.53f+.82f*r),u*(1-u)*(.59f+2.16f*r),-.17f+.26f*Sin(j*11));
                sparks.Dot(at,.034f+.046f*r,Tint(Color.white,.78f*kick*(1-u)));
                if(j%6==0)haze.Dot(at,.51f,Tint(Ice,kick*.088f));
            }
        }
        tracksSet=t>=.45f;
        if(t>.24f&&t<1.65f){
            foreach(var prop in stock)Nudge(prop,p,.41f,Min(.05f,Time.deltaTime));
            for(int leg=0;leg<4;leg++){
                float age=Repeat((stridePhase+1.57f*leg)/(2*PI),1);
                var hoof=runner.TransformPoint(new Vector3(leg%2==0?-.124f:.124f,.03f,
                    leg<2?-.19f:.19f));
                for(int k=0;k<13;k++){
                    float u=Repeat(age+.03f*k,1);
                    var q=hoof+new Vector3(-.81f*u,u*(1-u)*(.69f+SeedFx(k)),.197f*Sin(12*k)*u);
                    haze.Dot(q,.42f*u+.16f,Tint(Ice,.18f*(1-u)));
                    sparks.Dot(q,.046f,Tint(Color.white,.79f*(1-u)));
                }
            }
        }
        for(int j=0;j<49;j++){
            float u=Repeat(t*2+j*.4369f,1),r=SeedFx(j);
            var at=p+new Vector3(-.23f-u,.13f+1.1f*r-.087f*u*u,.19f*Sin(41*j));
            lines.Line(at,at+Vector3.left*(.18f+.33f*r),.021f,Tint(Ice,.82f*(1-u)));
        }
    }

    // Lower parcels settle in a short compression stroke. The final fall
    // starts from the last fully constrained transform of each individual box.
    static readonly Vector3[] rubble={
        new Vector3(-.52f,.012f,-.92f),new Vector3(-1.01f,.02f,-.69f),
        new Vector3(.065f,.014f,-.755f),new Vector3(-.24f,.443f,-.79f),
        new Vector3(-.779f,.462f,-.747f),new Vector3(-.513f,.833f,-.658f)
    };
    readonly Transform[] avalancheBoxes=new Transform[24];
    // The failed push shakes the whole heap. The real push transfers from
    // the shoulders to the neighbouring boxes, finally reaching the rim.
    bool TossParcel(int k,float t,float side,float reach,float level,
                    ref Vector3 basePoint,ref Quaternion spin){
        float seed=SeedFx(92+k),twist=SeedFx(k+247);
        float release=PileBeat.Release+.107f*reach+.039f*twist;
        float flight=InverseLerp(release,release+.347f+.134f*seed,t);
        if(flight>=1)return false;
        float squeeze=GateAt(t,1.925f,2.04f,2.16f,PileBeat.Gather);
        float strain=(.63f+.37f*Sin(31*t+reach))*squeeze;
        float tuck=GateAt(t,PileBeat.Gather,2.37f,PileBeat.Drive,release);
        float shove=StepAt(t,PileBeat.Drive+.068f*reach,release);
        float heave=(.39f+.24f*level)*(1-.74f*reach);
        basePoint+=P(side*(.051f*strain-.046f*tuck+.103f*shove),
            (.19f*strain+.12f*shove)*level+shove*heave-tuck*.105f*level,0);
        spin*=Quaternion.Euler(5*strain,0,-side*(8*strain+11*shove));
        if(flight<=0)return true;

        // Keep scale constant. Throw the top parcels past the top edge and
        // the others past the sides, accounting for depth on wide displays.
        bool overhead=level>.57f&&reach<.45f;
        float near=Lerp(-1.82f,-3.28f,twist);
        float halfHeight=(6+near)*Tan(cam.fieldOfView*.5f*Deg2Rad);
        float away=overhead?.51f+seed:halfHeight*cam.aspect+1.25f+.4f*seed;
        var pivot=Vector3.up*(.18f+.049f*level);
        var p=basePoint+spin*pivot;
        p.x=Lerp(p.x,side*away,flight);
        p.z=Lerp(p.z,near,flight);
        float rise=overhead?3.35f+halfHeight:.34f+.29f*twist;
        p.y+=flight*(rise+(1-flight)*(1.62f+2.79f*seed+.94f*level));
        spin=Quaternion.Euler((184+206*twist)*flight,143*side*flight,
                              -side*(123+173*seed)*flight)*spin;
        basePoint=p-spin*pivot;
        if(flight<.35f&&level<.3f)
            haze.Dot(P(p.x,.087f+flight,p.z),.44f+flight,Tint(Color.white,.33f*(1-flight/.35f)));
        return true;
    }
    void Stack(float t,Nicholas santa){
        bool square=Theme=="plaza";
        for(int k=0;k<avalancheBoxes.Length;k++){
            var extra=avalancheBoxes[k];
            if(!extra){
                extra=avalancheBoxes[k]=Object.Instantiate(boxes[k%boxes.Length],antics[2]);
            }
            int row=k/6,col=(k/2)%3,side=k%2==0?1:-1;
            float u=t-(square?.66f+.041f*k:.77f+.053f*k);
            bool active=u>=0&&(square||k<12);
            if(!active){extra.gameObject.SetActive(false);continue;}
            if(!square){
                extra.gameObject.SetActive(true);
                float drop=Clamp01(u/.58f),hop=Max(0,u-.58f);
                float scatter=StepAt(t,1.6f+.032f*(k%5),2.27f+.044f*(k%5));
                float scatterX=scatter*(.38f+.28f*SeedFx(105+k));
                extra.position=new Vector3(side*(.42f+.37f*col+.47f*(1-drop)+scatterX),.02f+row*.268f+3.62f*(1-drop*drop)+Bounce(hop,2.3f,16)+.14f*Sin(PI*scatter),-.83f+.43f*(k%3)+scatter*.41f);
                extra.rotation=Quaternion.Euler(182*(1-drop),k*47+scatter*73,side*(114*(1-drop)+13*scatter));
                extra.localScale=boxScales[k%boxes.Length]*(.77f*(1-StepAt(t,3.19f+.11f*SeedFx(k),3.67f)));
                continue;
            }
            float fall=Clamp01(u/.53f),seed=SeedFx(39+k);
            float x=.414f+.361f*col+.049f*Sin(3.1f*k)-.032f*row;
            float y=.016f+.315f*row+3.72f*(1-fall*fall)+Bounce(Max(0,u-.53f),2.07f,19);
            float z=-.591f+.39f*col+.153f*Sin(k*2.19f);
            var p=P(side*(x+.36f*(1-fall)),y,z);
            var q=Quaternion.Euler(159*(1-fall),k*47,side*98*(1-fall));
            bool visible=TossParcel(k,t,side,col*.5f,row/3f,ref p,ref q);
            extra.gameObject.SetActive(visible);
            if(!visible)continue;
            extra.SetPositionAndRotation(p,q);
            extra.localScale=boxScales[k%boxes.Length]*(.778f+.07f*seed);
        }
        if(square&&!parcelsTossed&&t>=PileBeat.Release){
            parcelsTossed=true;
            GroundHit(Vector3.zero,.78f);
            Burst(santa.Left,Amber,27,2.43f);
            Burst(santa.Right,Amber,27,2.43f);
        }
        var hands=(santa.Left+santa.Right)*.5f;
        var spread=santa.Right-santa.Left;
        float roll=Clamp(Atan2(spread.y,spread.x)*Rad2Deg,-18,19);
        var root=hands+new Vector3(0,-.143f,-.127f);
        var axis=Quaternion.AngleAxis(roll,Vector3.forward);
        float s=t-1.38f,tip=EaseFx(1.09f,1.38f,t);
        if(!prankLanded&&t>1.669f){prankLanded=true;GroundHit(new Vector3(-.5f,.01f,-.69f),1);}
        for(int i=0;i<boxes.Length;i++){
            var tr=boxes[i];var foot=groundings[i];
            float size=1-.047f*i;
            float age=t-(.211f+i*.179f),arrival=InverseLerp(-.249f,0,age);
            foot.gameObject.SetActive(false);
            if(arrival<=0){tr.gameObject.SetActive(false);continue;}
            float bounce=Max(0,age);
            float compress=Exp(-16*bounce)*Sin(41*bounce);
            if(!crashed){
                float sway=i*(3.65f*Sin(t*10-.41f*i)+2.82f*tip);
                axis=Quaternion.AngleAxis(roll+sway,Vector3.forward);
                lastParcel[i]=root;
                lastTurn[i]=axis*Quaternion.Euler(0,16*Sin(2.4f*i+.64f)+5*Cos(i+t*6),0);
                root+=axis*Vector3.up*((.401f-.047f*compress)*size);
            }
            var center=lastParcel[i];
            var spin=lastTurn[i];
            if(s<0){
                center+=new Vector3((i%2==0?-1:1)*1.32f*(1-arrival),2.18f*(1-arrival*arrival),
                    -.53f*(1-arrival));
                spin*=Quaternion.Euler(16*(1-arrival),91*(1-arrival),(i%2==0?1:-1)*32*(1-arrival));
            }else{
                float hang=.269f+.047f*i+(i==5?.067f:0);
                float fall=Clamp01(s/hang);
                var landing=rubble[i];
                // Keep the upper parcels in place until the wearer breaks free.
                float slip=StepAt(s,hang,hang+.255f);
                if(!square&&i>=3){
                    landing.x+=(i==4?-.29f:.81f)*slip;
                    landing.y=Lerp(landing.y,i==5?.409f:.022f,slip);
                    landing.z-=.18f*slip;
                }
                float after=Max(0,s-hang);
                var settle=Quaternion.Euler(-2+i*2,17*Sin(3.7f*i)+7,4*Cos(2.14f*i)-4);
                float flung=4*fall*(1-fall);
                center=Vector3.Lerp(center,landing,fall);
                center.y=Lerp(lastParcel[i].y,landing.y,fall*fall)+.09f*flung;
                center.x-=(.18f+.092f*i)*flung;
                center.z-=.15f*flung;
                center.y+=Bounce(after,1.73f+.072f*i,22);
                // The parcels arrive one after another, throwing a puff of
                // powder up from each corner and rocking against the pile.
                if(after>0&&after<.256f){
                    for(int k=0;k<31;k++){
                        var ray=RadFx(2.4f*k);
                        var particle=landing+ray*(.198f+after*(.81f+SeedFx(k+i)*2.41f));
                        particle.y+=after*(2.375f+SeedFx(75+k)-7.3f*after);
                        float life=1-StepAt(after,.06f,.256f);
                        haze.Dot(particle,.22f+.58f*after,Tint(Color.white,.22f*life));
                        sparks.Dot(particle,.053f,Tint(Ice,.88f*life));
                    }
                }
                spin=Quaternion.Slerp(spin,settle,fall)*Quaternion.Euler(-12*flung,58*flung,(27+4*i)*flung-6*Sin(after*38)*Exp(-after*17));
                float slide=0;
                if(square){
                    bool visible=TossParcel(24+i,t,landing.x<-.28f?-1:1,
                        .1f+.61f*Abs(landing.x),landing.y,ref center,ref spin);
                    if(!visible){tr.gameObject.SetActive(false);continue;}
                }else{
                    float strain=Sin(t*20+i)*GateAt(t,1.96f,2.055f,2.31f,2.49f);
                    float push=StepAt(t,2.48f+.05f*SeedFx(i),2.84f);
                    center+=P(.038f*strain,.017f*Abs(strain),-.053f*strain);
                    spin*=Quaternion.Euler(9*strain,0,11*strain);
                    slide=EaseFx(2.55f+.074f*Sin(4*i),3.03f+.2f*SeedFx(i+2),t);
                    center.x+=(landing.x<-.5f?-.12f:.14f)*push;
                    center.x+=slide*(landing.x<-.5f?-1.47f:1.78f);
                    center.y+=Sin(slide*PI)*(.29f+.32f*SeedFx(i+422))-.28f*slide;
                    center.y=Max(.018f,center.y);
                    spin*=Quaternion.Euler(35*slide,109*slide,71*slide);
                    size*=1-StepAt(slide,.67f,1);
                }
                if(center.y<.56f){
                    foot.gameObject.SetActive(true);
                    foot.position=new Vector3(center.x,.014f,center.z);
                    foot.localScale=Vector3.one*(1.2f*(1-center.y/.58f)*size*(1-slide));
                }
                if(after>0&&after<.16f)
                    stars.Dot(center+Vector3.up*.053f,.42f,Tint(Amber,1-after/.16f));
            }
            tr.gameObject.SetActive(true);
            tr.SetPositionAndRotation(center,spin);
            tr.localScale=Vector3.Scale(boxScales[i],new Vector3(1+.042f*compress,1-.107f*compress,1+.042f*compress))*(size/(1-.047f*i));
        }
        crashed=s>=0;
    }
    static readonly Color maple=new Color(1,.49f,.034f);
    void Toffee(float t,Nicholas santa){
        float s=t-1.10f;
        SurfaceSpray(santa.Belt,t-1.528f,.77f);
        if(!prankLanded&&t>1.528f){prankLanded=true;GroundHit(santa.Belt,1);}
        if(s>.424f&&s<.766f){
            float age=s-.424f;
            for(int k=0;k<97;k++){
                float r=SeedFx(716+k);
                var p=new Vector3(-.23f,0,1.44f)+RadFx(k*2.4f)*(.133f+age*(2.4f+2.2f*r));
                p.y=Max(.015f,age*(1.65f+2.3f*r-8.74f*age));
                float mist=1-StepAt(age,.17f,.34f);
                if(k%3==0)haze.Dot(p,.51f+.24f*r,Tint(Color.white,.26f*mist));
                sparks.Dot(p,.028f+.055f*r,Tint(Color.white,.76f*mist));
            }
        }
        float spread=EaseFx(0,.199f,t),fade=EaseFx(2.65f,1.79f,t);
        sticky.SetColor("_Tint",Tint(maple,fade));
        pool.position=new Vector3(0,.001f,-.069f);
        pool.localScale=new Vector3(spread,spread,spread);
        for(int j=0;j<threads.Length;j++){
            int side=j<5?-1:1;
            float a=(j%5)*PI*.4f+.381f,phase=SeedFx(j+32);
            var ankle=side<0?santa.BootL:santa.BootR;
            var basePt=new Vector3(.323f*side+.187f*Cos(a),.022f,.235f*Sin(a)-.024f);
            var sole=ankle+new Vector3(.121f*Cos(a),-.114f,.167f*Sin(a)-.104f);
            // The base remains pinned. After the boots come off, the last
            // threads cling to the heels a little longer, neck down and snap.
            float recoil=EaseFx(.057f+.089f*phase,.174f+.149f*phase,s);
            sole=Vector3.Lerp(sole,basePt,recoil);sole.y=Max(.016f,sole.y);
            float pull=Vector3.Distance(sole,basePt);
            float radius=(.029f+phase*.033f)*spread*(1-recoil)*Sqrt(.17f/(.135f+pull));
            for(int row=0;row<=16;row++){
                float v=row/16f,neck=Sin(PI*v);
                var core=Vector3.Lerp(basePt,sole,v);
                core.y-=Min(.21f*pull,Max(0,sole.y-.032f)*.21f)*neck;
                core.x+=.024f*Sin(j*1.61f+13*t)*neck+.085f*pull*Cos(a)*neck*neck;
                float bead=Exp(-236*Pow(v-Repeat(phase-1.52f*s,1),2));
                float r=radius*(.48f+2.54f*Pow(1-v,5)+1.21f*Pow(v,6)+.67f*bead);
                for(int k=0;k<=10;k++)tendril[row*11+k]=core+RadFx(k*.2f*PI)*r;
            }
            var mesh=threads[j];mesh.vertices=tendril;mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
        for(int j=0;j<syrupBits.Length;j++){
            float q=SeedFx(j+473),a=j*2.4f;
            float u=s-.151f*q;
            float r=(.013f+.027f*SeedFx(j+39))*spread;
            var tr=syrupBits[j];
            var p=new Vector3(.95f*Cos(a),.021f,.55f*Sin(a)-.051f)*(.91f+.27f*q);
            float stretch=.42f;
            if(j%3!=0){
                if(u<0){tr.gameObject.SetActive(false);continue;}
                float travel=Min(u,(3.16f+q*2.89f)/9.24f);
                p=new Vector3((j%2==0?1:-1)*(.316f+travel*(.785f+.8f*Cos(a))),.038f+Max(0,u*(3.16f+q*2.89f-9.24f*u)),
                    (1.68f+.63f*Sin(a))*travel-.126f);
                stretch=p.y>.063f?1.24f+.49f*Sin(j+u*15):.42f;
            }
            tr.gameObject.SetActive(true);
            tr.position=p;
            tr.localScale=new Vector3(1.08f,stretch,1)*r*fade;
        }
    }

    void PullGum(float t,Nicholas santa){
        bool live=t>1.152f&&t<1.922f;
        gumTrails.gameObject.SetActive(live);
        if(!live)return;
        for(int i=0;i<gumStrands.Length;i++){
            int sign=i<3?-1:1,layer=i%3-1;
            var cheek=film.TransformPoint(new Vector3(sign*.119f,layer*.064f,-.035f));
            var hand=(sign<0?santa.Left:santa.Right)+new Vector3(0,.036f*layer,-.035f);
            float snap=1.547f+.133f*SeedFx(411+i);
            float recoil=StepAt(t,snap,snap+.165f);
            float grow=StepAt(t,1.152f,1.223f);
            Vector3 tip=Vector3.Lerp(cheek,hand,grow*(1-recoil));
            var axis=(tip-cheek).normalized;
            var side=Vector3.Cross(axis,Vector3.forward);
            if(side.sqrMagnitude<.001f)side=Vector3.up;
            side.Normalize();
            var front=Vector3.Cross(axis,side);
            float length=Vector3.Distance(tip,cheek);
            float width=(layer==0?.026f:.017f)*grow*(1-recoil)*Sqrt(.136f/(.073f+length));
            for(int j=0;j<=20;j++){
                float u=j/20f,arc=Sin(PI*u);
                var core=Vector3.Lerp(cheek,tip,u);
                core.y+=arc*(.093f*layer-.032f+.047f*Sin(17*t+u*4+i)-.19f*recoil);
                core.z-=arc*(.014f+.084f*recoil);
                float neck=width*(.55f+2.2f*Pow(2*u-1,4)+.06f*Cos(19*u));
                for(int k=0;k<=8;k++){
                    float a=k*PI/4;
                    gumStrip[j*9+k]=core+neck*(side*Cos(a)+front*Sin(a));
                }
            }
            var mesh=gumStrands[i];mesh.vertices=gumStrip;
            mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
    }
    // Use the projected top of the actual bubble at each plaque. Store peak
    // displacement until the film tears so the badges cannot follow it down.
    readonly Vector3[] gumPush=new Vector3[3];
    public Vector3 BubblePush(int k)=>prankTimes[11]<0?Vector3.zero:gumPush[k];
    void PushPlaques(float t){
        var c=cam.WorldToViewportPoint(gumball.position);
        float metric=1920/(2*c.z*Tan(cam.fieldOfView*Deg2Rad*.5f));
        float radius=metric*gumball.localScale.x;
        float vertical=metric*gumball.localScale.y;
        float offset=(c.x-.5f)*1920*cam.aspect;
        for(int k=0;k<3;k++){
            int sign=k==0?0:k==1?-1:1;
            float x=sign*(cam.aspect>1?280:237);
            float dist=Max(0,Abs(offset-x)-88);
            float depth=1920*(1-c.y)-vertical*Sqrt(Max(0,1-dist*dist/(radius*radius)));
            float contact=dist<radius?Clamp01(((sign==0?321:334)-depth)/101):0;
            if(sign!=0)contact*=StepAt(gumPush[0].y,23,78);
            float push=Max(gumPush[k].y,contact*(sign==0?111:90));
            gumPush[k]=new Vector3(sign*.46f*push,push,sign*push*.112f);
        }
    }
    readonly Vector3[] gumReleased=new Vector3[3];
    void Gum(float t,Nicholas santa){
        float s=t-.98f;
        var q=santa.FaceRot;
        var lip=santa.Face+q*new Vector3(0,0,-.049f);
        bool blowing=s<0;
        gumball.gameObject.SetActive(blowing);
        film.gameObject.SetActive(!blowing);
        if(blowing){
            float r=.031f+.168f*EaseFx(.037f,.366f,t)+.483f*EaseFx(.308f,.92f,t);
            float wobble=.036f*Sin(23*t);
            // Keep the lower lip of the bubble attached. As the nameplates
            // reach the top of their travel the gum flattens and bulges sideways.
            var center=lip+q*new Vector3(.033f*Sin(14*t),r*.46f,-r*.82f);
            float halfHeight=r*(1.056f-wobble);
            float distance=cam.WorldToViewportPoint(center).z;
            float ceiling=cam.ViewportToWorldPoint(P(.5f,.88f,distance)).y;
            float squeeze=Clamp(.5f*(center.y+halfHeight-ceiling),0,.49f*halfHeight);
            float width=r*(1+wobble)+.42f*squeeze;
            gumball.SetPositionAndRotation(center-Vector3.up*squeeze,cam.transform.rotation);
            gumball.localScale=new Vector3(width,halfHeight-squeeze,r);
            PushPlaques(t);
        }else{
            if(!gumBurst)gumPush.CopyTo(gumReleased,0);
            for(int k=0;k<3;k++){
                float u=Max(0,s-.024f*k);
                gumPush[k]=gumReleased[k]*(Cos(u*15)*Exp(-5.3f*u)*(1-StepAt(u,.62f,.88f)));
            }
            if(!gumBurst){
                burstOrigin=lip+q*new Vector3(0,.197f,-.36f);gumBurst=true;
                if(Theme=="plaza")Burst(burstOrigin,new Color(1,.32f,.7f),31,1.91f);
            }
            float open=EaseFx(1.194f,1.401f,t),peelOff=EaseFx(1.664f,1.984f,t);
            float squash=1+1.57f*Exp(-28*s);
            glazeFilm.SetFloat("_Open",open);
            glazeFilm.SetColor("_Tint",new Color(1,.21f,.51f,1-peelOff));
            film.SetPositionAndRotation(santa.Face+q*new Vector3(0,-.423f*peelOff,-.29f*Exp(-32*s)-.136f*peelOff),q);
            film.localScale=new Vector3(squash*(1+.163f*GateAt(t,1.21f,1.49f,1.68f,1.81f)+.24f*peelOff),squash*(1+.59f*peelOff),1);
        }
        PullGum(t,santa);
        for(int i=0;i<gumBits.Length;i++){
            var tr=gumBits[i];float age=s-.064f*SeedFx(14+i);
            bool live=age>=0&&age<.548f;tr.gameObject.SetActive(live);
            if(!live)continue;
            float a=i*2.4f,r=SeedFx(i);
            var p=burstOrigin+CircleXY(a)*(.234f+age*(1.19f+2.6f*r))+new Vector3(0,age*(.69f-6.2f*age),-.88f*age);
            tr.SetPositionAndRotation(p,Quaternion.Euler(0,0,a*Rad2Deg-290*age));
            tr.localScale=new Vector3(1+2.73f*Exp(-8*age),1,1)*((.017f+.037f*r)*EaseFx(.548f,.119f,age));
        }
    }

    void Pane(float t,Nicholas santa){
        float s=t-1.5f;
        pane.gameObject.SetActive(s>=0);
        if(s<0){
            // Store a small history in world space. At each reversal the
            // trailing streaks continue travelling along the old tangent.
            for(int k=Min(swiftPath.Length-1,swiftCount);k>0;k--){
                swiftPath[k]=swiftPath[k-1];swiftTime[k]=swiftTime[k-1];
            }
            swiftPath[0]=Vector3.Lerp(santa.center,santa.Face,.18f);
            swiftTime[0]=t;swiftCount=Min(swiftPath.Length,swiftCount+1);
            // Keep the central sightline clear as the dive accelerates.
            float dive=EaseFx(.92f,1.49f,t);
            for(int i=0;i<29;i++){
                float r=SeedFx(i),length=.071f+.174f*r;
                Vector3 offset=CircleXY(2.4f*i)*(.247f+.28f*dive+.53f*SeedFx(i+9))+Vector3.forward*.29f;
                for(int k=1;k<swiftCount;k++){
                    float tail=(t-swiftTime[k])/length;if(tail>=1)break;
                    var a=swiftPath[k-1]+offset;
                    var b=swiftPath[k]+offset;
                    float strength=(1-tail)*EaseFx(.008f,.071f,Vector3.Distance(a,b));
                    lines.Line(a,b,.063f,Tint(i%4==0?Amber:Ice,.6f*strength));
                    lines.Line(a,b,.018f,Tint(Color.white,.83f*strength));
                }
            }
        }
        if(s<0)return;
        FitGlass(pane);
        if(!prints){
            hitPrint=cam.WorldToViewportPoint(santa.Face);
            float headWidth=.354f/NoelHeight(Max(.31f,hitPrint.z));
            var l=cam.WorldToViewportPoint(santa.Left+Vector3.up*.114f);
            var r=cam.WorldToViewportPoint(santa.Right+Vector3.up*.114f);
            glassFog.SetVector("_FacePrint",new Vector4(hitPrint.x,hitPrint.y,headWidth,0));
            glassFog.SetVector("_LeftPrint",l);glassFog.SetVector("_RightPrint",r);
            prints=true;
        }
        float slide=Nicholas.Slide(t);
        var eyeField=cam.WorldToViewportPoint(santa.Face+santa.FaceRot*new Vector3(0,.086f,-.018f));
        glassFog.SetVector("_EyeField",eyeField);
        glassFog.SetFloat("_SlideDistance",1.38f*slide/NoelHeight(Max(.31f,hitPrint.z)));
        glassFog.SetFloat("_FogAge",s);
        glassFog.SetFloat("_SheetAspect",cam.aspect);
        glassFog.SetColor("_Tint",Tint(Color.white,EaseFx(2.545f,2.245f,t)*(.78f+.22f*EaseFx(0,.28f,s))));
    }
}
}
