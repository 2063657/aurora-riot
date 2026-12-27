using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Collections;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
public sealed class Stage:MonoBehaviour {
    public const string Version="v0.1.45";
    bool portrait,expressions,sideView,reachTest,handStudio,handDemo;float handStart;float portraitStart;
    MotionCamera motion;
    bool cameraProof;
    Camera cam; Bridge bridge; Plaza plaza; Nicholas santa; Hud hud; Chimes chimes;
    readonly Queue<Visitor> visitors=new Queue<Visitor>();
    readonly Visitor[] slots=new Visitor[3];
    readonly float[] life=new float[7];
    static readonly float[] duration={6.15f,6.0f,5.85f,1.25f,6.05f,6.15f,5.7f};
    public static float EffectTime(int id)=>duration[Clamp(id,0,6)];
    static readonly float[] demoTimes={1.15f,3.35f,5.18f,7.95f,11.6f,13.6f,15.43f,18.5f};
    static readonly int[] demoEvents={0,1,2,3,2,1,0,3};
    static readonly string[] names={"Pip","Ruby","Frost","Biscuit"};
    float time,demoTime,lift,velocity,impact,tilt,tiltV,lateral,armTime,shake,startFPS;
    int demoIndex,round,frames,nextSlot;
    float fly,wind,spring,save,frameRate;
    bool demo=true,english,clean,wasUp;
    int jumps; float stagger,staggerV;
    float nextArrival=-1,lastBounce=-10,protectUntil,crackerAt=-1;
    int fastLanding;
    // Only the current act owns the skeleton. Likes accrue during the performance.
    readonly Applause applause=new Applause();
    Applause.Reward reward;
    float rewardAt,freeAfter,echoAt=-1,dropPower;
    int echoes;
    bool Busy=>time<protectUntil||reward!=null;
    bool Holding=>Busy||fastLanding!=0||Active()>0||time<freeAfter||lift>.06f;
    bool NeedsQueue(Visitor v)=>v.type=="chat"?Holding:Busy||time<freeAfter||fastLanding!=0;
    void FinishReward(){
        if(reward==null)return;
        reward.Dispose();reward=null;plaza.ClearCelebration();
        santa.Stunt(-1,time);
    }
    string Progress(string name){
        return applause.Credit(name)+"|"+applause.Total+"|"+applause.Queued+"|"+(reward?.tier??0);
    }
    void RewardTick(float dt){
        if(reward!=null&&time-rewardAt>=reward.Duration)FinishReward();
        if(reward==null&&applause.Queued>0&&!Busy&&Active()==0&&time>=freeAfter&&
           fastLanding==0&&lift<.02f&&save<.1f&&time-lastBounce>.75f){
            reward=applause.Next();rewardAt=time;handStudio=handDemo=expressions=portrait=sideView=false;
            santa.ClearSpill();santa.React(-1,time);santa.Stunt(20+reward.tier,time);
            plaza.Celebrate(time,reward.tier);
            chimes.Cue("Whoosh",.28f);
            if(proof!=null)Debug.Log($"NORTH AWARD tier={reward.tier} at={time:F2} owner={reward.name}");
        }
        if(reward==null)return;
        float age=time-rewardAt;
        bool At(float t)=>age>=t&&age-dt<t;
        if(reward.tier!=2){
            if(At(.36f))chimes.Cue("Bell",.49f);
            if(At(.72f)){chimes.Cue("Pop",.31f);chimes.Say("Ho");}
        }
        if(reward.tier==1)return;
        float start=reward.tier==3?.75f:0;
        if(At(start+.70f))chimes.Cue("Bell",.6f);
        if(At(start+1.03f))chimes.Cue("Whoosh",.44f);
        if(At(start+1.9f)||At(start+2.43f))chimes.Cue("Bell",.31f);
        if(At(start+3.146f)){chimes.Cue("Pop",.43f);chimes.Say("Merry");}
        if(At(start+3.34f)||At(start+3.71f))chimes.Cue("Pop",.31f);
        if(At(start+3.86f))chimes.Cue("Bell",.42f);
        if(At(start+4.55f)||At(start+5.39f)||At(start+6.11f))chimes.Cue("Bell",.27f);
        if(At(start+4.03f)||At(start+4.99f)||At(start+5.8f)||At(start+6.43f))chimes.Cue("Pop",.17f);
    }
    // A separate clock for short, cancellable performance beats. Impacts are
    // keyed to contact, including quieter taps and the first frame after a hitch.
    readonly List<(float at,string clip,float volume,float shake,bool voice)> stings=new List<(float,string,float,float,bool)>(10);
    void PrankStart(int i){
        if(i==36)plaza.Magnet(time);
        else if(i==9||i>=30&&i<=35)plaza.WinterGag(i,time);
        else plaza.Prank(time,i);
        freeAfter=time+WinterAct.Get(i).length;
        santa.ClearSpill();santa.Stunt(i<30?i+3:i,time);
        stings.Clear();
        var clock=WinterAct.Get(i);
        void S(float t,string fx,float v,float impact=0)=>stings.Add((time+clock.At(t),fx,v,impact,false));
        void V(float t,string line)=>stings.Add((time+clock.At(t),line,.53f,0,true));
        switch(i){
            case 7:S(.11f,"Rock",.44f,.52f);V(.18f,"GoingUp");S(.21f,"Whoosh",.62f);S(.83f,"Collision",.67f,.81f);break;
            case 8:S(.04f,"Whoosh",.43f);S(.398f,"Shards",.79f,1.37f);S(.54f,"Whoosh",.5f);S(.757f,"Collision",.56f,.8f);S(.758f,"Shards",.74f,1.08f);V(.84f,"Oops");break;
            case 9:S(.03f,"Frost",.42f);V(.42f,"Brakes");S(1.24f,"Squeak",.39f,.36f);S(1.56f,"Collision",.66f,.98f);V(1.64f,"Oof");break;
            case 10:S(0,"Whoosh",.31f);S(.28f,"Squelch",.76f,.45f);V(.47f,"Beard");break;
            case 11:S(.15f,"Arc",.65f,.81f);S(.23f,"Meteor",.38f,.73f);V(.32f,"Eek");S(.755f,"Arc",.73f,1.14f);S(.79f,"Meteor",.52f,.71f);V(.88f,"Yikes");break;
            case 12:S(0,"GaleHit",.64f);V(.32f,"Coat");S(.68f,"Whoosh",.46f,.57f);S(.94f,"Collision",.39f,.86f);S(1.48f,"Whoosh",.44f);break;
            case 13:S(.03f,"Whoosh",.23f);for(int j=0;j<5;j++){
                    float tap=.30f+.187f*j;
                    S(tap,"Bronze",.43f+.018f*j,.46f+.095f*j);
                    S(tap+.012f,"Collision",.16f);S(tap,"Clapper",.46f);
                }
                S(1.21f,"Whoosh",.54f);V(1.36f,"MyHead");break;
            case 30:S(0,"Hail",.51f);V(.14f,"NotAgain");S(1.18f,"Hail",.46f);S(2.36f,"Collision",.68f,.87f);break;
            case 31:S(.07f,"Rock",.75f,.93f);V(.41f,"Ground");S(.49f,"Collision",.37f,.84f);S(.25f,"Rock",.5f,1.32f);S(.91f,"Rock",.53f,1.23f);S(1.22f,"Collision",.59f,1.72f);S(1.50f,"Rock",.55f,1.53f);V(1.95f,"Oof");break;
            case 32:V(.01f,"LookOut");S(.08f,"Avalanche",.68f);S(.5f,"Frost",.47f,.61f);S(.86f,"Collision",.6f,.8f);V(1.34f,"Shiver");S(1.68f,"Frost",.32f);break;
            case 33:S(.25f,"Arc",.44f,.24f);V(.37f,"Yikes");S(.79f,"Arc",.46f,.52f);S(1.04f,"Snap",.39f);S(1.17f,"Pop",.3f,.72f);break;
            case 34:S(.18f,"Whoosh",.28f);S(.34f,"Popping",.58f);S(.44f,"Pop",.33f,.35f);V(.48f,"Seriously");S(.86f,"Popping",.42f);S(1.54f,"Pop",.49f,.46f);break;
            case 35:S(0,"Roll",.69f);S(.4f,"Collision",.54f,.54f);V(.46f,"Whoa");S(1.43f,"Shards",.54f,.79f);break;
            case 36:S(.07f,"Arc",.41f);V(.21f,"LetGo");S(.67f,"Whoosh",.33f);S(.944f,"Whoosh",.53f);S(1.184f,"Snap",.54f);S(1.422f,"Collision",.68f,1.04f);break;
            case 37:S(.19f,"Whoosh",.18f);V(.64f,"Achoo");S(1.06f,"GaleHit",.32f,.59f);break;
            case 38:S(.07f,"Hooves",.61f);S(.39f,"Bell",.41f);V(.48f,"HangOn");S(.92f,"Frost",.44f);S(1.09f,"Hooves",.47f);S(1.43f,"Collision",.45f,.96f);break;
            case 39:for(int n=0;n<6;n++)S(.211f+n*.179f,"Collision",.12f+.038f*n);
                V(.52f,"ComeOn");S(1.46f,"Rock",.48f,.84f);S(1.64f,"Collision",.5f);break;
            case 40:S(.12f,"Squelch",.45f);V(.15f,"Stuck");S(.74f,"Squelch",.51f);
                S(1.1f,"Squeak",.51f);S(1.42f,"Collision",.65f,.74f);S(2.288f,"Pop",.18f);S(2.453f,"Pop",.22f);break;
            case 41:S(.165f,"Squeak",.31f);S(.975f,"Pop",.56f,.45f);V(1.11f,"Muffled");S(1.39f,"Squelch",.36f);break;
            case 42:for(int j=0;j<4;j++)S(j*.33f,"Whoosh",.27f+.064f*j);
                S(1.45f,"Whoosh",.46f);S(1.49f,"Squelch",.51f,.43f);S(1.5f,"Collision",.59f);S(1.50f,"Shards",.66f,.94f);V(1.57f,"Oof");S(2,"Squeak",.52f);S(2.62f,"Collision",.21f);break;
        }
    }
    void TimedHits(){
        for(int i=stings.Count-1;i>=0;i--){
            var e=stings[i];if(e.at>time)continue;
            shake=Max(shake,e.shake);chimes.Cue(e.clip,e.volume,e.voice);stings.RemoveAt(i);
        }
        if(echoes>0&&time>=echoAt){
            shake=Max(shake,echoes==2?.92f:.53f);
            if(echoes==1)chimes.Cue("Collision",.22f);
            echoes--;echoAt=time+.175f;
        }
    }

