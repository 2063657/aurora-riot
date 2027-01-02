using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Plaza {
    readonly Camera cam;
    readonly Material backdrop,storm,shadow;
    readonly Transform village,twister,foot,coil;
    readonly Texture tall,wide;
    readonly Transform[] props=new Transform[12];
    readonly Brush snowLace,sparks,lines,haze,stars;
    struct Fleck {public Vector3 p,v;public float life,total;public Color c;}
    readonly Fleck[] bursts=new Fleck[340]; int cursor;
    float time;
    public Plaza(Camera c){
        cam=c;
        tall=Resources.Load<Texture>("Village");wide=Resources.Load<Texture>("Wide");
        backdrop=Mat("Back",Color.white);
        village=Quad("Nordic winter",backdrop);village.SetParent(cam.transform,false);village.localPosition=Vector3.forward*22;
        var cloud=Glow(28);
        shadow=Mat("Shade",new Color(.015f,.02f,.06f,.9f));shadow.mainTexture=cloud;
        foot=Quad("Contact",shadow);foot.rotation=Quaternion.Euler(90,0,0);
        sparks=new Brush(Tex(64,64,(x,y)=>{
            float r=Vector2.Distance(new Vector2(x,y),Vector2.one*.5f);
            return Tint(Color.white,Clamp01(1.4f-r*4.8f)+.3f*Exp(-15*r*r));
        }),6400,"Snow");
        stars=new Brush(Tex(96,96,(x,y)=>{
            float a=Abs(x-.5f),b=Abs(y-.5f),r=Sqrt(a*a+b*b);
            return Tint(Color.white,Clamp01(1-r*2)*Exp(-130*a*b)+.4f*Exp(-30*r*r));
        }),950,"Flares");
        haze=new Brush(cloud,1450,"Glints");
        lines=new Brush(Tex(8,128,(x,y)=>{
            float dy=Abs(y-.5f);return new Color(1,1,1,.75f*Exp(-dy*dy*500)+.46f*Exp(-dy*dy*24));
        }),6200,"Aurora streamers");
        storm=Mat("Haze",Color.white);
        storm.mainTexture=Tex(256,256,(x,y)=>{
            // Seamless noise on the torus.
            float a=2*PI*x,b=2*PI*y;
            float px=3+Cos(a)+.7f*Sin(b),py=4+Sin(a)+.7f*Cos(b);
            return new Color(.14f+.8f*PerlinNoise(px*2,py*2),.24f+.69f*PerlinNoise(px*4,py*4),0);
        },true);
        twister=Show("Polar funnel",Surface(52,40,(u,v)=>Spiral(u*2*PI,v,0)),storm);
        var gold=Metal(new Color(1,.64f,.12f));
        var ruby=Metal(new Color(.75f,.023f,.064f),.79f);
        var green=Metal(new Color(.01f,.56f,.44f),.85f);
        var glaze=Metal(Color.white,.13f);glaze.mainTexture=Peppermint();
        var star=Star();var cane=Cane();
        var orb=Surface(26,18,(u,v)=>{
            float a=2*PI*u,h=PI*v;return new Vector3(Cos(a)*Sin(h),-Cos(h),Sin(a)*Sin(h))*.49f;
        });
        var cap=Surface(18,4,(u,v)=>new Vector3(Cos(2*PI*u)*.115f,.454f+.124f*v,Sin(2*PI*u)*.115f));
        var band=Surface(26,4,(u,v)=>new Vector3(Cos(2*PI*u)*.493f,.05f*(v-.5f)+.038f*Sin(u*PI*10),Sin(2*PI*u)*.493f));
        var hook=Surface(16,8,(u,v)=>{
            float rad=.086f+.018f*Cos(2*PI*v);
            return new Vector3(rad*Cos(2*PI*u),.638f+rad*Sin(2*PI*u),.018f*Sin(2*PI*v));
        });
        var lacquer=Mat("NoelFoil",Color.white);
        for(int i=0;i<props.Length;i++){
            Transform tr;
            if(FloorToy(i))tr=MakeFloorToy(i,lacquer);
            else if(i%4==0)tr=Show("Peppermint",cane,glaze);
            else if(i%4==1)tr=Show("Polaris",star,gold);
            else{
                tr=Show("Bauble",orb,i%4==2?ruby:green);Show("Cap",cap,gold,tr);Show("Filigree",band,gold,tr);Show("Wire",hook,gold,tr);
            }
            props[i]=tr;
            float scale=BaseSize(i);
            tr.localScale=Vector3.one*scale;
        }
        SetDressing();
        SetupImpacts();SetupWinterGags();SetupPranks();SetupCelebration();BuildSpectacles();
        // Six filigree branches for near flakes, using a softer core than the glints.
        snowLace=new Brush(Tex(128,128,(u,v)=>{
            u-=.5f;v-=.5f;float r=Sqrt(u*u+v*v);
            float theta=Abs(Repeat(Atan2(v,u)+PI/6,PI/3)-PI/6);
            float x=r*Cos(theta),y=r*Sin(theta);
            float b=Max(Abs(y-.95f*(x-.225f))-.018f,Abs(x-.297f)-.076f);
            float c=Max(Abs(y-1.05f*(x-.33f))-.014f,Abs(x-.375f)-.043f);
            float d=Min(Max(y-.017f,x-.461f),Min(b,c));
            float alpha=Clamp01(.5f-d*63)+.26f*Exp(-r*r*16);
            return Tint(Color.white,Clamp01(alpha));
        }),220,"Lace snow");
        coil=Show("Sugar spring",Surface(190,12,(u,v)=>{
            float a=u*PI*7,h=v*PI*2,r=.9f+.05f*Cos(h);
            return new Vector3(Cos(a)*r,u*.96f+.053f*Sin(h),Sin(a)*r);
        }),glaze);
    }
    readonly float[] startFx={-20,-20,-20};
    public void Special(int kind,float t){startFx[kind-4]=t;}
    // Stagger the shells in banks. Each comet owns its rising trail and
    // burst, so there is no flame or emitter parented to the boots.
    void Specials(float t){
        float age=t-startFx[0];
        if(age<0||age>6.05f)return;
        if(age<3.08f){
            for(int i=0;i<13;i++){
                float side=(i&1)==0?-1:1;
                int rank=i/2;
                float u=age-(i<6?.29f+.048f*i:.85f+.113f*(i-6));
                if(u<0)continue;
                float height=rank%3==0?2.53f:rank%3==1?3.47f:3.09f;
                var target=P(i==12?0:side*(rank%3==1?.63f:1.18f),height+.23f*SeedFx(i),.52f+.84f*SeedFx(i+7));
                FireworkShell(i,u,P(side*.17f,.08f,.09f),target,.48f+.16f*SeedFx(i+23));
            }
        }
        // A single stray spark skips past each boot and seems to go out.
        if(Theme!="plaza"&&age>=2.62f&&age<4.15f){
            float hop=StepAt(age,3.18f,3.43f);
            float x=Lerp(-.97f,-.34f,StepAt(age,2.62f,3.12f))+.69f*hop-.35f*StepAt(age,3.55f,3.85f);
            float dim=1-GateAt(age,3.54f,3.73f,3.97f,4.11f)*.95f;
            var spark=P(x,.057f+.235f*Sin(PI*hop),-.29f);
            stars.Dot(spark,.38f*dim,Color.white,t*8);
            haze.Dot(spark,.58f,Tint(Amber,.68f*dim));
            for(int i=0;i<14;i++){
                float q=Repeat(4*age+i*.382f,1);
                var p=spark+P(.18f*Sin(2.4f*i)*q,.49f*q*(1-q),-.12f*q);
                sparks.Dot(p,.06f,Tint(i%2==0?Amber:Rose,(1-q)*dim));
            }
        }
        for(int i=0;i<7;i++){
            float u=age-4.15f-.04f*i;
            if(u<0)break;
            FireworkShell(i+4,u,P(0,.07f,-.07f),P((i-3)*.44f,3.39f-.31f*Abs(i-3),1.28f),.46f+.04f*(i%3));
        }
    }
    // Render after the shared flame and smoke batches have been reset.
    // The two impact beats match the actual boot planting times in Nicholas.
    void FireworkCinder(float age,Nicholas santa){
        if(age<2.62f||age>4.19f)return;
        var first=santa.BootL;
        var next=santa.BootR;
        if(first.x>next.x){var swap=first;first=next;next=swap;}
        first+=P(-.038f,0,-.257f);first.y=.049f;
        next+=P(.036f,0,-.257f);next.y=.049f;
        float approach=StepAt(age,2.62f,2.97f);
        float leap=InverseLerp(3.19f,3.39f,age);
        float scuttle=StepAt(age,3.54f,3.76f);
        var p=Vector3.Lerp(P(-.97f,.071f,-.35f),first,approach);
        p=Vector3.Lerp(p,next,leap);
        p=Vector3.Lerp(p,P(0,.06f,-.14f),scuttle);
        p.y+=1.51f*leap*(1-leap);
        float burn=GateAt(age,2.62f,2.83f,3.164f,3.19f)+
            GateAt(age,3.19f,3.32f,3.508f,3.55f)+.91f*GateAt(age,3.994f,4.129f,4.14f,4.18f);
        if(burn>.05f){
            float lift=.47f+.074f*Sin(age*34);
            for(int j=-1;j<=1;j++){
                var foot=p+P(.055f*j,0,0);
                var trail=P(.087f*j+.033f*Sin(age*25+j),(.16f+.84f*burn)*(lift-.11f*Abs(j)),0);
                Flame(foot,trail,.34f-.064f*Abs(j),burn,38+j);
            }
            haze.Dot(p+Vector3.up*.09f,.74f,Tint(new Color(1,.28f,.042f),burn*.76f));
            if(burn>.41f)IgniteParcels(p,.121f);
        }
        var flare=Tint(Amber,.19f+.77f*burn);
        stars.Dot(p,.14f+.17f*burn,flare,age*7);
        for(int i=0;i<16;i++){
            float q=Repeat(4.37f*age+i*.382f,1);
            var point=p+P(.19f*Sin(2.4f*i)*q,1.17f*q*(1-q),-.12f*q);
            sparks.Dot(point,.053f,Tint(i%2==0?Amber:Rose,(1-q)*flare.a));
        }
        for(int i=0;i<2;i++){
            float a=age-(i==0?3.19f:3.54f);
            if(a<0||a>.54f)continue;
            var anchor=i==0?first:next;
            for(int j=0;j<20;j++){
                var v=RadFx(j*2.4f)*(.63f+1.48f*SeedFx(37+j))+Vector3.up*(1.08f+2.57f*SeedFx(110+j));
                var q=anchor+v*a-Vector3.up*(9.7f*a*a);
                if(q.y>0)lines.Line(q,q-(v-Vector3.up*(19.4f*a))*.039f,.02f,Tint(Amber,1-a/.54f));
                if(j<5)Puff(anchor+P(a*Signed(j)*.35f,.11f+a*.64f,0),.25f+a*.57f,
                    .49f*EaseFx(.54f,.12f,a),j,Exp(-9*a),.41f);
            }
        }
    }
    void FireworkShell(int id,float age,Vector3 origin,Vector3 center,float travel){
        float s=age-travel;
        if(s>1.19f)return;
        Color hue=id%5==0?Rose:id%5==1?Mint:id%5==2?Amber:id%5==3?Lilac:Ice;
        if(s<.24f){
            for(int j=0;j<22;j++){
                float u=(age-j*.011f)/travel;
                if(u<0||u>1)continue;
                float k=1-j/22f;
                var p=Vector3.Lerp(origin,center,u);
                p.y+=.51f*u*(1-u);
                p.x+=.1f*Sin(PI*u)*(id%2==0?1:-1);
                p+=RadFx(2.4f*j+id)*(.097f*(1-k));
                sparks.Dot(p,.048f+.064f*k,Tint(Color.Lerp(hue,Color.white,k*k),k));
                if(j==0){stars.Dot(p,.39f,hue,id);haze.Dot(p,.77f,Tint(hue,.62f));}
            }
        }
        if(s<0)return;
        float flash=1-StepAt(s,.018f,.21f);
        haze.Dot(center,1.78f,Tint(hue,.63f*flash));
        stars.Dot(center,1.19f,Tint(Color.white,flash),id);
        for(int j=0;j<78;j++){
            float a=j*2.39996f+id;
            float r=SeedFx(j+83*id);
            float life=.74f+.45f*SeedFx(j+91);
            if(s>life)continue;
            float size=j<21?.34f:.54f+.5f*r;
            var ray=P(Cos(a),Sin(a),.46f*Sin(j*5))*size;
            float trail=Max(0,s-.061f-.09f*r);
            var p=center+ray*(1-Exp(-4*s))-Vector3.up*(s*s*.62f);
            var tail=center+ray*(1-Exp(-4*trail))-Vector3.up*(trail*trail*.62f);
            Color c=Color.Lerp(j<21?Amber:hue,Color.white,.29f+flash*.68f);
            float light=(1-StepAt(s,.39f,life))*(.83f+.17f*Sin(32*s+12*j));
            lines.Line(p,tail,.022f,Tint(c,.86f*light));
            sparks.Dot(p,.067f,Tint(c,light));
            if(j%7==0)stars.Dot(p,.19f,Tint(c,light),a);
        }
    }
    static float BaseSize(int i)=>i==4?.324f:i==5?.34f:i==8?.35f:i==11?.371f:(i%4==0?.49f:i%4==1?.29f:.275f)*(1-.13f*(i%3));
    static Vector3 Spiral(float a,float v,float t) {
        float r=.31f+2.55f*Pow(v,1.45f)+.09f*Sin(v*13);
        return new Vector3(Cos(a)*r+.36f*Sin(5.6f*v+t),v*5.55f,Sin(a)*r+.34f);
    }
    public void Burst(Vector3 point,Color col,int n,float strength){
        for(int i=0;i<n;i++){
            var dir=Random.onUnitSphere;
            float life=Random.Range(.29f,1.25f);
            bursts[cursor]=new Fleck{p=point,v=(dir+Vector3.up*.45f)*Random.Range(.48f,1.28f)*strength,life=life,total=life,c=Color.Lerp(col,Color.white,Random.value*.69f)};
            cursor=(cursor+1)%bursts.Length;
        }
    }
    // Once the field lets go, the same contact solver as for loose gifts takes
    // over at the current position and velocity, including on early rescue.
    float gravityPhase,gravityCycle,gravityStarted,cyclonePhase,flightBank,cycloneStarted;
    static void ReleaseOrnament(FloorItem item,Vector3 p,Vector3 v){
        item.aloft=false;
        p.y=Max(0,p.y-item.Support(item.rotation));
        item.offset=p;
        item.velocity=v;
        item.model.SetPositionAndRotation(item.Position,item.rotation);
    }
    void Ornaments(float dt,float pull){
        // The funnel can fade before its load comes down. Keep this clock
        // separate from the six-second animal and scenery animation.
        float stormAge=time-giftAt;
        bool vortex=gift==1&&Theme=="plaza"&&stormAge>0&&stormAge<Stage.EffectTime(1);
        bool cyclone=vortex||cyclonePhase>0;
        float phase=vortex?stormAge/6f:cyclone?cyclonePhase:gravityPhase;
        float touchdown=landed-giftAt;
        if(touchdown<5.42f||touchdown>6.22f)touchdown=6.22f;
        bool weightless=Theme=="plaza"&&gravityPhase>0;
        for(int i=0;i<stock.Length;i++){
            var item=stock[i];
            if(item.missing)continue;
            Vector3 ground=item.Position;
            if(pull>0&&!item.falling&&(item.kind==1||item.kind==2)){
                MagnetOrnament(item,pull,i);
                continue;
            }
            if(item.falling||phase<=0){
                if(item.aloft){
                    ReleaseOrnament(item,item.airPosition,item.velocity);
                    item.Contact(item.Position,item.offset.y);
                }else item.airPosition=ground;
                continue;
            }
            bool box=item.kind==4;
            float seed=Repeat(.618034f*i+.11f,1),r=Repeat(.367f*i+.29f,1);
            // Light ornaments lift first. Boxes settle before the smaller pieces.
            float start=.014f+.061f*seed+(1-item.mobility)*.155f;
            float release=.65f+r*.096f+(box?-.043f:0);
            if(weightless){
                // Hand off to the floor solver about 0.6s before touchdown.
                release=.71f+.072f*r-(box?.051f:0);
            }else if(vortex){
                // The first heavy box lets go just after Santa hits. The
                // lighter decorations hang in the collapsing column longer.
                release=(touchdown+.043f+.125f*r+(box?0:.119f))/6f;
            }
            float rise=StepAt(phase,start,start+(cyclone?.142f:.232f));
            if(rise<=0||(!item.aloft&&phase>=release)){item.airPosition=ground;continue;}
            item.aloft=true;

            float age=Min(phase,release)-start,angle=i*2.39996f+Repeat(giftAt*.84f,2*PI);
            float level=.88f+2.08f*r+(box?-.21f:.12f);
            Vector3 target,drift;
            if(vortex){
                // Keep the actual orbit continuous across a gift hand-off.
                // The local clock rewinds at that point, the angular one does not.
                float orbit=time-cycloneStarted;
                float curl=StepAt(stormAge,4.45f,5.65f);
                float speed=3.18f+.73f*seed;
                // Integral of the smooth velocity ramp used at release.
                float ramp=InverseLerp(4.45f,5.65f,stormAge);
                float lost=Max(0,stormAge-5.65f)+1.2f*ramp*ramp*ramp*(1-.5f*ramp);
                float spin=orbit*speed-1.49f*lost;
                angle=i*2.39996f+Repeat(cycloneStarted*.84f,2*PI)+spin;
                float radius=.68f+.164f*level+.13f*seed;
                float depth=Sin(angle);
                float height=level+.25f*Sin(1.42f*angle);
                float behind=1.04f+radius*depth;
                // Carry the last sweep up over Santa instead of letting
                // every foreground pass appear to hit the floor.
                float near=1-StepAt(behind,-.19f,.65f);
                height=Lerp(height,.79f+.52f*seed,near);
                float crown=2.32f+.92f*r+.19f*depth;
                target=new Vector3(radius*Cos(angle),Lerp(height,crown,curl),behind);
                drift=new Vector3(-depth,0,Cos(angle))*(radius*(speed-1.49f*curl));
            }else if(cyclone){
                angle+=age*(18.6f+seed*3.7f);
                float radius=.72f+.155f*level+.21f*seed;
                // Twist up the outside of the funnel. The near side dips low
                // across the centre to leave the actor's face unobstructed.
                target=new Vector3(radius*Cos(angle),level+.33f*Sin(angle*1.63f),
                    .69f+radius*Sin(angle));
                float near=(1-StepAt(target.z,-.35f,.47f))*(1-StepAt(Abs(target.x),.58f,1.05f));
                target.y=Lerp(target.y,.33f+.37f*seed,near);
                drift=new Vector3(-Sin(angle),0,Cos(angle))*(radius*1.56f);
            }else if(weightless){
                // Each parcel floats in a small orbit on its own side of Santa.
                // Keep the tangent at release so the landing isn't a rewind.
                float rate=6.3f+3.4f*r;
                float a=i*2.39996f+(gravityCycle-start)*rate;
                float lane=Sign(ground.x)*(.8f+.53f*seed);
                target=new Vector3(lane+.18f*Sin(a),level+.24f*Cos(1.8f*a),
                    .51f+1.68f*seed+.41f*Cos(a));
                drift=new Vector3(.18f*Cos(a),-.432f*Sin(1.8f*a),-.41f*Sin(a))*(rate/Stage.EffectTime(0));
            }else{
                angle+=age*(6.3f+3.4f*r);
                // Let low foreground ornaments drift across the toes as
                // the field weakens instead of crowding both outer edges.
                float near=1-StepAt(ground.z,-.33f,.41f);
                float settle=near*StepAt(phase,.45f,release);
                float lane=Sign(ground.x)*(.58f+.69f*seed);
                float x=Lerp(lane,ground.x*.58f,settle)+.24f*Sin(angle);
                target=new Vector3(x,level+.24f*Cos(angle*1.8f),
                    Lerp(.54f*ground.z+.84f*seed,-.49f,settle)+(.66f-.48f*settle)*Cos(angle));
                drift=new Vector3(.64f*Cos(angle),0,-(.93f-.68f*settle)*Sin(angle));
            }
            target.z=Clamp(target.z,-.74f,cam.aspect>1?2.2f:3.11f);
            float edge=.238f*(6+target.z)-item.radius;
            target.x=Clamp(target.x,-edge,edge);
            item.velocity=drift*item.mobility+Vector3.down*(.41f+.35f*r);
            float pivot=item.pivot;
            Vector3 centre=ground+Vector3.up*pivot;
            Vector3 point=Vector3.Lerp(centre,target,rise);
            // Complete whole rotations around the centre of mass. Interpolating
            // toward an arbitrary quaternion can reverse at the 180 degree seam.
            float turns=InverseLerp(start,release,phase)*(seed>.5f?1:-1);
            float turn=360*SmoothStep(0,1,Abs(turns))*Sign(turns);
            if(vortex)turn=180*Sign(turns)*(StepAt(phase,start,.29f)
                +2*StepAt(phase,.30f,.71f)+StepAt(phase,.72f,.91f));
            var rot=Quaternion.Euler(turn*(cyclone?2:1),turn,turn*(r>.5f?1:-1))*item.rotation;
            Vector3 p=point-rot*(Vector3.up*pivot);
            p.y=Max(p.y,item.Support(rot));
            var velocity=Vector3.ClampMagnitude((p-item.airPosition)/Max(.001f,dt),7);
            if(phase>=release){
                if(vortex){
                    item.velocity.x=velocity.x;
                    item.velocity.z=velocity.z;
                }
                ReleaseOrnament(item,p,item.velocity);
                item.Contact(p,item.offset.y);
                continue;
            }
            item.model.SetPositionAndRotation(p,rot);
            if(Unsupported(p,-.72f*item.radius))item.contact.gameObject.SetActive(false);
            else item.Contact(point,point.y-centre.y+item.offset.y);
            item.airPosition=p;
            if(rise<.1f)continue;
            Color c=cyclone?Ice:i%2==0?Amber:Mint;
            stars.Dot(point+new Vector3(-.27f,.33f,-.33f)*item.size,.18f,
                Tint(Color.white,rise*Pow(.5f+.5f*Sin(time*6+i),4)));
            if(cyclone)lines.Line(point,point-velocity*.071f,.024f,Tint(c,rise*.42f));
        }
    }
    float landed=-10;
    public void Landing(float t){landed=t;}
    void Weather(float t,float wind,Nicholas santa){
        float ageSnow=WinterAct.Get(1).Local(t-taps[1]);
        float snow=SmoothStep(0,1,ageSnow/.27f)*SmoothStep(1,0,(ageSnow-1.07f)/.39f);
        if(Theme=="plaza")snow=StepAt(t,snowStart,snowStart+.19f)*(1-StepAt(t,snowStop-.37f,snowStop));
        bool naturalSnow=Theme=="plaza"&&snow>0&&wind<.01f;
        if(naturalSnow){
            float elapsed=Clamp(t-snowLast,0,.08f);snowLast=t;
            snowBoost=MoveTowards(snowBoost,snowTarget,elapsed*2.5f);
            snowClock+=elapsed*(.57f+.82f*snowBoost);
            snowSlip+=elapsed*(.017f+.31f*snowBoost);
        }
        Shader.SetGlobalFloat("_Snowfall",snow*(naturalSnow?.5f+.72f*snowBoost:1));
        float power=Max(snow,wind);
        if(power>.001f){
            float f=Tan(cam.fieldOfView*Deg2Rad*.5f);
            for(int j=0;j<(wind>.12f?1720:Theme=="plaza"?455+FloorToInt(1090*snowBoost):735+FloorToInt(550*snowBoost));j++){
                float q=naturalSnow?SeedFx(j+3267):Repeat(j*.618034f,1),speed=.16f+.22f*q+.24f*wind;
                float y=1.07f-1.14f*Repeat(j*.43257f+t*speed,1);
                float x=1.22f*Repeat(j*.758323f+wind*(t*.09f+.24f*Sin(5*y+t*3))+.024f*Sin(3*t+j),1)-.11f;
                if(wind<.01f){
                    if(naturalSnow){
                        y=1.04f-Repeat(1.07f*SeedFx(j+5127)+snowClock*(.55f+.56f*q),1.07f);
                        x=1.22f*Repeat(j*.758323f+snowSlip*(.51f+.49f*q)+(.019f+.026f*snowBoost)*Sin(3*t+j+2*y),1)-.11f;
                    }else y=1.04f-Repeat(j*.61237f*.82f+(t-taps[1])*(.55f+.56f*q),1.07f);
                }
                float d=2.6f+Repeat(j*.349912f,1)*6;
                var p=cam.transform.TransformPoint(new Vector3((2*x-1)*f*d*cam.aspect,(2*y-1)*f*d,d));
                float size=(.003f+.008f*q*q)*d*(naturalSnow?.89f+1.04f*snowBoost:1);
                var c=Tint(new Color(.87f,.95f,1),power*(.32f+.54f*q));
                sparks.Dot(p,size,c);
                if(naturalSnow&&snowBoost>.5f&&j%5==0){
                    float gust=(snowBoost-.5f)*2;
                    lines.Line(p,p+new Vector3(-.89f,1.61f,0)*size*gust,.12f*size,Tint(c,.46f*gust*c.a));
                }
                if(wind>.12f&&j%4==0)lines.Line(p,p+new Vector3(-size*(.32f+wind*2.65f*Cos(y*5+t*3)),size*1.21f,0),size*.24f,c);
                if(j%17==0)haze.Dot(p,size*5,Tint(Color.white,power*.13f));
                if(wind>.01f&&j%17==0){
                    for(int k=0;k<3;k++){
                        float a=k*PI/3+t*1.9f+j;
                        var v=new Vector3(Cos(a),Sin(a),0)*size*1.14f;
                        lines.Line(p-v,p+v,.16f*size,c);
                    }
                }
            }
        }
        if(wind>.01f)for(int j=0;j<420;j++){
            float q=Repeat(j*.6712f,1),v=Repeat(j*.49291f+t*(.26f+.14f*q),1),a=j*2.39996f+t*(4.2f+q*1.6f);
            var p=Spiral(a,v,0)+new Vector3(.32f*Cos(j),.09f*Sin(j),.33f*Sin(j*3));
            float alpha=wind*Sin(v*PI)*(.009f+.035f*q)*Lerp(.1f,1,InverseLerp(.38f,1.15f,Vector2.Distance(p,santa.Face)));
            haze.Dot(p,1.17f+.79f*q,Tint(new Color(.8f,.93f,1),alpha),.38f*Sin(a),.31f);
        }
        float uLand=t-landed;{float u=uLand;
        if(u>=0&&u<1.45f){
            for(int j=0;j<164;j++){
                float a=j*2.4f,q=Repeat(j*.618034f,1),r=(1-Exp(-5*u))*(.51f+q*1.26f);
                var p=new Vector3(r*Cos(a),.04f+Max(0,u*(3.1f*q-3.9f*u)),r*Sin(a));
                haze.Dot(p,.39f+u*.43f,Tint(Color.white,.029f*(1-u/1.45f)));
                sparks.Dot(p,.07f,Tint(Ice,1-u/1.45f));
            }
            for(int j=0;j<5;j++){
                float a=t*5+j*PI*.4f;
                var p=santa.Face+new Vector3(.47f*Cos(a),.37f+.1f*Sin(2*a),.4f*Sin(a));
                stars.Dot(p,.17f,Tint(Amber,Sin(PI*u/1.45f)),a*.47f);
            }
        }
        }
        if(naturalSnow){
            // Keep large six-armed crystals circulating throughout a combo.
            // Integrate velocity so changing level never restarts their fall.
            float f=Tan(cam.fieldOfView*Deg2Rad*.5f);
            float amount=38+106*snowBoost;
            for(int i=0;i<amount;i++){
                float depth=SeedFx(i+1367),r=SeedFx(i+831);
                float y=1.065f-Repeat(1.13f*SeedFx(i+465)+snowClock*(.89f-.42f*depth),1.13f);
                float x=1.18f*Repeat(SeedFx(i+1741)+snowSlip*(1-.5f*depth)+.037f*Sin(i*1.37f+3*y+2*t),1)-.09f;
                float d=2.21f+depth*4.44f;
                var p=cam.transform.TransformPoint(new Vector3((2*x-1)*f*d*cam.aspect,(2*y-1)*f*d,d));
                float size=(.014f+.019f*(1-depth))*(.94f+1.25f*snowBoost)*d;
                float alpha=snow*(.81f-.37f*depth)*Clamp01(amount-i);
                snowLace.Dot(p,size,Tint(new Color(.88f,.96f,1),alpha),i+snowClock*(2-4*r),.81f+.17f*Sin(i+3*t));
            }
        }else if(snow>.01f){
            float age=ageSnow;
            float f=Tan(cam.fieldOfView*Deg2Rad*.5f);
            for(int i=0;i<145;i++){
                float r=Repeat(i*.754877f,1),near=Repeat(i*.432313f,1);
                float y=1.05f-(age-.67f*r)*(.85f+.58f*near);
                if(y<-.035f||y>1.035f)continue;
                float x=.01f+.98f*Repeat(i*.58131f,1)+.034f*Sin(4*age+i*1.37f);
                float d=2.8f+near*3.6f;
                Vector3 p=cam.transform.TransformPoint(new Vector3((2*x-1)*f*d*cam.aspect,(2*y-1)*f*d,d));
                float size=(.011f+.022f*(1-near))*d;
                snowLace.Dot(p,size,Tint(new Color(.88f,.96f,1),snow*(.7f-.35f*near)),i+age*(2-4*r),.67f+.29f*Sin(i+4.3f*age));
            }
        }
    }
    void Snow(float t,float fly,float wind,float save){
        if(Theme=="plaza")for(int i=0;i<430;i++){
            float u=Repeat(i*.7548777f,1),s=Repeat(i*.56984f,1);
            float x=(u-.5f)*11+.17f*Sin(t+i*3.78f);
            float y=Repeat(i*.36911f*9-t*(.28f+.5f*u),9)-2;
            float z=(s-.4f)*9;
            var p=new Vector3(x,y,z);
            float size=.021f+.053f*Repeat(i*.739f,1);
            float a=(.15f+.64f*s)*(.74f+.26f*Sin(i+t*2));
            if(s<.095f)haze.Dot(p,size*2.9f,Tint(Color.white,a*.79f));
            else sparks.Dot(p,size,Tint(new Color(.82f,.92f,1),a));
        }
        if(fly+wind>.01f){
            for(int i=0;i<340;i++){
                float a=i*2.39996f+t*(.6f+3*wind);
                float v=Repeat(i*.618034f+t*(.22f+.14f*Sin(i)),1);
                float r=.9f+.7f*Sin(i*22.2f);
                var b=new Vector3(r*Cos(a),v*4.23f,r*Sin(a));
                var p=Vector3.Lerp(b,Spiral(a,v,t*1.82f)+new Vector3(.23f*Cos(i),0,.29f*Sin(i)),wind);
                float opacity=Sin(v*PI)*Clamp01(fly+wind);
                Color c=Color.Lerp(Ice,Color.white,.5f+.5f*Sin(i));c.a=opacity;
                sparks.Dot(p,.028f+.025f*Abs(Cos(i*1.51f)),c);
                if(i%4==0)stars.Dot(p,.13f,c,a);
                if(i%3==1)lines.Line(p,p+new Vector3(.12f*Sin(a)*wind,-.066f,0),.009f,c);
            }
        }
    }
    void ShedSnow(float age,Nicholas santa){
        // Each shoulder jolts in turn. The heavier clumps separate from the
        // hat, collar and cuffs first, followed by the last dry powder.
        for(int i=0;i<136;i++){
            float side=(i&1)==0?-1:1,seed=SeedFx(i+22);
            float a=age-6.29f-.37f*seed-.056f*(i%3);
            if(a<0||a>.48f)continue;
            var p=i%3==0?santa.HatTop:i%3==1?santa.Face:santa.center;
            float radius=i%3==0?.086f:i%3==1?.186f:.383f;
            p+=new Vector3(side*(radius+a*(.66f+2.32f*SeedFx(i+39))),
                .068f*Cos(i)+a*(.64f+1.47f*seed-9.13f*a),-.15f-.49f*a-.1f*Sin(i));
            if(p.y<.014f)continue;
            float alpha=1-StepAt(a,.19f,.48f);
            sparks.Dot(p,.059f+.108f*seed,Tint(Color.white,alpha));
            if(i%3==0)haze.Dot(p,.28f+.43f*a,Tint(Ice,.23f*alpha));
        }
    }
    void Ribbons(float t,float fly,float wind,float spring,float save,Vector3 center){
        storm.SetFloat("_Strength",wind*.75f);twister.gameObject.SetActive(wind>.005f);
        twister.localRotation=Quaternion.Euler(0,t*88,0);
        if(wind>.02f)for(int i=0;i<1430;i++){
            float q=Repeat(i*.67123f,1),v=Repeat(i*.31671f+t*(.31f+.29f*q),1);
            float a=i*2.39996f+t*(4.2f+q*2.4f);
            var p=Spiral(a,v,0)+new Vector3(.28f*Cos(i*3),0,.38f*Sin(i));
            if(i%3==0)p=new Vector3(Repeat(q*7+t*2.7f,7)-3.5f,4.7f-v*5,Sin(i*35)*2);
            float flakeAlpha=wind*(.28f+.63f*q)*Sin(PI*v);
            var c=Tint(Color.white,flakeAlpha);
            sparks.Dot(p,.021f+.049f*q,c);
            if(i%4==0)lines.Line(p,p+new Vector3(.065f*Sin(a),-.021f,0),.014f,c);
            if(i%7==0)haze.Dot(p,.54f,Tint(Color.white,.064f*flakeAlpha));
        }
        if(fly>.01f)for(int j=0;j<13;j++){
            float a=j*2.39996f,r=.65f+.55f*Abs(Sin(j));
            float h=Repeat(j*.374f+t*.49f,1);
            Vector3 p=new Vector3(Cos(a)*r,h*3.4f,Sin(a)*r+.4f);
            float f=fly*Sin(PI*h);
            lines.Line(p,p+Vector3.down*.61f,.058f,Tint(Ice,.32f*f));
            for(int k=0;k<2;k++){
                Vector3 tip=p-Vector3.up*k*.079f;
                for(int side=-1;side<=1;side+=2)lines.Line(tip,tip+new Vector3(.056f*side,-.051f,0),.02f,Tint(Ice,f));
            }
            stars.Dot(p,.18f,Tint(Ice,f));
        }
        coil.gameObject.SetActive(spring>.014f);
        if(Theme=="plaza"&&gift==2&&spring>.014f){
            float age=t-giftAt;
            float tip=GateAt(age,2.86f,3.02f,3.09f,3.39f);
            coil.localScale=new Vector3(.84f,PlazaArc.SpringHeight(age),.84f);
            coil.localRotation=Quaternion.Euler(0,0,-9*tip);
        }else{
            coil.localScale=new Vector3(1,spring*(.12f+.24f*(.5f+.5f*Sin(10*t))),1);
            coil.localRotation=Quaternion.identity;
        }
        if(save>.02f){
            for(int side=-1;side<=1;side+=2)for(int j=0;j<10;j++){
                Vector3 prev=default;
                float phase=j/9f;
                for(int k=0;k<=22;k++){
                    float q=k/22f;
                    var p=center+new Vector3(side*(.16f+q*(1.18f-.61f*phase)),.29f+Pow(q,1.5f)*(1.48f-.77f*phase)-phase*.68f+.15f*Sin(q*PI+t*6),.47f);
                    if(k>0){
                        lines.Line(prev,p,.107f*Sin(q*PI),Tint(j%2==0?Amber:Mint,.76f*save));
                        lines.Line(prev,p,.018f,Tint(Color.white,.5f*save));
                    }
                    prev=p;
                }
                stars.Dot(prev,.22f,Tint(Amber,save));
            }
        }
        float alpha=Clamp01(save+spring+wind+fly)*(save>.01f?1:SmoothStep(0,1,(t-landed)/1.34f));
        var glow=save>.05f?Mint:spring>.02f?Rose:wind>.05f?Lilac:Ice;
        if(alpha>.01f)for(int j=0;j<3;j++){
            Vector3 prev=default;float r=.59f+j*.24f;
            for(int k=0;k<=90;k++){
                float a=k*2*PI/90;float f=Pow(.5f+.5f*Sin(a*3-6*t+j),2);
                var p=new Vector3(Cos(a)*r,.037f+j*.022f,Sin(a)*r);
                if(k>0){
                    lines.Line(prev,p,.067f,Tint(glow,alpha*(.24f+.48f*f)));
                    lines.Line(prev,p,.013f,Tint(Color.white,alpha*(.16f+.8f*f)));
                }
                prev=p;
            }
        }
    }
    // The launch point is exactly the overlay seat. The arc travels into the scene in depth.
    void Signature(Visitor[] slots,Nicholas santa){
        for(int i=0;i<slots.Length;i++){
            var v=slots[i];if(v==null)continue;
            if(v.type!="gift"||v.effect>3)continue;
            float phase=(time-v.start)/.67f;if(phase<0||phase>=1)continue;
            var seat=Hud.Seat(i,cam.aspect>1,time,v);
            Vector3 p0=cam.ViewportToWorldPoint(new Vector3(seat.x,1-seat.y,4.9f));
            Vector3 p2=v.effect==2?Vector3.up*.08f:v.effect==3?santa.center:i==1?santa.Right:santa.Left;
            Vector3 p1=(p0+p2)*.5f+new Vector3((i==1?1:-1)*.58f,.31f,-.66f);
            Color c=v.effect==0?Ice:v.effect==1?Lilac:v.effect==2?Rose:v.effect==3?Mint:Amber;
            Vector3 prior=p0;
            for(int j=0;j<=23;j++){
                float u=Clamp01(phase*1.49f-.49f*(1-j/23f));
                Vector3 p=Vector3.Lerp(Vector3.Lerp(p0,p1,u),Vector3.Lerp(p1,p2,u),u);
                if(j>0){
                    float weight=j/23f;
                    lines.Line(prior,p,.076f*weight,Tint(c,.74f*weight));
                    lines.Line(prior,p,.018f*weight,Tint(Color.white,.82f*weight));
                }
                prior=p;
            }
            float power=Sin(phase*PI);
            stars.Dot(prior,.45f*power,Tint(ivorySpark,power),time*7);
            haze.Dot(prior,.82f*power,Tint(c,power));
        }
    }
    static readonly Color ivorySpark=new Color(1,.92f,.66f);
    float heartAt=-10,giftAt=-10;bool launch;int gift;
    readonly float[] taps={-10,-10,-10};
    public void Settle(){snowStop=0;ClearMoonCues();StopSpectacle();ClearImpacts();ClearCelebration();ClearPranks();ClearWinterGags();landed=giftAt=heartAt=-10;gravityPhase=gravityCycle=cyclonePhase=0;for(int j=0;j<3;j++)startFx[j]=-20;for(int i=0;i<taps.Length;i++)taps[i]=-10;}
    float snowBoost;
    public void Snow(float now,bool overlap){
        snowBoost=overlap?Min(1,snowBoost+.34f):0;
        if(overlap&&now-taps[1]<1.8f)return;
        taps[1]=now-(overlap?.53f:0);
    }
    public void Flick(int kind,float now){taps[kind]=now;}
    public void Hearts(float now,bool burst){heartAt=now;launch=burst;}
    public void Salute(int kind,float now){
        giftAt=now;gift=kind;flightBank=Sign(Sin(walk));
        if(kind==0)gravityStarted=now;
        if(kind==1)cycloneStarted=now;
    }
    void Reactions(float t,Nicholas santa){
        float h=t-heartAt;
        if(h>=0&&h<2.2f)for(int j=0;j<(launch?38:13);j++){
            float u=(h-j*.009f)/.73f;if(u<0||u>=1)continue;
            var center=new Vector3((j%2==0?1:-1)*(.36f+.53f*u+.16f*Sin(11*u+j)),.55f+2.3f*u,-.66f);
            float r=(launch?.156f:.112f)*(.8f+.48f*Abs(Sin(j)))*Sin(PI*u);
            Color c=Tint(new Color(1,.16f,.32f),.96f*Sin(PI*u));
            Vector3 prev=default;
            for(int k=0;k<=26;k++){
                float a=k*PI/13;
                var p=center+r*new Vector3(Pow(Sin(a),2)*Sin(a),(.81f*Cos(a)-.31f*Cos(2*a)-.125f*Cos(3*a)-.0625f*Cos(4*a)),0);
                if(k>0)lines.Line(prev,p,.032f,c);
                prev=p;
            }
            haze.Dot(center,r*3,c);
        }
        float s=t-giftAt;
        if(gift!=1&&s>0&&s<2.4f)for(int j=0;j<5;j++){
            float u=(s-.15f*j)/1.65f;if(u<0||u>1)continue;
            float a=j*2.4f;
            var core=new Vector3(.91f*Cos(a),2.4f+.54f*Sin(a),.42f);
            Color c=Tint(gift==1?Color.white:gift==2?Rose:Amber,Sin(PI*u));
            for(int k=0;k<43;k++){
                float dir=k*2.4f;
                var ray=new Vector3(Cos(dir),Sin(dir),.38f*Sin(k))*((1-Exp(-u*4))*(.46f+.25f*Sin(k*7)));
                var p=core+ray-Vector3.up*(u*u*.68f);
                lines.Line(p,p-.22f*ray,.016f,c);stars.Dot(p,.09f,c,dir);
            }
        }
    }
    public void Draw(float t,float dt,float fly,float wind,float spring,float save,float lift,Nicholas santa,float shake,Visitor[] slots){
        time=t;
        float phase=(t-giftAt)/Stage.EffectTime(gift);
        gravityCycle=gravityPhase=gift==0&&phase>0&&phase<1?phase:0;
        if(Theme=="plaza"&&gravityPhase>0){
            // A consecutive gift rewinds giftAt, but never rewinds an orbit
            // or brings the cast down for a second takeoff.
            gravityCycle=(t-gravityStarted)/Stage.EffectTime(0);
            gravityPhase=Max(phase,Min(gravityCycle,Stage.FloatHandoff/Stage.EffectTime(0)));
        }
        // The final 1.1 seconds belong to the snow shedding, after touchdown.
        cyclonePhase=gift==1&&t>giftAt&&t-giftAt<6f?(t-giftAt)/6f:0;
        Shader.SetGlobalVector("_Protect",santa.Face);
        Shader.SetGlobalVector("_Weather",new Vector4(fly,wind,spring,save));
        Shader.SetGlobalFloat("_Now",t);
        // The ground in the painted village and the physical floor must travel together.
        // Rotate and translate the camera only on impacts. Never track vertical jumps.
        if(spectacle==12&&cam.fieldOfView>35){
            float age=t-began;
            cam.fieldOfView-=6.2f*GateAt(age,1.84f,3.13f,3.58f,4.23f)
                              +4.3f*GateAt(age,7.43f,7.99f,8.45f,9.15f);
        }
        float h=44*Tan(cam.fieldOfView*Deg2Rad*.5f);
        Vector3 jolt=new Vector3(.034f*Sin(42*t),.048f*Sin(51*t),0)*shake;
        if(shake<.016f)jolt=Vector3.zero;
        cam.transform.position=new Vector3(0,1.55f,-6)+jolt;
        cam.transform.rotation=Quaternion.Euler(0,0,.31f*Sin(t*5.2f)*wind+.29f*shake*Cos(t*47));
        village.localRotation=Quaternion.Inverse(cam.transform.rotation);
        village.localPosition=Vector3.forward*22-jolt*(22f/6);
        backdrop.mainTexture=SceneTexture(cam.aspect>1);
        float safety=(Theme=="ancient"?1.002f+.023f*Clamp01(Abs(wind)+shake*4):1.025f)+(spectacle==10?0:Max(0,shake-.32f)*.033f);
        float ratio=Theme=="plaza"?cam.aspect:(float)backdrop.mainTexture.width/backdrop.mainTexture.height;
        float height=h*safety*Max(1,cam.aspect/ratio);
        village.localScale=new Vector3(height*ratio,height,1);
        SceneFrame(t,santa);
        var center=santa.center;
        foot.position=new Vector3(center.x*.87f,.015f,center.z);
        foot.localScale=new Vector3(2.4f+lift,.95f+lift,1)*santa.StageSize*(spectacle==13?1-GateAt(t-began,1.16f,1.56f,4.19f,5.1f):1);
        shadow.SetColor("_Tint",new Color(.008f,.009f,.05f,.91f-.37f*lift));
        Nights(t,dt,santa);Ornaments(dt,MagneticPull(t,santa));
        if(Theme=="moon"){
            Shader.SetGlobalFloat("_Snowfall",0);
            MoonLike(t-heartAt);
        }else{
            Snow(t,fly,wind,save);Weather(t,wind,santa);
            Ribbons(t,fly,wind,spring,save,center);
            if(gift==1&&t-giftAt>6.28f&&t-giftAt<7.1f)ShedSnow(t-giftAt,santa);
        }
        for(int i=0;i<bursts.Length;i++){
            ref var b=ref bursts[i];if(b.life<=0)continue;
            b.life-=dt;b.v.y-=3.8f*dt;b.p+=b.v*dt;
            if(b.p.y<0){b.p.y=.015f;b.v.y=Abs(b.v.y)*.47f;}
            float v=b.life/b.total;Color c=Tint(b.c,v);
            sparks.Dot(b.p,.082f*v,c);
            if(i%3==0)stars.Dot(b.p,.22f*v,c,t+i);
            else lines.Line(b.p,b.p-b.v*.05f,.019f*v,c);
        }
        for(int i=0;Theme!="moon"&&!santa.HandStudio&&!santa.AtGlass&&spectacle!=13&&i<2;i++){
            Vector3 p=i==0?santa.Left:santa.Right;
            var c=save>.03f?Mint:i==0?Ice:Amber;
            haze.Dot(p,.59f,Tint(c,.18f+save*.4f));
            for(int j=0;j<8;j++){
                float k=Repeat(j*.125f+t*.89f,1),a=j*2.39f+t*4;
                stars.Dot(p+new Vector3(.15f*Cos(a),.12f*Sin(a)+k*.2f,.13f*Sin(a)),.087f*Sin(k*PI),Tint(c,.8f));
            }
        }
        if(Theme!="moon"){Specials(t);Reactions(t,santa);if(!Cinematic)Signature(slots,santa);}
        ImpactFrame(t,santa);PrankFrame(t,santa);WinterGagFrame(t,santa);
        if(Theme=="moon")MoonChatFrame(t,santa);
        CelebrationFrame(t,santa);SpectacleMask();MoonGiftFrame(t,santa);MoonGearFrame(t,santa);
        if(Theme=="moon"){
            PrintFrame(santa);ParkFleet();EndProps();regolith.Flush();
            if(!openBasin&&basin.gameObject.activeSelf)basin.gameObject.SetActive(false);
            Shader.SetGlobalVector("_MoonState",lunarLight);
        }
        ProjectShadows();snowLace.Flush();
        haze.Flush();lines.Flush();sparks.Flush();stars.Flush();
    }
}
}
