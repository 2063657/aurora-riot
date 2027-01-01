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
            haze.Dot(p,size*3.74f+.45f,Tint(new Color(.75f,.86f,1),.153f*fade));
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
        // A split husk with folded, irregular wings. Each wing expands
        // from a narrow base, then curls back along a different axis.
        var m=new NoelCraft();
        var honey=new Color(1,.812f,.425f);
        var milk=new Color(1,.994f,.905f);
        var husk=new Color(.64f,.235f,.029f);
        int key=variant*167;
        int count=variant%4+3;
        m.Patch(8,4,Color.Lerp(honey,milk,.64f),(u,v)=>{
            var g=Globe(u,v);
            return Vector3.Scale(g,P(.52f,.43f,.49f))+P(0,-.16f,0);
        });
        for(int i=0;i<count;i++){
            int k=key+i*19;
            float angle=2*PI*(i+.33f*Signed(k+28))/count;
            var radial=RadFx(angle);
            var cross=RadFx(angle+PI*.5f);
            float extent=.68f+.46f*SeedFx(116+k);
            float bend=.32f+.52f*SeedFx(87+k);
            float width=.31f+.17f*SeedFx(72+k),rise=.76f*Signed(51+k);
            if(i==0){rise=.87f;extent*=.57f;}
            if(i==1){rise=-.48f;extent*=.92f;}
            float twist=Signed(k+47);
            Color tint=Color.Lerp(milk,honey,.26f*SeedFx(24+k));
            m.Patch(9,5,tint,(u,v)=>{
                float a=2*PI*u;
                float fold=1+.235f*Cos(3*a+k+v*3)+.18f*Sin(2*a+v*7);
                float r=Pow(Max(0,Sin(v*PI)),.48f)*fold*(.58f+.74f*v);
                float y=rise*v+bend*v*(1-v)-.17f+.085f*Sin(k+5*v);
                var center=radial*(.094f+extent*v)+Vector3.up*y+cross*(twist*.225f*v*v);
                return center+r*(width*cross*Cos(a)+(.32f*Vector3.up-.21f*rise*radial)*Sin(a))
                    +radial*(r*.177f*Cos(3*a+k));
            });
            // Caramel-coloured seams are visible even on a tumbling piece.
            if(i%2==0)m.Patch(5,3,Color.Lerp(husk,honey,.52f*SeedFx(k+22)),(u,v)=>{
                float a=u*2*PI;
                return radial*(.32f+.27f*v)+cross*(.152f*Cos(a)*Sin(PI*v))+
                    Vector3.up*(-.31f+.69f*v+.13f*Sin(a)*Sin(PI*v));
            });
        }
        // Two thin curls of torn hull instead of a round brown seed.
        for(int h=0;h<2;h++){
            float side=h*2-1,tilt=.36f*Signed(key+47+h);
            m.Patch(5,3,Color.Lerp(husk,honey,.18f+h*.25f),(u,v)=>{
                float x=u*2-1;
                return P(.298f*x+.09f*tilt,-.58f+.154f*x*x+.043f*Sin(x*5+key)+.045f*v,
                    .12f*side*(1-x*x)*v+.093f*x+tilt*.23f);
            });
        }
        return m.Finish("Butterfly popcorn "+variant);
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
    static float CornSlope(float r,float a){
        float ripple=Sin(5*a+4*r)+.56f*Cos(9*a-3*r)+.31f*Sin(14*a+8*r);
        return Max(0,1-Pow(r,1.55f)+r*(1-r)*.21f*ripple);
    }
    static Mesh PackedCorn(){
        // Opaque interior under the rolling outer kernels. Even the deep
        // folds around the shoulders stay filled during the buried beat.
        var m=new NoelCraft();
        m.Patch(126,58,new Color(.626f,.386f,.123f),(u,v)=>{
            var d=RadFx(u*PI*2)*v;
            float h=heapY*CornSlope(v,u*PI*2)-.096f+.044f*Sin(52*d.x)*Cos(31*d.z)+.026f*Cos(33*d.x+17*d.z);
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
        // Distribute the bank and pour evenly across all sixteen silhouettes.
        // A grain stays in its original batch for its whole trajectory.
        for(int i=0;i<cornBatch.Length;i++)
            cornBatch[i]=new Scatter("Butterfly popcorn "+i,winterRoots[4],Kernel(i),butter,scatterShade,90);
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
        carton.localScale=CartonScale;
        carton.gameObject.SetActive(t<1.51f);
        // Until the tub tips past the horizon the visible layer rides inside
        // the physical rim. No world-space fall through the moving paper wall.
        if(t<firstCorn+.047f)for(int j=0;j<114;j++){
            float r=Sqrt((j+.5f)/114),size=.067f+.045f*SeedFx(742+j);
            float retract=StepAt(t,firstCorn-.029f+.016f*SeedFx(300+j),firstCorn+.047f);
            var start=RadFx(2.39996f*j)*(.222f*r)+Vector3.up*(.215f+.077f*(1-r*r)+.009f*Signed(j+9)-.056f*retract);
            cornBatch[j&15].Add(carton.TransformPoint(start),size*(1-retract),13*j,j);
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
    const int cornRate=872;
    const float firstCorn=.354f,lastCorn=1.28f,grainLife=.357f;
    static readonly Vector3 CartonScale=new Vector3(2.26f,1.84f,2.26f);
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
            grain.size=.069f+.097f*q;
            grain.speed=7.36f+2.57f*SeedFx(j+3192);
            grain.spin=731+641*q;
            TubPose(birth,out var emit,out var tilt);
            var disc=RadFx(j*2.39996f);
            // The inner lip of BuildPopcorn is radius .286, at y=.21.
            // Start within it and slide along the open end's normal before
            // gravity takes over. The only wide spray is after a collision.
            float open=StepAt(birth,firstCorn,.459f);
            float inner=.286f*CartonScale.x-grain.size-.028f;
            var axis=tilt*Vector3.up;
            var lowEdge=Vector3.ProjectOnPlane(Vector3.down,axis).normalized;
            var radius=Vector3.Lerp(lowEdge*.76f,tilt*disc*r,open)*inner;
            grain.start=emit+axis*(.21f*CartonScale.y+.033f)+radius;
            float speed=grain.speed;
            var launch=Vector3.Slerp(axis,Vector3.down,.59f+.32f*open)*speed;
            launch+=tilt*disc*(.14f+1.24f*r)*open;
            grain.speed=-launch.y;
            grain.lateral=launch+Vector3.up*grain.speed;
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
                float floor=height*heapY*CornSlope(Sqrt(r2),Atan2(p.z+.236f,p.x));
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
                    // Rebounds cannot pass back up through the tub.
                    float headroom=Max(0,carton.position.y-.91f-contact);
                    grain.kick.y=Min(2.32f+3.1f*SeedFx(j+3771),Sqrt(104*headroom));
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
            cornBatch[j&15].Add(p,size*fade,age*grain.spin,j);
        }
    }
    void CornBank(float t,float height,float spread){
        // One golden-angle distribution across the exposed half of the bank.
        // Stagger the outer grains and shed a moving layer down the slope
        // until the last handful settles. No per-kernel GameObjects.
        const int count=414;
        float pouring=GateAt(t,.532f,.69f,1.311f,1.508f);
        float growth=StepAt(t,.53f,1.153f);
        float settle=1-StepAt(t,1.71f,1.907f);
        for(int j=0;j<count;j++){
            float q=SeedFx(303+j);
            float size=.096f+.073f*SeedFx(j+727);
            float area=(j+.34f)/count;
            float a=PI*(.883f+Repeat(j*.618034f,1)*1.236f)+.066f*Signed(j+51);
            float r=Pow(area,.378f);
            float age=t-.53f-.47f*SeedFx(j+217)*r;
            float born=StepAt(age,0,.067f)*settle;
            if(born<=.001f)continue;
            float slide=Sin(t*14+q*23)*pouring;
            r=Clamp01(r+.024f*slide+.025f*Signed(515+j)-.16f*(1-growth)*r);
            float h=height*heapY*CornSlope(r,a);
            float d=r*spread;
            float y=Max(.31f*size,h+.095f*Signed(j+411)+.069f*slide);
            var p=new Vector3(heapX*d*Cos(a),y,heapZ*d*Sin(a)-.236f);
            p.y+=size*.53f+(.024f+.042f*q)*pouring*Abs(slide);
            cornBatch[j&15].Add(p,size*born,j+growth*232+slide*71,j);
        }
    }
    void CornBreakout(float t,Vector3 face){
        // Loose kernels roll past the foot of the bank and coast to a stop.
        for(int i=0;i<86;i++){
            float u=t-1.54f-.12f*SeedFx(i+99);
            if(u<0)continue;
            float angle=PI*(1.01f+.98f*SeedFx(i+73)),r=.067f+.052f*SeedFx(i+7);
            float x=1-Exp(-u*(6.3f+4*SeedFx(i)));
            var p=RadFx(angle)*(.55f+(.58f+SeedFx(5+i))*x);
            p.y=r+Max(0,.46f-u*u*12)+Bounce(Max(0,u-.196f),1.47f+SeedFx(i+33),29);
            cornBatch[i&15].Add(p+Vector3.back*.24f,r*EaseFx(1.98f,1.88f,t),i+514*x,i);
        }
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
            float size=(.067f+.071f*SeedFx(591+j))*clear*(1-StepAt(t,1.817f,1.968f));
            cornBatch[j&15].Add(p,size,age*803,j);
        }
    }
}
}
