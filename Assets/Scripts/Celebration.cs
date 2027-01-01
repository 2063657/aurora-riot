using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // A single mesh for each moving piece. Vertex alpha separates paper, velvet
    // and metal so the parcels can share geometry with different wrapping dyes.
    sealed class NoelCraft {
        readonly List<Vector3> pts=new List<Vector3>();
        readonly List<Color> color=new List<Color>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int> indices=new List<int>();
        public static readonly Color gold=new Color(1,.63f,.119f,1);
        public static readonly Color braid=new Color(1,.856f,.414f,1);
        public static readonly Color dark=new Color(.41f,.132f,.018f,1);
        public static readonly Color paper=new Color(1,1,1,0);
        public static readonly Color ruby=new Color(.61f,.016f,.048f,.25f);
        public static readonly Color lining=new Color(.243f,.012f,.04f,.25f);
        public Mesh Finish(string label){
            var m=new Mesh{name=label};
            m.SetVertices(pts);m.SetUVs(0,uv);m.SetColors(color);
            m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }
        public void Patch(int nx,int ny,Color c,System.Func<float,float,Vector3> f){
            for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++){
                float u=x/(float)nx,v=y/(float)ny;
                int i=pts.Count;
                pts.Add(f(u,v));color.Add(c);uv.Add(new Vector2(u,v));
                if(x==nx||y==ny)continue;
                indices.Add(i);indices.Add(i+1);indices.Add(i+nx+1);
                indices.Add(i+1);indices.Add(i+nx+2);indices.Add(i+nx+1);
            }
        }
        // Successive rounded-rectangle contours can fold back down the inside
        // of the box. Unlike a solid prop this leaves an actual velvet cavity.
        public void Rim(Color c,params Vector3[] path){
            Patch(24,path.Length-1,c,(u,v)=>{
                Vector3 ring=path[RoundToInt(v*(path.Length-1))];
                int i=RoundToInt(u*24)%24,corner=i/6;
                float a=(corner+(i%6)/5f)*PI*.5f;
                float r=Min(.038f,Min(ring.x,ring.z));
                return new Vector3((corner==0||corner==3?1:-1)*(ring.x-r)+r*Cos(a),
                    ring.y,(corner<=1?1:-1)*(ring.z-r)+r*Sin(a));
            });
        }
        public void Pipe(int n,float r,Color c,System.Func<float,Vector3> path){
            Patch(8,n,c,(u,v)=>{
                var dir=(path(Min(1,v+.001f))-path(Max(0,v-.001f))).normalized;
                Vector3 a=Vector3.Cross(dir,Vector3.forward).normalized;
                if(a.sqrMagnitude<.001f)a=Vector3.right;
                var b=Vector3.Cross(dir,a);
                return path(v)+r*(a*Cos(u*2*PI)+b*Sin(u*2*PI));
            });
        }
        public void Badge(Vector3 center,float r,int face){
            Patch(10,1,braid,(u,v)=>{
                float a=u*PI*2;
                float w=(RoundToInt(u*10)%2==0?1:.48f)*v;
                return center+r*new Vector3(w*Sin(a),w*Cos(a),face*.25f*(1-v));
            });
        }
        public void Silk(int n,System.Func<float,float,Vector3> f){
            Patch(8,n,gold,f);
            for(int k=-1;k<=1;k+=2){
                float edge=k<0?.047f:.953f;
                Patch(1,n,braid,(u,v)=>{
                    float x=edge+.026f*(u-.5f);
                    var tang=f(x,Min(1,v+.001f))-f(x,Max(0,v-.001f));
                    return f(x,v)+.0017f*Vector3.Cross(tang,f(x+.005f,v)-f(x-.005f,v)).normalized;
                });
            }
        }
        public static Mesh Case(){
            var m=new NoelCraft();
            m.Rim(paper,new Vector3(0,.001f,0),new Vector3(.474f,.001f,.312f),
                new Vector3(.494f,.021f,.332f),new Vector3(.494f,.542f,.332f),
                new Vector3(.483f,.553f,.322f));
            m.Rim(gold,new Vector3(.495f,.532f,.333f),new Vector3(.496f,.55f,.334f),
                new Vector3(.482f,.561f,.32f),new Vector3(.451f,.561f,.29f));
            m.Rim(lining,new Vector3(.451f,.561f,.29f),new Vector3(.447f,.072f,.286f),new Vector3(0,.072f,0));
            m.Rim(gold,new Vector3(.495f,.028f,.333f),new Vector3(.496f,.046f,.334f));
            for(int s=-1;s<=1;s+=2){
                int side=s;
                m.Silk(5,(u,v)=>new Vector3((u-.5f)*.189f,.55f*v,side*(.335f+.006f*Sin(u*PI))));
                m.Silk(5,(u,v)=>new Vector3(side*(.498f+.006f*Sin(u*PI)),.55f*v,(u-.5f)*.161f));
                for(int k=0;k<8;k++){
                    float x=(k/4==0?-1:1)*(.171f+.077f*(k%4));
                    m.Badge(new Vector3(x,.135f+.174f*(k%2),side*.334f),k%3==0?.042f:.021f,side);
                    m.Badge(new Vector3(x,.431f-.176f*(k%2),side*.334f),.013f,side);
                }
            }
            return m.Finish("Parcel • embossed star velvet lining");
        }
        public static Mesh Cover(){
            var m=new NoelCraft();
            m.Rim(gold,new Vector3(0,.547f,0),new Vector3(.51f,.547f,.342f),new Vector3(.527f,.564f,.36f));
            m.Rim(paper,new Vector3(.527f,.564f,.36f),new Vector3(.527f,.672f,.36f),
                new Vector3(.511f,.688f,.344f),new Vector3(0,.688f,0));
            m.Rim(braid,new Vector3(.528f,.65f,.361f),new Vector3(.528f,.661f,.361f));
            m.Silk(10,(u,v)=>new Vector3((u-.5f)*.19f,.692f+.006f*Sin(u*PI),(v-.5f)*.717f));
            m.Silk(10,(u,v)=>new Vector3((v-.5f)*1.05f,.704f+.006f*Sin(u*PI),(u-.5f)*.16f));
            for(int s=-1;s<=1;s+=2){
                int side=s;
                m.Silk(3,(u,v)=>new Vector3((u-.5f)*.189f,.546f+.149f*v,side*(.362f+.005f*Sin(u*PI))));
                m.Silk(3,(u,v)=>new Vector3(side*(.528f+.004f*Sin(u*PI)),.545f+.16f*v,(u-.5f)*.16f));
                // A full return loop and a forked, curling tail on each side.
                m.Silk(35,(u,v)=>{
                    float a=v*PI*2,w=(u-.5f)*(.196f+.061f*Sin(PI*v)),b=1-Cos(a);
                    return new Vector3(side*(.036f+.182f*b+w*.34f*Sin(a)),.774f+.069f*b+.11f*Sin(a)+.018f*Sin(PI*u),
                        w*Cos(.66f*a)+.082f*Sin(a)+side*.046f*b);
                });
                m.Silk(21,(u,v)=>{
                    float w=u-.5f,f=v*(.93f+.18f*Abs(w)),q=SmoothStep(0,1,(f-.54f)*2.22f);
                    return new Vector3(side*(.03f+.338f*f+.159f*w+.047f*Sin(f*6)),
                        .751f+.029f*Sin(f*6)-.36f*q+.022f*Sin(u*PI),-.065f-.41f*f+.038f*Cos(7*f)+w*.06f);
                });
            }
            m.Patch(24,12,gold,(u,v)=>new Vector3(.106f*Cos(u*2*PI)*Sin(v*PI),.817f+.088f*Cos(v*PI),-.045f+.116f*Sin(v*PI)*Sin(u*2*PI)));
            return m.Finish("Parcel • gilded lid and silk bow");
        }
        // Build the open coach as a curved hull with rolled edges. Its two
        // runners curl back under the prow, each held on a pair of braces.
        static Vector3 CoachSide(float u,float v,int side){
            float back=Pow(1-u,4),nose=Pow(u,5);
            float drop=.078f*back+.06f*nose;
            float lip=.655f+.38f*back+.14f*nose+.066f*Cos(2*PI*u);
            return new Vector3((u-.5f)*(1.04f+.4f*v)+.082f*nose,
                Lerp(.225f+drop,lip,v),side*(.24f+.066f*Sin(PI*u)+.055f*Sin(v*PI*.77f)));
        }
        public static Mesh Sleigh(){
            var m=new NoelCraft();
            m.Patch(28,4,lining,(u,v)=>Vector3.Lerp(CoachSide(u,0,-1),CoachSide(u,0,1),v));
            for(int k=-1;k<=1;k+=2){
                int s=k;
                m.Patch(36,10,ruby,(u,v)=>CoachSide(u,v,s));
                float e=s<0?0:1;
                m.Patch(10,12,ruby,(u,v)=>Vector3.Lerp(CoachSide(e,v,-1),CoachSide(e,v,1),u));
                m.Pipe(12,.035f,braid,u=>Vector3.Lerp(CoachSide(e,1,-1),CoachSide(e,1,1),u));
                m.Pipe(44,.038f,gold,u=>CoachSide(u,1,s));
                m.Pipe(44,.022f,braid,u=>CoachSide(u,.82f,s));
                m.Pipe(44,.025f,gold,u=>CoachSide(u,.05f,s));
                m.Pipe(26,.022f,gold,u=>CoachSide(e,u,s));
                m.Badge(new Vector3(0,.397f,s*.372f),.141f,s);
                for(int j=0;j<2;j++){
                    int a=j*2-1;
                    m.Pipe(26,.011f,braid,u=>CoachSide(.5f+a*(.12f+.32f*u),.38f+.19f*Sin(2*PI*u),s)+Vector3.forward*(s*.014f));
                    m.Pipe(16,.026f,gold,u=>new Vector3(a*(.385f-.089f*Sin(u*PI)),.047f+.24f*u,.246f*s));
                }
                m.Pipe(24,.036f,gold,u=>new Vector3(-.78f+1.46f*u,.043f+.095f*Pow(1-u,12),s*.246f));
                m.Pipe(38,.035f,gold,u=>{
                    float a=u*PI*1.68f;
                    return new Vector3(.68f+(.225f-.1f*u)*Sin(a),.241f-(.198f-.102f*u)*Cos(a),s*.246f);
                });
                m.Pipe(12,.024f,braid,u=>new Vector3(.77f,.75f+.15f*u,s*.31f));
                m.Patch(14,9,braid,(u,v)=>new Vector3(.77f+.061f*Cos(u*PI*2)*Sin(v*PI),
                    .901f+.064f*Cos(v*PI),s*.31f+.061f*Sin(u*PI*2)*Sin(v*PI)));
            }
            return m.Finish("Solstice • lacquer coach and scrolled runners");
        }
    }

    sealed class NoelParcel {
        public readonly Transform root,lid,cover;
        public Transform shade;
        public PresentModel surprise;
        public NoelParcel(Mesh box,Mesh top,Material fabric,Transform parent){
            root=Show("Ribboned present",box,fabric,parent);
            lid=new GameObject("Brass hinge").transform;lid.SetParent(root,false);
            lid.localPosition=new Vector3(.496f,.547f,0);
            cover=Show("Satin bow",top,fabric,lid);cover.localPosition=-lid.localPosition;
        }
        public void FoldBack(float phase){
            // Tuck the lids behind their own boxes to free both sides.
            float u=SmoothStep(0,1,phase);
            lid.localPosition=new Vector3(0,.547f,.331f);
            cover.localPosition=-lid.localPosition;
            lid.localPosition+=Vector3.up*(.11f*Sin(PI*u));
            lid.localRotation=Quaternion.Euler(216*u,0,0);
            lid.localScale=Vector3.one*(1-.995f*SmoothStep(0,1,(u-.41f)/.59f));
        }
        public void Open(float phase,int side){
            float u=Clamp01(phase);
            lid.localPosition=new Vector3(.496f*side,.547f,0);
            cover.localPosition=-lid.localPosition;
            lid.localPosition+=Vector3.up*(.51f*Sin(PI*u));
            lid.localRotation=Quaternion.AngleAxis(-side*(118*SmoothStep(0,1,u)+16*Sin(PI*u)),Vector3.forward);
        }
    }

    Transform festivities,procession,coach;
    readonly Transform[] flyers=new Transform[2];
    readonly Material[] coats=new Material[2];
    readonly NoelParcel[] deliveries=new NoelParcel[6];
    // Secondary parcels share both meshes and dyes with the featured boxes.
    readonly NoelParcel[] giftRain=new NoelParcel[18];
    NoelParcel favour,superBox;
    readonly NoelParcel[] fan=new NoelParcel[5];
    int fanSize,nextToken;
    public int PrizeId=>(int)favour.surprise.kind;
    public static Vector2 FanSeat(int i,int n){
        // Lower corners sit below the face; the centre box anchors the arc.
        float x=n==1?0:(2f*i/(n-1)-1);
        return new Vector2(.5f+x*(n==2?.213f:.378f),.723f-.17f*x*x);
    }
    void FanFrame(float age,Nicholas santa){
        for(int i=0;i<fanSize;i++){
            var box=fan[i];
            float t=age-.19f-.105f*i;
            box.root.gameObject.SetActive(t>=0);
            if(t<0)continue;
            var seat=FanSeat(i,fanSize);
            float depth=3.38f+.34f*Abs(seat.x-.5f);
            float u=SmoothStep(0,1,t/.57f),flash=age-.83f-.2f*i;
            float scale=NoelHeight(depth)*Min(cam.aspect*(fanSize==5?.166f:.194f),.127f);
            var at=NoelScreen(seat.x,seat.y+.004f*Sin(5*t),depth);
            var origin=seat.x<.5f?santa.Left:santa.Right;
            var point=Vector3.Lerp(origin,at,u)+Vector3.up*.28f*Sin(PI*u);
            float close=SmoothStep(0,1,(age-Applause.Shared+.33f)/.33f);
            var rot=cam.transform.rotation*Quaternion.Euler(11,17*(seat.x-.5f)+5*Sin(3*t),22*(1-u)*Sin(i+5*t));
            box.root.SetPositionAndRotation(point-rot*Vector3.up*(.27f*scale)+Vector3.up*.43f*close,rot);
            box.root.localScale=Vector3.one*(scale*SmoothStep(.14f,1,u)*(1-.999f*close));
            box.FoldBack(flash/.26f);
            PresentToViewer(box,flash,1.08f);
            if(flash>=0&&flash<.38f)stars.Dot(point,scale*1.32f,Tint(Amber,1-flash/.38f),t);
        }
    }
    Material personalWrapping;
    Brush sequins;
    int celebrationTier;
    float celebrationStart;
    static readonly Color[] joyPalette={
        new Color(.70f,.013f,.047f),new Color(.016f,.52f,.35f),
        new Color(.062f,.246f,.73f), new Color(.79f,.098f,.325f),
        new Color(.042f,.58f,.81f),new Color(.429f,.104f,.753f)
    };
    static Transform Sprig(string name,Transform parent){
        var x=new GameObject(name).transform;x.SetParent(parent,false);return x;
    }
    void SetupCelebration(){
        festivities=Sprig("Northlight celebrations",null);
        var box=NoelCraft.Case();var lid=NoelCraft.Cover();
        var dyes=new Material[joyPalette.Length];
        var shade=Mat("Shade",new Color(.023f,.016f,.082f,.92f));shade.mainTexture=Glow(12);
        for(int i=0;i<deliveries.Length;i++){
            dyes[i]=Mat("NoelFoil",joyPalette[i]);
            var item=deliveries[i]=new NoelParcel(box,lid,dyes[i],festivities);
            item.shade=Quad("Contact • parcel",shade);item.shade.SetParent(festivities,false);
            item.shade.localRotation=Quaternion.Euler(90,0,0);
        }
        for(int i=0;i<giftRain.Length;i++)
            giftRain[i]=new NoelParcel(box,lid,dyes[(i*5+3)%dyes.Length],festivities);
        personalWrapping=new Material(dyes[1]);
        favour=new NoelParcel(box,lid,personalWrapping,festivities);
        for(int j=0;j<fan.Length;j++)fan[j]=new NoelParcel(box,lid,dyes[1+j],festivities);
        superBox=new NoelParcel(box,lid,dyes[2],festivities);
        BuildBalloons();
        StockGifts();
        procession=Sprig("The midnight mail",festivities);
        coach=Show("The gilded sleigh",NoelCraft.Sleigh(),dyes[0],procession);
        for(int j=0;j<4;j++){
            var parcel=new NoelParcel(box,lid,dyes[1+j],coach);
            parcel.root.localScale=Vector3.one*(j==3?.309f:.401f);
            parcel.root.localRotation=Quaternion.Euler(0,12*j-19,j==0?14:j==3?-9:-4);
            parcel.root.localPosition=new Vector3(j==3?-.13f:(j-1)*.36f,j==3?.94f:.579f,.06f*Sin(j*3));
        }
        for(int j=0;j<flyers.Length;j++){
            Transform rig=flyers[j]=Sprig("Flying harness",procession);
            var animal=Model("Reindeer",1);
            animal.SetParent(rig,false);
            var coat=coats[j]=Mat("NoelTeam",Color.white);
            coat.mainTexture=Resources.Load<Texture2D>("Reindeer_albedo");
            var renderers=animal.GetComponentsInChildren<Renderer>();
            var previous=renderers[0].sharedMaterial;
            foreach(var r in renderers)r.sharedMaterial=coat;
            Object.Destroy(previous);
        }
        sequins=new Brush(Tex(16,32,(x,y)=>new Color(1,.92f+.08f*y,.82f+.18f*x,
            Clamp01(22*Min(Min(x,1-x),Min(y,1-y))))),1250,"Foil showers");
        ClearCelebration();
    }
    public void Celebrate(float t,int tier,int people=1){
        if(tier<1||tier>3)return;
        celebrationTier=tier;celebrationStart=t;
        if(tier!=2){
            int colour=Random.Range(0,4);
            personalWrapping.SetColor("_Tint",joyPalette[colour<2?colour+1:colour+2]);
        }
        paperSeed=(paperSeed+941)%8191;
        scatterLatched=false;lastParty=-1;
        fanSize=tier==1&&people>1?people:0;
        foreach(var item in fan)item.root.gameObject.SetActive(false);
        if(Theme=="moon"){
            if(tier!=2){
                manifest=nextToken;
                nextToken=(nextToken+Max(1,fanSize))%souvenirs.Length;
            }
        }else ChooseGifts(tier);
        festivities.gameObject.SetActive(true);
    }
    public void ClearCelebration(){
        SupplyMode(false);
        celebrationTier=0;
        festivities.gameObject.SetActive(false);
        Shader.SetGlobalVector("_Noel",Vector4.zero);
        Shader.SetGlobalVector("_Salvo",Vector4.zero);
        sequins.Flush();
    }
    float NoelHeight(float depth)=>2*depth*Tan(.5f*cam.fieldOfView*Deg2Rad);
    Vector3 NoelScreen(float x,float y,float depth)=>cam.ViewportToWorldPoint(new Vector3(x,1-y,depth));
    Vector3 TreeTip(int side){
        bool wideView=cam.aspect>1;
        return village.TransformPoint(new Vector3(side*(.5f-(wideView?494f/1672:36f/992)),
            .5f-(wideView?370f/941:558f/1586),0));
    }
    void CelebrationFrame(float t,Nicholas santa){
        if(celebrationTier==0)return;
        float age=t-celebrationStart;
        bool both=celebrationTier==3,global=celebrationTier!=1;
        float show=age-(both?.75f:0);
        if(age<0||(global?show>=Applause.Gala:age>=(fanSize>0?Applause.Shared:Applause.Single))){ClearCelebration();return;}
        SupplyMode(Theme=="moon");
        if(lunarDelivery){
            if(global)LunarStation(show,santa);
            if(!global||both)DeliverMoonBoxes(age,santa);
            lastParty=show;
            return;
        }
        bool chosen=fanSize==0&&celebrationTier!=2&&age<(both?2.01f:Applause.Single);
        favour.root.gameObject.SetActive(chosen&&age>.23f);
        if(chosen)Present(age,both,santa);else if(fanSize>0)FanFrame(age,santa);
        bool flight=global&&show>=0&&show<2.01f;
        procession.gameObject.SetActive(flight);
        if(flight)MidnightMail(.75f+show*.925f);
        ParcelShower(show,global,santa);
        if(global && show>1 && show<3.6f){
            for(int k=0;k<57;k++){
                float start=1.07f+k*.013f,u=(show-start)/1.27f;
                if(u<0||u>1)continue;
                Vector3 p=MailPosition(.75f+start*.925f)+new Vector3(.54f*Sin(k*19)*u,-3.67f*u*u,-.73f*u);
                float f=Sin(u*PI);
                stars.Dot(p,.23f*f,Tint(k%2==0?Amber:ivorySpark,f),k+u*7);
                sequins.Dot(p+Vector3.right*.11f,.104f*f,joyPalette[k%6],u*9+k,.54f);
            }
        }
        for(int i=0;i<deliveries.Length;i++){
            float launch=2.045f+i*.083f;
            bool drop=global&&show>launch&&show<7.25f;
            var item=deliveries[i];
            item.root.gameObject.SetActive(drop);item.shade.gameObject.SetActive(false);
            if(drop)Delivery(item,i,show,launch);
        }
        if(global)Illuminate(show,both,santa);
        else Shader.SetGlobalVector("_Noel",Vector4.zero);
        if(!global||show<0)Shader.SetGlobalVector("_Salvo",Vector4.zero);
        sequins.Flush();
    }

    float lastParty;
    bool scatterLatched;
    readonly Vector3[] caught=new Vector3[6];
    void ParcelShower(float t,bool global,Nicholas santa){
        bool live=global&&t>=0;
        superBox.root.gameObject.SetActive(live&&t>.93f&&t<2.93f);
        balloonRig.gameObject.SetActive(live);
        if(live){
            float fall=InverseLerp(.94f,1.62f,t),after=Max(0,t-1.62f);
            float shrink=1-StepAt(t,2.32f,2.91f);
            var from=MailPosition(.75f+.94f*.925f)+P(-.73f,-.27f,0);
            var at=Vector3.Lerp(from,P(0,.012f,-.69f),fall*fall);
            at.y+=.14f*Abs(Sin(17*after))*Exp(-6*after);
            superBox.root.SetPositionAndRotation(at,Quaternion.Euler(12*(1-fall),-16+29*(1-fall),-16*(1-fall)+5*Sin(t*55)*GateAt(t,1.65f,1.83f,2,2.09f)));
            superBox.root.localScale=Vector3.one*(shrink*Lerp(.62f,1.34f,fall));
            superBox.FoldBack(InverseLerp(1.97f,2.29f,t));
            if(lastParty<1.62f&&t>=1.62f)Burst(at+Vector3.up*.08f,Color.white,156,3.8f);
            Unwrap(P(0,.79f,-.7f),t-2.04f,.85f,4,true);
            Finale(t);
        }
        float fade=1-StepAt(t,8.24f,8.96f);
        for(int i=0;i<giftRain.Length;i++){
            var root=giftRain[i].root;
            float rnd=SeedFx(411+i),side=i%2==0?-1:1;
            bool held=i<6;
            float start=held?Nicholas.CatchAt(i)-1.12f:2.055f+.039f*(i-6);
            float u=t-start;
            root.gameObject.SetActive(live&&u>=0);
            if(!live||u<0)continue;
            float size=held?.344f:.239f+.106f*rnd;
            Vector3 end=held?P(side*(.175f+.031f*(i/2)),.016f+.289f*(i/2),-.79f):P(side*(.71f+.58f*rnd),.016f,.37f+.37f*Sin(i));
            float flight=held?1.12f:1.17f+.61f*rnd;
            float f=Clamp01(u/flight),tail=Max(0,u-flight);
            Vector3 target=end;
            if(held){
                // Land one pair at a time, riding the measured wrist rather
                // than an idealised pose. Cache release positions before the fall.
                if(!scatterLatched){
                    Vector3 hand=side<0?santa.Left:santa.Right;
                    caught[i]=hand+P(-side*.069f,.075f+.252f*(i/2),-.144f);
                }
                target=caught[i];
            }
            Vector3 p=Vector3.Lerp(P(side*.16f,.65f,-.55f),target,f);
            p.y+=4*f*(1-f)*(held?2.63f:2.21f+rnd);
            p.x+=side*Sin(PI*f)*(.47f+.42f*rnd);
            float roll=side*(327*(1-f)+15*rnd);
            if(held&&t>=5.9f){
                float s=Clamp01((t-5.9f)/(.54f+.21f*rnd));
                p=Vector3.Lerp(target,end,s);
                p.y+=4*s*(1-s)*(.16f+.34f*rnd);
                p.x+=side*.36f*Sin(PI*s);roll+=side*354*s;
                tail=Max(0,t-6.44f-.21f*rnd);
            }
            if(!held||t>=5.9f)p.y+=.153f*Abs(Sin(tail*17))*Exp(-tail*5);
            if(i==6||i==7){
                float pickup=StepAt(t,6.84f,7.24f);
                p=Vector3.Lerp(p,(i==6?penguin:cub).Pickup-Vector3.up*.09f-Vector3.forward*.118f,pickup);
                roll+=side*16*pickup;
            }
            root.SetPositionAndRotation(p,Quaternion.Euler(22*Sin(PI*f),17*side+240*(1-f),roll));
            root.localScale=Vector3.one*(size*fade*StepAt(u,0,.11f));
            if(f<1)stars.Dot(p,.18f,Tint(Amber,Sin(PI*f)),i+t*4);
        }
        if(t>=5.9f)scatterLatched=true;
        lastParty=t;
    }

    // A common burst rig for the foreground box and the smaller presents.
    // Each flake slows in the air, changes apparent width as it turns and falls.
    void Unwrap(Vector3 source,float elapsed,float radius,int seed,bool large){
        if(elapsed<0||elapsed>1.47f)return;
        float flash=Exp(-7.6f*elapsed);
        haze.Dot(source,radius*1.86f,Tint(Amber,.69f*flash+.14f*Clamp01(1-elapsed)));
        stars.Dot(source,radius*1.19f,Tint(ivorySpark,flash),elapsed);
        int amount=large?110:19;
        for(int j=0;j<amount;j++){
            int k=seed*97+j;
            float a=elapsed-.081f*Repeat(.4852f*k,1);
            if(a<=0)continue;
            float random=Repeat(.61803f*k,1),q=a/(large?.73f:.64f);
            if(q>1)continue;
            float side=(k%2==0?-1:1);
            float x=side*(.25f+1.67f*Repeat(k*.739f,1))*(1-Exp(-4*q));
            float y=q*(2.45f+3.13f*random-q*4.04f);
            float z=.67f*Sin(k*5.37f)*q;
            var p=source+radius*new Vector3(x+.064f*Sin(k+15*q),y,z);
            if(!large&&p.y<0)continue;
            float f=(1-SmoothStep(0,1,(q-.61f)/.39f));
            Color c=k%3==0?ivorySpark:joyPalette[k%joyPalette.Length];
            float flick=Abs(Sin(14*q+3*k));
            float w=radius*(large?.070f:.092f);
            if(j%4==0)stars.Dot(p,w*2.83f,Tint(ivorySpark,f*flick),q*6);
            else sequins.Dot(p,w,Tint(c,f*(.62f+.36f*flick)),k+4*q,.16f+.44f*flick);
        }
    }
    void Present(float age,bool both,Nicholas santa){
        Vector3 hand=santa.Right;
        float magic=Sin(PI*Clamp01((age-.085f)/.414f));
        if(magic>.001f){
            haze.Dot(hand,.82f,Tint(Amber,.69f*magic));
            for(int j=0;j<19;j++){
                float a=2.4f*j+age*11,dist=(.096f+.18f*Repeat(j*.71f,1))*magic;
                var p=hand+new Vector3(Cos(a),Sin(a),.24f*Cos(j))*dist;
                stars.Dot(p+Vector3.back*.137f,.18f*magic,Tint(ivorySpark,magic),a);
            }
        }
        if(age<.23f)return;
        float outwards=SmoothStep(0,1,(age-.36f)/.36f);
        float grow=SmoothStep(0,1,(age-.23f)/.154f);
        float takeoff=both?SmoothStep(0,1,(age-1.48f)/.48f):0;
        float vanish=both?SmoothStep(0,1,(takeoff-.71f)/.29f):SmoothStep(0,1,(age-Applause.Single+.23f)/.23f);
        float depth=4.09f;
        float width=NoelHeight(depth)*Min(cam.aspect*.312f,.18f);
        float scale=Lerp(.231f,width,outwards)*grow;
        // The near edge of this angled box projects slightly left of its pivot.
        var target=NoelScreen(cam.aspect>1?.502f:.49f,.60f+.068f*SmoothStep(0,1,(age-.68f)/.32f),depth);
        var centre=Vector3.Lerp(hand+new Vector3(0,.089f,-.13f),target,outwards);
        centre.y+=.005f*Sin((age-.72f)*9)*outwards;
        float pop=Clamp01((age-.72f)/.23f);
        scale*=1+.041f*Sin(PI*pop);
        var orientation=Quaternion.Euler(9+5*Sin(outwards*PI),Lerp(-29,8,outwards)+2*Sin(age*5),9*(1-outwards)+13*Sin(76*age)*GateAt(age,.32f,.54f,.70f,.76f));
        if(takeoff>0){
            // Draw the parcel and its golden tail along the same arc. Keep the
            // camera-space scale stable until it begins to recede into the tree.
            Vector3 tip=TreeTip(-1);
            Vector3 mid=NoelScreen(.266f,.36f,5.3f);
            Vector3 prev=centre;
            for(int j=0;j<=28;j++){
                float u=Clamp01(takeoff-(28-j)*.019f);
                var p=Vector3.Lerp(Vector3.Lerp(target,mid,u),Vector3.Lerp(mid,tip,u),u);
                if(j>0){
                    float alpha=(j/28f)*(1-vanish);
                    float apparent=(6+p.z)*.026f;
                    lines.Line(prev,p,apparent,Tint(Amber,alpha));
                    lines.Line(prev,p,apparent*.25f,Tint(ivorySpark,alpha));
                }
                prev=p;
            }
            centre=prev;
            orientation*=Quaternion.Euler(0,takeoff*350,takeoff*31);
            scale*=Lerp(1,.56f,takeoff);
        }
        float visual=Max(.001f,scale*(1-vanish));
        favour.root.localScale=Vector3.one*visual;
        favour.root.SetPositionAndRotation(centre-orientation*(Vector3.up*.29f*visual),orientation);
        favour.Open(pop*(1-SmoothStep(0,1,takeoff*3.2f)),1);
        PresentToViewer(favour,age-.72f,1.055f*(1-SmoothStep(0,1,takeoff*4)));
        SweetShower(age-.72f);
        if(age>=.72f)Unwrap(target+Vector3.up*(width*.31f),age-.72f,width,0,true);
        for(int j=0;j<9;j++){
            var p=favour.root.TransformPoint(new Vector3((j%2==0?1:-1)*.47f,.038f+j*.062f,-.36f));
            stars.Dot(p,.221f*visual,Tint(ivorySpark,Pow(.5f+.5f*Sin(8*age+2.71f*j),7)),age);
        }
    }

    const float mailSize=.099f;
    Vector3 MailPosition(float t){
        float u=(t-.75f)/1.85f;
        float margin=.204f/cam.aspect;
        return NoelScreen(Lerp(-margin,1+margin,u),.292f-.038f*Sin(u*PI)+.007f*Sin(u*4*PI),8.96f);
    }
    static Quaternion Bank(float t){
        float u=(t-.75f)/1.85f;
        return Quaternion.Euler(14,-8+13*u,5.5f*Cos(PI*u)-2*Cos(4*PI*u));
    }
    void MidnightMail(float t){
        float scale=mailSize*NoelHeight(8.96f);
        procession.SetPositionAndRotation(MailPosition(t),Bank(t));
        procession.localScale=Vector3.one*scale;
        coach.localPosition=new Vector3(-1.045f,-.63f+.019f*Sin(14*t),0);
        coach.localRotation=Quaternion.Euler(0,0,2.5f*Sin(10*t));
        for(int j=0;j<flyers.Length;j++){
            float stride=t*14.1f+j*2.11f;
            Transform rig=flyers[j];
            rig.localPosition=new Vector3(.306f+j*1.045f,-.414f+.07f*Sin(stride)+.051f*j,.036f*j);
            rig.localRotation=Quaternion.Euler(0,86,4*Cos(stride));
            coats[j].SetMatrix("_ToDeer",rig.worldToLocalMatrix);
            coats[j].SetMatrix("_FromDeer",rig.localToWorldMatrix);
            coats[j].SetFloat("_Gallop",stride);
            for(int s=-1;s<=1;s+=2){
                var prev=j==0?coach.TransformPoint(new Vector3(.75f,.73f,s*.296f)):
                    flyers[j-1].TransformPoint(new Vector3(-s*.132f,.42f,.13f));
                var end=rig.TransformPoint(new Vector3(-s*.146f,.452f,.14f));
                var start=prev;
                for(int k=1;k<=15;k++){
                    float q=k/15f;
                    var p=Vector3.Lerp(start,end,q)-Vector3.up*(scale*(.119f+.031f*Cos(stride))*Sin(PI*q));
                    sequins.Line(prev,p,scale*.011f,NoelCraft.gold);
                    prev=p;
                }
                var lamp=rig.TransformPoint(new Vector3(-s*.131f,.43f,.17f));
                stars.Dot(lamp,.151f*scale,ivorySpark,t);
            }
        }
        var prow=coach.TransformPoint(new Vector3(.77f,.908f,-.33f));
        stars.Dot(prow,scale*.314f,ivorySpark,t);
        haze.Dot(prow,scale*.62f,Tint(Amber,.51f));
        for(int j=0;j<144;j++){
            float u=Repeat(t*1.4f+j*.618034f,1),a=j*2.4f;
            var p=procession.TransformPoint(new Vector3(-1.66f-u*2.33f,
                -.505f+.19f*Sin(u*6+a)-u*u*.18f,.24f*Cos(a)));
            float f=(1-u)*(.6f+.4f*Sin(t*11+j));
            sparks.Dot(p,scale*(.046f+.068f*f),Tint(j%2==0?Amber:ivorySpark,f));
            if(j%7==0)stars.Dot(p,scale*.24f,Tint(Amber,f),a);
            if(j%3==0)lines.Line(p,p+Vector3.left*(scale*.25f),.014f*scale,Tint(Amber,f));
        }
    }
    void Delivery(NoelParcel item,int i,float t,float launch){
        int side=i<3?-1:1,row=i<3?i:5-i;
        // Project the three floor marks onto a shallow foreground plane.
        // This keeps the roaming animals and street parcels behind the six
        // deliveries and preserves equal apparent size across the rows.
        float depth=4.97f-.19f*row;
        float h=NoelHeight(depth),w=h*cam.aspect;
        float lane=w*(row==1?.224f:.394f);
        float size=Min(.132f*w,.082f*h);
        var land=new Vector3(side*lane,1.55f-h*(.158f+.075f*row),depth-6);
        var from=P(0,.58f,-.51f);
        float duration=.901f-.049f*i;
        float progress=Clamp01((t-launch)/duration);
        float air=t-launch-duration;
        float bounce=air<0?0:.146f*Abs(Sin(16.1f*air))*Exp(-5.6f*air);
        var p=Vector3.Lerp(from,land,progress);
        p.x+=.395f*side*Sin(PI*progress);
        p.y=Lerp(from.y,land.y,progress*progress)+.286f*Sin(PI*progress)+bounce;
        float shrink=1-SmoothStep(0,1,(t-6.823f-.024f*i)/.289f);
        float unit=size*(.28f+.72f*SmoothStep(0,1,progress*2.6f))*Max(.001f,shrink);
        item.root.localScale=Vector3.one*unit;
        float tumble=Sin(PI*progress);
        item.root.SetPositionAndRotation(p,Quaternion.Euler(27*tumble,
            -side*8+150*side*(1-progress),Sin(PI*2*progress)*33*side+side*bounce*71));
        float open=t-3.146f-row*.043f;
        float shake=GateAt(open,-.38f,-.22f,-.025f,.05f)*StepAt(air,0,.066f);
        item.root.Rotate(0,0,15*Sin(74*open)*shake);
        item.root.position+=Vector3.up*(.06f*shake*Abs(Sin(74*open)));
        item.FoldBack(Min(open/.216f,(2.67f-open)/.21f));
        OpenGroupGift(item,open);
        if(air>-.14f){
            item.shade.gameObject.SetActive(true);
            item.shade.position=land;
            item.shade.localScale=new Vector3(2.43f,1.981f,1)*unit*Clamp01(1.3f+land.y-p.y);
        }
        if(progress<1){
            var dir=new Vector3(.16f*side*Cos(PI*progress),-.33f*progress,.06f).normalized;
            for(int k=0;k<17;k++){
                float q=Repeat(k*.618f+t*3,1);
                var dust=p-.754f*dir*q+new Vector3(.14f*Sin(k*2.4f),.052f*Sin(k),0);
                sparks.Dot(dust,.095f,Tint(ivorySpark,(1-q)*Sin(PI*progress)));
            }
            stars.Dot(p+Vector3.up*unit,unit*.64f,Tint(Amber,Sin(progress*PI)),t);
        }else if(air<.39f){
            for(int k=0;k<15;k++){
                float a=k*2.4f;
                var mote=land+new Vector3((.31f+air)*Cos(a),air*(1-.4f*Sin(k)-2.3f*air),(.31f+air)*Sin(a));
                sparks.Dot(mote,.088f,Tint(ivorySpark,1-air/.39f));
            }
        }
        Unwrap(land+Vector3.up*(size*.57f),open,size*.66f,i+1,false);
    }

    void Illuminate(float t,bool both,Nicholas santa){
        float pulseTime=both?t-1.21f:t-.71f;
        float amount=SmoothStep(0,1,(pulseTime+.52f)/.37f)*(1-SmoothStep(0,1,(t-8.19f)/.81f));
        if(both)amount*=SmoothStep(0,1,(pulseTime+.14f)/.14f);
        float flash=Exp(-5.12f*Abs(pulseTime));
        float shower=SmoothStep(0,1,(t-2.89f)/.22f)*(1-SmoothStep(0,1,(t-3.35f)/.82f));
        Shader.SetGlobalVector("_Noel",new Vector4(amount,Clamp01((pulseTime+.47f)/.57f),flash*amount,shower));
        if(!both&&t<1.02f){
            var a=santa.Left;var b=santa.Right;
            if(a.x>b.x){var temp=b;b=a;a=temp;}
            a.z-=.083f;b.z-=.083f;
            // Tension removes the initial loop of slack. The tips peel away
            // from the gloves, travelling toward the two star finials.
            float strength=SmoothStep(0,1,t/.17f)*(1-SmoothStep(0,1,(t-.601f)/.25f));
            float taut=SmoothStep(0,1,(t-.164f)/.38f);
            Vector3 prev=a;
            for(int i=1;i<=43;i++){
                float q=i/43f;
                var p=Vector3.Lerp(a,b,q);
                p.y-=(.263f-.227f*taut)*Sin(q*PI);
                p.z-=.286f*Sin(q*PI);
                float w=.033f*(.65f+.35f*Sin(q*11-t*11));
                sequins.Line(prev,p,w,Tint(NoelCraft.gold,strength));
                lines.Line(prev,p,w*1.05f,Tint(ivorySpark,strength*.74f));
                prev=p;
            }
            for(int s=-1;s<=1;s+=2){
                Vector3 start=s<0?a:b;prev=start;
                float phase=Clamp01((t-.235f)/.48f);
                var uv=cam.WorldToViewportPoint(TreeTip(s));
                var tip=cam.ViewportToWorldPoint(new Vector3(uv.x,uv.y,4.91f));
                for(int i=1;i<=32;i++){
                    float q=i/32f*phase;
                    var p=Vector3.Lerp(start,tip,q);
                    p.x+=s*.228f*Sin(q*PI);
                    p.y-=.286f*Sin(q*PI*2);
                    float energy=Sin(PI*phase)*.72f;
                    lines.Line(prev,p,.12f,Tint(Amber,energy));
                    lines.Line(prev,p,.024f,Tint(ivorySpark,energy));
                    prev=p;
                }
                stars.Dot(prev,.398f,Tint(ivorySpark,Sin(PI*phase)),t*5);
            }
        }
        if(amount>0){
            for(int s=-1;s<=1;s+=2){
                var tip=TreeTip(s);
                float radius=village.localScale.y;
                float flare=amount*(.29f+.71f*flash+.19f*Sin(t*9+s));
                stars.Dot(tip,radius*(.093f+flash*.063f),Tint(ivorySpark,flare),t*.63f);
                haze.Dot(tip,radius*.222f,Tint(Amber,.65f*flare));
                for(int j=0;j<24;j++){
                    float u=Repeat(j*.61803f+t*.68f,1);
                    var p=tip+new Vector3(-s*.098f*(.5f+.5f*Sin(3.31f*j+3*u)),u*.249f-.257f,0)*radius;
                    stars.Dot(p,radius*.019f,Tint(ivorySpark,amount*Sin(PI*u)),j+t);
                }
            }
        }
        if(t>2.43f)SkyRockets(t);
        if(t>6.86f)GoldenFountains(t-1.31f);
    }
    // The finale fills each side once the six gifts have settled.
    void GoldenFountains(float t){
        float strength=GateAt(t,5.55f,5.94f,6.46f,7.18f);
        float h=NoelHeight(9.41f);
        for(int s=-1;s<=1;s+=2){
            var foot=NoelScreen(.5f+s*.431f,.714f,9.41f);
            for(int j=0;j<49;j++){
                float rnd=Repeat(j*.618034f,1);
                float u=Repeat(1.47f*t+.3831f*j,1);
                float side=(.21f*Repeat(.741f*j,1)-.168f)*s;
                float rise=.71f+.54f*rnd;
                Vector3 Fountain(float phase)=>foot+h*new Vector3(phase*side,phase*(rise-1.32f*phase),.038f*Sin(j*4)*phase);
                var p=Fountain(u);
                float alpha=strength*(1-StepAt(u,.45f,.85f));
                Color c=Tint(j%5==0?ivorySpark:Amber,alpha);
                lines.Line(Fountain(Max(0,u-.027f)),p,h*.00128f,c);
                sparks.Dot(p,h*.009f,c);
                if(j%8==0)stars.Dot(p,h*.022f,c,t*4);
            }
        }
        // A late cascade of tumbling foil settles after the aerial finale.
        for(int i=0;i<72;i++){
            float k=Repeat(i*.618f,1);
            float fall=(t-5.57f-.39f*k)/1.29f;
            if(fall<=0||fall>=1)continue;
            float a=t*9+i*2.41f;
            var p=NoelScreen(.07f+.86f*Repeat(i*.809f,1)+.036f*Sin(a),.22f+.59f*fall,8.96f);
            sequins.Dot(p,h*.012f,Tint(i%3==0?Amber:joyPalette[i%6],Sin(PI*fall)*strength),a,.12f+.56f*Abs(Cos(a)));
        }
    }
    // Fireworks bloom between the scoreboard and the village skyline.
    // Place them behind the actor so waved arms occlude the trails correctly.
    void SkyRockets(float t){
        const float depth=13.9f;
        float h=NoelHeight(depth);
        for(int i=0;i<15;i++){
            int side=i%2==0?-1:1;
            float age=t-(i<7?3.028f+i*.157f:4.514f+(i-7)*.236f);
            if(age<-.544f||age>1.19f)continue;
            bool star=i==2||i==5;
            float offset=i<2?.332f:i==2?0:i<5?.216f:.373f;
            float y=i==2?.272f:i<2?.288f:i<5?.308f:.245f;
            if(i>=7){
                offset=.171f+.188f*Repeat(.62f*i,1);
                y=.249f+.091f*Repeat(.41f*i,1);
            }
            var core=NoelScreen(.5f+side*offset,y,depth);
            Color c=i==0||i==4?Rose:i==1||i==6?Mint:i==3?Ice:Amber;
            if(i>=7)c=i%4==0?Rose:i%4==1?Ice:i%4==2?Mint:Amber;
            float fade=1-SmoothStep(0,1,(t-6.96f)/.29f);
            float size=h*(star?.087f:i<2?.094f:.07f);
            if(age<0){
                float s=1+age/.544f;
                var start=NoelScreen(.5f+side*.268f,.635f,depth);
                Vector3 prev=start;
                for(int j=0;j<=19;j++){
                    float q=Clamp01(s-(19-j)*.014f);
                    var p=Vector3.Lerp(start,core,1-(1-q)*(1-q));
                    p.x+=h*.009f*Sin(3*PI*q);
                    if(j>0)lines.Line(prev,p,h*.0041f,Tint(Amber,j*.042f));
                    prev=p;
                }
                stars.Dot(prev,.033f*h,Tint(ivorySpark,Sin(PI*s)),t*4);
                continue;
            }
            float flash=Exp(-age*8);
            haze.Dot(core,size*2.4f,Tint(c,fade*(.48f*flash+.146f*Clamp01(1-age))));
            stars.Dot(core,size*1.28f,Tint(ivorySpark,flash*fade),t);
            for(int j=0;j<86;j++){
                float a=(j+i*.25f)*2.39996f;
                var ray=new Vector3(Cos(a),Sin(a),.24f*Cos(j*7));
                ray*=size*(.47f+.55f*Repeat(j*.618033f,1));
                if(star&&j<60){
                    float theta=(j/6)*PI*.2f;
                    float r=j/6%2==0?1:.45f;
                    Vector3 p=new Vector3(Sin(theta),Cos(theta),0)*r;
                    Vector3 q=new Vector3(Sin(theta+.2f*PI),Cos(theta+.2f*PI),0)*(1.45f-r);
                    ray=Vector3.Lerp(p,q,j%6/6f)*size;
                }
                if(i==11||i==12){
                    float a1=j*PI*2/86;
                    // Jewel hearts traced by the two middle salvos.
                    ray=size*new Vector3(Pow(Abs(Sin(a1)),3)*Sign(Sin(a1)),
                        (13*Cos(a1)-5*Cos(2*a1)-2*Cos(3*a1)-Cos(4*a1))/16f,0);
                }
                float reach=1-Exp(-age*5);
                var pos=core+ray*reach-Vector3.up*(size*age*age*.71f);
                float life=fade*(1-SmoothStep(0,1,(age-.321f)/(.572f+.241f*Sin(j*2.39f))));
                if(life<=0)continue;
                Color ink=Tint(Color.Lerp(c,ivorySpark,.27f+.18f*Sin(29*age+j)),life);
                float prior=Max(0,age-(star?.04f:.108f));
                var prev=core+ray*(1-Exp(-prior*5))-Vector3.up*(size*prior*prior*.71f);
                lines.Line(prev,pos,size*.025f,ink);
                sparks.Dot(pos,size*(star?.083f:.057f),ink);
                if(j%5==0)stars.Dot(pos,size*.124f,Tint(ivorySpark,life),a);
            }
        }
    }
}
}
