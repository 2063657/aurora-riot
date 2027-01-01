using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Northlight {
// All bone targets operate in the calibrated front-facing rest frame of the offline rig.
sealed partial class Nicholas {
    readonly Transform root;
    readonly SkinnedMeshRenderer skin;
    public Renderer ShadowCaster=>skin;
    readonly Material suit;
    bool workshop;
    public void Dress(){workshop=!workshop;suit.SetFloat("_Workshop",workshop?1:0);}
    static readonly int stainId=Shader.PropertyToID("_Stain");
    static readonly int headId=Shader.PropertyToID("_BrowXYZ");
    readonly Dictionary<string,Transform> joints=new Dictionary<string,Transform>();
    readonly Dictionary<string,Quaternion> bind=new Dictionary<string,Quaternion>();
    readonly Vector3 hip;
    readonly int[] morph=new int[41];
    readonly float[] weights=new float[41];
    readonly Arm[] arms={new Arm(-1),new Arm(1)};
    public bool HandStudio;
    public Quaternion PoseFrame(string joint)=>joints[joint].rotation*Quaternion.Inverse(bind[joint]);
    public Vector3 PosePivot(string joint)=>joints[joint].position;
    public bool EVAVisible=>skin.enabled&&skin.gameObject.activeInHierarchy&&!AtGlass&&!HandStudio&&!belowStage&&Preview<0;
    public int HandPreset;
    public string HandsCaption(bool en){
        if(HandPreset>0)return FingerRig.Label(HandPreset,en);
        int left=arms[0].digits.Pose,right=arms[1].digits.Pose;
        if(left==0&&right==0)return en?"Show your palms":"请举起双手";
        return (en?"L ":"左 ")+FingerRig.Label(left,en)+(en?"   R ":"   右 ")+FingerRig.Label(right,en);
    }
    float torso,landAt=-10,side=1,force;
    public void ClearSpill(){landAt=-10;}
    public void Spill(float t,float v){landAt=t;side=-side;force=Clamp01(-v/5);}
    float yaw,tilt,bow,lean,automatic=1;
    public Vector3 Left=>joints["GloveL"].position;
    public Vector3 Right=>joints["GloveR"].position;
    public Quaternion FaceRot=>joints["Head"].rotation*Quaternion.Inverse(bind["Head"]);
    public Vector3 Face=>joints["Head"].position+FaceRot*new Vector3(0,.195f,-.18f);
    public Vector3 BootL=>joints["BootL"].position;
    public Vector3 BootR=>joints["BootR"].position;
    public Vector3 center=>joints["Spine"].position;
    public bool Raised=>arms[0].up&&arms[1].up;
    public Nicholas(){
        root=Object.Instantiate(Resources.Load<GameObject>("Nicholas")).transform;
        root.rotation=Quaternion.Euler(0,180,0);
        skin=root.GetComponentInChildren<SkinnedMeshRenderer>();
        skin.updateWhenOffscreen=true;skin.gameObject.layer=8;
        Material m=suit=Art.Mat("VelvetLight",Color.white);
        m.mainTexture=Resources.Load<Texture>("Velvet");
        m.SetTexture("_Weave",Resources.Load<Texture>("Weave"));m.SetFloat("_Fabric",1);skin.sharedMaterial=m;
        foreach(Transform t in skin.bones){joints[t.name]=t;bind[t.name]=t.rotation;}
        hip=joints["Pelvis"].position;
        FitCostume();
        foreach(var arm in arms){
            Vector3 femur=joints[arm.calf].position-joints[arm.thigh].position;
            Vector3 tibia=joints[arm.boot].position-joints[arm.calf].position;
            arm.femur=femur.magnitude;arm.tibia=tibia.magnitude;
            arm.thighRest=Quaternion.FromToRotation(femur,Vector3.down);
            arm.shinRest=Quaternion.FromToRotation(tibia,Vector3.down);
            arm.digits=new FingerRig(arm.s,joints,bind);
            arm.upperAxis=(joints[arm.fore].position-joints[arm.upper].position).normalized;
            arm.lowerAxis=(joints[arm.glove].position-joints[arm.fore].position).normalized;
        }
        string[] ids={"BlinkL","BlinkR","Jaw","Smile","Brow","Round","SmileL","FrownL","DimpleL","BrowRaiseL","BrowDownL","CheekRaiseL","NoseSneerL","LipRaiseL","MouthPullL","JawShiftL","EyeWideL","SquintL","SmileR","FrownR","DimpleR","BrowRaiseR","BrowDownR","CheekRaiseR","NoseSneerR","LipRaiseR","MouthPullR","JawShiftR","EyeWideR","SquintR","BrowInnerUp","CheekPuff","MouthStretch","ChinUp","LipPress","Funnel","Joy","Surprised","Grumpy","Worried","Wink"};
        for(int i=0;i<ids.Length;i++){
            morph[i]=skin.sharedMesh.GetBlendShapeIndex(ids[i]);
            if(morph[i]<0)Debug.LogError("Missing expression "+ids[i]);
        }
    }
    sealed class Arm {
        public readonly string clav,upper,fore,glove,thigh,calf,boot;
        public readonly int s;
        public FingerRig digits;
        public float mix,last=-1,wrist=-1;
        public bool up;
        public Vector3 a,b,liveA,liveB,upperAxis,lowerAxis;
        public Vector3 ankle;
        public float femur,tibia;
        public Quaternion thighRest,shinRest,toe;
        public Arm(int sign){
            s=sign;string suffix=s<0?"L":"R";
            clav="Clav"+suffix;upper="Upper"+suffix;fore="Fore"+suffix;glove="Glove"+suffix;
            thigh="Thigh"+suffix;calf="Calf"+suffix;boot="Boot"+suffix;
            a=new Vector3(s*.48f,-.86f,-.2f);b=new Vector3(s*.25f,-.35f,-.9f);liveA=a;liveB=b;
        }
        public void Sample(Limb l,float dt){
            float now=Time.unscaledTime;
            if(l!=null && l.visible && l.Upper.sqrMagnitude>.04f){
                last=now;liveA=l.Upper.normalized;
                if(l.hand&&l.Lower.sqrMagnitude>.04f){
                    wrist=now;liveB=Vector3.RotateTowards(liveA,l.Lower.normalized,2.34f,0);
                    float alignment=Vector3.Dot(liveA,liveB);
                    if(alignment>.90f){
                        Vector3 axis=(liveA+liveB).normalized;
                        float amount=SmoothStep(0,1,InverseLerp(.90f,.975f,alignment));
                        liveA=Vector3.Slerp(liveA,axis,amount);
                        liveB=Vector3.Slerp(liveB,axis,amount);
                    }
                }
            }
            if(now-wrist>.24f)liveB=Vector3.Slerp(liveB,liveA,1-Exp(-7*dt));
            bool on=now-last<.24f;
            mix=Lerp(mix,on?1:0,1-Exp(-(on?24:6)*dt));
            up=now-wrist<.18f && on && liveA.y+liveB.y>.85f;
        }
    }
    void Rotate(string key,Quaternion rotation){joints[key].rotation=rotation*bind[key];}
    public float Preview=-1,Speaking;
    int stunt=-1;float stuntAt=-100;
    float scorchAt=-100,flakeAt=-100,puffAt=-100;
    bool scorched,puffed;
    public void Stunt(int kind,float now){
        if(kind<0){scorchAt=flakeAt=puffAt=-100;}
        if(kind==7)flakeAt=now;
        scorched=puffed=false;
        pickupRemaining=0;stunt=kind;stuntAt=now;
    }
    static float Beat(float t,float start,float peak,float release,float end){
        return SmoothStep(0,1,InverseLerp(start,peak,t))*SmoothStep(1,0,InverseLerp(release,end,t));
    }
    // Separate reaction cues keep the blast, impact and recovery readable even with a live face.
    float shield,flinch,daze,panic,squeeze,grin,tease,scowl,dizzy;
    float PartyTime(float age)=>stunt==22?age:stunt==23?age-.75f:-10;
    // Gifts and the ballistic jump run on the physics clock. Short chat acts share
    // one animation clock with the prop renderer, the fabric and the face rig.
    float ComicTime(float real){
        if(stunt==7)return WinterAct.Get(1).Local(real);
        if(stunt>=10&&stunt<=16)return WinterAct.Get(stunt-3).Local(real);
        if(stunt>=30&&stunt<=42)return WinterAct.Get(stunt).Local(real);
        return real;
    }
    void ExpressionCue(float t,float age){
        shield=stunt==7?Beat(age,.01f,.19f,.78f,1.18f):0;
        flinch=stunt==9?Beat(age,.2f,.25f,.38f,.68f):0;
        daze=stunt==9?Beat(age,.33f,.46f,.71f,1.04f):0;
        if(stunt==6 && !scorched && age>=.48f){scorched=true;scorchAt=stuntAt+.48f;}
        if(stunt==9 && !puffed && age>=.22f){puffed=true;puffAt=stuntAt+.22f;}
        panic=squeeze=grin=tease=scowl=dizzy=0;
        switch(stunt){
          case 4:panic=Beat(age,.14f,.31f,2.12f,2.3f);squeeze=Beat(age,2.18f,2.3f,2.53f,2.72f);break;
          case 5:panic=Beat(age,0,.37f,1.31f,1.52f);squeeze=Beat(age,1.34f,1.4f,1.55f,1.85f);break;
          case 6:panic=Beat(age,.04f,.25f,.44f,.53f)+Beat(age,.67f,.86f,1.09f,1.32f);
                 squeeze=Beat(age,.46f,.52f,.66f,.8f)+Beat(age,1.19f,1.31f,1.73f,2.34f);break;
          case 7:squeeze=shield*(.82f+.13f*Sin(age*28));break;
          case 8:panic=Beat(age,.27f,.49f,1.83f,2.02f);squeeze=Beat(age,2.59f,2.66f,2.75f,2.93f);break;
          case 9:panic=daze;squeeze=flinch;break;
          case 11:panic=Beat(age,0,.07f,.14f,.21f)+Beat(age,.52f,.68f,.91f,1.19f);
                  squeeze=Beat(age,.1f,.18f,.46f,.6f);break;
          case 13:panic=Beat(age,.08f,.19f,.24f,.31f);squeeze=Beat(age,.26f,.3f,.49f,.64f);
                  scowl=Beat(age,.53f,.67f,.99f,1.19f);break;
          case 14:panic=Beat(age,.2f,.25f,.61f,.73f);squeeze=Beat(age,.65f,.73f,.85f,1.08f);
                  dizzy=Beat(age,.76f,.89f,.98f,1.2f)+Beat(age,WinterAct.ZapLand,1.65f,1.775f,1.929f);break;
          case 15:scowl=Beat(age,.06f,.22f,.77f,.95f);panic=Beat(age,.82f,.94f,1.03f,1.2f);break;
          case 21:case 22:case 23:
                  float party=PartyTime(age);
                  if(stunt!=22){grin=Beat(age,0,.25f,stunt==21?2.07f:1.31f,stunt==21?2.18f:1.54f);tease=Beat(age,.71f,.79f,.92f,1.04f);}
                  grin=Max(grin,Beat(party,stunt==23?.65f:0,.94f,8.51f,Applause.Gala));
                  panic=.86f*Beat(party,2.79f,3.01f,3.17f,3.42f);
                  tease=Max(tease,Beat(party,3.86f,3.98f,4.08f,4.21f));break;
        }
        float soot=Beat(t-scorchAt,0,.055f,2.06f,4.27f);
        if(stunt==14)soot=Max(soot,.53f*Beat(age,WinterAct.ZapFirst,.24f,1.724f,1.94f)
            +.33f*Beat(age,WinterAct.ZapSecond,.82f,1.746f,1.929f)+.39f*Beat(age,WinterAct.ZapLast,1.30f,1.79f,1.921f));
        float powder=Beat(stunt==7?age:t-flakeAt,.07f,.58f,.92f,1.55f);
        if(stunt==5)powder=Max(powder,Beat(age,.18f,.68f,4.14f,5.89f));
        if(stunt==6)soot=Max(soot,1.21f*Beat(age,.48f,.53f,4.97f,5.68f));
        if(stunt==57){
            float ash=Plaza.VolcanoSoot(age);
            soot=Max(soot,ash);
            powder=Max(powder,.16f*ash);
        }
        if(stunt==4)soot=Max(soot,.73f*Beat(age,4.15f,4.24f,5.29f,5.98f));
        if(stunt==62)powder=Max(powder,.58f*Beat(age,ArmorBeat.Dive,5.81f,8.36f,ArmorBeat.End));
        if(stunt==33)soot=Max(soot,.74f*Beat(age,1.06f,1.17f,1.45f,1.64f));
        if(stunt<0 && eventKind==1)powder=Max(powder,1.94f*Beat(t-eventStart,.35f,5.2f,6.32f,6.92f));
        if(stunt==32)powder=Max(powder,Beat(age,.49f,.7f,1.51f,2.31f)*(1-.65f*Beat(age,.64f,.79f,1.32f,1.49f)));
        if(stunt==35)powder=Max(powder,.8f*Beat(age,.45f,.68f,1.62f,2.12f));
        if(stunt==30)powder=Max(powder,.62f*Beat(age,.14f,.65f,2.7f,3.28f));
        if(stunt==31){
            // Dark stone dust on the velvet with powder on the cap and shoulders.
            float dust=Beat(age,1.476f,1.566f,2.326f,2.803f);
            soot=Max(soot,.57f*dust);
            powder=Max(powder,.27f*dust);
        }
        float smudge=Beat(t-puffAt,0,.04f,.6f,1.04f);
        suit.SetVector(stainId,new Vector4(soot,powder,smudge,stunt==6?Clamp01(soot):0));
    }
    int eventKind=-1;
    float eventStart=-100;
    float lostFace=100;
    Body lastFace;
    public void React(int kind,float time){eventKind=kind;eventStart=time;}
    public string Reaction {get;private set;}
    static float Window(float t,float start,float peak,float end){
        if(t<start||t>end)return 0;
        return SmoothStep(0,1,Min(1,(t-start)/(peak-start),(end-t)/.24f));
    }
    // Expressions are mixed on a shared budget to avoid twice displacing lips or eyelids.
    void Respond(float t,float dt,float gust,float air,float bounce,float halo,float impact,float shock){
        float elapsed=t-eventStart;
        float hit=Window(elapsed,0,.14f,.81f),hold=Window(elapsed,.23f,.56f,1.98f);
        float startle=eventKind==0?hit:0;
        float worry=eventKind==1?hold:0;
        float resist=eventKind==1?hit:0;
        float smile=eventKind==3?Window(elapsed,.16f,.54f,2.15f):0;
        float wink=eventKind==7?Window(elapsed,.01f,.1f,.44f):eventKind==3?Window(elapsed,1.32f,1.47f,1.88f):0;
        float kick=eventKind==2?hit:0;
        float cringe=Max(impact, eventKind==2?Window(elapsed,0,.04f,.27f):0);
        if(eventKind>=0){
            startle=Max(startle,air*.54f);
            worry=Max(worry,gust*(.52f+.16f*Sin(t*3.5f)));
            resist=Max(resist,gust*Max(0,Sin(t*3.5f+3.14f))*.67f);
            kick=Max(kick,bounce*(.47f+.32f*Sin(t*7.6f)));
            smile=Max(smile,halo*.66f);
        }
        float sp=t-stuntAt;
        if(stunt>=4 && stunt<=6){worry=Max(worry,Window(sp,.1f,.34f,stunt==6?2.61f:2.85f));}
        float big=kick+smile;
        float scale=1/Max(1,big+wink+worry+resist+startle);
        float idle=1-Clamp01(big+wink+worry+resist+startle);
        float blink=Max(Clamp01(1.9f-Abs(Repeat(t+.4f,3.13f)-1.65f)*16),cringe);
        blink*=1-Clamp01(wink+big*.3f*scale);
        Reaction=eventKind<0?"rest":eventKind==0?"lift":eventKind==1?"wind":eventKind==2?"bounce":"saved";
        for(int i=0;i<41;i++){
            float a=0;
            switch(i){
              case 0: case 1:a=blink;break;
              case 2:a=.046f*idle+.27f*kick*scale;break;
              case 3:a=idle*(.24f+.11f*Sin(t*1.9f));break;
              case 4:a=.12f*idle;break;
              case 5:a=gust*.17f;break;
              case 9:case 21:a=.28f*kick*scale;break;
              case 17:case 29:a=(1-blink)*.38f*resist*scale;break;
              case 36:a=big*scale;break;
              case 37:a=startle*scale;break;
              case 38:a=resist*scale;break;
              case 39:a=worry*scale;break;
              case 40:a=wink*scale;break;
            }
            Shape(i,a,dt);
        }
    } 
    static readonly int[] order={-1,36,40,37,38,39,2,0,1,35};
    static readonly string[] names={"自然","微笑","俏皮眨眼","惊讶","生气","担心","张嘴","左眼","右眼","圆唇"};
    static readonly string[] english={"Rest","Joy","Wink","Surprise","Grumpy","Worried","Jaw","Left blink","Right blink","Round"};
    public string Caption(bool en) => (en?english:names)[(int)(Max(0,Preview)/1.5f)%order.Length];
    void Shape(int i,float value,float dt){
        if(Preview<0 && grin+scowl+dizzy>0){
            value*=1-Clamp01(grin+scowl+dizzy);
            if(i==36)value+=grin*(1-tease);
            if(i==40)value+=tease;
            if(i==38)value+=scowl;
            if(i==39)value+=dizzy*.67f;
            if(i==0)value+=dizzy*.72f;
            if(i==2)value+=dizzy*.41f;
            if(i==28)value+=dizzy*.42f;
            if(i==31&&stunt==15)value+=scowl*.82f;
        }
        if(Preview<0 && (panic>0 || squeeze>0)){
            float startled=panic*(1-squeeze);
            value*=1-Clamp01(startled+squeeze);
            if(i==37)value+=.94f*startled;
            if(i<2)value+=squeeze;
            if(i==10||i==22)value+=.72f*squeeze;
            if(i==11||i==23)value+=.46f*squeeze;
            if(i==34)value+=.48f*squeeze;
            if(i==2)value+=.16f*shield;
        }
        if(Preview<0 && specialFace>0)value=Lerp(value,comicFace[i],specialFace);
        if(i==2&&Preview<0)value=Max(value,Speaking);
        weights[i]=Lerp(weights[i],Clamp01(value)*100,1-Exp(-(i<2?34:17)*dt));
        if(weights[i]<.03f)weights[i]=0;
        if(morph[i]>=0)skin.SetBlendShapeWeight(morph[i],weights[i]);
    }
    float Elbow(Arm r){
        Vector3 elbow=joints[r.fore].position;
        return Vector3.Angle(joints[r.upper].position-elbow,joints[r.glove].position-elbow);
    }
    public string Angles(bool en){
        string Read(Arm r)=>Time.unscaledTime-r.wrist<.22f ? RoundToInt(Elbow(r))+"°" : "—";
        return (en?"L ":"左 ")+Read(arms[0])+(en?"   R ":"   右 ")+Read(arms[1]);
    }
    public string ArmProof(){
        string Read(Arm r){
            Vector3 d=joints[r.glove].position-joints[r.upper].position;
            return $"angle={Elbow(r):F2} delta={d:F4} wrist={joints[r.glove].position:F4}";
        }
        return Read(arms[0])+" / "+Read(arms[1]);
    }
    // Support polygon enclosing the FBX outsole, relative to BootR in the rest frame.
    // Mirror it for BootL. The toe projects .302 m forward, the heel .146 m back.
    static readonly Vector2[] sole={
        new Vector2(-.098f,.148f),new Vector2(.05f,.148f),new Vector2(.19f,-.071f),
        new Vector2(.2f,-.222f),new Vector2(.147f,-.306f),new Vector2(.019f,-.306f),
        new Vector2(-.099f,-.133f)
    };
    // Determine outsole support from the final shoe orientation. A pointed
    // foot and an upturned heel require very different ankle heights.
    static float SoleHeight(int side,Quaternion shoe){
        Vector3 d=Quaternion.Inverse(shoe)*Vector3.down;
        float r=0;
        foreach(var pt in sole)r=Max(r,pt.x*d.x*side+pt.y*d.z);
        return r+Max(-.16128f*d.y,.06f*d.y)+.0007f;
    }

    // Hold each boot to its own lower leg. The buckle and fur cuff used to
    // retain a world-space pitch even when the shin swept through 90 degrees.
    static Quaternion AnkleRotation(Quaternion lower,Quaternion wanted){
        var local=Quaternion.Inverse(lower)*wanted;
        if(local.w<0)local=new Quaternion(-local.x,-local.y,-local.z,-local.w);
        // Limit swing as a vector so that pitch and roll cannot combine into
        // a sharp fold. Fade extreme requests back to neutral through a flip.
        float x=local.x,y=local.y,z=local.z;
        float weight=SmoothStep(0,1,InverseLerp(.06f,.49f,local.w));
        float radius=Sqrt(x*x/.032f+y*y/.023f+z*z/.012f);
        float gain=weight/Max(1,radius);
        return lower*new Quaternion(x*gain,y*gain,z*gain,Sqrt(Max(0,1-(x*x+y*y+z*z)*gain*gain)));
    }

    public int invalidKnees;
    public float maxFlex,maxAnkle;
    float PlantLeg(Arm leg,Transform pelvis,Quaternion frame){
        Transform top=joints[leg.thigh],shin=joints[leg.calf],foot=joints[leg.boot];
        Vector3 delta=pelvis.position+leg.ankle-top.position;
        Vector3 local=Quaternion.Inverse(frame)*delta;
        // Keep each thick boot on its own side, even during a banked turn.
        local.x=leg.s*Max(-.049f,local.x*leg.s);
        delta=frame*local;
        float toeOut=8+21*SmoothStep(0,1,InverseLerp(.14f,.52f,local.x*leg.s));
        Quaternion heading=frame*Quaternion.Euler(0,-leg.s*toeOut,0);
        float a=leg.femur,b=leg.tibia;
        float minSpan=Sqrt(a*a+b*b+2*a*b*Cos(111*Deg2Rad));
        float maxSpan=Sqrt(a*a+b*b+2*a*b*Cos(5*Deg2Rad));
        float clearance=0;
        Quaternion upper=heading,lower=heading,shoe=heading;
        for(int i=0;i<4;i++){
            // Never rotate a knee around the singular point directly above
            // its hip. A crouch at that point otherwise flips the bend by 180°.
            var v=Quaternion.Inverse(heading)*delta;
            v.y=Min(v.y,-.195f+1.6f*Abs(v.z));
            float span=Clamp(v.magnitude,minSpan,maxSpan);
            float knee=Acos(Clamp((span*span-a*a-b*b)/(2*a*b),-1,1))*Rad2Deg;
            float lead=Acos(Clamp((span*span+a*a-b*b)/(2*a*span),-1,1))*Rad2Deg;
            float reach=Sqrt(v.z*v.z+v.y*v.y);
            float pitch=Atan2(-v.z,-v.y)*Rad2Deg;
            float spreadAngle=Clamp(Atan2(v.x,Max(.001f,reach))*Rad2Deg,-72,72);
            // A single hinge axis shared by thigh and calf, expressed in
            // the actor's pelvis frame. Never choose an arbitrary IK pole.
            pitch=Clamp(pitch,-34-lead,119-lead);
            Quaternion ray=heading*Quaternion.Euler(pitch,0,spreadAngle);
            upper=ray*Quaternion.Euler(lead,0,0);
            lower=ray*Quaternion.Euler(lead-knee,0,0);
            // The neutral sole is a hard contact. Keep it flush when the shin
            // can reach it, while retaining the joint limit for airborne poses.
            shoe=leg.toe*Vector3.up==Vector3.up&&Quaternion.Angle(lower,leg.toe)<20
                ?leg.toe:AnkleRotation(lower,leg.toe);
            if(belowStage)break;
            Vector3 ankle=top.position+upper*Vector3.down*a+lower*Vector3.down*b;
            clearance=SoleHeight(leg.s,shoe)-ankle.y;
            if(clearance<=.001f)break;
            delta.y+=clearance;
        }
        top.rotation=upper*leg.thighRest*bind[leg.thigh];
        shin.rotation=lower*leg.shinRest*bind[leg.calf];
        foot.rotation=shoe*bind[leg.boot];
        Vector3 u=shin.position-top.position,l=foot.position-shin.position;
        float flex=Vector3.Angle(u,l),ankleTurn=Quaternion.Angle(lower,shoe);
        maxFlex=Max(maxFlex,flex);maxAnkle=Max(maxAnkle,ankleTurn);
        if(float.IsNaN(flex)||flex>112||ankleTurn>21||
           Vector3.Dot(Vector3.Cross(u,l),upper*Vector3.right)>0)invalidKnees++;
        return Max(0,clearance);
    }
    void LandingTargets(float flop,float elapsed,float stance,float x){
        Transform pelvis=joints["Pelvis"];
        Quaternion frame=pelvis.rotation*Quaternion.Inverse(bind["Pelvis"]);
        float seated=SmoothStep(0,1,InverseLerp(.15f,.88f,flop));
        foreach(var leg in arms){
            var boot=joints[leg.boot];
            float lead=leg.s==side?1:0;
            float kick=lead*Arc(elapsed,.13f,.51f);
            var forward=frame*V(leg.s*(.435f+.036f*lead),-.128f+.11f*kick,-.515f-.053f*lead);
            leg.ankle=Vector3.Lerp(boot.position-pelvis.position,forward,seated);
            var flexed=frame*Quaternion.Euler(54+12*kick,-12*leg.s,0);
            leg.toe=Quaternion.Slerp(boot.rotation*Quaternion.Inverse(bind[leg.boot]),flexed,seated);
            // A planted ankle has a world target, not one inherited from the
            // breathing and waving keys. PhysicalComedy may move it afterwards.
            var planted=Quaternion.Euler(0,-8*leg.s,0);
            var anchor=V(x+leg.s*.311f,SoleHeight(leg.s,planted),.07f);
            leg.ankle=Vector3.Lerp(leg.ankle,anchor-pelvis.position,stance);
            leg.toe=Quaternion.Slerp(leg.toe,planted,stance);
        }
    }
    void PlantFeet(){
        Transform pelvis=joints["Pelvis"];
        Quaternion frame=pelvis.rotation*Quaternion.Inverse(bind["Pelvis"]);
        // Resolve any residual floor penetration once, across both legs.
        // Modifying the pelvis during the first solve would bias the second.
        float rise=0;
        foreach(var leg in arms)rise=Max(rise,PlantLeg(leg,pelvis,frame));
        if(rise>.001f)pelvis.position+=Vector3.up*rise;
    }
    public void Tick(float t,float dt,Body p,bool connected,float x,float lift,float fall,float gust,float air,float bounce,float halo,float impact,float shove,float turn){
        root.localScale=Vector3.one;root.position=Vector3.zero;
        float smooth=1-Exp(-13*dt),locked=Clamp01(air+gust+bounce*.5f+impact);
        bool face=p!=null&&p.face;
        // Leave only chest breathing when the tracker is connected, even during brief occlusion.
        automatic=MoveTowards(automatic,connected?0:1,dt*(connected?6f:2f));
        float idle=automatic*Sin(t*2.5f),joy=automatic*Sin(t*3.7f);
        float wave=automatic*Pow(Max(0,Sin(t*1.18f+.34f)),3)*(1-locked)*(1-halo);
        float shock=Clamp01(.55f*air+.83f*gust+Abs(shove)*.023f+bounce*.62f+impact);
        yaw=Lerp(yaw,p!=null?Clamp(p.turn,-52,52):automatic*11*Sin(t*1.63f),smooth);
        tilt=Lerp(tilt,p!=null?p.tilt:idle*4,smooth);
        bow=Lerp(bow,p!=null?p.bow:joy*3,smooth);
        lean=Lerp(lean,p!=null?Clamp(p.lean,-1,1):idle*.09f,smooth);

        float elapsed=t-landAt;
        float age=ComicTime(t-stuntAt);
        ExpressionCue(t,age);
        float rocket=stunt==4?Beat(age,.08f,.31f,2.12f,2.31f):0;
        float tuck=stunt==4?Beat(age,.45f,.69f,1.68f,2.07f):0;
        float stiff=stunt==5?Beat(age,0,.44f,1.34f,1.48f):0;
        float burst=stunt==5?Beat(age,1.35f,1.44f,1.73f,2.1f):0;
        float shiver=stunt==5?Beat(age,1.91f,2.27f,2.93f,3.52f):0;
        float duck=stunt==6?Beat(age,.04f,.29f,.45f,.56f):0;
        float slam=stunt==6?Beat(age,.47f,.58f,1.08f,1.37f):0;
        float returnStep=stunt==6?SmoothStep(0,1,InverseLerp(2.55f,3.88f,age)):0;
        float retreat=stunt==6?1.45f*(1-Pow(1-InverseLerp(.48f,1.37f,age),2))*(1-returnStep):0;
        float stumble=stunt==6?Beat(age,2.52f,2.90f,3.59f,3.95f):0;
        float stride=Sin(returnStep*4*PI);
        float leap=stunt==8?Beat(age,.23f,.47f,2.3f,2.6f):0;
        float land=stunt==8?Beat(age,2.58f,2.68f,2.75f,2.96f):0;
        // Short independent beats. All offsets are local to the gesture, so they
        // leave no residual velocity or lean when the live performer takes over.
        float hide=stunt==11?Beat(age,.01f,.19f,.47f,.73f):0;
        float peek=stunt==11?Beat(age,.46f,.71f,.91f,1.18f):0;
        float pie=stunt==13?Beat(age,.29f,.39f,.43f,.63f):0;
        float wipe=stunt==13?Beat(age,.48f,.62f,.92f,1.14f):0;
        float zap=stunt==14?Beat(age,.23f,.27f,.62f,.72f):0;
        float jolt=zap*Sin((age-.23f)*54);
        float wilt=stunt==14?Beat(age,.62f,.78f,.93f,1.18f):0;
        float blow=stunt==15?Beat(age,.1f,.29f,.82f,1.02f):0;
        float recoil=stunt==15?Beat(age,.88f,1.03f,1.05f,1.2f):0;
        float quick=Clamp01(hide+peek+pie+wipe+zap+wilt+blow+recoil);
        bool giving=stunt==21||stunt==23;
        float tip=giving?Beat(age,0,.14f,.236f,.35f):0;
        float offer=giving?Beat(age,.23f,.355f,.83f,1.05f):0;
        float flourish=giving?Beat(age,.85f,1.09f,1.31f,1.55f):0;
        float present=Clamp01(tip+offer+flourish);
        float party=PartyTime(age);
        float pull=stunt==22?Beat(party,0,.16f,.59f,.83f):0;
        float apart=SmoothStep(0,1,InverseLerp(.18f,.69f,party));
        float cheer=Beat(party,.75f,1.03f,2.38f,2.78f);
        float follow=cheer*(1-2*SmoothStep(0,1,InverseLerp(.86f,2.5f,party)));
        float gather=Beat(party,2.49f,2.81f,2.9f,3.08f);
        float reveal=Beat(party,2.9f,3.13f,3.43f,3.83f);
        float salute=Beat(party,3.48f,3.82f,8.51f,Applause.Gala);
        float gala=Clamp01(present+pull+cheer+gather+reveal+salute);
        float cheerWave=Sin(13*party);
        float show=Clamp01(quick+gala);
        float dx=-.14f*hide+.14f*peek+.102f*jolt+.44f*blow-.19f*recoil
                 +.07f*cheer*Sin(6*party)-.075f*follow;
        float dy=-.13f*hide+zap*.236f+.095f*jolt-.15f*wilt
                 +.19f*blow-.04f*offer+.036f*cheer*Abs(cheerWave)
                 -.07f*gather+.082f*reveal;
        float spin=21*peek-18*pie+wipe*18*Cos(age*18)+24*blow
                   -21*recoil+12*tip+18*follow;
        float squash=stunt==2?Window(age,0,.12f,5.85f):0;
        float thrown=Clamp01(rocket+burst+slam+squash);
        float pose=Clamp01(thrown+shield+flinch+daze+leap+land+stiff+shiver+duck+show);
        float extraRoll=rocket*20*Sin(age*5)+stiff*3*Sin(age*39)+shiver*10*Sin(age*21)-slam*61+squash*54*Sin(3.75f*age)*Clamp01(lift*1.6f)
          +shield*12+burst*32+flinch*41-daze*26+leap*12-land*18;
        float fold=rocket*12-tuck*46-stiff*7-shiver*16+burst*29+slam*32+squash*(42*Cos(age*7.8f)+14)
          -shield*22+flinch*58-daze*31+leap*18-land*45;
        extraRoll+=19*hide-16*peek+11*pie+18*jolt-26*wilt
                   -(56+6*Sin(age*19))*blow+23*recoil-9*tip-8*flourish+7*cheer*Sin(party*6)-8*salute;
        fold+=-53*hide-11*peek+33*pie-12*wipe+8*zap-29*wilt
              -14*blow-7*tip-4*offer+8*cheer-17*gather+8*reveal;
        float flop=force*SmoothStep(0,1,elapsed/.15f)*SmoothStep(1,0,(elapsed-.87f)/.73f)*(1-Clamp01(lift*4));
        // Short reactions land on their own timing, without borrowing the long gift spill.
        if(stunt==8 && landAt>=stuntAt && landAt-stuntAt<1)flop=0;
        float down=stunt==6 && age<3.14f?flop*SmoothStep(1,0,(elapsed-.61f)/.55f):0;
        float brace=flop*SmoothStep(0,1,(elapsed-.25f)/.43f);
        float tumble=freeFall(lift,fall)*(1-pose);
        float flail=Clamp01(air+gust+bounce+tumble)*Clamp01(lift*3);
        float roll=flail*(gust*69*Sin(4.2f*t-.85f)+air*38*Cos(3*t)+side*tumble*47);
        float freeFall(float height,float speed)=>Clamp01(height*2)*Clamp01((1.5f-speed)*.33f);
        float drag=flop*Window(elapsed,.07f,.34f,1.29f);
        float sway=Sin(t*2.55f)*air;
        torso=Lerp(torso,p!=null?Clamp(p.torso,-90,90):0,1-Exp(-9*dt));
        float crouch=Clamp01(impact*.83f+.12f+.05f*joy+.36f*shield+.5f*duck+.83f*land);
        crouch=Clamp01(crouch+.83f*hide+.37f*wipe+.4f*wilt+.56f*blow+.36f*gather);
        float free=SmoothStep(0,1,Clamp01(lift*2.8f));
        float tiltBody=Clamp(roll+extraRoll,-88,88)+turn+gust*30*Sin(t*3.7f)+air*13*Sin(t*3)+shove*.5f;
        Quaternion pelvis=Quaternion.Euler(Clamp(-.8f*fall,-9,10),torso+7*idle+19*gust*Cos(4*t),tiltBody*.42f);
        joints["Pelvis"].position=hip+new Vector3(Clamp(x+.32f*lean+.032f*idle,-.61f,.61f),lift-.158f*crouch+.008f*idle-.54f*flop-.085f*down-.058f*land+.046f*stumble*Abs(stride),retreat+.18f*flop+.41f*gust*Sin(4.2f*t+1.57f));
        if(show>0){
            Vector3 pos=joints["Pelvis"].position;
            pos.x=Lerp(pos.x,0,show)+dx;
            pos.y+=dy;
            pos.z+=.085f*hide;
            joints["Pelvis"].position=pos;
            pelvis=Quaternion.Slerp(pelvis,Quaternion.Euler(0,spin*.48f,tiltBody*.34f),show);
        }
        // Let the spine carry the performer's idle sway. Keeping the hip on
        // its neutral support line leaves enough knee travel for both soles.
        float stance=1-SmoothStep(0,1,Clamp01((Abs(lift)*10+Abs(fall)*.12f+gust+air+flop+pose+impact+Abs(shove)*.02f)*2));
        joints["Pelvis"].position=Vector3.Lerp(joints["Pelvis"].position,hip+V(x,-.02f,0),stance);
        pelvis=Quaternion.Slerp(pelvis,Quaternion.identity,stance);
        Rotate("Pelvis",pelvis);
        Quaternion spine=Quaternion.Euler(fold-14*stumble+impact*14-10*air+shove*.65f-34*flop+51*brace-19*tumble+9*sway,torso+slam*27+rocket*13*Sin(age*7)-shield*13+automatic*12*Sin(t*1.3f)+gust*36*Sin(4.3f*t)+Clamp(yaw-torso,-40,40)*.24f,tiltBody*.78f-lean*7-idle*2+side*(62*flop-43*brace+38*down)+18*sway);
        if(show>0)spine=Quaternion.Slerp(spine,Quaternion.Euler(fold,spin,tiltBody*.78f),show);
        Rotate("Spine",spine);
        Quaternion chest=spine*Quaternion.Euler(idle*2+(1-automatic)*.23f*Sin(t*1.85f)+impact*7+shove*.46f,-7*wave,tiltBody*.18f+joy*2);
        if(show>0)chest=Quaternion.Slerp(chest,spine*Quaternion.Euler(0,0,tiltBody*.18f),show);
        Rotate("Chest",chest);
        Quaternion head=Quaternion.Slerp(Quaternion.identity,chest,.52f)*Quaternion.Euler(bow-fold*.33f-4*shock+halo*6+shove*.24f+19*drag,Clamp(yaw-torso,-48,48)+torso*.48f,tilt+.28f*tiltBody);
        if(pose>0){
            Quaternion braced=chest*Quaternion.Euler(-20*shield-20*tuck+29*duck-15*flinch+11*burst+17*land+14*leap,
                13*shield-28*duck+14*daze,7*shield-18*slam+9*daze*Sin(age*19));
            if(show>0)braced*=Quaternion.Euler(-9*hide+18*peek+14*pie+9*wipe
                +12*zap-19*wilt+8*blow
                -8*tip-9*offer+11*flourish+15*cheer+11*reveal,
                -17*hide-46*peek+14*wipe*Sin(age*21)+21*blow+21*follow-14*tip,
                -8*hide+10*pie+14*jolt+10*blow-9*offer+13*salute);
            head=Quaternion.Slerp(head,braced,pose);
        }
        Rotate("Head",head);
        Rotate("Plume",head*Quaternion.Euler(5*joy+fall*2,7*idle,8*joy+shove*.45f+gust*47*Sin(t*8)+22*side*drag));
        Rotate("Beard",Quaternion.Slerp(chest,head,.74f)*Quaternion.Euler(fall*4+2*joy+gust*31,0,shove*.5f+gust*27*Cos(t*9)));
        if(show>0){
            joints["Plume"].rotation=Quaternion.Euler(24*tip,0,-39*tip+38*blow+16*jolt)*joints["Plume"].rotation;
            joints["Beard"].rotation=Quaternion.Euler(11*jolt,0,blow*(48+11*Sin(29*age)))*joints["Beard"].rotation;
        }
        for(int j=0;j<2;j++){
            Arm r=arms[j];int s=r.s;
            r.Sample(p==null?null:j==0?p.l:p.r,dt);
            float phase=t*4+flail*Sin(t*6)+s*1.44f;
            float kick=free*Clamp01(.52f+.47f*Sin(phase)+s*slam*.55f+rocket*.47f*Sin(age*12+s*1.58f));
            float knee=17+38*crouch+kick*55+flop*(s==side?34:16);
            Quaternion thigh=Quaternion.Euler(8+19*crouch+kick*76+tumble*22+flop*(s==side?69:81),torso,s*(8+free*(12+22*thrown)+5*impact)+tiltBody*.38f);
            float curled=Clamp01(tuck+land+slam);
            if(curled>0){
                float bend=104*tuck+59*land+(72+29*s)*slam;
                thigh=Quaternion.Slerp(thigh,Quaternion.Euler(bend/curled,torso,s*(14)+tiltBody*.32f),curled);
                knee=Lerp(knee,(115*tuck+103*land+(73-22*s)*slam)/curled,curled);
            }
            if(leap>0){
                thigh=Quaternion.Slerp(thigh,Quaternion.Euler(s<0?67:-16,torso,s*20),leap);
                knee=Lerp(knee,s<0?84:72,leap);
            }
            if(stumble>0){
                float step=s*stride;
                thigh=Quaternion.Slerp(thigh,Quaternion.Euler(12+30*step,torso,s*9),stumble);
                knee=Lerp(knee,16+31*Max(0,step),stumble);
            }
            void PoseLeg(float amount,float swing,float bend,float spread){
                if(amount<=0)return;
                thigh=Quaternion.Slerp(thigh,Quaternion.Euler(swing,spin*.44f,spread),amount);
                knee=Lerp(knee,bend,amount);
            }
            PoseLeg(zap,6+s*9*jolt,12,20*s+6*jolt);
            PoseLeg(blow,s<0?8:36,s<0?24:58,s<0?-75:-42+12*Sin(age*31));
            Rotate(r.thigh,thigh);
            Rotate(r.calf,thigh*Quaternion.Euler(-knee,0,-s*4));
            Quaternion boot=Quaternion.Euler(-8*free+kick*24-30*flop,torso-s*8,s*7*free);
            if(quick>0)boot=Quaternion.Slerp(boot,Quaternion.Euler(-9*blow,spin*.5f-8*s,-14*blow),quick);
            Rotate(r.boot,Quaternion.Slerp(boot,thigh*Quaternion.Euler(-knee-9,0,0),Clamp01(tuck+leap+slam)));
            float waving=s>0?wave:0;
            float flutter=Sin(phase*1.46f);
            Vector3 a0=new Vector3(s*(.61f+.07f*idle),-.79f+.1f*joy,-.12f);
            Vector3 b0=new Vector3(s*(.17f+.15f*joy),-.52f+.12f*idle,-.82f);
            Vector3 a=Vector3.Slerp(a0,new Vector3(s*.92f,.28f,-.3f),waving);
            Vector3 b=Vector3.Slerp(b0,new Vector3(.4f*Sin(t*12),.93f,-.24f),waving);
            if(p!=null && r.mix<.2f){a=a0;b=b0;}
            float gesture=Clamp01(free+.55f*impact+halo);
            a=Vector3.Slerp(a,new Vector3(s*(.76f+.08f*flutter),.29f+.38f*flutter-halo*.28f,-.27f+.12f*joy),gesture);
            b=Vector3.Slerp(b,new Vector3(s*.3f+.36f*joy,.67f+.39f*flutter,-.32f-halo*.46f),gesture);
            a=Vector3.Slerp(a,new Vector3(s*.74f,Sin(t*9+s*1.36f),-.38f),flail);
            b=Vector3.Slerp(b,new Vector3(s*Cos(t*7),Sin(t*9+s*1.36f-.9f),-.46f),flail);
            float blend=r.mix*(1-.25f*impact)*(1-.93f*flail);
            a=Vector3.Slerp(chest*a,r.liveA,blend);
            b=Vector3.Slerp(chest*b,r.liveB,blend);
            a=Vector3.Slerp(a,new Vector3(s*.73f,s!=side?-.78f:.70f,-.28f),flop);
            b=Vector3.Slerp(b,new Vector3(s*.28f,s!=side?-.95f:.68f,-.5f),drag);
            a=Vector3.Slerp(a,new Vector3(s*.54f,-.94f,-.24f),brace);
            b=Vector3.Slerp(b,new Vector3(s*.18f,-.63f,-.75f),brace);
            float g=Sin(age*14+s*1.57f);
            if(rocket>0){a=Vector3.Slerp(a,new Vector3(s*.7f,-.83f+.37f*g,-.32f),rocket);b=Vector3.Slerp(b,new Vector3(s*.4f,-.84f,.42f*g),rocket);}
            if(stiff+shiver>0){
                float f=Clamp01(stiff+shiver);
                a=Vector3.Slerp(a,chest*new Vector3(s*.64f,-.58f+.12f*g,-.45f),f);
                b=Vector3.Slerp(b,chest*new Vector3(-s*.84f,.69f,-.41f),f);
            }
            if(Abs(slam)>.001f){
                a=Vector3.Slerp(a,new Vector3(-slam,.84f*s*slam,-.32f),Abs(slam));
                b=Vector3.Slerp(b,new Vector3(-slam,.67f*s*slam,-.48f),Abs(slam));
            }
            if(squash>0&&free>.01f){
                a=Vector3.Slerp(a,new Vector3(s*.62f,.78f,-.35f),free*squash);
                b=Vector3.Slerp(b,new Vector3(-s*.24f,.89f,-.41f),free*squash);
            }
            if(down>0){a=Vector3.Slerp(a,new Vector3(s,-.28f,-.35f),down);b=Vector3.Slerp(b,new Vector3(s*.44f,-.82f,-.5f),down);}
            void PoseArm(float amount,Vector3 upper,Vector3 lower){
                if(amount<=0)return;
                a=Vector3.Slerp(a,chest*upper.normalized,amount);
                b=Vector3.Slerp(b,chest*lower.normalized,amount);
            }
            if(shield>0){
                // One forearm above the eyes, the other turned out into the snow.
                if(s<0)PoseArm(shield,new Vector3(-.34f,.45f,-.81f),new Vector3(.9f,.36f,-.31f));
                else PoseArm(shield,new Vector3(.77f,-.37f,-.49f),new Vector3(.08f,.53f,-.85f));
            }
            if(duck>0)PoseArm(duck,new Vector3(s*.78f,.38f,-.56f),new Vector3(-s*.62f,.78f,-.24f));
            if(tuck>0)PoseArm(tuck,new Vector3(s*.28f,-.7f,-.66f),new Vector3(-s*.44f,-.79f,-.27f));
            if(burst+flinch>0)PoseArm(burst+flinch,new Vector3(s,.83f+s*.28f,-.12f),new Vector3(s*.36f,.88f,.22f));
            if(daze>0)PoseArm(daze,new Vector3(s*.51f,-1,-.23f),new Vector3(s*.19f,-1,-.3f));
            if(leap>0)PoseArm(leap,new Vector3(s*.59f,s*.85f,-.3f),new Vector3(s*.6f,s*.46f,-.57f));
            if(land>0)PoseArm(land,new Vector3(s*.66f,-.41f,-.82f),new Vector3(s*.13f,-.13f,-.96f));
            if(stumble>0)PoseArm(stumble,new Vector3(s*.62f,-.75f,s*.42f*stride),new Vector3(s*.51f,.16f+s*.6f*stride,-.73f));
            if(quick>0){
                // Shelter the crown, then cautiously peer from behind one sleeve.
                PoseArm(hide,new Vector3(s*.53f,.52f,-.7f),new Vector3(-s*.76f,.63f,-.19f));
                if(s<0)PoseArm(peek,new Vector3(-.53f,.27f,-.83f),new Vector3(.81f,.56f,-.23f));
                else PoseArm(peek,new Vector3(.96f,-.09f,-.25f),new Vector3(.24f,-.39f,-.83f));
                PoseArm(pie,new Vector3(s*.97f,.37f,.16f),new Vector3(s*.5f,.13f,-.96f));
                if(s>0)PoseArm(wipe,new Vector3(.16f,-.28f,-.94f),new Vector3(-.66f+.36f*Sin(age*19),.77f,-.12f));
                else PoseArm(wipe,new Vector3(-.67f,-.73f,-.23f),new Vector3(-.36f,.26f,-.87f));
                PoseArm(zap,new Vector3(s,.02f+.38f*jolt,-.1f),new Vector3(.31f*s,.94f,.34f*jolt));
                PoseArm(wilt,new Vector3(.36f*s,-1,-.32f),new Vector3(.31f*s,-1,-.28f));
                if(s<0)PoseArm(blow,new Vector3(-.68f,.02f,-.73f),new Vector3(.72f,.68f,-.23f));
                else PoseArm(blow,new Vector3(.97f,-.31f,.09f),new Vector3(1,.37f*Sin(age*28)-.45f,-.1f));
                PoseArm(recoil,new Vector3(s*.99f,.12f,-.21f),new Vector3(s*.54f,.69f,-.46f));
            }
            if(gala>0){
                if(s>0)PoseArm(tip,new Vector3(.58f,.59f,-.55f),new Vector3(-.8f,.55f,-.16f));
                else PoseArm(tip,new Vector3(-.51f,-.69f,-.39f),new Vector3(.43f,-.26f,-.88f));
                // World-space presentation keeps both wrists on the sides of the
                // box, independently of the head tilt and any incoming torso turn.
                if(offer>0){
                    float extend=SmoothStep(0,1,InverseLerp(.38f,.71f,age));
                    a=Vector3.Slerp(a,new Vector3(s*.41f,-.84f+.13f*extend,-.39f-.16f*extend),offer);
                    b=Vector3.Slerp(b,new Vector3(-s*.23f,-.67f+.14f*extend,-.71f-.11f*extend),offer);
                }
                PoseArm(flourish,new Vector3(s*.87f,.24f,-.43f),new Vector3(s*.44f,.57f,-.67f));
                PoseArm(pull,new Vector3(s*(.27f+.69f*apart),-.73f+.93f*apart,-.57f),
                             new Vector3(s*(-.76f+1.3f*apart),.26f+.41f*apart,-.68f));
                if(s>0)PoseArm(cheer,new Vector3(.79f,.6f,-.09f),new Vector3(.71f*cheerWave,.86f,-.29f));
                else PoseArm(cheer,new Vector3(-.79f,-.48f,-.36f),new Vector3(-.6f,.47f,-.69f));
                PoseArm(gather,new Vector3(s*.43f,-.69f,-.62f),new Vector3(-s*.79f,.56f,-.34f));
                PoseArm(reveal,new Vector3(s*.72f,.68f,-.14f),new Vector3(s*.46f,.87f,-.23f));
                if(s<0)PoseArm(salute,new Vector3(-.86f,.56f,-.2f),new Vector3(.63f*cheerWave,.92f,-.1f));
                else PoseArm(salute,new Vector3(.4f,-.77f,-.49f),new Vector3(-.91f,.38f,-.25f));
            }
            if(HandStudio){a=new Vector3(s*.003f,-.60f,-.8f);b=new Vector3(-s*.43f,.665f,-.62f);}
            r.a=Vector3.Slerp(r.a,a.normalized,1-Exp(-(pose>.15f?29:r.mix>.25?28:15)*dt));
            r.b=Vector3.Slerp(r.b,b.normalized,1-Exp(-(pose>.15f?27:r.mix>.25?26:13)*dt));
            float raise=Clamp01(r.a.y+.18f);
            float reach=r.mix*SmoothStep(0,1,InverseLerp(.18f,.93f,-r.a.z));
            Rotate(r.clav,chest*Quaternion.Euler(0,s*(raise*6+reach*16),s*raise*17));
            // Correct each actual rest direction instead of assuming a perfectly horizontal T pose.
            Quaternion qa=Quaternion.FromToRotation(r.upperAxis,r.a);
            Quaternion qb=Quaternion.FromToRotation(qa*r.lowerAxis,r.b)*qa;
            Rotate(r.upper,qa);Rotate(r.fore,qb);
            r.digits.Drive(p==null?null:(j==0?p.fingersL:p.fingersR),HandPreset,HandStudio,
                joints[r.glove],bind[r.glove],qb*Quaternion.Euler(s*12,4*joy,s*(3+5*automatic*flutter)),dt);
        }
        // Rotate the fully posed skeleton around the torso, after solving the world-space limbs.
        // The compact second somersault is faster. Open the legs before ground contact.
        if(stunt==4 && age>.41f && age<2.18f && lift>.02f){
            float turns=SmoothStep(0,1,InverseLerp(.41f,1.34f,age))+SmoothStep(0,1,InverseLerp(1.17f,2.18f,age));
            Transform pelvisJoint=joints["Pelvis"];
            Vector3 pivot=pelvisJoint.position+new Vector3(0,.19f,-.12f);
            pelvisJoint.RotateAround(pivot,Quaternion.Euler(0,23,0)*Vector3.right,-360*turns);
        }
        // Gravity, storm and terrain contact all pass through the same final constraint.
        LandingTargets(flop,elapsed,stance,x);
        PhysicalComedy(age, lift, t-eventStart, elapsed, gust, air);
        PlantFeet();
        BlendPickup(dt);
        Dress(age);
        StageScale(age);
        suit.SetVector(headId,joints["Head"].position);
        suit.SetMatrix("_HeadFrame",Matrix4x4.Rotate(bind["Head"]*Quaternion.Inverse(joints["Head"].rotation)));
        if(Preview>=0){
            int active=order[(int)(Preview/1.5f)%order.Length];
            float u=Repeat(Preview,1.5f);
            float v=SmoothStep(0,1,Clamp01(Min(u,1.5f-u)*4));
            for(int i=0;i<41;i++)Shape(i,i==active?v:0,dt);
            return;
        }
        if(face){lastFace=p;lostFace=0;}else lostFace+=dt;
        if(!face && lostFace<.18f && lastFace!=null){face=true;p=lastFace;}
        if(!face){Respond(t,dt,gust,air,bounce,halo,impact,shock);return;}
        Reaction="tracked";
        bool extended=p.expression!=null&&p.expression.Length==30;
        Shape(0,p.left,dt);Shape(1,p.right,dt);
        Shape(2,p.open,dt);Shape(3,extended?0:p.smile,dt);
        Shape(4,extended?0:p.brow,dt);Shape(5,p.round,dt);
        for(int i=6;i<41;i++){
            float value=extended&&i<36?p.expression[i-6]:0;
            if(extended){
                if(i==17||i==29)value*=.68f*(1-(i==17?p.left:p.right));
                if(i==35)value*=.75f*(1-p.open)*(1-p.round);
                if(i==16||i==28)value*=1-(i==16?p.left:p.right);
                if(i==14||i==26||i==15||i==27)value*=.6f;
            }
            Shape(i,value,dt);
        }
    }
}
}
