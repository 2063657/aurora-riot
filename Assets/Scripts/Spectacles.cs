using UnityEngine;
using static Northlight.Art;
using static UnityEngine.Mathf;
namespace Northlight {
sealed partial class Plaza {
    readonly Transform[] stageSets=new Transform[7],giantShadows=new Transform[2];
    static readonly float[] eruptionImpacts={2.45f,3.06f,3.87f,4.61f,5.49f,6.48f};
    readonly Transform[] debris=new Transform[84],iceSpears=new Transform[17];
    Transform volcano,well,wall,giantEntry;
    Material caldera,aperture,fronts,thawSurface;
    Transform thawPool;
    Nicholas giant;
    int spectacle;
    float began,previous;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static Mesh Shale(int seed){
        var m=new NoelCraft();
        for(int i=0;i<10;i++){
            Vector3 Edge(int k){
                int j=k%10;
                return RadFx(j*PI*.2f)*(.7f+.29f*SeedFx(j+seed))+Vector3.up*(.17f+.19f*SeedFx(j*7+seed));
            }
            var a=Edge(i);var b=Edge(i+1);
            m.Patch(1,3,Color.white,(u,v)=>{
                var e=Vector3.Lerp(a,b,u);
                return v<.2f?Vector3.up*.37f:v<.5f?e:v<.9f?e*.78f-Vector3.up*.59f:Vector3.down*.5f;
            });
        }
        return m.Finish("Sheared rock");
    }
    static Mesh LavaRock(int seed){
        return Surface(23,16,(u,v)=>{
            var d=RadFx(u*PI*2)*Sin(PI*v)-Vector3.up*Cos(PI*v);
            var p=P(d.x+.39f*d.z,d.y-.63f*d.x,d.z+.54f*d.y);
            float r=.51f+.29f*PerlinNoise(seed+4+1.6f*p.x,5+1.7f*p.y)
                        +.18f*PerlinNoise(11*p.z+4,7*p.x+seed)+.073f*Sin(9*d.z-4*d.y+seed);
            return Vector3.Scale(d,P(1.11f,.81f+.09f*Sin(seed),1))*r;
        });
    }
    void BuildSpectacles(){
        BuildFire();
        for(int i=0;i<stageSets.Length;i++)stageSets[i]=Sprig("Winter gift "+(i+7),null);
        Material lava=Mat("Caldera",Color.white),basalt=Mat("CoalCrust",Color.white);
        lava.mainTexture=basalt.mainTexture=storm.mainTexture;
        caldera=lava;
        var cone=Surface(94,37,(u,v)=>{
            float a=u*PI*2,ro=.095f*Sin(a*7)+.072f*Sin(a*19+v*3)+.023f*Sin(a*37);
            return RadFx(a)*(1.94f-1.57f*Pow(v,.72f)+ro)+Vector3.up*(v*(1+.37f*ro)-.04f);
        });
        volcano=Show("Basalt caldera",cone,lava,stageSets[0]);
        for(int i=0;i<debris.Length;i++)debris[i]=Show("Lava bomb",i<eruptionImpacts.Length?LavaRock(i*13):Shale(i*13),basalt,stageSets[0]);
        aperture=Mat("Aperture",new Color(1,.44f,.108f));
        aperture.mainTexture=storm.mainTexture;
        well=Quad("Event horizon",aperture);well.SetParent(stageSets[1],false);
        foreach(var node in stageSets[1].GetComponentsInChildren<Transform>(true))node.gameObject.layer=9;
        fronts=Mat("LivingFire",Color.white);
        fronts.mainTexture=storm.mainTexture;fronts.SetFloat("_Wall",1);
        wall=Quad("Colliding weather fronts",fronts);wall.SetParent(stageSets[2],false);
        var shardMat=Mat("ShatterGlass",Color.white);
        shardMat.mainTexture=storm.mainTexture;shardMat.SetFloat("_Fracture",.8f);
        for(int i=0;i<iceSpears.Length;i++){
            var m=new NoelCraft();
            m.Patch(6,3,new Color(.52f,.76f,1,.2f),(u,v)=>RadFx(2*PI*u)*(v>.97f?.003f:.09f+.035f*Sin(3*v))+P(.06f*v,v,0));
            iceSpears[i]=Show("Glacial blade",m.Finish("Faceted spear"),shardMat,stageSets[2]);
        }
        thawSurface=Metal(Amber,.28f);
        thawPool=Show("Meltwater",Surface(72,10,(u,v)=>{
            float a=u*PI*2, ripple=1+.083f*Sin(5*a)+.056f*Cos(9*a);
            return P(v*Sin(a)*ripple, .012f+.061f*(1-Pow(v,6))+.012f*Sin(17*v+5*a)*v*(1-v), v*Cos(a)*ripple);
        }),thawSurface,stageSets[2]);
        foreach(var node in stageSets[2].GetComponentsInChildren<Transform>(true))node.gameObject.layer=9;
        giantEntry=Sprig("Midnight blue Father Christmas",stageSets[3]);
        giant=new Nicholas();
        giant.MakeGiant(giantEntry);
        for(int i=0;i<2;i++)giantShadows[i]=GagShadow("Boot shadow",stageSets[3]);
        BuildArmor(stageSets[5]);
        BuildBlocks(stageSets[6]);
        StopSpectacle();
    }
    public void BeginSpectacle(int id,float now){
        StopSpectacle();spectacle=id;began=now;previous=-1;
        // On first load the shell pieces still have the FBX origin. Wait
        // for their first socket update before exposing them to the camera.
        if(id!=12)stageSets[id-7].gameObject.SetActive(true);
    }
    void StopSpectacle(){
        EndMarch();
        if(spectacle==8)snowShade.localScale=P(1.36f,.83f,1);
        if(spectacle==13)StopBlocks();
        spectacle=0;
        foreach(var set in stageSets)set.gameObject.SetActive(false);
        Shader.SetGlobalVector("_SpillLight",Vector4.zero);
    }
    // Offset only the rendered pose. The normal walk and floor solvers keep
    // their state, so an interrupted sequence restores everyone immediately.
    // Render one continuous orbit in the image plane. Delay recession
    // until the first arc reads, then accelerate into the distant throat.
    static Vector3 Whirlpool(Vector3 point,float pull,float turns,bool returning){
        float a=turns*pull*(.38f+.62f*pull)*(returning?-1:1);
        var radial=point-P(0,1.55f,point.z);
        radial.y+=.81f*Sin(PI*pull);
        radial=Quaternion.AngleAxis(a,Vector3.forward)*radial;
        return P(0,1.55f,Lerp(point.z,11.2f,pull*pull*pull))+radial*(1-pull*pull);
    }
    // Tiny silhouette first, accelerating over the final third of the throw.
    static float Outbound(float age,float landing){
        float u=InverseLerp(4.58f,landing,age);
        return u*(.19f+.81f*u*u);
    }
    void DrawIntoWell(Transform model,Transform shadow,float lag){
        if(spectacle!=8)return;
        float age=time-began;
        float landing=5.13f+lag;
        float f=StepAt(age,.18f+lag,1.49f+lag)*(1-Outbound(age,landing));
        if(f<=0)return;
        bool returning=age>=4.58f;
        model.position=Whirlpool(model.position,f,233+131*lag,returning);
        if(returning)model.position+=Vector3.up*(.82f*Sin(f*PI));
        model.rotation=Quaternion.Euler(21*Sin(f*PI),360*f,(returning?-1:1)*180*f)*model.rotation;
        if(shadow==snowShade)shadow.localScale=P(1.36f,.83f,1);
        shadow.localScale*=1-StepAt(f,.02f,.28f);
    }
    void SpectacleMask(){
        if(spectacle==8&&time-began>1.77f&&time-began<4.69f)
            cam.cullingMask=(1<<8)|(1<<9);
    }
    public bool Cinematic=>spectacle>=7&&time-began>.05f&&time-began<Stage.EffectTime(spectacle)-.16f;
    void SpectacleFrame(float now,Nicholas santa){
        if(spectacle==0)return;
        float t=now-began;
        if(t>=Stage.EffectTime(spectacle)){StopSpectacle();return;}
        float E(float a,float b)=>StepAt(t,a,b);
        float B(float a,float b,float c,float d)=>GateAt(t,a,b,c,d);
        void Slam(float hit,Vector3 pos,float energy,bool pit=false){
            if(previous>=hit||t<hit)return;
            pos.y=.05f;
            if(spectacle!=7||Theme!="plaza")GroundHit(pos,energy);
            Landing(now);
            if(pit){
                Crater(now,pos,energy,spectacle==7);
                if(spectacle==10){
                    var mark=pits[(nextPit-1)%pits.Length];
                    mark.boot=true;
                    mark.root.rotation=Quaternion.Euler(0,hit<2?11:-7,0);
                }
            }
            Burst(pos,pit&&spectacle!=10?Amber:Color.white,84,2.74f);
        }
        float warm=0,cool=0;
        switch(spectacle){
        case 11:cool=PulseFrame(t,santa);break;
        case 12:ArmorFrame(t,santa);break;
        case 13:BlocksFrame(t,santa);break;
        case 7:{
            float reveal=B(0,.54f,7.26f,8.76f),blow=B(.74f,1.16f,5.67f,7.24f);
            float surge=B(.82f,1.04f,1.24f,1.72f)+B(3.35f,3.78f,4.26f,4.79f)+B(4.51f,4.99f,5.34f,5.85f);
            warm=blow*(.65f+.46f*surge);
            // Fixed depth and silhouette. The snow line occludes the base.
            float depth=19.5f,h=NoelHeight(depth);
            var summit=NoelScreen(cam.aspect>1?.425f:.356f,cam.aspect>1?.35f:.305f,depth);
            volcano.position=summit-Vector3.up*h*.169f;
            volcano.localScale=P(h*.172f,h*.175f,h*.097f);
            caldera.SetVector("_Eruption",new Vector4(reveal,blow,0,0));
            if(previous<1.04f&&t>=1.04f)GroundHit(Vector3.zero,.68f);
            // Ash column: hot at the vent, charcoal billows collapsing
            // outward at the top. Keep the densest part behind the crater lip.
            for(int i=0;i<64;i++){
                float speed=.26f+.14f*SeedFx(i),u=Repeat(t*speed+SeedFx(111+i),1);
                float climb=u*(1.65f+3.31f*blow+.49f*surge);
                float width=.27f+.61f*u+1.43f*u*u;
                float a=i*2.4f+u*1.45f;
                var p=summit+P(1.02f*u*u+width*Cos(a),climb-.42f*u*Sin(a),.08f+.47f*Sin(a));
                float heat=blow*(1-StepAt(u,.015f,.27f));
                Puff(p,.78f+(1.83f+.53f*SeedFx(i+90))*u,reveal*(.54f+.39f*blow)*GateAt(u,0,.12f,.64f,1),i*.371f,heat);
                if(i<13)Flame(summit+P(.63f*Sin(i),-.18f,-.37f),P(.53f*Cos(i),.69f+(.84f+.84f*surge)*blow,0),.62f,blow,100+i);
            }
            haze.Dot(summit,4.39f,Tint(Amber,blow*.82f));
            // Ballistic spatter falls back onto the slopes behind the bombs.
            for(int j=0;j<180;j++){
                float u=Repeat(t*(.65f+.47f*SeedFx(j))+SeedFx(j+400),1);
                float h0=(.57f+1.69f*SeedFx(j+21))*(1+.38f*surge);
                var p=summit+P((1.16f+2.54f*SeedFx(j+137))*Cos(2.4f*j)*u,4*u*(1-u)*h0-.56f*u,-.43f-u);
                sparks.Dot(p,.035f+.081f*SeedFx(j),Tint(j%3==0?Rose:Amber,blow*(1-u*u)));
            }
            for(int i=0;i<debris.Length;i++){
                int wave=i%eruptionImpacts.Length;
                bool large=i<eruptionImpacts.Length,finale=wave==5;
                float delay=large?0:.78f*SeedFx(i+53)-.35f;
                float hit=eruptionImpacts[wave]+delay;
                float flight=large?(finale?1.63f:1.41f):1.31f+.46f*SeedFx(28+i);
                float age=t-hit,u=Clamp01(1+age/flight);
                float side=wave%2==0?1:-1;
                float size=large?(finale?.56f:.37f+.09f*SeedFx(i)):.056f+.142f*SeedFx(i+72);
                // Each bomb has its own approach lane. Vary the points per
                // eruption, never per frame, to keep flight and impact aligned.
                var end=large?LavaLanding(wave,size,began):
                    P(side*(.51f+1.23f*SeedFx(i)),.54f*size,.53f+2.04f*Sin(i*2.41f));
                var rock=debris[i];
                bool live=u>0&&age<1.71f;
                rock.gameObject.SetActive(live);
                if(!live)continue;
                float arc=1.69f+1.87f*SeedFx(i+91);
                Vector3 Path(float f)=>Vector3.Lerp(summit,end,f)+P((large?.81f:1.62f)*Sin(i*3.71f),arc,.13f)*(4*f*(1-f));
                var pos=Path(u);
                if(age>=0){
                    pos+=P(.46f*side*(1-Exp(-4*age)),Bounce(age,large?1.69f:2.64f,12),-.31f*age);
                    if(large){
                        float power=finale?1.54f:1.04f;
                        Slam(hit,end,power,true);
                        BlastAsh(wave,age,end,santa);
                    }else if(age<.46f&&size>.129f){
                        if(Theme=="plaza"&&previous<hit)IgniteParcels(end,size*.52f);
                        float dust=EaseFx(.46f,.05f,age);
                        var source=end+P(0,.05f+.71f*age,0);
                        Puff(source,.23f+.82f*age,.73f*dust,i,.84f*Exp(-10*age),.17f);
                        for(int j=0;j<6;j++){
                            var chip=source+RadFx(2.4f*j+i)*(age*1.61f);
                            chip.y+=age*(1.6f+1.74f*SeedFx(j+73)-9*age);
                            if(chip.y>0)sparks.Dot(chip,.051f,Tint(Amber,dust));
                        }
                    }
                }
                float fade=EaseFx(1.71f,.95f,age);
                rock.SetPositionAndRotation(pos,Quaternion.Euler(387*u+i*14,57*i+149*u,504*u+158*Clamp01(age*1.9f)));
                rock.localScale=Vector3.one*size*fade;
                if(!large){
                    if(age<0&&size>.121f){
                        var tail=(Path(Max(0,u-.05f))-pos).normalized;
                        Flame(pos,tail*(size*3.91f)+P(0,.11f,0),size*1.98f,.81f,i);
                        sparks.Dot(pos+tail*size*2.6f,.064f,Amber);
                    }
                    continue;
                }
                haze.Dot(pos,1.71f,Tint(Rose,.46f*fade));
                for(int j=0;j<6;j++){
                    float f=Max(0,u-.017f*(j+1));
                    var p=Path(f);
                    if(age<0){
                        var dir=(p-pos).normalized;
                        Puff(p,.54f+.11f*j,.44f,j+i*6,1.03f-.21f*j);
                        Flame(pos+P(.145f*Sin(j),.12f*Cos(j),.09f),dir*(.98f+.19f*j)+P(.16f*Sin(j),.29f,0),.61f,.94f,j+23*i);
                        sparks.Dot(p+P(.29f*Sin(8*t+j),.19f*Cos(j),0),.074f,Amber);
                    }else Flame(pos+RadFx(j)*.19f,P(.09f*Sin(j),.44f+.34f*SeedFx(j),0),.33f,fade*.77f,j);
                }
            }
            break;
        }
        case 8:{
            float field=B(.02f,1.84f,4.49f,5.22f);
            cool=field;
            DrawIntoWell(deer,deerContact,.18f);
            DrawIntoWell(snowman,snowShade,.04f);
            foot.localScale*=1-B(.76f,1.46f,4.83f,5.47f);
            float depth=15.6f,h=NoelHeight(depth);
            well.SetPositionAndRotation(NoelScreen(.5f,.5f,depth),cam.transform.rotation);
            well.localScale=P(h*cam.aspect,h,1);
            aperture.SetFloat("_OrbitAge",t);aperture.SetFloat("_Pull",field);aperture.SetFloat("_Aspect",cam.aspect);
            aperture.SetTexture("_Town",backdrop.mainTexture);
            for(int i=0;i<stock.Length;i++){
                var item=stock[i];
                if(item.falling||item.missing)continue;
                float inTime=.07f+.36f*SeedFx(i+18);
                float seed=SeedFx(i+17),phi=2.4f*i+began*3.2f;
                float land=4.97f+.58f*seed;
                float f=E(inTime,inTime+1.24f);
                bool returning=t>=4.58f;
                if(f<=0||t>=land&&previous>=land)continue;
                float spread=.49f+.96f*SeedFx(i+61);
                var target=P(Cos(phi)*spread,0,.69f+1.38f*Sin(phi));
                if(t>=land){
                    MoveFromWell(item,target);
                    Burst(item.Position,Ice,6,1.14f);
                    continue;
                }
                if(returning){
                    float u=Outbound(t,land);
                    f=1-u;
                    var end=target+Vector3.up*item.Support(item.rotation);
                    item.model.position=Vector3.Lerp(P(0,1.55f,11.2f),end,u)+
                        P(.52f*Cos(phi),.46f+1.23f*seed,0)*Sin(PI*u);
                }else item.model.position=Whirlpool(item.Position,f,272+99*seed,false);
                float turn=(returning?-1:1)*f;
                item.model.rotation=Quaternion.Euler(turn*(174+31*i),360*turn,418*turn)*item.rotation;
                if(f>.04f)item.contact.gameObject.SetActive(false);
            }
            Slam(5.13f,Vector3.zero,1);
            break;
        }
        case 9:{
            var duel=new ThermalDuel(t);
            cool=B(.09f,.66f,4.29f,5.39f);warm=B(.91f,1.66f,4.12f,4.99f);
            float h=NoelHeight(10);
            wall.SetPositionAndRotation(NoelScreen(.5f,.5f,10),cam.transform.rotation);
            wall.localScale=P(h*cam.aspect,h,1);
            fronts.SetColor("_Tint",new Color(.76f*warm,0,cool,1));
            float shatter=E(3.56f,4.57f);
            for(int i=0;i<iceSpears.Length;i++){
                float f=SeedFx(i),reach=B(.16f+.29f*f,.69f+.41f*f,4.04f,4.91f);
                var a=NoelScreen(.03f+.14f*f,(i+.4f)/iceSpears.Length,6.61f+.52f*Sin(i*7));
                a+=P(.89f*Cos(i)*shatter,shatter*(2.5f*f-4*shatter),-1.64f*shatter);
                iceSpears[i].SetPositionAndRotation(a,Quaternion.Euler(i*5,13*Sin(i),-53-62*f+314*shatter));
                iceSpears[i].localScale=P(1.31f+.5f*Sin(i),(.54f+.51f*f)*cam.aspect*1.64f,1.28f)*reach;
            }
            for(int i=0;i<36;i++){
                var basePt=NoelScreen(.59f+.49f*SeedFx(i+66),.01f+1.21f*SeedFx(i+157),7.67f);
                Flame(basePt,P(-.21f*Sin(i),1.53f+1.51f*SeedFx(i),0),1.14f+.68f*SeedFx(i+93),warm*.31f,i);
                float u=Repeat(t*(.65f+.59f*SeedFx(i+81))+SeedFx(i+73),1);
                var p=NoelScreen(.88f-.39f*u,SeedFx(11+i)-.19f*u,5.41f);
                sparks.Dot(p,.037f,Tint(Amber,warm*Sin(PI*u)));
                if(i<21&&Abs(duel.front)<.98f){
                    var seam=P(duel.front+.082f*Sin(i+6*t),santa.center.y+1.67f*u-.42f,santa.center.z-.46f);
                    Puff(seam,.21f+.32f*u,.26f*warm*Sin(PI*u),i,0,1.48f);
                }
            }
            // The burners follow the moving joints, including during the
            // spin when the right glove passes through the cold front.
            float kindle=B(1.22f,1.65f,4.28f,4.62f);
            for(int s=-1;s<=1;s+=2){
                var glove=s<0?santa.Left:santa.Right;
                var boot=s<0?santa.BootL:santa.BootR;
                for(int j=0;j<17;j++){
                    int id=j+17*(s+1)/2;
                    var p=j<3?glove:j<6?boot:j<8?santa.HatTop+P(s*.11f,-.21f,.14f):
                          j<10?santa.Face+P(s*.26f,-.1f,.22f):
                          Vector3.Lerp(santa.center,santa.Face,(j-10)*.12f)+P(s*.31f,.008f,-.16f);
                    p+=P(.081f*Cos(5*j+s),.083f*Sin(j),-.15f);
                    float heated=StepAt(p.x-duel.front,.018f,.16f);
                    float flare=kindle*heated;
                    if(flare>.01f){
                        float length=.38f+.37f*SeedFx(id);
                        float width=j>=6&&j<10?.32f:.42f;
                        Flame(p,P(.12f*s+.064f*Sin(id+5*t),length,0),width*heated,flare*.86f,91+id);
                        float a=Repeat(1.9f*t+SeedFx(id+86),1);
                        sparks.Dot(p+P(.24f*s,.93f,0)*a,.041f,Tint(Amber,flare*(1-a)));
                    }
                    float cold=(1-heated)*duel.strength*(1-duel.drain);
                    if(cold>.01f){
                        float flash=cold*Pow(Max(0,Cos(8*t+2.4f*id)),16);
                        stars.Dot(p,.21f,Tint(Ice,flash),t+id);
                    }
                }
            }
            if(previous<1.46f&&t>=1.46f)Burst(santa.center,Ice,43,2.07f);
            float melt=duel.Liquid,chill=duel.freeze;
            float reform=B(5.56f,5.69f,6.34f,6.48f);
            thawPool.gameObject.SetActive(melt>.01f);
            float breadth=Sqrt(melt);
            thawPool.localPosition=P(.27f+.204f*breadth,.023f,-.30f);
            thawPool.localScale=P(.52f*breadth,melt,.58f*breadth);
            thawSurface.SetColor("_Tint",Color.Lerp(new Color(.975f,.208f,.032f),new Color(.36f,.78f,1),E(5.45f,5.95f)));
            if(melt>0)for(int i=0;i<46;i++){
                float f=SeedFx(i+7),u=Repeat(t*(1.46f+.28f*f)+SeedFx(i+131),1);
                float x=.079f+.706f*f,z=-.26f-.31f*SeedFx(i+55);
                var source=P(x,.082f,z);
                var shade=Color.Lerp(Amber,Ice,E(5.45f,5.95f));
                if(chill<=0){
                    float runoff=(.6f+1.39f*(1-f))*(1-melt);
                    var d=source+P(-.06f*(1-u),runoff*(1-u*u),0);
                    lines.Line(d,d+P(0,.16f*u*runoff,0),.024f,Tint(Amber,Sin(PI*melt)*Sin(PI*u)));
                }
                haze.Dot(source,.214f,Tint(shade,.18f*melt));
                if(reform>0){
                    var crest=P(.044f+f*(.67f-.42f*StepAt(chill,.47f,.85f)),2.38f*chill+.076f*Sin(i),z);
                    var bead=Vector3.Lerp(source,crest,u);
                    sparks.Dot(bead,.053f,Tint(Ice,reform*Sin(PI*u)));
                    if(i%3==0)stars.Dot(crest,.19f,Tint(Color.white,reform*(1-u)),2*t+i);
                    haze.Dot(crest,.22f,Tint(Ice,.12f*reform));
                }
            }
            if(t>=6.51f&&previous<6.51f){
                Burst(P(-.31f,1.19f,-.42f),Ice,106,3.36f);
                Burst(P(.27f,.58f,-.41f),Color.white,47,2.3f);
                GroundHit(Vector3.zero,.66f);
            }
            Slam(3.58f,Vector3.zero,.86f);Slam(4.31f,Vector3.zero,1);
            break;
        }
        case 10:{
            GiantMarch(t);
            for(int leg=0;leg<2;leg++){
                var pos=leg==0?giant.BootL:giant.BootR;
                bool show=t<7.53f&&pos.z>-5;
                giantShadows[leg].gameObject.SetActive(show);
                if(!show)continue;
                SetShade(giantShadows[leg],pos+Vector3.back*.38f,3.01f,4.15f);
                giantShadows[leg].localScale*=EaseFx(3.36f,.77f,pos.y)*E(0,.39f);
            }
            // The last boots pass either side of the lens. Only break
            // visible paving, never emit a plume through the camera.
            for(int k=0;k<7;k++){
                float hit=Nicholas.Footfalls[k],age=t-hit;
                if(age<0||age>1.32f)continue;
                var p=Nicholas.PrintAt(k);
                bool stamp=k==5;
                if(giantAlternate)p.x=-p.x;
                float force=stamp?1.64f+.31f*stampLevel:.53f+k*.129f;
                if(k>=2)Slam(hit,p,force,true);
                for(int j=0;j<(stamp?131+stampLevel*22:63);j++){
                    var dir=RadFx(j*2.4f);
                    float f=SeedFx(151+j+k*23);
                    var pt=p+dir*(.63f+age*(1.7f+f*2.88f));
                    pt.y+=age*(1.45f+3.84f*SeedFx(37+j)-7.49f*age);
                    if(pt.y>.01f&&pt.z>-4.26f)sparks.Dot(pt,.045f+.082f*f,Tint(Color.white,EaseFx(.91f,.41f,age)));
                    if(j<17){
                        var plume=p+dir*(.78f+age*(.73f+f*2.71f))+P(0,age*(.38f+f*.92f),0);
                        if(plume.z>-3.39f)
                            Puff(plume,(stamp?1.68f+.23f*stampLevel:1.15f)*(.56f+age),.64f*GateAt(age,0,.075f,.26f,1.01f),f,0,1.51f);
                    }
                }
            }
            if(t>=7.55f&&previous<7.55f)Burst(santa.center,Color.white,38,1.36f);
            if(t>=8.12f&&previous<8.12f)Landing(now);
            break;
        }
        }
        Shader.SetGlobalVector("_SpillLight",new Vector4(warm,cool,0,0));
        previous=t;
    }
}
}
