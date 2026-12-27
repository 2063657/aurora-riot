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
        for(int i=0;i<props.Length;i++){
            Transform tr;
            if(i%4==0)tr=Show("Peppermint",cane,glaze);
            else if(i%4==1)tr=Show("Polaris",star,gold);
            else{
                tr=Show("Bauble",orb,i%4==2?ruby:green);Show("Cap",cap,gold,tr);Show("Filigree",band,gold,tr);Show("Wire",hook,gold,tr);
            }
            props[i]=tr;
            float scale=BaseSize(i);
            tr.localScale=Vector3.one*scale;
        }
        SetDressing();
        SetupImpacts();SetupPranks();SetupWinterGags();SetupCelebration();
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
    void Specials(float t){
        float age=t-startFx[0];
        if(age<1.87f&&age>.3f){
            for(int j=0;j<128;j++){
                float q=Repeat(j*.618f+t*2,1);
                var p=new Vector3((j%2==0?-1:1)*(.28f+.18f*q)+.08f*Sin(j*3),1.48f-q*1.48f,.12f);
                lines.Line(p,p-Vector3.up*.2f,.023f,Tint(j%3==0?Rose:Amber,.83f*(1-q)));
            }
        }
        if(age<2.65f)for(int i=0;i<7;i++){
            float u=age-.106f*i;if(u<0)continue;
            float a=i*2.4f;
            var core=new Vector3(1.1f*Cos(a),2.78f+.72f*Sin(a),.4f);
            Color c=i%3==0?Rose:i%3==1?Amber:Mint;
            if(u<.57f){
                var p=Vector3.Lerp(Vector3.zero,core,u/.57f);
                stars.Dot(p,.37f,c,a);lines.Line(p,p-core*.39f,.054f,c);continue;
            }
            float s=u-.57f;if(s>1.32f)continue;
            for(int j=0;j<75;j++){
                float b=j*2.4f;
                var v=new Vector3(Cos(b),Sin(b),.24f*Sin(j*5))*(.52f+.56f*Repeat(j*.618f,1));
                Vector3 p=core+v*(1-Exp(-4*s))-Vector3.up*s*s*.68f;
                Color ink=Tint(c,SmoothStep(1,0,s/1.32f));
                lines.Line(p,p-v*(.29f*Exp(-s*3))+Vector3.up*.18f*s,.021f,ink);sparks.Dot(p,.068f,ink);
            }
        }
    }
    static float BaseSize(int i)=>(i%4==0?.49f:i%4==1?.29f:.275f)*(1-.13f*(i%3));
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
    // All actors on the plaza sample one gift clock. Flight is a visual offset
    // from each item's solved floor pose, so a rescue can restore it in one frame.
    float gravityPhase,cyclonePhase,flightBank;
    void Ornaments(float dt){
        bool cyclone=cyclonePhase>0;
        float phase=cyclone?cyclonePhase:gravityPhase;
        for(int i=0;i<stock.Length;i++){
            var item=stock[i];
            Vector3 ground=item.Position;
            if(item.falling||phase<=0){item.airPosition=ground;continue;}
            bool box=item.kind==4;
            float seed=Repeat(.618034f*i+.11f,1),r=Repeat(.367f*i+.29f,1);
            // Light baubles peel off first. Heavy parcels rejoin the ground
            // sooner, with less rebound. Finish before Santa's own impact.
            float start=.014f+.061f*seed+(1-item.mobility)*.155f;
            float touch=.81f+r*.072f+(box?-.051f:0);
            float rise=StepAt(phase,start,start+(cyclone?.142f:.232f));
            float fall=InverseLerp(touch-.158f,touch,phase);
            float air=rise*(1-fall*fall);
            float rebound=InverseLerp(touch,touch+.065f,phase);
            float hop=4*rebound*(1-rebound)*item.mobility*.205f;
            if(air<=0&&hop<=0){item.airPosition=ground;continue;}

            float age=phase-start,angle=i*2.39996f;
            float level=.88f+2.08f*r+(box?-.21f:.12f);
            Vector3 target;
            if(cyclone){
                angle+=age*(18.6f+seed*3.7f);
                float radius=.78f+.17f*level+.27f*seed;
                // Twist up the outside of the funnel. The near side dips low
                // across the centre to leave the actor's face unobstructed.
                target=new Vector3(radius*Cos(angle),level+.33f*Sin(angle*1.63f),
                    .69f+radius*Sin(angle));
                float near=(1-StepAt(target.z,-.35f,.47f))*(1-StepAt(Abs(target.x),.58f,1.05f));
                target.y=Lerp(target.y,.33f+.37f*seed,near);
            }else{
                angle+=age*(6.3f+3.4f*r);
                float lane=Sign(ground.x)*(.8f+.53f*seed);
                target=new Vector3(lane+.18f*Sin(angle),level+.24f*Cos(angle*1.8f),
                    .51f+1.68f*seed+.41f*Cos(angle));
            }
            float pivot=item.pivot;
            Vector3 centre=ground+Vector3.up*pivot;
            Vector3 point=Vector3.Lerp(centre,target,rise*(1-SmoothStep(0,1,fall)));
            point.y=Lerp(centre.y,target.y,air)+hop;
            // Complete whole rotations around the centre of mass. Interpolating
            // toward an arbitrary quaternion can reverse at the 180 degree seam.
            float turns=InverseLerp(start,touch,phase)*(seed>.5f?1:-1);
            float turn=360*SmoothStep(0,1,Abs(turns))*Sign(turns);
            var rot=Quaternion.Euler(turn*(cyclone?2:1),turn,turn*(r>.5f?1:-1))*item.rotation;
            Vector3 p=point-rot*(Vector3.up*pivot);
            p.y=Max(p.y,item.Support(rot));
            item.model.SetPositionAndRotation(p,rot);
            if(Unsupported(p,-.72f*item.radius))item.contact.gameObject.SetActive(false);
            else item.Contact(point,point.y-centre.y+item.offset.y);
            var velocity=Vector3.ClampMagnitude((p-item.airPosition)/Max(.001f,dt),7);
            item.airPosition=p;
            if(air<.1f)continue;
            Color c=cyclone?Ice:i%2==0?Amber:Mint;
            stars.Dot(point+new Vector3(-.27f,.33f,-.33f)*item.size,.18f,
                Tint(Color.white,air*Pow(.5f+.5f*Sin(time*6+i),4)));
            if(cyclone)lines.Line(point,point-velocity*.071f,.024f,Tint(c,air*.42f));
        }
    }
    float landed=-10;
    public void Landing(float t){landed=t;}
    void Weather(float t,float wind,Nicholas santa){
        float ageSnow=WinterAct.Get(1).Local(t-taps[1]);
        float snow=SmoothStep(0,1,ageSnow/.27f)*SmoothStep(1,0,(ageSnow-1.07f)/.39f);
        Shader.SetGlobalFloat("_Snowfall",snow);
        float power=Max(snow,wind);
        if(power>.001f){
            float f=Tan(cam.fieldOfView*Deg2Rad*.5f);
            for(int j=0;j<(wind>.12f?1720:735);j++){
                float q=Repeat(j*.618034f,1),speed=.16f+.22f*q+.24f*wind;
                float y=1.07f-1.14f*Repeat(j*.43257f+t*speed,1);
                float x=1.22f*Repeat(j*.758323f+wind*(t*.09f+.24f*Sin(5*y+t*3))+.024f*Sin(3*t+j),1)-.11f;
                if(wind<.01f){
                    y=1.04f-Repeat(j*.61237f*.82f+(t-taps[1])*(.55f+.56f*q),1.07f);
                }
                float d=2.6f+Repeat(j*.349912f,1)*6;
                var p=cam.transform.TransformPoint(new Vector3((2*x-1)*f*d*cam.aspect,(2*y-1)*f*d,d));
                float size=(.003f+.008f*q*q)*d;
                var c=Tint(new Color(.87f,.95f,1),power*(.32f+.54f*q));
                sparks.Dot(p,size,c);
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
        if(snow>.01f){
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
        for(int i=0;i<430;i++){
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
        coil.localScale=new Vector3(1,spring*(.12f+.24f*(.5f+.5f*Sin(10*t))),1);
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
    public void Settle(){ClearImpacts();ClearCelebration();ClearPranks();ClearWinterGags();landed=giftAt=heartAt=-10;gravityPhase=cyclonePhase=0;for(int j=0;j<3;j++)startFx[j]=-20;for(int i=0;i<taps.Length;i++)taps[i]=-10;}
    public void Flick(int kind,float now){taps[kind]=now;}
    public void Hearts(float now,bool burst){heartAt=now;launch=burst;}
    public void Salute(int kind,float now){giftAt=now;gift=kind;flightBank=Sign(Sin(walk));}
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
        gravityPhase=gift==0&&phase>0&&phase<1?phase:0;
        cyclonePhase=gift==1&&phase>0&&phase<1?phase:0;
        Shader.SetGlobalVector("_Protect",santa.Face);
        Shader.SetGlobalVector("_Weather",new Vector4(fly,wind,spring,save));
        Shader.SetGlobalFloat("_Now",t);
        // The ground in the painted village and the physical floor must travel together.
        // Rotate and translate the camera only on impacts. Never track vertical jumps.
        float h=44*Tan(cam.fieldOfView*Deg2Rad*.5f);
        Vector3 jolt=new Vector3(.034f*Sin(42*t),.048f*Sin(51*t),0)*shake;
        if(shake<.016f)jolt=Vector3.zero;
        cam.transform.position=new Vector3(0,1.55f,-6)+jolt;
        cam.transform.rotation=Quaternion.Euler(0,0,.31f*Sin(t*5.2f)*wind+.29f*shake*Cos(t*47));
        village.localRotation=Quaternion.Inverse(cam.transform.rotation);
        village.localPosition=Vector3.forward*22-jolt*(22f/6);
        backdrop.mainTexture=cam.aspect>1?wide:tall;
        float safety=1.025f+Max(0,shake-.32f)*.033f;
        village.localScale=new Vector3(h*cam.aspect*safety,h*safety,1);
        var center=santa.center;
        foot.position=new Vector3(center.x*.87f,.015f,center.z);
        foot.localScale=new Vector3(2.4f+lift,.95f+lift,1);
        shadow.SetColor("_Tint",new Color(.008f,.009f,.05f,.91f-.37f*lift));
        Nights(t,dt,santa);Ornaments(dt);
        Snow(t,fly,wind,save); Weather(t,wind,santa);
        Ribbons(t,fly,wind,spring,save,center);
        for(int i=0;i<bursts.Length;i++){
            ref var b=ref bursts[i];if(b.life<=0)continue;
            b.life-=dt;b.v.y-=3.8f*dt;b.p+=b.v*dt;
            if(b.p.y<0){b.p.y=.015f;b.v.y=Abs(b.v.y)*.47f;}
            float v=b.life/b.total;Color c=Tint(b.c,v);
            sparks.Dot(b.p,.082f*v,c);
            if(i%3==0)stars.Dot(b.p,.22f*v,c,t+i);
            else lines.Line(b.p,b.p-b.v*.05f,.019f*v,c);
        }
        for(int i=0;!santa.HandStudio&&!santa.AtGlass&&i<2;i++){
            Vector3 p=i==0?santa.Left:santa.Right;
            var c=save>.03f?Mint:i==0?Ice:Amber;
            haze.Dot(p,.59f,Tint(c,.18f+save*.4f));
            for(int j=0;j<8;j++){
                float k=Repeat(j*.125f+t*.89f,1),a=j*2.39f+t*4;
                stars.Dot(p+new Vector3(.15f*Cos(a),.12f*Sin(a)+k*.2f,.13f*Sin(a)),.087f*Sin(k*PI),Tint(c,.8f));
            }
        }
        Specials(t);Reactions(t,santa);Signature(slots,santa);ImpactFrame(t,santa);PrankFrame(t,santa);MagneticPull(t,santa);WinterGagFrame(t,santa);CelebrationFrame(t,santa);snowLace.Flush();
        haze.Flush();lines.Flush();sparks.Flush();stars.Flush();
    }
}
}