    void Strike(float strength,Vector3 place,bool crater=true){
        place.y=0;
        if(crater)plaza.Crater(time,place,strength);
        plaza.GroundHit(place,Min(1,strength));
        shake=Max(shake,strength);
        if(proof!=null)Debug.Log($"NORTH IMPACT {time:F2} at={place} power={strength}");
    }
    void EndReaction(){
        FinishReward();echoes=fastLanding=0;dropPower=freeAfter=protectUntil=0;stings.Clear();crackerAt=-1;chimes.StopCues();
    }
    string proof; bool recording,sweep,reel;
    // Deterministic gameplay capture for the preview. The regular game always waits for input.
    void ReelFrame(){
        void Like(int i,int n)=>Trigger(new Visitor{type="like",name=names[i],icon=i,count=n,effect=2});
        void Chat(int i,int id)=>Trigger(new Visitor{type="chat",name=names[i],icon=i,effect=id});
        switch(proofFrame){
            case 7:Chat(0,42);break;
            case 189:Chat(1,31);break;
            case 348:Chat(2,11);break;
            case 448:Chat(3,40);break;
            case 594:Chat(0,36);break;
            case 700:Chat(1,13);break;
            case 807:Chat(2,8);break;
            case 906:Chat(3,41);break;
            case 1014:Chat(0,9);break;
            case 1128:Chat(1,38);break;
            case 1241:Chat(2,34);break;
            case 1383:Chat(3,1);break;
            case 1476:Chat(0,0);break;
            case 1526:Chat(1,2);break;
            case 1628:Chat(2,39);break;
            case 1739:Chat(3,33);break;
            case 1835:Chat(0,10);break;
            case 1931:Chat(1,30);break;
            case 2097:Chat(2,12);break;
            case 2258:Chat(3,35);break;
            case 2376:Chat(0,37);break;
            case 2479:Chat(1,7);break;
            case 2603:Chat(2,32);break;
            case 2725:Like(0,4);break;
            case 2755:Like(0,1);break;
            case 2836:Like(1,3);Like(2,4);Like(3,3);Trigger(new Visitor{type="like",name="",count=30});break;
            case 2862:Like(0,5);break;
            case 3124:Trigger(new Visitor{type="gift",name=names[0],icon=0,effect=4});break;
            case 3317:Trigger(new Visitor{type="gift",name=names[1],icon=1,effect=5});break;
            case 3514:Trigger(new Visitor{type="gift",name=names[2],icon=2,effect=6});break;
            case 3702:Trigger(new Visitor{type="gift",name=names[2],icon=2,effect=2});break;
            case 3892:Trigger(new Visitor{type="gift",name=names[0],icon=0,effect=0});break;
            case 4126:Trigger(new Visitor{type="gift",name=names[1],icon=1,effect=1});break;
        }
    }
    int proofIndex,proofFrame;
    static readonly float[] shots={.7f,1.25f,2.95f,3.42f,4.08f,4.99f,5.42f,6.56f,7.12f,8.4f,9.45f,10.32f,
        10.97f,11.97f,12.65f,13.74f,14.87f,15.53f,16.82f,17.58f,18.13f,18.76f,19.34f,20.04f,
        20.64f,21.18f,21.82f,22.45f,23.03f,23.72f,24.47f,25.03f,25.76f,26.5f,27.22f,27.68f,
        28.43f,29.15f,30.46f,33.1f,36.23f,37.25f,37.64f,37.95f,38.32f,38.91f,39.64f,
        41.55f,44.47f,46.55f,46.99f,47.29f,47.71f,48.24f,49.13f,49.65f,50.1f,50.63f,
        52.39f,54.06f,55.43f,56.28f,57.71f,58.75f,59.61f,61.28f,62.50f,64.73f,66.45f,68.89f,70.18f,71.83f,73.26f,74.98f,76.94f,79.24f,80.93f,81.91f};
    void Start(){
        Random.InitState(202612);
        Application.runInBackground=true;QualitySettings.vSyncCount=0;QualitySettings.antiAliasing=2;
        Application.targetFrameRate=30;
        cam=new GameObject("Stage camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.014f,.032f,.094f);
        cam.nearClipPlane=.13f;cam.farClipPlane=36;cam.fieldOfView=46.25f;cam.allowHDR=false;
        cam.tag="MainCamera";
        santa=new Nicholas();plaza=new Plaza(cam);
        chimes=new Chimes(gameObject);hud=new Hud();
        var args=System.Environment.GetCommandLineArgs();
        for(int i=0;i<args.Length;i++){
            if(args[i]=="-northProof" && i+1<args.Length)proof=args[i+1];
            if(args[i]=="-facePreview"){portrait=expressions=true;demo=false;}
            if(args[i]=="-faceAction"){portrait=true;demo=true;}
            if(args[i]=="-faceClose"){portrait=true;demo=false;}
            if(args[i]=="-handShow"){handDemo=handStudio=true;demo=false;}
            if(args[i]=="-handLive"){handStudio=true;demo=false;}
            if(args[i]=="-riotDemo")demo=true;
            if(args[i]=="-follow")demo=false;
            if(args[i]=="-reachTest")reachTest=true;
            if(args[i]=="-northFilm")recording=true;
            if(args[i]=="-northSweep")sweep=true;
            if(args[i]=="-northClean")clean=true;
            if(args[i]=="-northEnglish")english=true;
        }
        reel=proof!=null&&recording&&System.Array.IndexOf(args,"-impactReel")>=0;
        if(reel){demo=false;Application.targetFrameRate=-1;}
        cameraProof=proof!=null && System.Array.IndexOf(args,"-cameraCheck")>=0;
        if(proof==null&&System.Array.IndexOf(args,"-riotDemo")<0&&System.Array.IndexOf(args,"-faceAction")<0)demo=false;
        reachTest=reachTest&&proof!=null;
        bridge=new Bridge(!cameraProof&&(reachTest||handStudio&&proof!=null)?15115:(proof!=null?15145:15201));
        motion=new MotionCamera(bridge,cameraProof);
        if(proof==null){
            PortraitWindow();
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if(bridge.FeedOk)try{
                var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Control"));
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/opt/homebrew/opt/python@3.13/bin/python3.13","-B -S console_face.py --headless"){WorkingDirectory=dir,UseShellExecute=false});
            }catch(System.Exception e){Debug.LogWarning(e.Message);}
#endif
        }
        if(proof!=null && !recording && !handStudio && !cameraProof && !reachTest && !sweep){
            for(int k=9;k<shots.Length;k++)shots[k]+=k<15?2:k<75?4:8f;
        }
        if(proof!=null){Directory.CreateDirectory(proof);if(recording){Time.captureFramerate=30;chimes.Offline(reel?148:11);}StartCoroutine(Capture());}
        startFPS=Time.realtimeSinceStartup;
        Debug.Log("NORTH START "+Version+" "+Screen.width+" x "+Screen.height+" "+SystemInfo.graphicsDeviceName);
    }
    IEnumerator Capture(){
        while(true){
            yield return new WaitForEndOfFrame();
            if(recording||time>=shots[proofIndex]){
                var snap=ScreenCapture.CaptureScreenshotAsTexture();
                string fn=recording?proofFrame.ToString("D4"):(proofIndex++).ToString("D2");
                File.WriteAllBytes(Path.Combine(proof,fn+(recording?".jpg":".png")),recording?snap.EncodeToJPG(96):snap.EncodeToPNG());Destroy(snap);
                if(!recording)Debug.Log($"NORTH SHOT {fn} {time:F2}s {Screen.width}x{Screen.height} fps={frameRate:F1} lift={lift:F2} mode={TitleId()} reaction={santa.Reaction}");
                if(handStudio)Debug.Log("NORTH HAND "+fn+" "+santa.HandsCaption(true));
                if(reachTest){
                    Debug.Log("NORTH ARM "+fn+" "+santa.ArmProof());
                    sideView=proofIndex==2||proofIndex==3||proofIndex==4||proofIndex==6||proofIndex==7;
                }
                if(cameraProof){
                    if(proofIndex==1||proofIndex==4||proofIndex==5||proofIndex==7)ToggleMotion();
                    if(proofIndex==2||proofIndex==3||proofIndex==6||proofIndex==7)ToggleClean();
                    if(proofIndex==4)handStudio=false;
                    if(proofIndex==6)Sim(2,false);
                }
                proofFrame++;
                if(!recording && sweep){
                    if(proofIndex==5){english=true;SwitchView();}
                    if(proofIndex==7)clean=true;
                }
                if(proofIndex==shots.Length||proofFrame>=(reel?4440:315)){if(recording)chimes.Save(proof);Debug.Log($"NORTH LEGS invalid={santa.invalidKnees} max={santa.maxFlex:F1} ankle={santa.maxAnkle:F1}");Debug.Log("NORTH FINISH");Application.Quit();yield break;}
            }
        }
    }
    void PortraitWindow(){
        int height=Min(1920,(int)(Display.main.systemHeight*.86f));height-=height%16;
        Screen.SetResolution(height*9/16,height,FullScreenMode.Windowed);
    }
    void SwitchView(){
        int w=Display.main.systemWidth,h=Display.main.systemHeight;
        if(Screen.width<Screen.height){
            int newWidth=Min(1920,(int)(w*.82f),(int)(h*1.48f));newWidth-=newWidth%16;
            Screen.SetResolution(newWidth,newWidth*9/16,FullScreenMode.Windowed);
        } else {
            PortraitWindow();
        }
    }
    void ResetShow(){
        EndReaction();plaza.Settle();santa.ClearSpill();santa.Stunt(-1,time);jumps=0;stagger=staggerV=0;santa.React(-1,time);
        System.Array.Clear(life,0,life.Length);visitors.Clear();
        for(int i=0;i<3;i++)Release(i);
        applause.Reset();demoTime=0;demoIndex=0;armTime=0;lift=velocity=tilt=tiltV=impact=fly=wind=spring=save=0;nextArrival=-1;nextSlot=0;
    }
    void Release(int i){
        if(slots[i]?.photo!=null)Destroy(slots[i].photo);
        slots[i]=null;
    }
    bool Receive(Visitor v){
        if(demo){ResetShow();hud.ClearBoard();}
        demo=false;
        // Never mix simulated identities with an incoming live audience.
        v.icon=-1;
        if(v.type=="like"){
            if(applause.Queued>=96||v.count<1||v.count>(string.IsNullOrEmpty(v.name)?50:10))return false;
            Trigger(v);return true;
        }
        if(v.effect>=0){handStudio=handDemo=expressions=portrait=sideView=false;}
        if(v.effect==3){Trigger(v);return true;}
        if(v.type=="chat"&&((!Holding&&visitors.Count==0)||v.effect<0)){Trigger(v);return true;}
        if(visitors.Count>=96)return false;visitors.Enqueue(v);return true;
    }
    void Sim(int i,bool auto){
        if(!auto){handStudio=handDemo=false;expressions=false;demo=false;}
        int n=auto?(i>=4?3:(i+round)%4):i%4;
        if(auto&&i==3)n=round%4;
        var v=new Visitor{type=i<3?"gift":i==7?"like":"chat",name=names[n],effect=i%4,icon=n,
            count=i==7?Applause.Personal:1,message=i==3?"救援":i==4?"爆竹":i==5?"下雪":"跳跃"};
        if(i==7)v.effect=2;
        if(auto||NeedsQueue(v)&&i!=3&&i!=7){if(visitors.Count<96)visitors.Enqueue(v);}
        else if(i!=7||applause.Queued<96)Trigger(v);
    }
    void Trigger(Visitor v){
        int index=nextSlot;
        for(int k=0;k<3;k++)if(slots[(nextSlot+k)%3]==null){index=(nextSlot+k)%3;break;}
        
        bool merged=false;
        if(v.type=="like"&&string.IsNullOrEmpty(v.name)){
            applause.Add(v);plaza.Hearts(time,false);chimes.Cue("Bell",.16f);return;
        }
        if(v.type=="like"){
            for(int k=0;k<slots.Length;k++){
                var old=slots[k];
                if(old==null || old.type!="like" || old.name!=v.name || time-old.start>5.5f)continue;
                merged=true;index=k;
                if(string.IsNullOrEmpty(v.avatar)){v.photo=old.photo;old.photo=null;}
                break;
            }
        }
        if(!merged && slots[index]!=null){
            for(int k=0;k<3;k++)if(slots[k].start<slots[index].start)index=k;
        }
        nextSlot=(index+1)%3;Release(index);
        if(!string.IsNullOrEmpty(v.avatar)){
            try{
                var bytes=System.Convert.FromBase64String(v.avatar);
                // Input contract: small local portrait in PNG format, up to 256 square.
                if(bytes.Length>=33&&bytes[0]==137&&bytes[1]==80&&bytes[2]==78&&bytes[3]==71&&
                   bytes[16]==0&&bytes[17]==0&&bytes[18]*256+bytes[19]<=256&&
                   bytes[20]==0&&bytes[21]==0&&bytes[22]*256+bytes[23]<=256){
                    Texture2D tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    if(tex.LoadImage(bytes,false)){v.photo=Hud.Portrait(tex,-1);Destroy(tex);}
                    else Destroy(tex);
                }
            }catch(System.FormatException){}
        }
        v.start=time;slots[index]=v;
        if(proof!=null)Debug.Log($"NORTH VIEWER slot={index} type={v.type} effect={v.effect} photo={v.photo!=null}");
        int i=v.effect;
        if(v.type=="like"){
            applause.Add(v);v.effect=2;
            hud.Score(v,Active(),time);
            if(proof!=null)Debug.Log($"NORTH LIKES global={applause.Total} user={v.personal} personal={v.combo} group={v.team}");
            plaza.Hearts(time,false);chimes.Cue("Bell",.16f);
            return;
        }
        if(i>=0&&i!=3)hud.Score(v,Active(),time);
        if(v.type=="chat"&&i>=7){
            life[3]=save=0;
            PrankStart(i);
            return;
        }
        if(i<0){chimes.Ring(5);plaza.Burst(santa.Right,Amber,15,1);return;}
        if(v.type=="gift"&&i>=4&&i<=6){
            jumps=fastLanding=0;dropPower=0;life[0]=life[1]=life[2]=life[3]=save=0;life[i]=duration[i];
            protectUntil=time+duration[i];
            santa.ClearSpill();santa.Stunt(i,time);plaza.Special(i,time);
            chimes.Cue(i==4?"Lift":i==5?"Frost":"Whoosh",.63f);
            return;
        }
        if(i<3&&life[3]>0)life[3]=save=0;
        if(v.type=="chat"&&i<3){
            plaza.Flick(i,time);freeAfter=time+WinterAct.Get(i).length;
            bool canAct=!Busy&&fastLanding==0&&lift<.06f;
            if(i==0){
                plaza.Firecracker(time);crackerAt=time+.22f;
                if(canAct){santa.ClearSpill();santa.Stunt(9,time);}
            }
            if(i==1){
                chimes.Cue("Frost",.8f);chimes.Say("Freezing");
                if(canAct){santa.ClearSpill();santa.Stunt(7,time);tiltV-=78;}
            }
            if(i==2&&!Busy&&fastLanding==0&&Active()==0){
                santa.ClearSpill();santa.Stunt(8,time);velocity=6.15f;fastLanding=8;
                stings.Add((time+1.64f,"Rock",.67f,1.38f,false));stings.Add((time+1.9f,"Ouch",.48f,0,true));
                chimes.Cue("Whoosh",.41f);
            }
            return;
        }
        if(i<3)plaza.Salute(i,time);
        Cast(i);
    }
    void Cast(int i){
        santa.React(i,time);
        if(i==3){
            EndReaction();plaza.Settle();santa.ClearSpill();santa.Stunt(-1,time);jumps=0;stagger=staggerV=0;
            System.Array.Clear(life,0,life.Length);
            fly=wind=spring=impact=0;save=1;tilt=0;nextArrival=time+.45f;
            tiltV=-tilt*5;velocity=-lift*6;shake=.36f;
        }else{
            fastLanding=0;
            dropPower=i==1?1.34f:i==0?1.28f:0;
            if(i==2){protectUntil=time+duration[2];life[0]=life[1]=0;}
            if(i!=2&&!Busy){santa.Stunt(-1,time);santa.ClearSpill();}
            life[3]=0;tiltV+=(i==1?-1:1)*(i==2?148:104);
            if(i==2){santa.Stunt(2,time);jumps=3;velocity=6.45f;lastBounce=time;}
            if(i==0)velocity=Max(velocity,5.3f);
            shake=.87f;
        }
        life[i]=duration[i];chimes.Ring(i);
        if(i==0||i==1)stings.Add((time+2.36f,i==0?"GetDown":"HangOn",.56f,0,true));
        if(i==2)stings.Add((time+4.76f,"Ride",.5f,0,true));
        plaza.Burst(i==2?Vector3.zero:santa.center,i==3?Amber:i==0?Ice:i==2?Rose:Lilac,94,3.05f);
        if(proof!=null)Debug.Log("NORTH EVENT "+i+" "+time.ToString("F2"));
    }
    int TitleId(){
        if(life[3]>0)return 3;
        if(life[0]>0&&life[1]>0&&life[2]>0)return 6;
        if(Active()>1)return 5;
        for(int i=0;i<3;i++)if(life[i]>0)return i;
        return 4;
    }
    int Active()=> (life[4]>0?1:0)+(life[5]>0?1:0)+(life[6]>0?1:0)+ (life[0]>0?1:0)+(life[1]>0?1:0)+(life[2]>0?1:0);
    bool Studio=>handStudio||sideView||portrait;
    void ToggleMotion(){
        if(demo||handDemo||expressions){
            handDemo=expressions=demo=false;ResetShow();
        }
        motion.Toggle();
    }
    void ToggleClean(){clean=!clean;Debug.Log("NORTH CLEAN "+clean);}
    bool pinned;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("NorthPin")] static extern int NorthPin(int pin);
#else
    static int NorthPin(int p)=>-1;
#endif
    string Panel(string op){
        if(op.StartsWith("progress/",System.StringComparison.Ordinal))return Progress(op.Substring(9));
        if(op=="status")return Version+"|"+RoundToInt(frameRate)+"|"+motion.Label(false)+"|"+motion.Hint(false)+"|"+(bridge.Live?"动捕在线":"自由动作")+"|"+(demo?"演示中":visitors.Count==0?"手动":"手动 · 待播放 "+visitors.Count)+"|"+(pinned?"已置顶":"未置顶")+"|"+(clean?"净屏":"互动提示")+"|"+(english?"EN":"中文")+"|"+(chimes.muted?"静音":"声音开启");
        if(op=="T"){int r=NorthPin(pinned?0:1);if(r<0)return "denied";pinned=r==1;}
        else if(op=="C")ToggleMotion();
        else if(op=="Tab")SwitchView();
        else if(op=="H")ToggleClean();
        else if(op=="L")english=!english;
        else if(op=="M")chimes.muted=!chimes.muted;
        else if(op=="R"||op=="D"||op=="V"||op=="G"||op=="J"||op=="P"||op=="F"){
            bool end=op=="D"&&demo||op=="V"&&sideView||op=="G"&&handDemo||op=="J"&&handStudio&&!handDemo||op=="P"&&expressions||op=="F"&&portrait&&!expressions;
            handStudio=handDemo=expressions=portrait=sideView=demo=false;
            if(op=="R"||op=="D"){ResetShow();hud.ClearBoard();}
            if(!end){demo=op=="D";sideView=op=="V";portrait=op=="F"||op=="P";expressions=op=="P";handStudio=op=="J"||op=="G";handDemo=op=="G";portraitStart=handStart=time;}
        }else return "denied";
        return "accepted";
    }
    void Keys(){
        if(Input.GetKeyDown(KeyCode.T))Panel("T");
        if(Input.GetKeyDown(KeyCode.Escape)){Application.Quit();return;}
        if(Input.GetKeyDown(KeyCode.Tab))SwitchView();
        bool plainC=Input.GetKeyDown(KeyCode.C)&&!Input.GetKey(KeyCode.LeftCommand)&&!Input.GetKey(KeyCode.RightCommand)&&
                    !Input.GetKey(KeyCode.LeftControl)&&!Input.GetKey(KeyCode.RightControl);
        if(Application.isFocused && plainC)ToggleMotion();
        if(Input.GetKeyDown(KeyCode.L))english=!english;
        if(Input.GetKeyDown(KeyCode.G)||Input.GetKeyDown(KeyCode.J)){
            bool play=Input.GetKeyDown(KeyCode.G);
            handStudio=!(handStudio&&play==handDemo);
            handDemo=play&&handStudio;handStart=time;
            portrait=expressions=sideView=demo=false;ResetShow();
        }
        if(Input.GetKeyDown(KeyCode.R)||Input.GetKeyDown(KeyCode.F)||Input.GetKeyDown(KeyCode.P)||
           Input.GetKeyDown(KeyCode.V)||Input.GetKeyDown(KeyCode.D))handStudio=handDemo=false;
        if(Input.GetKeyDown(KeyCode.V)){
            sideView=!sideView;portrait=expressions=false;
            if(sideView){ResetShow();demo=false;}
        }
        if(Input.GetKeyDown(KeyCode.F)){sideView=false;portrait=!portrait;expressions=false;if(portrait){ResetShow();demo=false;}}
        if(Input.GetKeyDown(KeyCode.P)){sideView=false;expressions=!expressions;portrait=expressions;portraitStart=time;ResetShow();demo=false;}
        if(Input.GetKeyDown(KeyCode.H))ToggleClean();
        if(Input.GetKeyDown(KeyCode.M))chimes.muted=!chimes.muted;
        if(Input.GetKeyDown(KeyCode.R)){hud.ClearBoard();sideView=portrait=expressions=demo=false;ResetShow();}
        if(Input.GetKeyDown(KeyCode.D)){sideView=false;if(expressions){expressions=portrait=false;}demo=!demo;if(demo)ResetShow();}
        for(int g=0;g<3;g++)if(Input.GetKeyDown(KeyCode.Alpha9)&&g==0||g==1&&Input.GetKeyDown(KeyCode.Alpha0)||g==2&&Input.GetKeyDown(KeyCode.B)){
            demo=false;if(visitors.Count<96)visitors.Enqueue(new Visitor{type="gift",effect=g+4,name=names[g],icon=g});
        }
        if(Input.GetKeyDown(KeyCode.Space)&&!Holding){velocity=4.25f;chimes.Ring(2);}
        for(int j=0;j<8;j++)if(Input.GetKeyDown(KeyCode.Alpha1+j)||Input.GetKeyDown(KeyCode.Keypad1+j))Sim(j,false);
        if(!Studio && !clean && Input.GetMouseButtonDown(0)){
            int pick=hud.Pick(Input.mousePosition);
            if(pick>=0&&pick<4)Sim(pick,false);
            if(pick==4){demo=!demo;if(demo)ResetShow();}
        }
    }
    void PhysicsTick(float dt){
        float force=Clamp01(fly+wind);
        if(life[0]<.55f && life[1]<.55f && save<.03f || fastLanding!=0)force=0;
        // Damped vertical pursuit in a field, ballistic fall and contact outside.
        float target=Min(1.38f,fly*(1.06f+.32f*Sin(time*3.5f))+wind*(1.06f+.54f*Sin(time*4.5f)));
        float acceleration=Lerp(-13.8f,(target-lift)*34-velocity*7.4f,force);
        float rocketTime=duration[4]-life[4]-.31f;
        bool rocket=rocketTime>=0&&rocketTime<=1.99f&&save<.01f;
        // Match the tucked flips, hold for a beat, then drive the landing into the plaza.
        if(rocket){
            if(rocketTime<.58f){
                float p=rocketTime/.58f;
                lift=1.41f*(2*p-p*p);velocity=4.86f*(1-p);
            }else if(rocketTime<1.45f){
                float p=(rocketTime-.58f)/.87f;
                lift=1.41f+.075f*Sin(PI*p);velocity=.27f*Cos(PI*p);
            }else {
                float p=(rocketTime-1.45f)/.54f;
                lift=1.41f*(1-p*p);velocity=-5.22f*p;
            }
        }
        if(save>.03f)acceleration=-(lift*118+velocity*19+2.8f);
        staggerV+=(-stagger*25-staggerV*6)*dt;stagger=Clamp(stagger+staggerV*dt,-.61f,.61f);
        if(!rocket){
            velocity+=acceleration*dt;lift+=velocity*dt;
            if(lift>1.74f){lift=1.74f;velocity=Min(velocity,0);}
        }
        if(lift<=0){
            if(velocity<-1.25f){
                bool heavy=dropPower>0&&fastLanding==0&&life[0]<.55f&&life[1]<.55f;
                bool stunt=save<.1f&&(heavy||velocity<-3.3f&&(spring>.1f||wind>.01f||fly>.01f||life[4]>0||life[5]>0||life[6]>0||time-lastBounce<1.2f));
                if(stunt&&fastLanding==0){
                    santa.Spill(time,velocity);plaza.Landing(time);tiltV+=155*Sin(time*5);
                    lastBounce=life[2]>0?time-.46f:time+.37f;
                }
                impact=Min(1,-velocity*.19f);
                if(save<.1f&&(stunt||fastLanding!=0)){
                    float power=heavy?dropPower:fastLanding==8?1.07f:life[4]>0?1.33f:life[5]>0?1.16f:life[6]>0?.71f:.88f;
                    Vector3 point=santa.center;point.z=life[6]>0?1.44f:0;
                    Strike(power,point);
                    if(fastLanding==8){plaza.JumpCrater(time,point);echoes=3;echoAt=time+.125f;shake=1.36f;plaza.Landing(time);}
                    if(heavy){
                        echoes=2;echoAt=time+.148f;dropPower=0;
                        shake=Max(shake,1.66f);protectUntil=Max(protectUntil,time+1.22f);
                    }
                    chimes.Cue("Collision",.4f+.32f*power);chimes.Say(fastLanding==8?"Oof":"Ouch");
                }else if(save<.1f)chimes.Cue("Collision",.27f);
                fastLanding=0;
            }
            lift=0;velocity=0;
        }
        if(jumps>0&&spring>.52f&&life[2]>.24f&&time-lastBounce>(force>.5f?.84f:.68f)&&(lift<=.02f||force>.5f)){
            jumps--;velocity=force>.4f?4.25f:6.32f;
            lastBounce=time;staggerV=jumps==0?3.1f:-3.1f;tiltV+=Sin(time*6)*195;chimes.Ring(2);
            plaza.Burst(Vector3.up*.06f,Rose,52,2.95f);
        }
        tiltV+=(-tilt*59-tiltV*8)*dt;tilt=Clamp(tilt+tiltV*dt,-27,27);
        impact*=Exp(-7*dt);shake*=Exp(-5*dt);
    }
    bool pinAttempted;
    void Update(){
        if(!pinAttempted && frames>=3 && proof==null){
            int pinResult=NorthPin(1);
            pinAttempted=pinResult>=0||time>2;
            pinned=pinResult==1;
        }
        if(santa==null)return;
        float dt=Min(.08f,Time.deltaTime);time+=dt;
        chimes.now=time;frames++;TimedHits();
        if(crackerAt>=0&&time>=crackerAt){
            crackerAt=-1;chimes.Cue("Pop",.73f);shake=Max(shake,.39f);
            if(!Busy){chimes.Say("Ouch");staggerV+=2.1f;tiltV+=244;}
        }
        if(Time.realtimeSinceStartup-startFPS>=1){
            frameRate=frames/(Time.realtimeSinceStartup-startFPS);startFPS=Time.realtimeSinceStartup;frames=0;
        }
        for(int j=0;j<life.Length;j++){
            float old=life[j];life[j]=Max(0,old-dt);
            if(j<4)continue;
            bool Passed(float beat)=>old>duration[j]-beat&&life[j]<=duration[j]-beat;
            if(j==4&&Passed(4.15f)){
                velocity=4.47f;tiltV+=190;shake=1.23f;
                chimes.Cue("Pop",.62f);chimes.Say("Yikes");
                plaza.Burst(santa.Belt,Amber,126,3.9f);
            }
            if((j==5&&Passed(3.96f))||(j==6&&Passed(3.15f))){
                var p=santa.Belt;p.y=.075f;
                plaza.Burst(p,j==5?Ice:Amber,63,2.16f);plaza.Landing(time);
                chimes.Cue(j==5?"Shards":"Collision",.53f);chimes.Say("Oof");shake=.95f;
            }
            float hit=duration[j]-(j==4?.31f:j==5?1.37f:.48f);
            if(old>hit&&life[j]<=hit){
                santa.React(2,time);santa.ClearSpill();velocity=j==4?4.86f:j==5?5.45f:5.8f;
                lastBounce=time;shake=j==6?1.4f:.57f;staggerV=j==6?3.9f:j==4?-2:1;
                tiltV=j==6?-420:255;
                if(j==6){Strike(1.35f,santa.center,false);chimes.Cue("Meteor",.86f);}
                if(j==5){plaza.GroundHit(Vector3.zero,.5f);chimes.Cue("Shards",.85f);}
                if(j==4){chimes.Say("Whoa");plaza.Burst(Vector3.zero,Amber,56,2.6f);}
                if(proof!=null)Debug.Log("NORTH SPECIAL "+j);
            }
        }
        for(int j=0;j<3;j++)if(slots[j]!=null&&time-slots[j].start>slots[j].ShowFor)Release(j);
        if(reel)ReelFrame();
        else {bridge.Read(Receive,Panel);motion.Tick();Keys();}
        if(demo){
            demoTime+=dt;
            if(demoTime>2.2f&&demoTime-dt<=2.2f)Sim(4+round%3,true);
            for(int j=0;j<3;j++){
                float hit=9.3f+j*.98f;
                if(demoTime>hit&&demoTime-dt<=hit)visitors.Enqueue(new Visitor{type="like",name=names[j],icon=j,effect=2,count=5-j});
            }
            if(demoIndex<demoTimes.Length&&demoTime>=demoTimes[demoIndex])Sim(demoEvents[demoIndex++],true);
            if(demoTime>22){demoTime=0;demoIndex=0;round++;}
        }
        RewardTick(dt);
        if(visitors.Count>0&&time>=nextArrival&&(!NeedsQueue(visitors.Peek())||visitors.Peek().effect==3)&&(visitors.Peek().type=="chat"||System.Array.Exists(slots,v=>v==null||time-v.start>1.56f))){
            Trigger(visitors.Dequeue());nextArrival=time+(visitors.Count>7?.55f:.92f);
        }
        float fade=1-Exp(-dt*(life[3]>0?16:3.85f));
        fly=Lerp(fly,Clamp01(life[0]*1.6f),fade);
        wind=Lerp(wind,Clamp01(life[1]*1.65f),fade);
        spring=Lerp(spring,Clamp01(life[2]*2),fade);
        save=Lerp(save,Clamp01(life[3]*1.6f),fade);
        float x=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0);
        lateral=Lerp(lateral,x*.42f,1-Exp(-9*dt));
        int steps=Max(1,CeilToInt(dt*100));
        for(int k=0;k<steps;k++)PhysicsTick(dt/steps);
        santa.Preview=expressions?time-portraitStart:-1;
        santa.HandStudio=handStudio;
        santa.HandPreset=handDemo?1+FloorToInt((time-handStart)/2.35f)%3:0;
        santa.Tick(time,dt,bridge.Live&&!expressions&&!handDemo?bridge.pose:null,handStudio||(!expressions&&bridge.Connected),Clamp(stagger+lateral+.62f*Sin(4.2f*time)*wind,-.63f,.63f),lift,velocity,wind,fly,spring,save,impact,tilt,-x*9);
        if(!santa.Raised)wasUp=false;
        armTime=Active()>0&&santa.Raised&&!wasUp?Min(1,armTime+dt/.8f):0;
        if(!handStudio&&armTime>=1){if(proof!=null)Debug.Log("NORTH ARMS RESCUE");Cast(3);wasUp=true;armTime=0;}
        cam.fieldOfView=handStudio?(cam.aspect>1?8f:14.8f):sideView?(cam.aspect>1?28f:31f):portrait?(cam.aspect>1?7.3f:10.2f):46.25f;
        chimes.now=time;chimes.Mix(wind);plaza.Draw(time,dt,fly,wind,spring,save,lift,santa,shake,slots);
        if(handStudio){
            cam.transform.position=new Vector3(santa.center.x,1.69f+lift,-5.68f);
            cam.transform.rotation=Quaternion.identity;
        }
        if(sideView){
            cam.transform.rotation=Quaternion.Euler(0,61f,0);
            cam.transform.position=new Vector3(0,1.32f+lift,-.19f)-cam.transform.forward*6f;
        }
        if(portrait){
            var f=santa.Face;
            cam.transform.position=new Vector3(f.x,f.y-.033f,f.z-5.9f);
        }
    }
    void OnGUI(){
        if(hud==null||Event.current.type!=EventType.Repaint)return;
        
        if(Studio)return;
        hud.Award=reward;hud.Age=time-rewardAt;
        hud.Show(time,clean,english,demo,TitleId(),slots,life,applause.Total/(float)Applause.Group,bridge.Live,bridge.FeedOk,chimes.muted,frameRate,plaza.PaneActor,plaza.PodiumLift(time));
    }
    void OnDestroy(){applause.Reset();reward?.Dispose();motion?.Close();bridge?.Dispose();}
}
}
