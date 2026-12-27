using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // Cross section runs from the leading runout, through the concave
    // face and overhanging lip, back down into the compacted snow behind.
    // The skirt stays below the ground plane throughout the run.
    Transform avalancheBody,runoutShade;
    const int plumes=15;
    readonly Transform[] curls=new Transform[plumes*3];
    static Vector3 Breaker(float x,float v){
        float edge=1-x*x*.63f+.086f*Sin(8*x+1)+.043f*Sin(17*x-1)+.029f*Cos(31*x+2*v);
        float a=PI*v;
        float lift=Sin(a)*edge;
        float lead=.67f*x*x+.093f*Sin(5*x-1)+.048f*Cos(13*x+5*v);
        // A foot protruding well in front, a trough, then a second
        // shoulder following the top of the wave as it curls forward.
        float z=lead-.64f*Exp(-v*v*76)-.34f*Exp(-Pow(v-.394f,2)*59)+1.27f*StepAt(v,.45f,1);
        float ridge=.048f*Sin(x*24+v*9)*Cos(15*x-13*v)+.021f*Sin(57*x-19*v)*Cos(28*v);
        float ripple=.013f*Sin(81*x+47*v)*Cos(62*v-51*x);
        return new Vector3(x*(1+.06f*Cos(a)),lift-.064f+Sin(a)*(ridge+ripple),z+ridge+2*ripple);
    }
    void BuildSurge(){
        // The photographed square has no depth of its own. Stop submerged
        // clothing at its surface, including below the near lip of the bank.
        var floor=new Material(Resources.Load<Shader>("UnderSnow"));
        Show("Below the drift",Surface(1,1,(u,v)=>new Vector3(9*u-4.5f,-.016f,8*v-4)),
            floor,winterRoots[2]);
        for(int i=0;i<3;i++)drifts[i]=Show("Avalanche front",Snowdrift(i),snowCrustMat,winterRoots[2]);
        driftShadow=GagShadow("Bank shadow",winterRoots[2]);
        runoutShade=GagShadow("Snow undercut",winterRoots[2]);
        var body=new NoelCraft();
        body.Patch(162,64,new Color(.84f,.918f,1),(u,v)=>Breaker(2*u-1,v));
        avalancheBody=Show("Grounded avalanche",body.Finish("Rolling snowpack"),snowCrustMat,winterRoots[2]);
        var roll=new NoelCraft();
        roll.Patch(19,12,new Color(.97f,.985f,1),(u,v)=>{
            var n=Globe(u,v);
            float r=1+.105f*Sin(6*n.x+7*n.z)*Cos(9*n.y)+.057f*Sin(14*n.y+4*n.z);
            return n*r;
        });
        for(int i=0;i<13;i++){
            Vector3 n=Globe(SeedFx(i+67),SeedFx(i+293));
            float r=.11f+SeedFx(i+31)*.178f;
            roll.Patch(7,4,Color.white,(u,v)=>n*.93f+r*Globe(u,v));
        }
        var powderRoll=roll.Finish("Powder crest");
        for(int i=0;i<curls.Length;i++)curls[i]=Show("Breaking snow",powderRoll,snowCrustMat,winterRoots[2]);
    }
    void SnowFront(float t){
        float run=Clamp01(t/.61f),collapse=StepAt(t,.574f,.838f);
        bool live=collapse<.998f;
        if(avalancheBody.gameObject.activeSelf!=live){
            avalancheBody.gameObject.SetActive(live);runoutShade.gameObject.SetActive(live);
            foreach(var curl in curls)curl.gameObject.SetActive(live);
        }
        if(!live)return;
        float width=4.55f+2.42f*StepAt(t,0,.42f);
        float approach=StepAt(t,-.025f,.169f);
        float height=(3.34f+.69f*Sin(PI*run))*(1-collapse)*(.17f+.83f*approach);
        float depth=3.46f*(1-.52f*collapse);
        var scale=new Vector3(width,height,depth);
        var centre=new Vector3(-1.31f*(1-run),-.14f*collapse,12.9f-13.36f*run+1.25f*collapse);
        avalancheBody.position=centre;
        avalancheBody.localScale=scale;
        SetShade(runoutShade,centre+Vector3.back*1.4f,4.25f*width,5.5f*(1-collapse));
        for(int i=0;i<curls.Length;i++){
            // Three interleaved ranks. Low rollers spill out ahead along the
            // pavement while the crown curls down the face at varying speeds.
            int rank=i/plumes;
            float x=((i%plumes)+.46f+.29f*Signed(i+901))*2/plumes-1;
            float phase=t*(9+4*SeedFx(744+i))+i*2.38f;
            float v=rank==0?.413f+.065f*Sin(phase):rank==1?.188f+.074f*Sin(phase):.068f+.016f*Sin(phase);
            var basePoint=Breaker(x,v);
            float r=(rank==0?.186f:rank==1?.161f:.137f)*(.78f+.53f*SeedFx(212+i))*(1-.36f*x*x);
            float size=height*r;
            var peak=centre+Vector3.Scale(basePoint,scale);
            float fall=StepAt(t,.26f+x*.09f+.10f*SeedFx(i+203),.65f);
            peak.y+=size*(rank==0?.04f-1.51f*fall*fall:.11f);
            peak.z-=size*(.26f+.30f*Cos(phase)+(rank==0?.76f*fall:.22f));
            curls[i].SetPositionAndRotation(peak,Quaternion.Euler(-t*(517+201*SeedFx(12+i))+i*59,19*Sin(phase),x*27));
            curls[i].localScale=new Vector3(1.59f,1,1.02f)*size;
            for(int k=0;k<7;k++){
                float q=Repeat(t*3.41f+SeedFx(i*7+k),1);
                var p=peak+size*new Vector3(Signed(i*7+k+53)*(1+q),1.98f*Sin(PI*q)-1.32f*q*q,-.41f-1.73f*q);
                if(p.y<0)continue;
                float mist=Sin(q*PI)*(1-collapse)*approach;
                haze.Dot(p,size*2.38f,Tint(new Color(.69f,.805f,1),.068f*mist));
                sparks.Dot(p,.105f*size,Tint(Color.white,.93f*mist));
                if(k<2)snowBatch.Add(p,size*(.044f+.121f*SeedFx(i+k))*mist,591*q,i+k);
            }
        }
    }
    void Surge(float t,Nicholas santa){
        float surge=StepAt(t,.31f,.73f),crest=GateAt(t,.43f,.58f,.66f,.86f);
        float crestHeight=1-StepAt(t,1.28f,2.33f);
        SnowFront(t);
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
            haze.Dot(p,size*3+.38f,Tint(new Color(.75f,.86f,1),.116f*fade));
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
    // From the toasted hull at the split, over the puckered lip, then
    // underneath the flake. The rim is a single folded skin, with deep
    // creases where the expanding wings meet. Only built once per shape.
    static Mesh Kernel(int variant){
        // Uneven radial profiles for a butterfly, split fan, two broad wings
        // and a tight curl. Each negative sample tucks the rim into the core.
        float[] profile;
        Vector3 shape;
        switch(variant){
        case 0:
            profile=new[]{1.13f,.95f,.48f,-.2f,.65f,.88f,.75f,-.16f,.57f,1f,.84f,.26f,-.1f,.73f,.8f};
            shape=new Vector3(1.12f,.93f,1.02f); break;
        case 1:
            profile=new[]{.3f,-.46f,.94f,1.08f,.57f,.82f,-.1f,.96f,.84f,.16f,-.36f,.75f,1.1f,.65f,.49f};
            shape=new Vector3(.87f,.97f,1.18f); break;
        case 2:
            profile=new[]{1.12f,.78f,.99f,.24f,-.29f,.22f,.75f,.92f,.63f,1.16f,.57f,-.23f,.17f,.86f,.72f};
            shape=new Vector3(1.19f,.86f,.92f); break;
        default:
            profile=new[]{.3f,.61f,-.27f,.73f,.97f,.44f,.96f,.81f,.72f,-.21f,.35f,.65f,.98f,.53f,.95f};
            shape=new Vector3(.98f,1.18f,.89f); break;
        }
        int n=profile.Length,bottom=4*n+1;
        var point=new Vector3[bottom+1];
        var color=new Color32[point.Length];
        var index=new int[n*8*3];
        var ivory=new Color(.995f,.989f,.927f);
        var cream=new Color(.978f,.899f,.647f);
        var toast=new Color(.78f,.38f,.078f);
        var hull=new Color(.361f,.134f,.028f);
        var pit=RadFx(2.21f*variant)*.097f;
        point[0]=pit+Vector3.up*.132f;
        color[0]=hull;
        point[bottom]=Vector3.Scale(shape,-pit-Vector3.up*.783f);
        color[bottom]=variant==1?toast:cream;
        int next=0;
        void Face(int a,int b,int c){
            index[next++]=a;index[next++]=b;index[next++]=c;
        }
        for(int i=0;i<n;i++){
            int seed=173*variant+23*i;
            float a=(i+.146f*Signed(seed+28))*(2*PI/n);
            float wing=profile[i],fold=Clamp01(-wing*4);
            float curl=.185f*Signed(seed+63)+.24f*Sin(2*a+variant);
            float skew=.135f*Sin(3*a+variant);
            var dir=RadFx(a);
            int j=1+i,k=1+(i+1)%n;
            void Vertex(int ring,Vector3 p,Color tint){
                int v=j+n*ring;
                point[v]=Vector3.Scale(shape,p);color[v]=tint;
            }
            // Dark pocket, raised lip, torn edge and pleated underside.
            float inner=.239f+.063f*Signed(seed+14);
            Vertex(0,pit+dir*inner+Vector3.up*(.341f+.23f*curl-.139f*fold),
                Color.Lerp(toast,cream,.72f*SeedFx(seed+6)));
            Vertex(1,pit*.46f+RadFx(a+skew)*(.414f+.23f*wing-.087f*curl)
                +Vector3.up*(.61f+curl+.16f*wing-.24f*fold),
                Color.Lerp(ivory,cream,.8f*fold+.21f*SeedFx(seed+11)));
            Vertex(2,dir*(.62f+.53f*wing)+Vector3.up*(.038f+.87f*curl+.15f*Signed(seed+7)),
                Color.Lerp(ivory,cream,.75f*fold+.21f*SeedFx(seed+34)));
            Vertex(3,RadFx(a-skew)*(.531f+.285f*wing)-Vector3.up*(.444f+.15f*wing-.17f*curl+.105f*Signed(seed)),
                Color.Lerp(ivory,fold>0?toast:cream,.24f+.51f*fold));
            Face(0,k,j);
            for(int row=0;row<3;row++){
                int first=j+row*n,second=k+row*n;
                Face(first,second,first+n);
                Face(second,second+n,first+n);
            }
            Face(j+n*3,k+n*3,bottom);
        }
        var grain=new Mesh{name="Butterfly popcorn "+variant,vertices=point,colors32=color,triangles=index};
        grain.RecalculateNormals();
        return grain;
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
    const float heapX=1.62f,heapY=2.34f,heapZ=1.31f;
    static float CornSlope(float r)=>Max(0,1-r*r);
    static Mesh PackedCorn(){
        // Opaque interior under the rolling outer kernels. Even the deep
        // folds around the shoulders stay filled during the buried beat.
        var m=new NoelCraft();
        m.Patch(126,58,new Color(.925f,.696f,.321f),(u,v)=>{
            var d=RadFx(u*PI*2)*v;
            float h=heapY*CornSlope(v)+.044f*Sin(52*d.x)*Cos(31*d.z)+.026f*Cos(33*d.x+17*d.z);
            return new Vector3(heapX*d.x,Max(.003f,h),heapZ*d.z);
        });
        return m.Finish("Caramel centres");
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
        // Consecutive release IDs partition the same 1,620 slots evenly.
        // A grain stays in its original batch for its whole trajectory.
        for(int i=0;i<cornBatch.Length;i++)
            cornBatch[i]=new Scatter("Butterfly popcorn "+i,winterRoots[4],Kernel(i),butter,scatterShade,405);
        LoadTub();
    }

    // Keep the label facing the audience as the heavy rim turns over.
    static void TubPose(float t,out Vector3 p,out Quaternion q){
        float flip=StepAt(t,.18f,.46f),exit=StepAt(t,1.285f,1.515f);
        float rock=Sin(PI*flip),shake=GateAt(t,.43f,.56f,1.21f,1.32f);
        p=new Vector3(.241f*rock+.047f*Sin(t*27)*shake+.66f*exit,
            2.73f+.29f*rock+.153f*flip+.29f*StepAt(t,.862f,1.154f)+.033f*Sin(16*t)+1.89f*exit,.148f-.27f*flip);
        q=Quaternion.Euler(-12+19*flip,6*Sin(10*t),-4+184*flip+6*shake*Sin(t*24)+38*exit);
    }
    void Popcorn(float t,Nicholas santa){
        TubPose(t,out var bucket,out var rotation);
        carton.SetPositionAndRotation(bucket,rotation);
        carton.localScale=new Vector3(2.26f,1.84f,2.26f);
        carton.gameObject.SetActive(t<1.51f);
        // The brimful crown slides towards the low side on the first tip.
        if(t<.426f)for(int j=0;j<114;j++){
            float r=Sqrt((j+.5f)/114),size=.067f+.045f*SeedFx(742+j);
            var start=RadFx(2.39996f*j)*(.262f*r)+Vector3.up*(.213f+.083f*(1-r*r)+.014f*Signed(j+9));
            float loose=Max(0,t-.302f-.047f*SeedFx(300+j));
            var p=carton.TransformPoint(start)-Vector3.up*(loose*(2+34*loose));
            cornBatch[j&3].Add(p,size*(1-StepAt(loose,.027f,.072f)),13*j+loose*552,j);
        }

        float fill=Clamp01((t-.53f)/.63f);
        float clear=StepAt(t,1.54f,1.913f);
        float height=Lerp(fill,StepAt(fill,0,1),.48f)*(1-clear);
        float spread=(.32f+.68f*Sqrt(fill))*(1+clear*.224f);
        if(height>.002f){
            cornBase.gameObject.SetActive(true);
            cornBase.position=new Vector3(0,0,-.236f);
            cornBase.localScale=new Vector3(spread,height,spread);
            SetShade(cartonShade,cornBase.position,5.91f*spread,4.21f*spread);
            CornBank(t,height,spread);
        }else{
            cornBase.gameObject.SetActive(false);
            SetShade(cartonShade,Vector3.zero,0,0);
        }
        CornPour(t,santa.HatTop,height,spread);
        if(t>1.54f)CornBreakout(t,santa.Face);
        foreach(var batch in cornBatch)batch.Submit();
    }
    struct CornFlight {
        public Vector3 start,lateral,kick;
        public float birth,speed,size,spin,hitAt,hitY;
    }
    const int cornRate=2020;
    const float firstCorn=.34f,lastCorn=1.28f,grainLife=.357f;
    CornFlight[] grains;
    float pourStart=-1;
    void LoadTub(){
        // Evaluate each release at the exact pose of the shaking rim.
        // Only the collisions depend on the live pose of the actor.
        grains=new CornFlight[1+FloorToInt((lastCorn-firstCorn)*cornRate)];
        for(int j=0;j<grains.Length;j++){
            ref var grain=ref grains[j];
            float birth=grain.birth=firstCorn+j/(float)cornRate;
            float q=SeedFx(300+j),r=Sqrt(SeedFx(4932+j));
            grain.size=.066f+.041f*q;
            grain.speed=7.36f+2.57f*SeedFx(j+3192);
            grain.spin=731+641*q;
            TubPose(birth,out var emit,out var tilt);
            var disc=RadFx(j*2.39996f);
            var offset=disc*(.548f*r);
            // As the rim goes through horizontal, spill over the low edge.
            offset.x=Lerp(.529f,offset.x,StepAt(birth,.34f,.421f));
            grain.start=emit+tilt*(offset+Vector3.up*.355f);
            grain.lateral=disc*(.22f+1.45f*r)+Vector3.back*.48f;
            grain.lateral.x+=.89f*(1-StepAt(birth,.36f,.463f));
        }
    }
    void CornPour(float t,Vector3 hat,float height,float spread){
        if(pourStart!=winterStart){
            pourStart=winterStart;
            for(int i=0;i<grains.Length;i++)grains[i].hitAt=-1;
        }
        int last=Min(grains.Length-1,FloorToInt((t-firstCorn)*cornRate));
        int first=Max(0,CeilToInt((t-firstCorn-grainLife)*cornRate));
        for(int j=first;j<=last;j++){
            ref var grain=ref grains[j];
            float age=t-grain.birth,size=grain.size;
            var p=grain.start+grain.lateral*age;
            p.y-=age*(grain.speed+23*age);
            if(grain.hitAt<0){
                float r2=(p.x*p.x/(heapX*heapX)+(p.z+.236f)*(p.z+.236f)/(heapZ*heapZ))/(spread*spread);
                float floor=height*heapY*Max(0,1-r2);
                var delta=p-hat;delta.y=0;
                float crown=hat.y-.57f*delta.sqrMagnitude;
                bool hitHat=crown>floor && delta.sqrMagnitude<.14f;
                float contact=(hitHat?crown:floor)+size;
                if(p.y<=contact){
                    // Solve y = h - v*t - 23*t^2 once at impact. Lock in
                    // this rebound even if the actor ducks out of the way.
                    float v=grain.speed;
                    grain.hitAt=(Sqrt(v*v+92*Max(0,grain.start.y-contact))-v)/46;
                    grain.hitY=contact;
                    var outward=hitHat?delta.normalized:new Vector3(p.x,0,p.z+.236f).normalized;
                    grain.kick=outward*(1.12f+3.32f*SeedFx(j+712));
                    grain.kick.y=1.98f+2.79f*SeedFx(j+3771);
                }
            }
            if(grain.hitAt>=0){
                float skip=Max(0,age-grain.hitAt),rebound=grain.kick.y;
                p.y=grain.hitY-26*skip*skip;
                p+=grain.kick*skip;
                if(p.y<size){
                    float landing=(rebound+Sqrt(rebound*rebound+104*(grain.hitY-size)))/52;
                    p.y=size+Bounce(Max(0,skip-landing),rebound*.46f,43);
                }
            }
            float fade=1-StepAt(age,.273f,grainLife);
            cornBatch[j&3].Add(p,size*fade,age*grain.spin,j);
        }
    }
    void CornBank(float t,float height,float spread){
        // One golden-angle distribution across the exposed half of the bank.
        // Stagger the outer grains and shed a moving layer down the slope
        // until the last handful settles. No per-kernel GameObjects.
        const int count=793;
        float pouring=GateAt(t,.532f,.69f,1.311f,1.508f);
        float growth=StepAt(t,.53f,1.153f);
        float settle=1-StepAt(t,1.71f,1.907f);
        for(int j=0;j<count;j++){
            float q=SeedFx(303+j);
            float size=.072f+.05f*SeedFx(j+727);
            float area=(j+.34f)/count;
            float a=PI*(.919f+Repeat(j*.618034f,1)*1.162f);
            float r=Pow(area,.378f);
            float age=t-.53f-.47f*SeedFx(j+217)*r;
            float born=StepAt(age,0,.067f)*settle;
            if(born<=.001f)continue;
            float slide=Sin(t*14+q*23)*pouring;
            r=Clamp01(r+.016f*slide+.012f*Signed(515+j));
            float h=height*heapY*CornSlope(r);
            float d=r*spread;
            float y=Max(.23f*size,h+.043f*Signed(j+411)+.037f*slide);
            var p=new Vector3(heapX*d*Cos(a),y,heapZ*d*Sin(a)-.236f);
            p.y+=size*.53f+(.024f+.042f*q)*pouring*Abs(slide);
            cornBatch[j&3].Add(p,size*born,j+growth*232+slide*71,j);
        }
    }
    void CornBreakout(float t,Vector3 face){
        for(int j=0;j<157;j++){
            float age=t-1.54f-.096f*SeedFx(712+j);
            if(age<=0)continue;
            float q=SeedFx(94+j),dir=j%2==0?-1:1;
            var p=RadFx(j*2.39996f)*(.226f+1.78f*age);
            p.x+=dir*age*(1.48f+3.54f*q);
            p.z-=.47f;
            float v=2.56f+4.25f*SeedFx(j+721);
            float h=1.91f+.34f*SeedFx(19+j);
            p.y=h+age*(v-34*age);
            if(p.y<.067f){
                float land=(v+Sqrt(v*v+136*(h-.067f)))/68;
                p.y=.067f+Bounce(age-land,2.37f,43);
            }
            float clear=StepAt(((Vector2)(p-face)).sqrMagnitude,.023f,.076f);
            float size=(.059f+.047f*SeedFx(591+j))*clear*(1-StepAt(t,1.817f,1.968f));
            cornBatch[j&3].Add(p,size,age*803,j);
        }
    }
}
}
