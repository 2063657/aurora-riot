using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // Each chat prop owns its own clock. A second message can arrive during
    // the first one's follow-through without moving its point of contact.
    readonly float[] prankTimes=new float[13];
    Transform socket,plate,snowShot,window,pie,crust,cream,plunger,bell,arcFlash;
    readonly Transform[] tumblers=new Transform[8],grit=new Transform[21];
    Vector3 launchPoint;
    bool stoneSet;
    Material flashMat;
    readonly Transform[] drops=new Transform[84];
    Material glass;
    Vector3 whipPoint,ringPoint;
    bool splatted,rang;
    static readonly Color custard=new Color(1,.967f,.852f,0);
    static Vector3 CircleXY(float a)=>new Vector3(Cos(a),Sin(a),0);
    static void Scoop(NoelCraft craft,Color paint,Vector3 center,float x,float y,float z){
        craft.Patch(16,10,paint,(u,v)=>center+new Vector3(x*Sin(PI*v)*Cos(u*2*PI),-y*Cos(v*PI),z*Sin(v*PI)*Sin(u*2*PI)));
    }
    static void Lathe(NoelCraft craft,Color paint,params Vector2[] rings){
        craft.Patch(48,rings.Length-1,paint,(u,v)=>{
            var r=rings[RoundToInt(v*(rings.Length-1))];
            return RadFx(2*PI*u)*r.x+Vector3.up*r.y;
        });
    }
    static void Bead(NoelCraft craft,float r,float y,float size,Color paint){
        craft.Patch(48,8,paint,(u,v)=>RadFx(u*PI*2)*(r+size*Cos(v*2*PI))+Vector3.up*(y+size*Sin(v*2*PI)));
    }
    void SetupPranks(){
        Material enamel=SurfacePaint(Color.white,4);
        Transform Prop(string name,NoelCraft shape)=>Show(name,shape.Finish(name),enamel);
        var ruby=NoelCraft.ruby;
        var m=new NoelCraft();
        Color edge=new Color(.58f,.64f,.71f),ivory=Color.white;
        m.Rim(edge,new Vector3(.001f,-.141f,.001f),new Vector3(.581f,-.141f,.36f),
            new Vector3(.615f,-.117f,.392f),new Vector3(.628f,-.034f,.397f));
        m.Rim(ivory,new Vector3(.628f,-.034f,.397f),new Vector3(.62f,-.014f,.388f),
            new Vector3(.59f,0,.365f),new Vector3(.001f,0,.001f));
        var slabMat=SurfacePaint(Color.white,3);
        plate=Show("Springboard",m.Finish("Bevelled slate"),slabMat);
        m=new NoelCraft();
        m.Pipe(144,.041f,ivory,u=>RadFx(u*PI*12)*.282f+Vector3.up*u);
        Bead(m,.314f,.01f,.038f,ivory);Bead(m,.314f,.989f,.043f,ivory);
        plunger=Show("Catapult compression spring",m.Finish("Tempered steel"),Metal(new Color(.144f,.214f,.32f),.64f));
        landingStone=Mat("ImpactSlab",Color.white);
        landingStone.mainTexture=storm.mainTexture;
        landingStone.SetFloat("_Heavy",.46f);
        landingSeams=Show("Star fracture on slate",SmashedSlate(),landingStone);
        var cavity=Mat("Shade",new Color(.011f,.024f,.063f,.96f));
        cavity.mainTexture=Tex(96,64,(u,v)=>Tint(Color.white,Clamp01(22*Min(Min(u,1-u),Min(v,1-v)))));
        socket=Quad("Stone recess",cavity);socket.rotation=Quaternion.Euler(90,0,0);
        socket.localScale=new Vector3(1.33f,.87f,1);
        m=new NoelCraft();
        m.Rim(ivory,new Vector3(0,0,0),new Vector3(.061f,.032f,.043f),new Vector3(.03f,.073f,.047f),new Vector3(0,.076f,0));
        var chip=m.Finish("Loose slate");
        for(int j=0;j<grit.Length;j++)grit[j]=Show("Slate fragment",chip,slabMat);
        flashMat=Mat("Shade",new Color(.56f,.77f,1,0));
        arcFlash=Quad("Sheet lightning",flashMat);arcFlash.SetParent(cam.transform,false);
        arcFlash.localPosition=Vector3.forward*.175f;

        m=new NoelCraft();
        // One continuous, compacted surface with broad palm dents and crumbly
        // edges. Sample the unit sphere so the seam and both poles coincide.
        m.Patch(164,94,Color.white,(u,v)=>{
            var n=RadFx(2*PI*u)*Sin(v*PI)-Vector3.up*Cos(v*PI);
            float Noise(float f)=>PerlinNoise((n.x+.53f*n.y)*f+52,(n.z-.72f*n.y)*f+38)-.5f;
            float dens=.351f+.067f*Noise(2.34f)+.033f*Noise(6.21f)+.018f*Noise(14)+.012f*Noise(33);
            dens-=.012f*Max(0,Sin(14*n.z+2*n.x))*Max(0,n.y);
            return Vector3.Scale(n,P(1,.956f,1.03f))*dens;
        });
        var powderSnow=Matter(0);
        powderSnow.SetFloat("_Packed",1);
        snowShot=Show("Hand-packed snow",m.Finish("Snow crust"),powderSnow);
        BuildMagnet();glass=Mat("Breakaway",Color.white);
        window=Show("Shattered lens",LensPanes(),glass,cam.transform);
        window.localPosition=Vector3.forward*.31f;
        for(int i=0;i<cracks.Length;i++){
            panes[i]=new Material(glass);
            cracks[i]=Show("Impact "+i,LensPanes(13283+i*713),panes[i],cam.transform);
            cracks[i].gameObject.layer=8;
            cracks[i].gameObject.SetActive(false);
        }
        snowShot.gameObject.layer=8;
        m=new NoelCraft();
        var pastry=new Color(.776f,.351f,.096f,0);
        var baked=new Color(.968f,.572f,.201f,0);
        Lathe(m,pastry,new Vector2(0,-.119f),new Vector2(.292f,-.119f),new Vector2(.323f,-.102f),
            new Vector2(.385f,.031f),new Vector2(.352f,.048f),new Vector2(.309f,-.061f),new Vector2(0,-.061f));
        m.Patch(168,9,baked,(u,v)=>{
            float rake=Cos(2*PI*(24*u-.28f*v));
            return RadFx(u*PI*2)*(.321f+.068f*v+.009f*rake)+Vector3.up*(-.103f+.128f*v);
        });
        m.Patch(192,16,baked,(u,v)=>{
            float a=2*PI*u,w=2*PI*v,r=.042f+.011f*Cos(24*a+w);
            return RadFx(a)*(.367f+r*Cos(w))+Vector3.up*(.023f+r*Sin(w)+.009f*Sin(a*24));
        });
        Bead(m,.272f,-.117f,.009f,baked);
        for(int i=0;i<82;i++){
            float a=i*2.4f,r=.317f+.064f*SeedFx(i);
            var p=RadFx(a)*r+Vector3.up*((r-.317f)*1.89f-.096f);
            Scoop(m,pastry,p,.008f,.006f,.008f);
        }
        crust=Prop("Fluted shortcrust",m);
        m=new NoelCraft();
        Scoop(m,custard,Vector3.up*.051f,.347f,.102f,.347f);
        void Rosette(Vector3 c,float size){
            m.Patch(32,18,custard,(u,v)=>{
                float a=2*PI*u+2.36f*v;
                float r=size*Pow(1-v,.53f)*(1+.103f*Cos(7*PI*2*u))*(.91f+.19f*Sin(5.4f*v));
                return c+RadFx(a)*r+size*new Vector3(.364f*v*v,1.62f*v,.031f*Sin(a*7));
            });
        }
        for(int j=0;j<14;j++){
            float a=j*PI/7;
            Rosette(RadFx(a)*.268f+Vector3.up*.104f,.067f);
            if(j%2==0)Scoop(m,ruby,RadFx(a+.214f)*.197f+Vector3.up*.139f,.031f,.028f,.031f);
        }
        Rosette(Vector3.up*.121f,.135f);
        Scoop(m,ruby,Vector3.up*.281f,.073f,.074f,.073f);
        m.Pipe(12,.007f,new Color(.127f,.31f,.08f,0),v=>new Vector3(.067f*v*v,.316f+.128f*v,0));
        pie=Prop("Piped chantilly with cherries",m);
        m=new NoelCraft();
        Scoop(m,custard,Vector3.zero,.178f,.109f,.068f);
        for(int i=0;i<15;i++){
            var p=CircleXY(i*PI*2/15)*(.136f+.058f*SeedFx(i+2));
            p.y*=.74f;p.z=.024f;
            Scoop(m,custard,p,.036f+.039f*SeedFx(i+26),.047f+.043f*SeedFx(i+48),.045f);
            if(i%2==0)Rosette(p+Vector3.back*.021f,.056f);
            if(i>=8&&i%2==0)Scoop(m,custard,p-Vector3.up*.063f,.034f,.122f*SeedFx(i)+.048f,.031f);
        }
        Scoop(m,ruby,new Vector3(.121f,.117f,-.052f),.045f,.044f,.045f);
        m.Pipe(9,.005f,new Color(.134f,.326f,.06f,0),v=>new Vector3(.121f+.034f*v*v,.153f+.074f*v,-.051f));
        for(int j=0;j<5;j++){
            float x=.081f*(j-2),length=.129f*(.52f+SeedFx(j));
            m.Patch(12,12,custard,(u,v)=>new Vector3(x,-.037f-length*v,-.04f)+
                RadFx(PI*2*u)*(.032f-.019f*Sin(v*PI)));
            Scoop(m,custard,new Vector3(x,-.037f-length,-.04f),.032f,.033f,.032f);
        }
        cream=Prop("Whipped cream",m);
        m=new NoelCraft();
        Scoop(m,custard,Vector3.zero,.88f,.77f,.63f);
        Scoop(m,custard,new Vector3(-.53f,.15f,.11f),.68f,.37f,.42f);
        var pearl=m.Finish("Custard globules");
        for(int i=0;i<drops.Length;i++)drops[i]=Show("Pie splatter",pearl,enamel);

        var candy=Metal(Color.white,.08f);candy.mainTexture=Peppermint();
        var candyCane=Cane();
        m=new NoelCraft();
        m.Pipe(12,.013f,NoelCraft.dark,u=>new Vector3(0,.41f*u,0));
        for(int i=0;i<84;i++){
            float a=i*2.4f;
            var p=Vector3.up*(i*.0048f);
            m.Patch(2,5,i%3==0?new Color(.126f,.474f,.247f,0):new Color(.018f,.31f,.198f,0),(u,v)=>
                p+RadFx(a)*(.136f*v)+RadFx(a+PI*.5f)*((u-.5f)*.042f*(1-v))+
                Vector3.up*(v*.11f+.022f*v*v+.012f*Sin(u*PI)));
        }
        for(int j=0;j<5;j++)Scoop(m,ruby,RadFx(2.4f*j)*.081f+Vector3.up*(.13f+.05f*j),.038f,.036f,.039f);
        var holly=m.Finish("Windblown fir");
        for(int j=0;j<tumblers.Length;j++)tumblers[j]=Show("Windblown decorations",j%2==0?candyCane:holly,j%2==0?candy:enamel);

        bell=CastBell();
        SetupAntics();
        foreach(var tr in new[]{village,window,pane,powder})tr.gameObject.layer=8;
        ClearPranks();
    }
    Transform CastBell(){
        var m=new NoelCraft();
        var bronze=new Color(.756f,.37f,.114f,.11f);
        var inner=new Color(.253f,.093f,.026f,.06f);
        var lip=new Color(.994f,.677f,.278f,1);
        var patina=new Color(.417f,.193f,.068f,.04f);
        // A hollow, flared skirt with a thick rolled lip, turned moulding,
        // recessed waist, relief medallions and a double strap crown.
        Lathe(m,inner,new Vector2(.634f,0),new Vector2(.576f,-.019f),new Vector2(.538f,.003f),
            new Vector2(.432f,.117f),new Vector2(.354f,.35f),new Vector2(.31f,.673f),new Vector2(.25f,.793f),new Vector2(0,.881f));
        Lathe(m,bronze,new Vector2(.631f,-.003f),new Vector2(.647f,.019f),new Vector2(.644f,.043f),
            new Vector2(.619f,.072f),new Vector2(.549f,.127f),new Vector2(.498f,.184f),
            new Vector2(.471f,.241f),new Vector2(.451f,.296f),new Vector2(.429f,.404f),
            new Vector2(.409f,.551f),new Vector2(.401f,.689f),new Vector2(.39f,.762f),
            new Vector2(.375f,.805f),new Vector2(.345f,.84f),new Vector2(.275f,.877f),
            new Vector2(.224f,.889f),new Vector2(.152f,.901f),new Vector2(.133f,.926f),new Vector2(0,.929f));
        Bead(m,.617f,.009f,.029f,lip);Bead(m,.611f,.076f,.011f,patina);
        Bead(m,.491f,.19f,.019f,lip);Bead(m,.462f,.266f,.012f,patina);
        Bead(m,.449f,.303f,.009f,lip);Bead(m,.405f,.607f,.012f,lip);
        Bead(m,.402f,.64f,.009f,patina);Bead(m,.389f,.756f,.019f,lip);
        Bead(m,.377f,.804f,.009f,patina);Bead(m,.15f,.904f,.013f,lip);
        for(int side=-1;side<=1;side+=2){
            m.Pipe(64,.029f,bronze,u=>new Vector3(.055f*side+.128f*Cos(u*2*PI),
                .991f+.113f*Sin(u*2*PI),side*.031f));
        }
        m.Pipe(14,.021f,patina,u=>Vector3.up*(.001f+.88f*u));
        Scoop(m,patina,new Vector3(0,.031f,0),.104f,.128f,.104f);
        for(int j=0;j<10;j++){
            float theta=-PI*.5f+j*PI*.2f;
            Vector3 Emboss(float x,float y){
                float radius=.438f-.157f*y+.031f*Cos((y+.126f)*17)*Max(0,-y);
                return RadFx(theta+2.31f*x)*radius+Vector3.up*(y+.44f);
            }
            m.Pipe(30,.011f,lip,v=>Emboss(.109f*Sin(PI*2*v),.132f*Cos(PI*2*v)));
            m.Pipe(30,.005f,patina,v=>Emboss(.091f*Sin(PI*2*v),.113f*Cos(PI*2*v)));
            for(int n=0;n<6;n++){
                float a=PI/3*n;
                m.Pipe(4,.0087f,lip,v=>Emboss(.078f*Sin(a)*v,.093f*Cos(a)*v));
                for(int k=-1;k<=1;k+=2){
                    float b=a+.927f*k;
                    m.Pipe(3,.0049f,lip,v=>Emboss(.043f*Sin(a)+.029f*Sin(b)*v,.051f*Cos(a)+.031f*Cos(b)*v));
                }
            }
            Scoop(m,bronze,Emboss(0,0),.023f,.023f,.023f);
            for(int k=-1;k<=1;k+=2){
                m.Pipe(22,.0078f,lip,v=>RadFx(theta+PI*.2f*v)*(.403f+.002f*Sin(v*PI*4))+
                    Vector3.up*(.694f+k*.027f*Sin(v*PI*3)));
            }
            for(int k=0;k<5;k++){
                var center=RadFx(theta+k*PI*.04f)*.481f+Vector3.up*.227f;
                Scoop(m,lip,center,.014f,.014f,.014f);
            }
        }
        return Show("Cast bronze bell",m.Finish("Snowdrop foundry"),SurfacePaint(Color.white,1));
    }
    Transform curtain;
    Material veil;
    // Animated opaque core covers the cut, soft fringe leaves the skyline visible.
    void DriftAcross(float age,bool snow){
        float u=snow?InverseLerp(1.39f,1.883f,age):InverseLerp(1.278f,1.944f,age);
        if(u<=0||u>=1)return;
        FitGlass(curtain);curtain.gameObject.SetActive(true);
        veil.SetFloat("_Phase",u);veil.SetFloat("_Snow",snow?1:0);
    }
    void ResetLens(){
        curtain.gameObject.SetActive(false);
        foreach(var tr in cracks)tr.gameObject.SetActive(false);
        cam.cullingMask=~0;backdrop.SetFloat("_GlassOnly",0);
        Shader.SetGlobalVector("_BellPlane",Vector4.zero);Shader.SetGlobalFloat("_CreamAge",0);Shader.SetGlobalFloat("_DeepPit",0);
    }
    void ClearPranks(){
        ResetLens();
        magnetAt=-100;horseshoe.gameObject.SetActive(false);
        if(prankTimes[8]>=0){deer.gameObject.SetActive(true);deerContact.gameObject.SetActive(true);}
        for(int i=0;i<prankTimes.Length;i++)prankTimes[i]=-100;
        foreach(var tr in new[]{socket,plate,snowShot,window,pie,crust,cream,plunger,bell,arcFlash,powder})tr.gameObject.SetActive(false);
        foreach(var tr in antics)tr.gameObject.SetActive(false);
        landingSeams.gameObject.SetActive(false);
        foreach(var tr in grit)tr.gameObject.SetActive(false);
        foreach(var tr in tumblers)tr.gameObject.SetActive(false);
        foreach(var tr in drops)tr.gameObject.SetActive(false);
    }
    // Give props and Santa the upper strip only while their arc crosses it.
    public float PodiumLift(float now){
        float amount=0;
        // Use the motion clock so the board returns as soon as the overhead
        // prop clears. Lightning now conducts through the metal frames.
        float Cue(int id,float start,float from,float inAt,float outAt,float until){
            if(start<0)return 0;
            return GateAt(WinterAct.Get(id).Local(now-start),from,inAt,outAt,until);
        }
        // Only a full-frame cut or a solid prop crossing the badges clears the board.
        amount=Max(amount,Cue(13,prankTimes[6],0,.104f,1.59f,1.79f));
        return Max(amount,Cue(42,prankTimes[12],0,.21f,2.62f,2.79f));
    }
    public int PaneActor{
        get{
            if(prankTimes[12]>=0&&WinterAct.Get(42).Local(time-prankTimes[12])>=1.5f)return 42;
            if(prankTimes[1]>=0&&time-prankTimes[1]>=WinterAct.SnowHit(0))return 8;
            return -1;
        }
    }
    public bool TurningToSnowballs=>prankTimes[1]>=0;
    public void Prank(float t,int kind){
        if(kind>=37&&kind<=42){prankTimes[kind-30]=t;ResetAntic(kind);return;}
        if(kind<7||kind>13)return;
        if(kind==7)stoneSet=false;
        prankTimes[kind-7]=t;
        if(kind==10)splatted=false;
        if(kind==13)rang=false;
    }
    void PrankFrame(float t,Nicholas santa){ResetLens();
        float shatter=t-startFx[1]-1.37f;
        if(shatter>0&&shatter<3.91f)for(int i=0;i<IceHits;i++){
            float a=shatter-IceContact(i);
            Fracture(i,contactUV[i],a,i==1?1.16f:.91f,EaseFx(3.91f,3.08f,shatter),
                .07f+.21f*StepAt(a,0,.13f)+.16f*StepAt(shatter,IceContact(1),IceContact(1)+.19f));
            if(a<0||a>.51f)continue;
            var uv=contactUV[i];
            for(int j=0;j<40;j++){
                var dir=CircleXY(j*2.4f);
                var off=dir*(.005f+a*(.13f+.57f*SeedFx(i*47+j)))-Vector3.up*a*a*.88f;
                var p=cam.ViewportToWorldPoint(P(uv.x+off.x/cam.aspect,uv.y+off.y,.54f));
                sparks.Dot(p,.009f+.012f*SeedFx(j),Tint(Color.white,1-a/.51f));
            }
        }
        for(int i=0;i<prankTimes.Length;i++){
            float age=t-prankTimes[i];
            if(age<0||prankTimes[i]<0)continue;
            var clock=WinterAct.Get(i<7?i+7:i+30);
            float elapsed=age;
            age=clock.Local(elapsed);
            switch(i){
                case 0:Catapult(age,santa);break;
                case 1:if(Theme!="moon")SnowLens(age);break;
                case 12:AnticFrame(i,age,santa);LensImpact(elapsed-clock.At(1.5f),clock.At(2.62f)-clock.At(1.5f));break;
                case 2:break; // SLIP is handled by the ice and reindeer scene.
                case 3:Custard(age,santa);break;
                case 4:Voltage(age,santa);break;
                case 5:Blizzard(age,santa);break;
                case 6:Clang(age,santa);break;
                default:AnticFrame(i,age,santa);break;
            }
            if(elapsed>=clock.length){if(i==3)foreach(var drip in drops)drip.gameObject.SetActive(false);prankTimes[i]=-100;if(i==1||i==12)window.gameObject.SetActive(false);}
        }
    }
    Transform landingSeams;
    Material landingStone;

    // One fixed impact network on the square. Discontinuous cross fractures
    // share exact vertices with the main tears, progressively wider at the seat.
    static Mesh SmashedSlate(){
        var v=new System.Collections.Generic.List<Vector3>();
        var ink=new System.Collections.Generic.List<Color>();
        var triangles=new System.Collections.Generic.List<int>();
        Color blue=new Color(.25f,.384f,.56f),black=new Color(.012f,.017f,.036f);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color colour){
            int k=v.Count;
            v.Add(a);v.Add(b);v.Add(c);
            for(int j=0;j<3;j++){triangles.Add(k+j);ink.Add(colour);}
        }
        void Rip(Vector3 a,Vector3 b,float halfWidth){
            var side=Vector3.Cross((b-a).normalized,Vector3.up)*halfWidth;
            var u=a-side;var w=b-side*.79f;
            Tri(u,a+side,w,black);Tri(a+side,w,b+side*.79f,black);
            // Uneven facets catch a narrow strip of the blue sky.
            float sky=.49f+.46f*SeedFx(v.Count);
            Tri(u,w,u-side*(.19f+sky*.84f),Color.Lerp(blue,Color.white,sky));
            Tri(w,w-side*.37f,u-side*.42f,blue);
            Tri(a+side,b+side*.79f,b+side*1.18f,blue);
        }
        const int n=19;
        var rays=new Vector3[n,9];
        for(int i=0;i<n;i++){
            float angle=(i+.35f*Signed(613+i))*PI*2/n;
            float reach=i%3==1?.94f:1.48f+.55f*SeedFx(721+i);
            for(int j=1;j<9;j++){
                int k=i*42+j;
                float bend=angle+.11f*Signed(k+992);
                float distance=(j+.26f*Signed(k+82))*reach/8;
                rays[i,j]=RadFx(bend)*distance;
            }
        }
        for(int i=0;i<n;i++){
            int next=(i+1)%n;
            Tri(Vector3.zero,rays[i,1],rays[next,1],Color.Lerp(black,blue,.7f*SeedFx(453+i)));
            for(int j=1;j<9;j++){
                int k=i*42+j;
                Vector3 a=rays[i,j-1],b=rays[i,j];
                float width=(.049f-.0049f*j)*(.68f+.52f*SeedFx(k+11));
                Rip(a,b,width);
                if(j<4 && SeedFx(k+243)>.14f || j==5 && i%4==0)
                    Rip(b,rays[next,j],width*.54f);
                if(j==4||j==6){
                    float dir=Atan2(b.z,b.x)+(j==4?1:-1)*(.31f+.55f*SeedFx(k+574));
                    var split=b+RadFx(dir)*.128f;
                    Rip(b,split,width*.66f);
                    Rip(split,split+RadFx(dir-.28f)*(.14f+.24f*SeedFx(k+782)),width*.34f);
                }
            }
        }
        var mesh=new Mesh{name="Spalled slate and split cobbles"};
        mesh.SetVertices(v);mesh.SetColors(ink);mesh.SetTriangles(triangles,0);
        return mesh;
    }
    // A low powder front runs off the actual contact point. The denser
    // fragments leave the plume, follow short arcs, then hit the paving.
    void SurfaceSpray(Vector3 origin,float age,float strength){
        if(Theme!="plaza"||age<0||age>.56f)return;
        origin.y=.036f;
        for(int j=0;j<62;j++){
            float t=age-.033f*SeedFx(242+j);
            if(t<0)continue;
            float speed=strength*(.49f+SeedFx(195+j));
            var centre=origin+RadFx(2.39996f*j)*(.09f+speed*(1-Exp(-5.3f*t)));
            var tint=Tint(new Color(.86f,.91f,1),Clamp01((.56f-age)*2.8f));
            if(j%3==0)haze.Dot(centre+Vector3.up*t*.42f,.34f+.38f*t+.13f*speed,Tint(tint,.23f*tint.a));
            centre.y+=t*(1.25f+2.1f*speed-9.65f*t);
            if(centre.y>0)sparks.Dot(centre,.045f*strength,tint);
        }
    }
    void Catapult(float t,Nicholas santa){
        float s=t-.16f;
        if(!stoneSet){
            launchPoint=(santa.BootL+santa.BootR)*.5f;launchPoint.y=.012f;
            launchPoint.z-=.109f;stoneSet=s>=-.04f;
        }
        bool on=t<.774f;
        plate.gameObject.SetActive(on);socket.gameObject.SetActive(on);
        float raise=EaseFx(.156f,.281f,t)*EaseFx(.76f,.51f,t);
        float bounce=1+.28f*Sin(32*(t-.217f))*Exp(-5*Max(0,t-.28f));
        float length=raise*bounce*.98f;
        plate.SetPositionAndRotation(launchPoint+Vector3.up*(length+.142f*raise),Quaternion.Euler(0,0,8*raise*Sin(24*t)));
        plunger.gameObject.SetActive(on&&raise>.005f);
        plunger.position=launchPoint;
        plunger.localScale=new Vector3(1,Max(.01f,length),1);
        socket.position=launchPoint+Vector3.down*.009f;
        // Match the hip contact in Nicholas' catapult pose. The launch pad
        // is already retracted and the stone stays cracked until he gets up.
        var landing=new Vector3(-.47f,.007f,-.074f);
        float impact=t-.83f;
        SurfaceSpray(landing,impact,1.19f);
        bool broken=impact>=0&&t<1.49f;
        if(broken&&!landingSeams.gameObject.activeSelf)GroundHit(landing,.92f);
        landingSeams.gameObject.SetActive(broken);
        if(broken){
            landingSeams.position=landing;
            landingSeams.localScale=Vector3.one*(.17f+.83f*StepAt(impact,0,.089f));
            landingStone.SetFloat("_Elapsed",impact*2.5f);
            landingStone.SetColor("_Tint",Tint(Color.white,1-StepAt(t,1.25f,1.49f)));
        }
        for(int j=0;j<grit.Length;j++){
            var tr=grit[j];
            float u=(broken?impact:s)-.026f*SeedFx(j),r=SeedFx(153+j);
            bool airborne=u>0&&u<(broken?.444f:.595f)&&t<1.49f;
            tr.gameObject.SetActive(airborne);
            if(!airborne)continue;
            var p=broken?landing+RadFx(2.4f*j)*(.34f+u*(1.65f+1.1f*r)):
                launchPoint+RadFx(2.4f*j)*(.49f+.62f*u)+Vector3.left*(.51f*u);
            p.y+=Max(0,u*(2.03f+2.61f*r-(broken?12.6f:7.64f)*u));
            tr.SetPositionAndRotation(p,Quaternion.Euler(310*u+71*j,591*u+43*j,97*j-391*u));
            tr.localScale=Vector3.one*((.48f+.65f*r)*(broken?EaseFx(.44f,.248f,u):EaseFx(.59f,.46f,u)));
            haze.Dot(p,.413f,Tint(Color.white,.147f*EaseFx(.42f,.001f,u)));
        }
        for(int wave=0;wave<2;wave++){
            float u=t-(wave==0?.16f:.83f);if(u<0||u>.57f)continue;
            var origin=wave==0?launchPoint:landing;
            for(int j=0;j<123;j++){
                float a=j*2.4f,q=SeedFx(j),speed=1.43f+2.31f*q;
                var b=origin+RadFx(a)*(.32f+u*speed);
                b.y+=Max(0,u*((1.47f+3.34f*SeedFx(j+9))*(wave==0?1:.69f)-8.3f*u));
                float fade=EaseFx(.57f,.061f,u);
                if(wave==0)sparks.Dot(b,.031f+.07f*q,Tint(Color.white,fade));
                if(j%5==0)haze.Dot(b,.59f,Tint(wave==0?Ice:new Color(.66f,.74f,.86f),.125f*fade));
            }
        }
    }
    void SnowLens(float t){
        // Same isolated glass stage as the close-up, for the entire volley.
        GlassStage();
        snowShot.gameObject.SetActive(false);powder.gameObject.SetActive(false);
        float fade=EaseFx(4.2f,3.81f,t);
        for(int i=0;i<5;i++){
            var uv=contactUV[i];
            float s=t-WinterAct.SnowHit(i);
            if(s<-.486f)continue;
            if(s<0){
                float u=1+s/.486f,side=i%2==0?1:-1;
                // The volley crosses the body plane about .23s before the pane.
                // Throw from alternating shoulders. #3 skips once under both boots.
                float h=i==0?1.81f:i==1?.99f:i==2?1.21f:i==3?1.89f:2.28f;
                float lane=i==2?.82f:i==4?1.11f:1.58f;
                Vector3 src=P(side*lane,h,5.46f);
                Vector3 dst=cam.ViewportToWorldPoint(P(uv.x,uv.y,.94f));
                var p=Vector3.Lerp(src,dst,u)+P(-side*.121f,.79f,0)*(u*(1-u));
                if(i==2){
                    float v=u<.517f?u/.517f:(u-.517f)/.483f;
                    p.y=(u<.517f?Lerp(h,.338f,v):Lerp(.338f,dst.y,v))+.29f*v*(1-v);
                }
                snowShot.gameObject.SetActive(true);
                snowShot.SetPositionAndRotation(p,Quaternion.Euler(341*u+i*37,-214*u,57*i));
                snowShot.localScale=Vector3.one*(.90f+.032f*i);
                for(int j=0;j<65;j++){
                    float q=Repeat(SeedFx(j)+t*3,1);
                    var at=p+CircleXY(j*2.4f)*(.298f+q*.16f)+P(.27f*side,.17f,1.96f)*q;
                    sparks.Dot(at,.069f,Tint(Color.white,.86f*(1-q)));
                }
                continue;
            }
            float extent=(i==4?.29f:.115f)*StepAt(s,0,.094f);
            for(int k=i+1;k<5;k++)extent+=.069f*StepAt(t,WinterAct.SnowHit(k),WinterAct.SnowHit(k)+.126f);
            Fracture(i,uv,s,i==4?1.23f:.83f+.059f*i,fade*(i==4?1:.82f),extent);
            if(s>.45f)continue;
            powder.gameObject.SetActive(true);FitGlass(powder);
            snowDust.SetVector("_FacePrint",new Vector4(uv.x,uv.y,0,0));
            snowDust.SetFloat("_SheetAspect",cam.aspect);
            snowDust.SetFloat("_FogAge",s);
            snowDust.SetColor("_Tint",Tint(Color.white,.79f*EaseFx(.45f,.042f,s)));
            for(int j=0;j<95;j++){
                var offset=CircleXY(2.4f*j)*(.012f+s*(.13f+.61f*SeedFx(j)))-Vector3.up*s*s*.92f;
                var point=cam.ViewportToWorldPoint(P(uv.x+offset.x/cam.aspect,uv.y+offset.y,.48f));
                snowLace.Dot(point,.011f+.018f*SeedFx(j+55),Tint(Color.white,1-s/.45f),j+s*6);
            }
        }
    }
    void Custard(float t,Nicholas santa){
        float s=t-.30f;
        Shader.SetGlobalFloat("_CreamAge",Max(0,s));
        var face=santa.Face+santa.FaceRot*new Vector3(0,.004f,-.072f);
        pie.gameObject.SetActive(s<0);crust.gameObject.SetActive(s<.302f);
        cream.gameObject.SetActive(s>=0&&s<.91f);
        if(s<0){
            float u=t/.3f;
            pie.localScale=Vector3.one*(1.43f-.24f*u);
            pie.position=Vector3.Lerp(new Vector3(-1.24f,1.21f,-1.93f),face-Vector3.forward*.159f,u)+Vector3.up*(.358f*Sin(PI*u));
            pie.rotation=Quaternion.Euler(-67+152*Pow(u,3),19*Sin(PI*u),-31+29*u);
            crust.SetPositionAndRotation(pie.position,pie.rotation);
            crust.localScale=pie.localScale;
        }else{
            if(!splatted){whipPoint=face;splatted=true;}
            if(Theme=="plaza"&&s<.28f)for(int j=0;j<42;j++){
                float r=SeedFx(j+100);
                var d=CircleXY(2.4f*j);
                var drip=whipPoint+d*(.17f+s*(.81f+2*r))+P(0,-5*s*s,-.09f-.73f*s);
                sparks.Dot(drip,.107f*EaseFx(.28f,.09f,s),Tint(new Color(1,.93f,.78f),.89f));
            }
            // The action clock stretches the wipe. Eject the empty plate
            // immediately so the cream stays visible on his face.
            var crumb=whipPoint+new Vector3(s*3.96f,s*(-.71f-15.4f*s),-.15f-1.12f*s);
            crumb.y=Max(.154f,crumb.y);
            crust.SetPositionAndRotation(crumb,Quaternion.Euler(89-826*s,125*s,236*s));
            crust.localScale=Vector3.one*(1.19f*EaseFx(.302f,.218f,s));
            cream.SetPositionAndRotation(face+santa.FaceRot*Vector3.down*(s*s*.135f+.047f*SmoothStep(0,1,(s-.1f)/.26f)),santa.FaceRot);
            float scale=SmoothStep(1,0,(s-.64f)/.27f);
            float wipe=SmoothStep(1.24f,.81f,(s-.35f)/.24f);
            cream.localScale=new Vector3((1.05f+.71f*Exp(-s*14))*wipe,(1.12f+s*.22f)*wipe,1)*scale;
        }
        for(int i=0;i<drops.Length;i++){
            float u=s-.047f*SeedFx(i);
            var tr=drops[i];
            if(i%6==0){
                // Viscous film remains on the suit. Only small beads detach.
                float dt=u-.162f-.463f*SeedFx(31+i);
                float wet=EaseFx(0,.054f,dt)*EaseFx(.898f,.739f,s);
                tr.gameObject.SetActive(wet>.002f);
                if(wet<=.002f)continue;
                float dx=Signed(i+37)*.184f;
                var drip=face+santa.FaceRot*new Vector3(dx,-.203f,-.077f);
                drip+=new Vector3(.28f*dx*dt,-.18f*dt-5.85f*dt*dt,-.17f*dt);
                drip.y=Max(.016f,drip.y);
                float size=(.008f+.011f*SeedFx(i+41))*wet;
                tr.SetPositionAndRotation(drip,Quaternion.identity);
                tr.localScale=(drip.y<.02f?new Vector3(1.65f,.39f,1.65f):new Vector3(1,1+.60f*Exp(-6*dt),1))*size;
                continue;
            }
            bool active=u>0&&u<.71f;
            tr.gameObject.SetActive(active);if(!active)continue;
            // Adjacent beads come from the same torn fan of whipped cream.
            float a=2.4f*(i/6)+Signed(i+21)*.19f,r=SeedFx(15+i);
            var impulse=CircleXY(a)*(.91f+3.54f*r)+new Vector3(0,1.12f,-.38f-1.45f*SeedFx(i+710));
            var tip=whipPoint+CircleXY(a)*.125f;
            var p=tip+impulse*u-Vector3.up*(6.13f*u*u);
            var tangent=impulse-Vector3.up*(12.26f*u);
            bool landed=p.y<.012f;
            p.y=Max(.012f,p.y);
            tr.SetPositionAndRotation(p,landed?Quaternion.identity:Quaternion.FromToRotation(Vector3.right,tangent));
            float w=(.006f+.016f*SeedFx(i+7))*EaseFx(.71f,.44f,u);
            tr.localScale=(landed?new Vector3(2,.29f,1.76f):new Vector3(1+.96f*Exp(-u*8),1,.83f))*w;
            if(i%6>2||u>.29f||landed)continue;
            float strength=EaseFx(.29f,.066f,u);
            var head=p;
            for(int j=1;j<=6;j++){
                float q=j/6f,age=Max(0,u-q*strength*.105f);
                var trail=tip+impulse*age-Vector3.up*(6.13f*age*age);
                float breadth=(.013f+.048f*q*q)*strength;
                lines.Line(head,trail,breadth,new Color(1,.95f,.84f,strength));
                head=trail;
            }
        }
    }
    void ArcSegment(Vector3 a,Vector3 b,float width,float fade){
        lines.Line(a,b,width*4.5f,Tint(new Color(.23f,.34f,.76f),fade*.26f));
        lines.Line(a,b,width*1.87f,Tint(new Color(.59f,.76f,1),fade*.65f));
        lines.Line(a,b,width,Tint(Color.white,fade));
        sparks.Dot(b,width*1.34f,Tint(Color.white,fade));
    }
    void Voltage(float t,Nicholas santa){
        float strike=WinterAct.ZapContact(t),s=t-strike;
        bool second=strike==WinterAct.ZapSecond,final=strike==WinterAct.ZapLast;
        var tip=santa.HatTop+santa.FaceRot*P(0,-.062f,-.09f);
        float flash=Exp(-27*Abs(s))+.24f*Exp(-39*Abs(s-.132f));
        arcFlash.gameObject.SetActive(flash>.009f);
        FitGlass(arcFlash);
        flashMat.SetColor("_Tint",new Color(.79f,.86f,1,.31f*flash));
        int rays=final?12:8;
        if(s>=0&&s<.517f)for(int j=0;j<rays;j++){
            float phaseJ=j*2*PI/rays;
            var at=santa.center+RadFx(phaseJ)*.246f+Vector3.up*.21f;
            for(int k=1;k<=12;k++){
                int key=j*161+k+FloorToInt(s*18)*71;
                float v=k/12f;
                var end=santa.center+RadFx(phaseJ+.35f*(SeedFx(key)-.5f))*(.246f+v*(.49f+.43f*SeedFx(key+7))*(final?1.48f:1));
                end.y=Lerp(santa.center.y+.21f,.022f,v)+.169f*Sin(v*PI)*(SeedFx(key+42)-.5f);
                ArcSegment(at,end,.022f+flash*.037f,EaseFx(.517f,.246f,s)*(.5f+.49f*SeedFx(j+13)));
                at=end;
            }
            haze.Dot(at,.51f,Tint(Ice,.64f*EaseFx(.517f,.179f,s)));
        }
        if(s<.385f){
            // Hold each bolt for two or three frames, then re-strike on
            // another path from the same point on the cap.
            int phase=FloorToInt(Max(0,s)*12);
            float fade=s<0?.85f:SmoothStep(1,0,(s-.13f)/.255f);
            var top=tip+new Vector3(final?0:(second?1:-1)*(1.27f+.33f*SeedFx(phase)),3.86f,.31f);
            var p=top;
            float progress=Clamp01(1+s/(final?.153f:.17f));
            if(final){
                // A wide pair of leaders closes onto a single trunk at
                // the crown, with a separate branch on each side.
                for(int side=-1;side<=1;side+=2){
                    var from=top+P(side*2,0,0);
                    for(int j=1;j<=16;j++){
                        float u=Min(progress,j/16f);
                        var next=Vector3.Lerp(top+P(side*2,0,0),tip,u);
                        next.x+=Sin(u*PI)*(.38f*Sin(j*2.43f+phase)+.26f*Signed(j+41*phase));
                        ArcSegment(from,next,.034f+.022f*u,fade);
                        from=next;
                        if(u>=progress)break;
                    }
                }
            }
            for(int j=1;j<=22;j++){
                float u=Min(progress,j/22f);
                var b=Vector3.Lerp(top,tip,u);
                b.x+=(.56f*Sin(u*12+phase)+.48f*(SeedFx(61*phase+j)-.5f))*Sin(u*PI);
                ArcSegment(p,b,(final?.083f:second?.057f:.041f)*(1.16f-.51f*u)*(.82f+.32f*SeedFx(j+72)),fade);
                if(j%4==0){
                    var branch=b;
                    for(int k=0;k<7;k++){
                        var fork=branch+new Vector3((j%8==0?1:-1)*(.045f+.123f*SeedFx(phase+j*57+k)),
                            .073f-.251f*SeedFx(214+j*17+k),.016f);
                        ArcSegment(branch,fork,.019f*(1-k*.139f),fade*(1-.082f*k));branch=fork;
                    }
                }
                p=b;
                if(u>=progress)break;
            }
            haze.Dot(p,1.54f,Tint(Ice,.51f*fade));
            stars.Dot(p,.91f,Tint(Color.white,fade),.26f+phase);
        }
        if(s<0||s>.93f)return;
        var center=santa.center+Vector3.up*.22f;
        float power=SmoothStep(1,0,(s-.154f)/.27f);
        for(int j=0;j<12;j++){
            float a=j*PI/6-.21f;
            int key=41*j+FloorToInt(s*16);
            var p=center+CircleXY(a)*.52f;
            p.z-=.48f;
            for(int k=1;k<=8;k++){
                var next=center+CircleXY(a+k*.067f)*(.52f+.191f*SeedFx(k*38+key));
                next.z-=.48f;
                ArcSegment(p,next,.019f,power*SeedFx(key));p=next;
            }
            stars.Dot(p,.22f,Tint(Ice,power),s*5);
        }
        if(final){
            // Warm cinders escape the cap and turn to a thin soot trail.
            float lift=StepAt(t,WinterAct.ZapLand-.063f,WinterAct.ZapLand+.019f);
            float trail=lift*(1-StepAt(t,1.748f,1.936f));
            for(int i=0;i<16&&trail>0;i++){
                float u=Repeat(3.42f*s+i*.0625f,1);
                var p=tip+P(.097f*Sin(11*u+2*t)+.29f*u*u,.065f+1.02f*u,-.034f);
                haze.Dot(p,.18f+.48f*u,Tint(new Color(.29f,.31f,.37f),trail*.32f*(1-u)));
                if((i&3)==0)sparks.Dot(p,.049f,Tint(new Color(1,.49f,.11f),trail*(1-u)));
            }
        }
        for(int i=0;i<(final?82:57);i++){
            float a=i*2.4f;
            var p=tip+CircleXY(a)*(s*(1.6f+3*SeedFx(i)))-Vector3.up*(3.81f*s*s);
            if(p.y>.03f)lines.Line(p,p-CircleXY(a)*.13f,.023f,Tint(i%2==0?Color.white:new Color(.63f,.79f,1),power));
        }
    }
    void Blizzard(float t,Nicholas santa){

        float wind=SmoothStep(0,1,t/.122f)*SmoothStep(1,0,(t-.735f)/.184f);

        for(int j=0;j<tumblers.Length;j++){
            float q=SeedFx(j+15),u=(t-.093f*j)*2.16f;
            var tr=tumblers[j];
            bool live=u>0&&u<1&&wind>.004f;
            tr.gameObject.SetActive(live);
            if(!live)continue;
            var p=new Vector3((u-.5f)*6.61f,.16f+(.4f+2.21f*q)*Sin(u*PI)+.34f*u,j%2==0?.39f:-.41f);
            tr.SetPositionAndRotation(p,Quaternion.Euler(189*u,441*u-29*j,651*u+41*j));
            tr.localScale=Vector3.one*(j%2==0?.48f:.81f)*wind;
        }
        if(wind<=.001f)return;
        for(int j=0;j<391;j++){
            float q=SeedFx(j+18),u=Repeat(t*(1.54f+q)+j*.618f,1);
            float curl=Sin(PI*u),lift=(.23f+1.39f*SeedFx(j+590))*curl*curl;
            var p=new Vector3((u-.5f)*5.19f,.017f+lift*(1+.37f*Sin(13*u+7*q)),
                -.91f+1.98f*q+.26f*Cos(17*u+q*6));
            float fade=wind*curl;
            sparks.Dot(p,.034f+.065f*q,Tint(Color.white,.68f*fade));
            if(j%3==0)haze.Dot(p,.45f+.51f*q,Tint(new Color(.56f,.77f,1),.168f*fade),.36f*Sin(11*u),.47f);
        }
        float span=Max(2.06f,3.1f*cam.aspect+.85f);
        for(int i=0;i<392;i++){
            float q=SeedFx(i),v=SeedFx(i+600);
            float x=Repeat(q+(1.49f+1.42f*v)*t,1);
            var p=new Vector3((2*x-1)*span,3.84f*SeedFx(i+19)+.12f*Sin(8*x+12*v-8*t),2.9f*SeedFx(i+876)-1.61f);
            var c=Tint(i%3==0?Ice:Color.white,wind*(.38f+.55f*q));
            sparks.Dot(p,.019f+.059f*v,c,.045f,.65f);
            lines.Line(p,p-new Vector3(.17f+.79f*q,.023f*Sin(9*x+i),0),.009f+.021f*v,Tint(c,.57f*c.a));
            if(i%17==0)snowLace.Dot(p,.138f+.05f*v,c,12*t+q);
        }
        // Wind drives a line of low spindrift off the wide paving stones.
        for(int j=0;j<118;j++){
            float q=SeedFx(j+19),u=Repeat(time*(1.1f+q*.56f)+j*.618f,1);
            var p=new Vector3((u-.5f)*7,.06f+q*.51f+.32f*Sin(PI*u),-1.31f+2.51f*SeedFx(j));
            haze.Dot(p,.82f+1.24f*q,Tint(Color.white,.135f*wind*Sin(PI*u)),.14f+.21f*q,.41f);
        }
    }
    void Clang(float t,Nicholas santa){
        float s=t-.3f;
        bell.gameObject.SetActive(t<1.827f);
        if(!rang){ringPoint=new Vector3(santa.center.x,1.05f,santa.center.z-.078f);rang=s>=0;}
        if(t<1.827f){
            float u=Max(0,s),kick=EaseFx(.37f,.519f,t)*EaseFx(1.28f,1.012f,t);
            float drop=1-Pow(Clamp01(t/.3f),2);
            float peek=EaseFx(1.09f,1.255f,t),off=EaseFx(1.19f,1.68f,t);
            float rebound=Abs(Sin(PI*Min(4,u/.187f)));
            float angle=Sin(PI*u/.187f)*13*(1-off)*(1-peek)+3*peek+132*off*off;
            float y=.072f+4.38f*drop+.398f*rebound+.75f*peek+off*5.74f;
            float follow=EaseFx(.231f,.401f,t)*EaseFx(1.351f,1.095f,t);
            float x=Lerp(ringPoint.x,santa.Face.x,.71f*follow)-.025f*peek-.71f*off*off;
            var p=new Vector3(x,y,ringPoint.z-.077f);
            bell.SetPositionAndRotation(p,Quaternion.Euler(5*Sin(18*u)+9*off,7*Sin(13*u),angle-6*drop));
            bell.localScale=new Vector3(1.52f,1.89f-.23f*Exp(-48*Repeat(u,.187f))*kick,1.59f);
            // Keep sleeves and boots behind the near skirt while he pushes
            // against the casting. Leave the opening beneath the tilted rim.
            if(t>.18f&&t<1.43f){
                Vector3 n=bell.up;
                Shader.SetGlobalVector("_BellPlane",new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,p)-.026f));
            }
        }
        if(s<0||s>1.17f)return;
        for(int i=0;i<5;i++){
            float u=s-i*.187f;
            if(u<0||u>.41f)continue;
            for(int side=-1;side<=1;side+=2)for(int j=0;j<19;j++){
                float a=-.61f+j*.063f+(side<0?PI:0);
                float r=.38f+2.77f*u;
                if(Theme=="plaza"&&j%3==0&&u<.26f){
                    var pos=ringPoint+CircleXY(a)*(.47f+3.31f*u);
                    stars.Dot(pos,.18f,Tint(Amber,(1-u/.26f)*(.42f+.11f*i)),a+t*9);
                }
                lines.Line(ringPoint+CircleXY(a)*r,ringPoint+CircleXY(a+.063f)*r,
                    .047f,Tint(Amber,(1-u/.41f)*Sin(PI*j/19f)));
            }
        }
    }
}
}

