using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // One clock for the current physical stunt. All particles use local time,
    // including bounce times, so the same contacts play in live and recorded mode.
    int winterId=-1;
    float winterStart,winterDuration;
    bool winterHit;
    Vector3 hailContact,spillOrigin;
    readonly Vector3[] hailMarks=new Vector3[3];
    readonly bool[] hailBroke=new bool[3];
    readonly Transform[] winterRoots=new Transform[7];
    readonly Transform[] slidingStones=new Transform[2],drifts=new Transform[3];
    Transform hailer,driftShadow,slipIce,brakeDeer,hoofPrint,carton,cartonShade,
        driftBall,ballShade;
    Texture2D frostNoise;
    Material snowCrustMat,iceStone,slabSurface,pondSurface,brassPaint,gagShade,scatterShade;
    Scatter hailBatch,slateBatch,snowBatch,cornBatch;
    static readonly Color unlitWhite=new Color(1,1,1,.22f);
    static readonly Color signalRed=new Color(.89f,.028f,.044f,.24f);
    static float StepAt(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
    static float GateAt(float t,float a,float b,float c,float d)=>StepAt(t,a,b)*(1-StepAt(t,c,d));
    static float Signed(int i)=>2*SeedFx(i)-1;
    static Vector3 Globe(float u,float v)=>RadFx(u*2*PI)*Sin(PI*v)-Vector3.up*Cos(PI*v);
    static int GagIndex(int id)=>id==9?6:id-30;
    Transform GagShadow(string name,Transform root){
        var sh=Quad(name,gagShade);sh.SetParent(root,false);
        sh.localRotation=Quaternion.Euler(90,0,0);return sh;
    }
    static void SetShade(Transform tr,Vector3 p,float x,float z){
        tr.position=new Vector3(p.x,.017f,p.z);
        tr.localScale=new Vector3(x,z,1);
    }
    // Repeated irregular solids share a draw call. No per-stone objects or
    // runtime materials, and no dependency on GPU instancing variant stripping.
    sealed class Scatter {
        readonly Mesh mesh,ground;
        readonly Vector3[] contact;
        readonly int[] footprints;
        int touches;
        readonly Vector3[] block,normals,points,light;
        readonly int[] faces;
        readonly int stride;
        int count;
        readonly bool rock;
        public readonly Transform root;
        public Scatter(string name,Transform parent,Mesh shape,Material material,Material shade,int capacity){
            rock=name=="Slate splinters";
            block=shape.vertices;normals=shape.normals;var ink=shape.colors32;
            var indices=shape.triangles;stride=indices.Length;
            int len=block.Length*capacity;
            points=new Vector3[len];light=new Vector3[len];
            var colors=new Color32[len];faces=new int[capacity*stride];
            for(int j=0;j<capacity;j++){
                int start=j*block.Length;
                for(int i=0;i<stride;i++)faces[stride*j+i]=start+indices[i];
                for(int i=0;i<block.Length;i++)colors[start+i]=ink[i];
            }
            mesh=new Mesh{name=name};
            if(len>=65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.MarkDynamic();mesh.vertices=points;mesh.normals=light;mesh.colors32=colors;
            root=Show(name,mesh,material,parent);
            Object.Destroy(shape);
            ground=new Mesh{name=name+" shadows"};ground.MarkDynamic();
            contact=new Vector3[4*capacity];footprints=new int[6*capacity];
            var uv=new Vector2[contact.Length];
            for(int j=0;j<capacity;j++){
                int x=j*4,y=j*6;
                uv[x]=Vector2.zero;uv[x+1]=Vector2.right;uv[x+2]=Vector2.one;uv[x+3]=Vector2.up;
                footprints[y]=x;footprints[y+1]=x+1;footprints[y+2]=x+2;
                footprints[y+3]=x;footprints[y+4]=x+2;footprints[y+5]=x+3;
            }
            ground.vertices=contact;ground.uv=uv;
            Show(name+" contact",ground,shade,root);
        }
        public void Add(Vector3 center,float radius,float twist,int seed){
            if(radius<.002f||count*stride>=faces.Length||center.y>5||center.z< -5.4f||Abs(center.x)>8)return;
            var q=Matrix4x4.Rotate(Quaternion.Euler(twist*.53f+seed*91,seed*97+twist*.37f,twist));
            int k=count++*block.Length;
            for(int i=0;i<block.Length;i++){
                Vector3 chunk=block[i];
                if(rock){
                    chunk.x*=.76f+.61f*SeedFx(seed+19);
                    chunk.y*=.35f+.58f*SeedFx(seed+45);
                    chunk.z+=chunk.y*.32f;
                }
                points[k+i]=center+q.MultiplyVector(chunk)*radius;
                light[k+i]=q.MultiplyVector(normals[i]);
            }
            if(center.y>radius+.31f||center.y<0)return;
            float r=radius*2.34f*(1-StepAt(center.y-radius,0,.31f));
            var p=new Vector3(center.x+.24f*center.y,.009f,center.z+.11f*center.y);
            int index=touches++*4;
            contact[index]=p+new Vector3(-r,0,-r);
            contact[index+1]=p+new Vector3(r,0,-r);
            contact[index+2]=p+new Vector3(r,0,r);
            contact[index+3]=p+new Vector3(-r,0,r);
        }
        public void Submit(){
            mesh.vertices=points;mesh.normals=light;
            mesh.SetIndices(faces,0,count*stride,MeshTopology.Triangles,0,false);
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*28);
            ground.vertices=contact;
            ground.SetIndices(footprints,0,touches*6,MeshTopology.Triangles,0,false);
            ground.bounds=mesh.bounds;
            count=touches=0;
        }
    }
    Material Matter(int type){
        var mat=Mat("WinterMatter",Color.white);
        mat.mainTexture=frostNoise;mat.SetFloat("_Phase",type);return mat;
    }
    static Mesh Nugget(int rings,int slices,bool slab=false){
        var m=new NoelCraft();
        m.Patch(slices,rings,slab?new Color(.54f,.63f,.72f,1):Color.white,(u,v)=>{
            Vector3 p=Globe(u,v);
            float r=.957f+.047f*Sin(p.x*8+p.z*4)*Cos(7*p.y)+.043f*Cos(p.z*13-p.y*6);
            if(slab)return new Vector3(1.21f*p.x,.53f*p.y,.97f*p.z)*(r+.18f*Sin(p.z*6+p.x*4));
            float crown=.043f*Sin(9*p.y-7*p.x)+.046f*Cos(11*p.x-4*p.z);
            return Vector3.Scale(p,new Vector3(1.12f,.94f,.864f))*(r+crown);
        });
        return m.Finish(slab?"Slate":"Hail");
    }
    void SetupWinterGags(){
        for(int i=0;i<winterRoots.Length;i++){
            winterRoots[i]=Sprig("Winter scene "+(i==6?9:30+i),null);
            winterRoots[i].gameObject.SetActive(false);
        }
        frostNoise=Tex(256,256,(u,v)=>{
            float x=4+Cos(2*PI*u)+.59f*Sin(2*PI*v),y=4+Cos(2*PI*v)+.69f*Sin(2*PI*u);
            float g=SeedFx((int)(u*256)+256*(int)(v*256));
            return new Color(PerlinNoise(6*x,6*y),.69f*PerlinNoise(19*x,19*y)+.31f*g,g);
        },true);
        snowCrustMat=Matter(0);iceStone=Matter(1);brassPaint=Mat("NoelFoil",Color.white);
        gagShade=Mat("Shade",new Color(.013f,.027f,.078f,.91f));gagShade.mainTexture=Glow(14);
        scatterShade=Mat("Shade",new Color(.034f,.061f,.17f,.57f));scatterShade.mainTexture=gagShade.mainTexture;
        hailBatch=new Scatter("Ice pellets",null,Nugget(5,8),iceStone,scatterShade,550);
        snowBatch=new Scatter("Loose snow",null,Nugget(6,9),snowCrustMat,scatterShade,380);
        slateBatch=new Scatter("Slate splinters",winterRoots[1],Nugget(4,6,true),Matter(2),scatterShade,300);
        hailer=Show("Last hailstone",Nugget(14,23),iceStone,winterRoots[0]);
        BuildFault();BuildSurge();BuildLights();BuildPopcorn();BuildRoll();BuildPond();
        ClearWinterGags();
    }
    public void WinterGag(int id,float time){
        if(id!=9&&(id<30||id>35))return;
        ClearWinterGags();winterId=id;winterStart=time;winterDuration=WinterAct.Get(id).length;winterHit=aftershock=false;
        winterRoots[GagIndex(id)].gameObject.SetActive(true);
        if(id==30)System.Array.Clear(hailBroke,0,hailBroke.Length);
        hailBatch.root.gameObject.SetActive(id==30||id==9);
        snowBatch.root.gameObject.SetActive(id==32||id==35);
        if(id==9){
            deer.gameObject.SetActive(false);deerContact.gameObject.SetActive(false);
            scratchCount[0]=scratchCount[1]=0;
        }
    }
    void ClearWinterGags(){
        Shader.SetGlobalFloat("_PlazaRime",0);
        if(winterId==9){deer.gameObject.SetActive(true);deerContact.gameObject.SetActive(true);}
        foreach(var scene in winterRoots)scene.gameObject.SetActive(false);
        hailBatch.root.gameObject.SetActive(false);snowBatch.root.gameObject.SetActive(false);
        winterId=-1;
    }
    void WinterGagFrame(float t,Nicholas santa){
        if(winterId<0)return;
        float a=t-winterStart;
        if(a<0||a>=winterDuration){ClearWinterGags();return;}
        a=WinterAct.Get(winterId).Local(a);
        switch(winterId){
            case 30:HailShower(a,santa);break;
            case 31:Fault(a);break;
            case 32:Surge(a,santa);break;
            case 33:LiveWire(a,santa);break;
            case 34:Popcorn(a,santa);break;
            case 35:BigRoll(a,santa);break;
            case 9:Skid(a,santa);break;
        }
    }
    // Analytic ballistic arc. Each landing spends a fixed fraction of the
    // previous vertical impulse, after which the pellet rolls to rest.
    static float Bounce(float a,float v,float g){
        float b=2*v/g;
        for(int k=0;k<4;k++){
            if(a<b)return a*(v-.5f*g*a);
            a-=b;v*=.42f;b*=.42f;
        }
        return 0;
    }
    void HailShower(float t,Nicholas santa){
        // Three staggered volleys. Each clump breaks around the hat, not
        // through it. The last, heavier stone has a separate shattering pass.
        float width=Max(1.64f,cam.aspect*2.75f);
        for(int j=0;j<396;j++){
            float layer=SeedFx(701+j),q=SeedFx(1424+j);
            float z=Lerp(-2.74f,2.91f,layer);
            float x=width*(1+z/6)*Signed(j+3461);
            float r=(.018f+.051f*q*q)*(layer<.29f?1.22f:1);
            if(z<0&&Abs(x)<.39f)r*=.47f;
            float v=14+8*SeedFx(536+j);
            float age=t-(.157f+.276f*(j%3)+.235f*SeedFx(j+2371));
            if(age<-.53f||age>.84f)continue;
            float bounce=2.3f+3.6f*SeedFx(1801+j);
            float y=age<0?-age*(v+age*6):Bounce(age,bounce,22);
            float drift=age<0?age:1-Exp(-2.7f*age);
            var p=new Vector3(x+drift*Signed(j+2187)*.68f,y+r,z+drift*Signed(j+694)*.52f);
            float f=1-StepAt(age,.48f,.79f);
            // Hail holding on the ground is kicked sideways by the boots.
            if(age>0){
                var boot=p.x<0?santa.BootL:santa.BootR;
                float near=1-StepAt((p-boot).sqrMagnitude,.01f,.27f);
                p.x+=Sign(p.x-boot.x)*near*.178f;
                p.y+=near*Max(0,.16f-boot.y+.127f)*Sin(PI*Clamp01(age/.6f));
            }
            hailBatch.Add(p,r*f,age*600,j);
            if(age<0){
                lines.Line(p,p+new Vector3(.012f,v*.018f,0),.36f*r,Tint(Ice,.31f));
                if(j%4==0)stars.Dot(p,r*2,Tint(Color.white,.47f));
            }else if(age<.062f){
                for(int i=-1;i<2;i+=2){
                    Vector3 end=p+new Vector3(age*i*2.3f,age*1.8f-y,0);
                    lines.Line(end,end-new Vector3(i,.76f,0)*.047f,.008f,Tint(Ice,.79f));
                }
            }
        }
        for(int volley=0;volley<3;volley++){
            var anchor=volley==0?santa.Left:volley==1?santa.Right:santa.HatTop;
            float a=t-.204f-.279f*volley;
            if(a<-.21f||a>.472f)continue;
            if(a<0){
                var core=anchor+new Vector3(-4.47f*a,16*(-a)+.096f,-.036f);
                hailBatch.Add(core,.13f,540*a,volley);
                lines.Line(core,core+new Vector3(.079f,.329f,0),.12f,Tint(Color.white,.38f));
            }else{
                if(!hailBroke[volley]){hailMarks[volley]=anchor;hailBroke[volley]=true;}
                anchor=hailMarks[volley];
                for(int n=0;n<23;n++){
                    var burst=anchor+RadFx(n*2.4f)*(a*(1.47f+SeedFx(n+83)*2.27f));
                    burst.y+=.091f+a*(2.81f*Signed(n+16)-10.42f*a);
                    burst.y=Max(.022f,burst.y);
                    hailBatch.Add(burst,(.021f+.039f*SeedFx(n+76))*(1-StepAt(a,.21f,.46f)),a*751,n);
                }
                haze.Dot(anchor,.79f,Tint(Color.white,.71f*(1-StepAt(a,.023f,.19f))));
            }
        }
        float hit=t-1.13f;
        if(!winterHit){
            hailContact=santa.HatTop+Vector3.up*.208f;
            if(hit>=0){winterHit=true;Burst(hailContact,Ice,52,1.6f);GroundHit(Vector3.zero,.93f);}
        }
        hailer.gameObject.SetActive(hit>-.43f&&hit<.045f);
        var rock=hailContact+Vector3.up*(Max(-hit,0)*13.7f)+Vector3.left*Max(-hit,0)*.58f;
        hailer.position=rock;hailer.localRotation=Quaternion.Euler(t*219,t*80,t*127);
        hailer.localScale=Vector3.one*(.299f*(1-StepAt(hit,0,.05f)));
        if(hit<0&&hit>-.42f){
            haze.Dot(rock,.91f,Tint(Ice,.48f));
            stars.Dot(rock+new Vector3(-.126f,.08f,-.236f),.33f,Tint(Color.white,.89f),t);
        }
        if(hit>=0)for(int j=0;j<84;j++){
            float v=1.34f+SeedFx(j+631)*2.93f;
            var p=hailContact+RadFx(j*2.4f)*((.52f+2.44f*SeedFx(j+80))*hit+.056f);
            float r=.019f+.081f*Pow(SeedFx(2576+j),2);
            p.y+=hit*(v-10*hit);
            if(p.y<r){
                float land=(v+Sqrt(v*v+40*(hailContact.y-r)))/20;
                p.y=r+Bounce(hit-land,2.7f,17);
            }
            hailBatch.Add(p,r*(1-StepAt(hit,.51f,.88f)),791*hit,j);
        }
        hailBatch.Submit();
    }
    static float BreakEdge(float v){
        int k=RoundToInt(v*144);
        return .097f*Sin(36*v)+.043f*Sin(116*v)+.058f*Signed(k+320);
    }
    static Mesh StoneVeins(int sign){
        var m=new NoelCraft();
        // Hairline fractures branch away from matching teeth on the torn edge.
        for(int j=0;j<27;j++){
            float v=(4+j*5)/144f;
            var a=new Vector3(BreakEdge(v)+.027f*sign,-.002f,v*11.65f-3.15f);
            float slope=Signed(j+639);
            for(int k=0;k<16;k++){
                int key=81*j+k;
                var b=a+new Vector3(sign*(.064f+.206f*SeedFx(703+key)),0,.28f*slope+.19f*Signed(632+key));
                var g=Vector3.Cross(Vector3.up,b-a).normalized*(.066f-.0038f*k);
                m.Patch(2,1,Color.white,(u,w)=>Vector3.Lerp(a,b,w)+(2*u-1)*g);
                if(k==2||k==5||k==11){
                    var spur=b+new Vector3(sign*.272f,0,-.333f*Sign(slope));
                    m.Patch(2,1,Color.white,(u,w)=>Vector3.Lerp(b,spur,w)+(2*u-1)*g*(1-w));
                }
                a=b;
            }
        }
        return m.Finish("Mortar and frost fractures");
    }
    // Both waves of the quake vent dust along the seam. Shaded, translucent
    // stamps occlude the street behind them instead of glowing like sparks.
    readonly Transform[] masonryDust=new Transform[56];
    bool aftershock;
    Material hairline;
    void PrepareDust(){
        var dust=Mat("Shade",Color.white);
        dust.mainTexture=Tex(128,128,(u,v)=>{
            float x=u*2-1,y=v*2-1;
            float noise=.57f*PerlinNoise(12+4*x,7+4*y)+.27f*PerlinNoise(12*x+20,12*y+62)
                +.16f*PerlinNoise(u*29,v*29);
            float plume=Clamp01(1.21f-Sqrt(x*x+y*y)+.42f*(noise-.5f));
            var c=Color.Lerp(new Color(.19f,.19f,.28f),new Color(.86f,.82f,.74f),
                noise*.75f+.39f*y);
            return Tint(c,StepAt(plume,.2f,1)*(.36f+.44f*noise));
        });
        for(int j=0;j<masonryDust.Length;j++){
            var tr=masonryDust[j]=Quad("Stone dust",dust);
            tr.SetParent(winterRoots[1],false);
        }
    }
    void BuildFault(){
        PrepareDust();
        slabSurface=Mat("FaultLine",Color.white);slabSurface.SetTexture("_Grain",frostNoise);
        hairline=Mat("FaultLine",Color.white);hairline.SetFloat("_Polish",-1);hairline.SetTexture("_Grain",frostNoise);
        for(int j=0;j<2;j++){
            int sign=2*j-1;
            // The top, worn lip and broken vertical face are one folded strip.
            // A shared profile keeps both broken lips aligned from front to back.
            var slab=Surface(8,144,(u,v)=>{
                int column=RoundToInt(u*8),row=RoundToInt(v*144);
                float x=BreakEdge(v),y=-.006f;
                switch(column){
                    case 0:y=-3.68f;x+=sign*(.047f+.064f*Signed(117+row));break;
                    case 1:y=-1.09f;x+=sign*(.036f+.044f*Signed(317+row));break;
                    case 2:y=-.215f;x+=sign*Signed(407+row)*.022f;break;
                    case 3:y=-.023f;break;
                    case 4:x+=sign*(.024f+.019f*Signed(99+row));break;
                    case 5:x+=sign*.075f;break;
                    case 6:x+=sign*.53f;break;
                    case 7:x+=sign*1.18f;break;
                    case 8:x+=sign*4.5f;break;
                }
                if(column>=3&&column<=5)y+=.017f*Signed(305+row)*Max(.13f,StepAt(Abs(v-.27f),0,.17f));
                return new Vector3(x,y,13.46f*v-4.96f);
            });
            var uv=slab.uv;
            float[] distances={0,0,0,0,.027f,.075f,.53f,1.18f,4.5f};
            for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(distances[i%9],i%9>=4?1:0);
            slab.uv=uv;
            slidingStones[j]=Show("Splintered paving",slab,slabSurface,winterRoots[1]);
            Show("Surface fractures",StoneVeins(sign),hairline,slidingStones[j]);
        }
        var bed=Surface(1,1,(u,v)=>new Vector3((u-.5f)*6.98f,-3.53f,37.7f*v-5.16f));
        bed.uv=new Vector2[4];
        Show("Unlit foundation",bed,slabSurface,winterRoots[1]);
    }
    void Fault(float t){Shader.SetGlobalFloat("_DeepPit",1);
        // A fast rupture, a delayed second jolt and dust settling over the
        // open crack. Fade the remaining damage without rewinding the stones.
        float rupture=StepAt(t,.074f,.79f),second=StepAt(t,1.217f,1.32f);
        float visibility=1-StepAt(t,1.77f,2.142f);
        float shake=GateAt(t,.03f,.21f,1.37f,1.91f);
        float slide=rupture*(.833f+.167f*second+.035f*Sin(t*51)*shake);
        slabSurface.mainTexture=backdrop.mainTexture;
        slabSurface.SetFloat("_Aspect",cam.aspect);slabSurface.SetFloat("_Open",slide);
        slabSurface.SetColor("_Tint",Tint(Color.white,visibility));
        hairline.SetFloat("_Open",StepAt(t,.015f,.55f));
        hairline.SetColor("_Tint",Tint(Color.white,visibility));
        for(int i=0;i<2;i++){
            int side=2*i-1;
            slidingStones[i].position=new Vector3(side*slide*.648f,.012f*Sin((t+i)*49)*shake,
                side*shake*(.083f*Sin(t*29)+.11f*second));
        }

        if(t>=.25f&&!winterHit){GroundHit(Vector3.zero,1);winterHit=true;}
        if(t>=1.22f&&!aftershock){GroundHit(Vector3.forward*.4f,1);aftershock=true;}
        for(int j=0;j<masonryDust.Length;j++){
            var tr=masonryDust[j];
            float d=SeedFx(j+733)*9.2f-1.79f;
            float age=t-(j<29?.148f:1.18f)-.044f*Abs(d)-.26f*SeedFx(j+272);
            float u=age/(.69f+.53f*SeedFx(j+63));
            bool visible=u>0&&u<1;
            tr.gameObject.SetActive(visible);
            if(!visible)continue;
            float side=j%2==0?-1:1;
            float puff=Pow(Max(0,Sin(PI*u)),.58f)*visibility;
            float size=(.73f+1.11f*SeedFx(66+j))*puff;
            tr.position=new Vector3(side*(slide*.57f+u*(.37f+.89f*SeedFx(j+151))),.062f+
                u*(.29f+.69f*SeedFx(92+j)),d-.37f*age);
            tr.localScale=new Vector3(1.64f*size,size,1);
            tr.localRotation=Quaternion.Euler(0,0,side*(u*43-17));
        }
        for(int j=0;j<294;j++){
            float q=SeedFx(531+j),r=.018f+.154f*Pow(SeedFx(135+j),2);
            int side=j%2==0?-1:1;
            float d=SeedFx(930+j)*8.87f-2.04f;
            float age=t-(j<171?.12f+q*.53f:1.2f+q*.34f)-.031f*Abs(d);
            if(age<0)continue;
            var p=new Vector3(side*(slide*.64f+(.055f+1.36f*SeedFx(j+261))*(1-Exp(-4*age))),0,d);
            p.z+=age*Signed(j+61)*.69f;
            p.y=.66f*r+Bounce(age,1.28f+4.43f*SeedFx(j+553),17);
            if(j%5==0){
                p.x=side*(.57f*slide-.37f*StepAt(age,0,.35f));
                p.y=age*(2.5f+q-11*age);
                if(p.y< -2.9f)continue;
            }
            slateBatch.Add(p,r*visibility,(330+630*q)*Min(age,.65f),j);
            if(age<.28f)haze.Dot(p+Vector3.up*(age*.16f),.18f+.64f*age,
                Tint(new Color(.67f,.72f,.8f),.09f*(1-age/.28f)));
        }
        slateBatch.Submit();
    }
    static Mesh Snowdrift(int seed){
        var m=new NoelCraft();
        m.Patch(84,31,Color.white,(u,v)=>{
            var n=Globe(u,.452f+.548f*v);
            float edge=.029f*Sin(12*n.x+seed)*Cos(10*n.z)+.016f*Sin(n.z*21-5*n.x)
                +.009f*Cos(n.x*28+n.y*33)*Sin(n.z*36);
            return n*(1+edge);
        });
        // Churned crust, with a smoother crown where the hat breaks through.
        for(int k=0;k<89;k++){
            float a=2.39996f*k+.87f*seed,r=.28f+.67f*SeedFx(307+seed*73+k);
            Vector3 p=RadFx(a)*r+Vector3.up*Sqrt(1-r*r);
            float size=.034f+.129f*Pow(SeedFx(701+seed*31+k),2);
            var tint=Color.Lerp(new Color(.81f,.907f,1),Color.white,SeedFx(k+11));
            m.Patch(10,6,tint,(u,v)=>{
                var n=Globe(u,v);
                return p*(1-size*.37f)+n*(size*(1+.17f*Sin(n.z*6+n.x*7)*Cos(n.y*6)));
            });
        }
        return m.Finish("Wind-packed powder");
    }
    // A curling shelf above the street travels from the mountain peak down to
    // the actor. Separate powder lobes spin over its lip and shed loose snow.
    Transform avalancheShelf;
    readonly Transform[] curls=new Transform[11];
    void BuildSurge(){
        // The photographed square has no depth of its own. Stop submerged
        // clothing at its surface, including below the near lip of the bank.
        var floor=new Material(Resources.Load<Shader>("UnderSnow"));
        Show("Below the drift",Surface(1,1,(u,v)=>new Vector3(9*u-4.5f,-.016f,8*v-4)),
            floor,winterRoots[2]);
        for(int i=0;i<3;i++)drifts[i]=Show("Avalanche front",Snowdrift(i),snowCrustMat,winterRoots[2]);
        driftShadow=GagShadow("Bank shadow",winterRoots[2]);
        var shelf=new NoelCraft();
        shelf.Patch(112,32,new Color(.92f,.964f,1),(u,v)=>{
            float x=u*2-1;
            float edge=1-.58f*x*x+.084f*Sin(12*x)+.054f*Cos(31*x);
            float a=5.03f*v-1.49f;
            float lip=1+.084f*Sin(13*x+4*v)+.026f*Cos(47*x+14*v);
            return new Vector3(x,edge*(.26f+.67f*Sin(a)*lip),.42f*x*x+.53f*Cos(a)*lip+.30f*(1-v));
        });
        avalancheShelf=Show("Wind scoured cornice",shelf.Finish("Avalanche shelf"),snowCrustMat,winterRoots[2]);
        var roll=new NoelCraft();
        roll.Patch(30,16,new Color(.97f,.985f,1),(u,v)=>{
            var n=Globe(u,v);
            float r=1+.105f*Sin(6*n.x+7*n.z)*Cos(9*n.y)+.057f*Sin(14*n.y+4*n.z);
            return n*r;
        });
        for(int i=0;i<23;i++){
            Vector3 n=Globe(SeedFx(i+67),SeedFx(i+293));
            float r=.11f+SeedFx(i+31)*.178f;
            roll.Patch(9,6,Color.white,(u,v)=>n*.93f+r*Globe(u,v));
        }
        var powderRoll=roll.Finish("Powder crest");
        for(int i=0;i<curls.Length;i++)curls[i]=Show("Breaking snow",powderRoll,snowCrustMat,winterRoots[2]);
    }
    void Surge(float t,Nicholas santa){
        float surge=StepAt(t,.31f,.73f),crest=GateAt(t,.43f,.58f,.66f,.86f);
        float crestHeight=1-StepAt(t,1.28f,2.33f);
        float front=Clamp01(t/.765f);
        float descent=front*(1.19f-.19f*front);
        float width=.65f+3.19f*StepAt(t,0,.58f);
        float power=GateAt(t,0,.079f,.574f,.772f);
        Vector3 ridge=Vector3.Lerp(new Vector3(-1.5f,3.99f,13.6f),new Vector3(.08f,.25f,-1.14f),descent);
        ridge.y+=.54f*Sin(front*PI);
        float rise=.314f+2.75f*StepAt(t,.04f,.54f);
        avalancheShelf.SetPositionAndRotation(ridge,Quaternion.Euler(-18*front,6*Sin(front*PI),-7*(1-front)));
        avalancheShelf.localScale=new Vector3(width,rise,rise)*Max(.001f,power);
        avalancheShelf.gameObject.SetActive(power>.001f);
        for(int i=0;i<curls.Length;i++){
            var clump=curls[i];
            clump.gameObject.SetActive(power>.001f);
            if(power<=.001f)continue;
            float x=i*.2f-1,arc=front*9+i*.64f;
            float size=rise*(.242f+.117f*SeedFx(i+500))*power;
            float breaker=StepAt(t,.26f+.075f*x,.74f+.024f*Sin(i));
            var peak=ridge+new Vector3(width*x,rise*(.81f-.37f*x*x+.106f*Sin(arc)-.58f*breaker*breaker),
                rise*(-.24f+.118f*Cos(arc)+.20f*x*x-.41f*Sin(PI*.8f*breaker)));
            clump.SetPositionAndRotation(peak,Quaternion.Euler(-586*front+i*59,9*Sin(arc),x*16));
            clump.localScale=new Vector3(1.24f,1,.94f)*size;
            for(int k=0;k<7;k++){
                float q=Repeat(2.17f*front+SeedFx(i*7+k),1);
                float theta=4.3f*q;
                Vector3 p=peak+size*new Vector3(Signed(i*7+k+53),1.28f*Sin(theta)-1.62f*q*q,Cos(theta)-.95f);
                float mist=Sin(q*PI)*power;
                haze.Dot(p,size*2.33f,Tint(new Color(.77f,.885f,1),.18f*mist));
                sparks.Dot(p,.087f*size,Tint(Color.white,.93f*mist));
            }
        }
        // The bank appears only after the falling crest crosses the rear stair.
        float wave=StepAt(t,.416f,.612f)*crestHeight;
        for(int k=0;k<3;k++){
            int side=k-1;
            float length=side==0?1.43f:1.06f;
            float height=side==0?.912f:.762f;
            float z=(1-surge)*(3.81f+.38f*side)+(side==0?-.051f:-.32f);
            float x=side*(1.27f+.37f*StepAt(t,1.32f,2.15f))+.14f*Sin(7*t+k)*crest;
            Vector3 p=new Vector3(x,0,z);
            drifts[k].position=p;
            drifts[k].localScale=new Vector3((side==0?1.64f:1.13f)*(.56f+.44f*surge),
                .001f+wave*(height*1.52f+crest*(.61f+.32f*Sin(8*t+k))),length*(.81f+surge*.25f+.37f*crest));
            drifts[k].localRotation=Quaternion.Euler(0,13*Sin(k*17+t*3)*crest,0);
        }
        SetShade(driftShadow,drifts[1].position,7.4f*wave,4.76f*wave);
        if(!winterHit&&t>=.48f){GroundHit(Vector3.zero,1);winterHit=true;}
        for(int j=0;j<300;j++){
            float q=SeedFx(2117+j),age=t-(.356f+.32f*SeedFx(j+409));
            if(age<=0||age>1.06f)continue;
            float x=Signed(j+771)*2.54f,dx=Signed(j+121);
            var p=new Vector3(x+dx*.81f*age,1.92f+age*(1.29f+3.14f*q-12.56f*age),
                4.9f*(1-StepAt(t-age,.29f,.68f))-age*(2.13f+2.26f*SeedFx(j+171))-.13f);
            float size=.018f+.19f*Pow(SeedFx(j+1050),3);
            if(p.y<size)p.y=size;
            float fade=1-StepAt(age,.47f,.98f);
            if(t>.73f&&Abs(p.x)<.35f)fade*=1-StepAt(t,.73f,.91f);
            snowBatch.Add(p,fade*size,j+age*423,j);
            haze.Dot(p,size*4+.42f,Tint(new Color(.75f,.86f,1),.19f*fade));
            if(p.y>.22f)sparks.Dot(p+Vector3.up*.094f,.116f,Tint(Color.white,.64f*fade));
        }
        if(t>=1.25f)for(int j=0;j<136;j++){
            float u=t-1.25f-.39f*SeedFx(177+j);if(u<0)continue;
            float side=j%2==0?-1:1;
            float r=.012f+.057f*Pow(SeedFx(1519+j),2);
            var p=new Vector3(santa.Face.x+side*(.117f+u*(1.82f+Signed(j+122))),.89f+
                u*(2.8f+2.1f*SeedFx(931+j)-8.34f*u),-.29f+u*Signed(j+421)*1.64f);
            p.y=Max(p.y,r);
            snowBatch.Add(p,r*(1-StepAt(t,1.97f,2.31f)),u*393,j);
        }
        ClingingSnow(t-1.32f,santa,.93f);
        snowBatch.Submit();
    }
    // Frozen lumps cling to the fur and fly off under the head shake. Keep
    // the eye line free so that the shiver can still be read in portrait.
    void ClingingSnow(float age,Nicholas santa,float end){
        if(age<=0||age>end)return;
        for(int j=0;j<89;j++){
            float angle=j*2.399963f,delay=.173f+SeedFx(j+197)*.257f;
            float a=Max(0,age-delay),side=j%2==0?-1:1;
            var anchor=j<39?santa.HatTop:j<62?santa.Face+santa.FaceRot*new Vector3(.17f*side,-.195f,-.038f):
                j<76?santa.Left:santa.Right;
            var p=anchor+RadFx(angle)*(j<39?.148f:.082f);
            p.x+=side*a*(.44f+2.41f*SeedFx(331+j));
            float r=(.021f+.059f*SeedFx(138+j))*GateAt(age,0,.091f,end*.63f,end);
            p.y=Max(r,p.y+.031f*Sin(5*angle)+a*(1.61f*SeedFx(j+62)-11.91f*a));
            snowBatch.Add(p,r,469*a,j);
            if(j%3==0&&a>0)haze.Dot(p,r*6,Tint(Color.white,.18f));
        }
    }
    Transform whiskers;
    void BuildLights(){
        var m=new NoelCraft();
        for(int j=0;j<105;j++){
            float s=j%2==0?-1:1,q=SeedFx(150+j),h=SeedFx(631+j);
            var p=new Vector3(.13f*s,-.056f-.18f*q,-.027f+.074f*Signed(1009+j));
            var d=new Vector3(s*(.19f+.16f*h),.17f-.37f*q,.067f*Signed(990+j));
            Color tint=Color.Lerp(new Color(.756f,.859f,1,.18f),unlitWhite,h);
            m.Patch(2,11,tint,(u,v)=>p+v*d+new Vector3(.012f*Sin(19*v+q*12)*v,
                .012f*Sin(15*v+9*h)+.053f*v*v+.009f*(1-v)*(2*u-1),-.011f*Cos(11*v+4*h)));
        }
        whiskers=Show("Charged beard wisps",m.Finish("Static wisps"),brassPaint,winterRoots[3]);
    }
    void Discharge(Vector3 a,Vector3 b,int seed,float amount){
        if(amount<.01f)return;
        int n=Clamp(CeilToInt((b-a).magnitude*32),5,36);
        Vector3 last=a;
        for(int k=1;k<=n;k++){
            float u=k/(float)n;int j=k*23+seed*79;
            var tip=Vector3.Lerp(a,b,u)+new Vector3(Signed(j),Signed(j+200),Signed(j+79))*
                (Sin(PI*u)*.062f);
            lines.Line(last,tip,.033f,Tint(new Color(.26f,.37f,1),.84f*amount));
            lines.Line(last,tip,.009f,Tint(new Color(.91f,1,1),amount));last=tip;
        }
        stars.Dot(b,.218f,Tint(Color.white,amount));
    }
    // Charge runs along the suit rather than arriving on an unexplained prop.
    // The two bursts have different paths. A first zap leaps across the mittens,
    // then the charge stored in the beard travels down the boots to the ground.
    void LiveWire(float t,Nicholas santa){
        int beat=FloorToInt(t*33);
        float eventAge=t<.94f?t-.28f:t-1.05f;
        float bolt=GateAt(eventAge,-.055f,.023f,.156f,.344f);
        float charge=GateAt(t,.28f,.38f,.7f,.85f)+GateAt(t,1.05f,1.13f,1.37f,1.64f);
        float arc=Max(bolt,charge*.54f);
        var belt=santa.Belt+Vector3.back*.239f;
        var contact=t<.94f?santa.Right:belt;
        whiskers.SetPositionAndRotation(santa.Face,santa.FaceRot);
        whiskers.localScale=new Vector3(1.35f,1.25f,1)*Max(.001f,charge);
        whiskers.gameObject.SetActive(charge>.023f);
        if(t<.28f){
            float f=StepAt(t,.018f,.273f);
            haze.Dot(contact,.74f,Tint(Lilac,.72f*f));
            for(int k=0;k<21;k++){
                Vector3 d=CircleXY(k*2.4f);
                float r=(1-Repeat(1.49f*t+.618f*k,1))*.325f;
                lines.Line(contact+d*r,contact+d*(r+.062f),.017f,Tint(Ice,f));
            }
        }
        if(arc<.01f)return;
        for(int side=-1;side<=1;side+=2){
            int seed=beat+57*side+169;
            Vector3 hand=(side<0?santa.Left:santa.Right)+Vector3.back*.063f;
            Vector3 boot=(side<0?santa.BootL:santa.BootR)+Vector3.back*.23f;
            Vector3 hip=belt+new Vector3(.365f*side,0,-.058f);
            Vector3 shoulder=santa.Face+new Vector3(.395f*side,-.186f,.036f);
            Vector3 elbow=Vector3.Lerp(hand,shoulder,.48f)+new Vector3(.15f*side,-.128f,0);
            var ink=side<0?Ice:Lilac;
            Discharge(santa.HatTop,shoulder,seed,arc);
            Discharge(shoulder,elbow,seed+1,arc);
            Discharge(elbow,hand,seed+4,arc);
            Discharge(hand,hip,seed+5,arc);
            Discharge(hip,boot,seed+6,arc);
            var earth=new Vector3(boot.x+.28f*side,.021f,boot.z-.24f);
            Discharge(boot,earth,seed+7,bolt);
            for(int j=0;j<5;j++){
                float a=j*1.257f+2.86f*t;
                Discharge(hand,hand+CircleXY(a)*(.109f+.174f*SeedFx(j+seed)),seed+j,arc*.92f);
                Discharge(earth,earth+RadFx(a)*(.31f+.39f*SeedFx(j+46)),seed+j*4,bolt*.89f);
            }
            haze.Dot(earth,.89f,Tint(ink,.72f*bolt),0,.32f);
            haze.Dot(shoulder,.96f,Tint(ink,.39f*arc));
            haze.Dot(hand,.75f,Tint(ink,.67f*arc));
            haze.Dot(boot,.9f,Tint(ink,.61f*arc));
        }
        Discharge(santa.Right+Vector3.back*.13f,belt,beat,bolt);
        Discharge(santa.Left+Vector3.back*.13f,belt,beat+4,bolt);
        for(int k=0;k<42;k++){
            var dir=CircleXY(k*2.4f);
            if(k<12){
                var p=santa.Face+santa.FaceRot*new Vector3((k%2==0?1:-1)*(.31f+.11f*SeedFx(beat+k)),
                    -.22f+.19f*Sin(2.4f*k),-.032f);
                Discharge(p,p+dir*(.09f+.18f*SeedFx(beat+71*k)),beat+4*k,charge*.78f);
            }
            float u=eventAge-.061f*SeedFx(k);if(u<0||u>.32f)continue;
            var end=contact+dir*(u*3.72f+.063f)-Vector3.up*(u*u*4.5f);
            lines.Line(end-dir*.12f,end,.012f,Tint(Amber,1-u/.32f));
            sparks.Dot(end,.067f,Tint(Color.white,1-u/.32f));
        }
    }

    // Build each kernel from a toasted centre and five independently folded
    // petals. Irregular silhouette and occluded amber seams survive tumbling.
    static Mesh Kernel(){
        var m=new NoelCraft();
        for(int k=0;k<6;k++){
            float y=k==0?0:k==5?.86f:k==4?-.72f:.13f;
            Vector3 p=k==0?Vector3.zero:(RadFx(k*2.095f)*Sqrt(1-y*y)+Vector3.up*y)*.51f;
            float r=k==0?.56f:.43f+.15f*SeedFx(k+273);
            var color=k==0?new Color(.85f,.421f,.096f):Color.Lerp(
                new Color(1,.835f,.42f),new Color(1,.996f,.894f),SeedFx(k+35));
            m.Patch(6,4,color,(u,v)=>{
                var n=Globe(u,v);
                float fold=.139f*Sin(5*n.y+3*n.z)*Sin(n.x*6+2*n.z)+.052f*Cos(9*n.z+3*n.y);
                return p+n*(r*(1+fold));
            });
        }
        return m.Finish("Butterfly popcorn");
    }
    static void Marquee(NoelCraft m){
        // Raised enamel cartouche with rolled gold rail and tubular POP type.
        Vector3 Panel(float x,float y,float depth){
            float r=.251f+.1095f*(y+.21f);
            return new Vector3(x,y,-Sqrt(Max(.001f,r*r-x*x))-depth);
        }
        m.Patch(56,5,NoelCraft.gold,(u,v)=>Panel(.222f*v*Cos(2*PI*u),.132f*v*Sin(2*PI*u),.005f));
        m.Patch(56,5,signalRed,(u,v)=>Panel(.208f*v*Cos(2*PI*u),.118f*v*Sin(2*PI*u),.009f));
        for(int s=-1;s<=1;s++){
            int index=s;
            if(index!=0)m.Pipe(9,.013f,unlitWhite,u=>Panel(index*.108f-.03f,u*.108f-.054f,.021f));
            m.Pipe(25,.013f,unlitWhite,u=>{
                float a=2*PI*u;
                return Panel(index*.108f+.033f*Cos(a),index==0?.055f*Sin(a):.025f+.029f*Sin(a),.021f);
            });
        }
        for(int j=-1;j<=1;j++)m.Badge(Panel(.053f*j,.160f,.012f),j==0?.033f:.019f,-1);
    }
    Transform cornBase;
    static Mesh PackedCorn(){
        // A densely packed, darker second layer under the individually moving
        // kernels. The outer layer can be raked away without exposing bare floor.
        var m=new NoelCraft();
        m.Patch(112,45,new Color(.89f,.686f,.337f),(u,v)=>{
            float a=u*PI*2;
            Vector3 d=RadFx(a)*v;
            float h=.929f*(1-Pow(v,1.33f))+.043f*Sin(52*d.x)*Cos(31*d.z);
            return new Vector3(1.355f*d.x,Max(.009f,h),.843f*d.z-.3f);
        });
        for(int k=0;k<462;k++){
            float r=Sqrt((k+.51f)/462),a=PI*(1.019f+Repeat(k*.618034f,1)*.964f);
            float y=1.015f*(1-.972f*Pow(r,1.33f))-.023f+.045f*Signed(9962+k);
            var p=new Vector3(1.398f*r*Cos(a),Max(.048f,y),.898f*r*Sin(a)-.30f);
            for(int j=0;j<4;j++){
                int seed=k*5+j+7622;
                var offset=Globe(.3f*j+SeedFx(seed),.5f+.38f*Signed(seed+1701))*.037f;
                float size=.033f+.026f*SeedFx(seed+733);
                var tint=Color.Lerp(new Color(.91f,.664f,.324f),new Color(.995f,.921f,.631f),SeedFx(seed+263));
                m.Patch(5,3,tint,(u,v)=>p+offset+Globe(u,v)*size);
            }
        }
        return m.Finish("Caramel centres and folded petals");
    }
    void BuildPopcorn(){
        var m=new NoelCraft();
        Lathe(m,unlitWhite,new Vector2(0,-.21f),new Vector2(.25f,-.21f),new Vector2(.296f,.21f),
            new Vector2(.286f,.21f),new Vector2(.237f,-.199f),new Vector2(0,-.199f));
        for(int j=0;j<14;j++){
            float a=j*PI/7;
            m.Patch(6,4,signalRed,(u,v)=>RadFx(a+u*PI/14)*(.251f+.046f*v)+Vector3.up*(v*.42f-.21f));
        }
        Bead(m,.296f,.21f,.014f,unlitWhite);Bead(m,.251f,-.205f,.011f,NoelCraft.gold);
        Bead(m,.293f,.185f,.006f,NoelCraft.gold);Bead(m,.256f,-.179f,.004f,NoelCraft.braid);
        Marquee(m);
        carton=Show("POP • red striped carton",m.Finish("Rolled paper rim"),brassPaint,winterRoots[4]);
        cartonShade=GagShadow("Popcorn shadow",winterRoots[4]);
        var butter=Matter(3);
        cornBase=Show("Packed popcorn",PackedCorn(),butter,winterRoots[4]);
        cornBatch=new Scatter("Hot buttered popcorn",winterRoots[4],Kernel(),butter,scatterShade,642);
    }
    void Popcorn(float t,Nicholas santa){
        float fill=GateAt(t,.51f,.99f,1.64f,1.96f);
        cornBase.gameObject.SetActive(fill>.029f);
        // A second pocket pops beneath the first mound just as he tries
        // to dig free. One timing curve moves the base and exposed kernels.
        float second=GateAt(t,1.104f,1.187f,1.238f,1.442f);
        float slope=fill*(1+.24f*second);
        cornBase.localScale=new Vector3(1,slope,1);
        float lift=StepAt(t,0,.127f);
        float spill=Max(0,t-.424f);
        if(!winterHit){
            spillOrigin=(santa.Left+santa.Right)*.5f+Vector3.back*.096f;
            if(t>.424f)winterHit=true;
        }
        var bucket=spillOrigin+new Vector3(-1.74f*spill,spill*(.68f-6.1f*spill),-.43f*spill);
        bucket.y=Max(.31f,bucket.y);
        carton.SetPositionAndRotation(bucket,Quaternion.Euler(-7+76*spill,31*spill,94*spill));
        carton.localScale=Vector3.one*(lift*(1-StepAt(t,.86f,1.2f)));
        carton.gameObject.SetActive(t<1.21f);
        SetShade(cartonShade,Vector3.back*.38f,4.2f*fill,2.46f*fill);
        for(int j=0;j<193;j++){
            float q=SeedFx(j+153),speed=SeedFx(1458+j);
            float u=t-.386f-(j<43?0:.22f*SeedFx(517+j));
            float size=.043f+.046f*q;
            float a=j*2.39996f;
            Vector3 start=RadFx(a)*(.233f*Sqrt(q))+Vector3.up*(.18f+.085f*(1-q));
            if(u<=0){
                if(j<43)cornBatch.Add(carton.TransformPoint(start),size*lift,j*13,j);continue;
            }
            var p=spillOrigin+start+RadFx(a)*((.7f+SeedFx(j+325)*3.39f)*u);
            float v=j%4==2?-.52f-1.38f*speed:3.18f+3.88f*speed;
            p.y+=u*(v-9.23f*u);
            if(p.y<size){
                float first=(v+Sqrt(v*v+36.92f*(spillOrigin.y+start.y-size)))/18.46f;
                p.y=size+Bounce(u-first,2.18f,18);
            }
            float clearFace=p.z<santa.Face.z?StepAt(((Vector2)(p-santa.Face)).sqrMagnitude,.018f,.087f):1;
            cornBatch.Add(p,size*(1-StepAt(t,1.59f,1.91f))*(.26f+.74f*clearFace),u*577,j);
        }
        if(fill>.001f)for(int j=0;j<361;j++){
            float a=j*2.39996f,r=Sqrt((j+.15f)/361);
            float x=r*Cos(a),z=r*Sin(a);
            float h=1.04f*(1-.96f*Pow(r,1.33f))+.048f*Signed(1622+j);
            float size=.06f+.059f*SeedFx(820+j);
            var p=new Vector3(x*1.44f,Max(.045f,h*slope),z*.92f-.30f);
            // For the visible front slope, carry a scoop of kernels sideways
            // with each mitt, then put it back under gravity.
            Vector3 nearTo=p-(p.x<0?santa.Left:santa.Right);
            float swat=1-StepAt(nearTo.sqrMagnitude,.012f,.183f);
            p.x+=Sign(p.x)*swat*.16f;p.y+=swat*.094f;
            cornBatch.Add(p,size*Min(1,fill*2.73f),j*.46f+fill*93+swat*118,j);
        }
        for(int j=0;j<77;j++){
            float u=t-.86f-.63f*SeedFx(472+j);if(u<0||u>.56f)continue;
            int side=j%2==0?-1:1;
            var p=new Vector3(side*(.27f+u*(.59f+2.74f*SeedFx(762+j))),.79f+
                u*(1.85f+1.79f*SeedFx(j+530)-8.84f*u),-.52f+u*Signed(822+j));
            cornBatch.Add(p,.064f*(1-StepAt(u,.39f,.55f))*fill,u*610,j);
        }
        for(int j=0;j<88;j++){
            float age=t-1.124f-.078f*SeedFx(821+j);
            if(age<=0||age>.746f)continue;
            float a=j*2.4f,side=j%2==0?-1:1;
            var p=RadFx(a)*(.203f+age*(.91f+1.39f*SeedFx(j+26)));
            p.y=.942f+age*(3.15f+4.62f*SeedFx(497+j)-9.78f*age);
            p.z-=.41f;
            p.x+=side*age*.49f;
            p.y=Max(.04f,p.y);
            float clearance=StepAt(((Vector2)(p-santa.Face)).sqrMagnitude,.024f,.074f);
            cornBatch.Add(p,(.049f+.051f*SeedFx(j+89))*clearance*fill,age*553,j);
        }
        cornBatch.Submit();
    }
    void BuildRoll(){
        var m=new NoelCraft();
        m.Patch(72,36,Color.white,(u,v)=>{
            var n=Globe(u,v);
            return n*(.98f+.028f*Sin(n.y*13+3*n.x)*Cos(n.z*12)+.02f*Sin(n.z*24+n.y*7)*Cos(17*n.x));
        });
        for(int j=0;j<203;j++){
            float a=2.39996f*j,y=(j+.5f)*2/203-1,r=.038f+.119f*Pow(SeedFx(720+j),2);
            Vector3 axis=RadFx(a)*Sqrt(1-y*y)+Vector3.up*y;
            var tint=Color.Lerp(new Color(.756f,.852f,.97f),Color.white,SeedFx(823+j));
            m.Patch(10,6,tint,(u,v)=>{
                var n=Globe(u,v);
                return axis*(.978f-.56f*r)+n*(r*(.98f+.17f*Cos(5*n.z-2*n.x)*Sin(7*n.y)));
            });
        }
        driftBall=Show("Giant packed snowball",m.Finish("Packed sphere"),snowCrustMat,winterRoots[5]);
        ballShade=GagShadow("Rolling shadow",winterRoots[5]);
    }
    static Vector3 Roller(float a){
        Vector3 p=Nicholas.RollCenter(a);
        if(a<.42f){
            float u=a/.42f;
            p.x=-3.51f*(1-u);p.y=.823f+.177f*StepAt(u,.84f,1);
            p.z+=.53f*(1-u);
        }
        return p;
    }
    void BigRoll(float t,Nicholas santa){
        var p=Roller(t);
        float spin=t<.42f?-(t-.42f)*591:Nicholas.RollAngle(t);
        float capture=StepAt(t,.342f,.542f);
        float breakUp=StepAt(t,1.44f,1.519f);
        driftBall.gameObject.SetActive(t<1.519f);
        driftBall.SetPositionAndRotation(p,Quaternion.Euler(0,-8*Sin(4*t),spin));
        float r=(.798f+.08f*capture)*(1-breakUp);
        // Scale equally in the plane of the roll so the tread stays in
        // contact with the ground as the centre climbs over the trapped boots.
        float tread=Lerp(r,p.y*(1-breakUp),.73f*capture);
        driftBall.localScale=new Vector3(tread,tread,r*.947f);
        SetShade(ballShade,p,3.07f*(1-breakUp),2.47f*(1-breakUp));
        if(t>=.416f&&!winterHit){
            GroundHit(p,1);Burst(p+Vector3.back*.33f,Color.white,65,1.37f);winterHit=true;
        }
        if(t>1.46f&&t<1.86f){
            var center=Roller(1.44f);center.y=0;
            float front=(t-1.46f)/.4f;
            for(int k=0;k<133;k++){
                var p0=center+RadFx(k*2.4f)*(.37f+front*(1.85f+SeedFx(k)));
                p0.y=.055f+front*(1-front)*1.32f*SeedFx(k+154);
                snowBatch.Add(p0,(.019f+.069f*SeedFx(k+75))*(1-front),t*379,k);
                haze.Dot(p0,.27f+.53f*front,Tint(Color.white,.32f*(1-front)));
            }
        }
        for(int j=0;j<124;j++){
            float born=.11f+1.29f*SeedFx(j+19);
            float age=t-born;if(age<0||age>.62f)continue;
            Vector3 center=Roller(born);
            var chip=center+RadFx(j*2.4f)*(.53f+age*1.62f);
            float size=.014f+.047f*SeedFx(73+j);
            chip.y=size+Bounce(age,1.73f+2.17f*SeedFx(137+j),16);
            snowBatch.Add(chip,size*(1-StepAt(age,.33f,.62f)),age*434,j);
            haze.Dot(chip,.42f,Tint(Color.white,.29f*(1-age/.62f)));
        }
        float u=t-1.44f;
        if(u>=0)for(int j=0;j<233;j++){
            float a=2.39996f*j,q=SeedFx(422+j),y=Signed(j+276);
            Vector3 ray=RadFx(a)*Sqrt(1-y*y)+Vector3.up*y;
            var chip=Roller(1.44f)+ray*(.17f+.57f*q+(.8f+3.94f*SeedFx(j+353))*u);
            chip.y+=u*(1.34f-10.82f*u);
            float size=(.029f+.187f*Pow(SeedFx(159+j),3))*(1-StepAt(u,.36f,.692f));
            if(chip.y<size)chip.y=size+Bounce(Max(0,u-.254f),1.16f,17);
            if(chip.z<santa.Face.z)size*=Lerp(.18f,1,StepAt(((Vector2)(chip-santa.Face)).sqrMagnitude,.045f,.194f));
            snowBatch.Add(chip,size,614*u,j);
            if(j%2==0)haze.Dot(chip,.52f+.54f*u,Tint(new Color(.8f,.94f,1),.35f*(1-StepAt(u,.047f,.45f))));
        }
        ClingingSnow(t-1.42f,santa,.72f);
        snowBatch.Submit();
    }

    void BuildPond(){
        pondSurface=Mat("FaultLine",Color.white);
        pondSurface.SetTexture("_Grain",frostNoise);
        pondSurface.SetFloat("_Polish",1);
        slipIce=Show("Flash freeze",Surface(1,1,(u,v)=>new Vector3(2*u-1,-.002f,2*v-1)),pondSurface,winterRoots[6]);
        brakeDeer=Model("Reindeer",1);
        brakeDeer.SetParent(winterRoots[6],false);
        hoofPrint=GagShadow("Grounded hooves",winterRoots[6]);
    }
    readonly Vector3[,] scratches=new Vector3[2,100];
    readonly int[] scratchCount=new int[2];
    void Skid(float t,Nicholas santa){
        float freeze=GateAt(t,.053f,.417f,1.67f,2.11f);
        Shader.SetGlobalFloat("_PlazaRime",freeze);
        float engage=GateAt(t,.14f,1.187f,1.848f,2.12f);
        float check=GateAt(t,1.291f,1.427f,1.446f,1.689f);
        Vector3 stop=new Vector3(1.02f+.042f*check,0,.08f+.046f*check);
        // Match the path and scale of the ordinary plaza deer at both cuts.
        var p=Vector3.Lerp(deer.position,stop,engage);
        p.x+=.69f*Sin(engage*PI);
        var facing=Quaternion.Slerp(deer.rotation,Quaternion.Euler(0,-175-4*check,0),engage);
        brakeDeer.SetPositionAndRotation(p,facing);
        float height=Lerp(.86f,1.56f,engage);
        brakeDeer.localScale=Vector3.one*height;
        SetShade(hoofPrint,p,1.13f*height,1.79f*height);
        hoofPrint.localRotation=facing*Quaternion.Euler(90,0,0);
        if(engage>.57f)foreach(var prop in stock)Nudge(prop,p,.31f,Min(.05f,Time.deltaTime));
        if(!winterHit&&t>=1.32f){
            Burst(new Vector3(.76f,.736f,-.35f),Ice,36,1.21f);GroundHit(p,.66f);winterHit=true;
        }
        slipIce.gameObject.SetActive(freeze>.004f);
        slipIce.localScale=new Vector3(5.81f,1,5.28f);
        pondSurface.mainTexture=backdrop.mainTexture;
        pondSurface.SetFloat("_Aspect",cam.aspect);
        pondSurface.SetFloat("_Open",StepAt(t,.055f,.706f));
        slipIce.position=new Vector3(.08f,0,-.071f);
        pondSurface.SetColor("_Tint",Tint(Color.white,freeze));
        for(int j=0;j<219;j++){
            float a=2.4f*j,q=SeedFx(661+j),d=Sqrt(SeedFx(j+490));
            float x=3.65f*d*Cos(a),z=(Sin(a)>0?5.4f:2.68f)*d*Sin(a);
            var point=new Vector3(x,.013f,z);
            float age=t-.107f-.431f*d,life=GateAt(age,0,.078f,.117f,.39f);
            if(life<.002f)continue;
            float r=(.011f+.042f*q)*life;
            hailBatch.Add(point,r,27*j,j);
            if(j%3==0)stars.Dot(point,r*5,Tint(Ice,life*(.46f+.43f*Sin(26*t+j))));
            for(int arm=0;arm<6;arm++){
                var axis=RadFx(a+arm*PI/3);
                lines.Line(point,point+axis*(life*(.09f+q*.19f)),.013f,Tint(Color.white,.82f*life));
            }
        }
        // Trace each outsole separately. Break the scratch at airborne steps
        // rather than drawing a circle around the turning actor.
        for(int j=0;j<2;j++){
            int side=j*2-1;
            Vector3 boot=j==0?santa.BootL:santa.BootR;
            float skid=GateAt(t,.184f,.28f,1.26f,1.426f);
            int n=scratchCount[j];
            if(skid>.05f&&n<100){
                float a=2*PI*StepAt(t,.36f,1.22f)-.56f*StepAt(t,1.09f,1.36f);
                Vector3 stamp=new Vector3(boot.x-.108f*Sin(a),boot.y,boot.z-.108f*Cos(a));
                if(n==0||(stamp-scratches[j,n-1]).sqrMagnitude>.00085f){
                    scratches[j,n++]=stamp;scratchCount[j]=n;
                }
            }
            for(int k=1;k<n;k++){
                Vector3 from=scratches[j,k-1],to=scratches[j,k];
                float force=freeze*(1-StepAt(Max(from.y,to.y),.238f,.36f));
                if(force<.01f||(to-from).sqrMagnitude>.14f)continue;
                from.y=to.y=.017f;
                lines.Line(from,to,.013f,Tint(new Color(.74f,.88f,1),.69f*force));
            }
            skid*=1-StepAt(boot.y,.29f,.48f);
            if(skid<.01f)continue;
            for(int k=0;k<45;k++){
                float u=Repeat(t+SeedFx(k+961),.298f);
                var chip=new Vector3(boot.x+side*u*(1.51f+1.48f*SeedFx(k+560)),
                    .026f+Bounce(u,1+1.65f*SeedFx(k+24),17),boot.z-.176f+u*Signed(k+75)*1.42f);
                float force=skid*(1-u/.298f);
                hailBatch.Add(chip,.034f*force,u*534,k);
                if(k%2==0)sparks.Dot(chip,.119f,Tint(Color.white,force));
            }
        }
        hailBatch.Submit();
    }
}
}
