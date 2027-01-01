using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Northlight {
public sealed partial class Stage {
    // The inbox contains body actions only. Environmental and contact
    // cues have independent clocks; a gift always owns the whole stage.
    readonly Queue<Visitor> gifts=new Queue<Visitor>();
    readonly float[] overlayEnd=new float[12];
    int bodyAct=-1;
    float transition=-1,boardLift,collectUntil,rumbleUntil;
    bool GiftLive=>Active()>0||time<protectUntil;
    bool Reserved=>GiftLive||gifts.Count>0;
    // The moving ground and the eclipse take over the whole lunar set.
    bool OwnsFrame(int id)=>plaza.Theme=="moon"?(id==31||id==0||id==41):id==8||id==42||id==31||id==32;
    bool Isolated=>time<freeAfter&&OwnsFrame(bodyAct);
    int Waiting=>visitors.Count+gifts.Count;
    bool Overlay(int id)=>plaza.Theme!="moon"&&(id==1||id==0||id==11||id==10);
    bool CanLayer(int id)=>!Reserved&&LayerReady(id);
    bool LayerReady(int id)=>!Isolated&&(reward==null||reward.tier==1&&id==1)&&Overlay(id)
        &&!(id==11&&fastLanding==8&&time-vaultAt<WinterAct.VaultRelease+.12f);
    // Wait for a returning plaque before reaching for the handhold.
    bool BodyReady(int id)=>!Holding&&(plaza.Theme=="moon"||id!=2||plaza.PodiumLift(time+WinterAct.VaultCatch-.16f)<=0);
    bool Submit(Visitor v){
        int id=v.effect;
        if(plaza.Theme=="moon"&&id>=0&&v.type!="like"&&!LunarCue.Allows(id,v.type=="gift"))return false;
        if(v.type=="like"){
            if(applause.Queued>=96||v.count<1||v.count>(string.IsNullOrEmpty(v.name)?50:10))return false;
            Trigger(v);return true;
        }
        if(plaza.Theme=="plaza"&&v.type=="chat"){
            if(id==0||id==1)return SubmitWeather(v);
            if(JoinChat(v))return true;
        }
        if(id==3){
            if(Reserved)return true;
            Trigger(v);return true;
        }
        if(v.type=="gift")return BookGift(v);
        if(id<0){
            if(!Reserved&&!Isolated&&reward==null)Trigger(v);
            return true;
        }
        if((CanLayer(id)&&(plaza.Theme!="plaza"||visitors.Count==0))||BodyReady(id)&&!Reserved&&visitors.Count==0){
            Trigger(v);
            if(plaza.Theme=="plaza")HoldChatSlot(id);
            return true;
        }
        // Coalesce duplicate cues rather than replaying a backlog.
        if(plaza.Theme!="plaza")foreach(var item in visitors)if(item.effect==id){
            hud.Waiting(v,time,Waiting-1,item);
            item.count=Min(6,item.count+1);
            hud.Score(v,Active(),time);return true;
        }
        if(plaza.Theme!="moon"&&bodyAct==2&&fastLanding==0&&lift<.01f&&time<freeAfter)
            freeAfter=Min(freeAfter,time+.20f);
        if(id==31&&fastLanding==8){
            rumbleUntil=time+.8f;shake=Max(shake,.56f);chimes.Cue("Rock",.38f);
        }
        if(plaza.Theme=="plaza"&&visitors.Count>=96)return false;
        hud.Waiting(v,time,Waiting+applause.Queued);
        visitors.Enqueue(v);
        return true;
    }
    void Layer(int id,Visitor source){
        bool overlap=time<overlayEnd[id];
        bool idle=!Holding;
        overlayEnd[id]=time+WinterAct.Get(id).length;
        if(id==1){
            if(plaza.Theme=="plaza")SnowLayer(source,overlap);else plaza.Snow(time,overlap);
            if(!overlap)chimes.Cue("Frost",.59f);
            if(idle&&!overlap){chimes.Say("Freezing");santa.ClearSpill();santa.Stunt(7,time);tiltV-=68;}
        }else if(id==0){
            if(crackerAt>=0){plaza.Burst(santa.Right,Art.Amber,30,1.4f);return;}
            popNumber=plaza.Theme=="plaza"?source.count:1;
            plaza.Firecracker(time);crackerAt=time+.22f;
            nextPop=time+.265f;
            if(idle){santa.ClearSpill();santa.Stunt(9,time);}
        }else{
            if(overlap){
                overlayEnd[id]=Min(overlayEnd[id],time+.52f);
                plaza.Burst(santa.Face,id==11?Art.Ice:Color.white,26,1.18f);
                return;
            }
            PrankStart(id,idle);
        }
    }
    bool LayersActive(){
        foreach(float end in overlayEnd)if(end>time)return true;
        return false;
    }
    void ClearScene(){
        CancelMoonGift();
        if(reward!=null){
            applause.Resume(reward);reward=null;
        }
        santa.StopMoonChat();EndReaction();plaza.Settle();santa.ClearSpill();santa.Stunt(-1,time);santa.React(-1,time);
        jumps=0;lift=velocity=tilt=tiltV=stagger=staggerV=impact=shake=fly=wind=spring=save=life[3]=0;
        bodyAct=-1;rumbleUntil=0;System.Array.Clear(overlayEnd,0,overlayEnd.Length);
        for(int i=0;i<slots.Length;i++)Release(i);
    }
    void Direct(float dt){
        if(time<rumbleUntil&&fastLanding==8)shake=Max(shake,.38f+.19f*Sin(time*28));
        if(reward!=null&&time-rewardAt>=reward.Duration)FinishReward();
        CheckRelay();ChatBeat();
        if(gifts.Count>0&&!GiftLive&&!ChatFirst&&(plaza.Theme!="plaza"||time>=plazaThrough)){
            if(transition<0){
                transition=time+(Holding||LayersActive()?.30f:0);
            }
            if(time>=transition){
                ClearScene();
                Trigger(gifts.Dequeue());
                transition=-1;
            }
        }
        if(transition>=0)hud.Wash=SmoothStep(0,1,1-(transition-time)/.30f);
        else hud.Wash=MoveTowards(hud.Wash,0,dt*5);
        RewardTick(dt);
        if(!GiftLive&&ChatFirst&&visitors.Peek().type=="chat"){
            var next=visitors.Peek();
            if(ReadyFuse(next.effect)&&(LayerReady(next.effect)||BodyReady(next.effect)&&time>=nextArrival)){
                if(bodyAct==2&&time>=freeAfter){
                    stings.Clear();
                    for(int k=0;k<slots.Length;k++)if(slots[k]?.type=="chat"&&slots[k].effect==2)Release(k);
                }
                Trigger(visitors.Dequeue());HoldChatSlot(next.effect);
                if(!Overlay(next.effect))nextArrival=time+.15f;
            }
        }else if(!Reserved&&visitors.Count>0){
            // Examine each pending action at most once. A waiting body action
            // must not block a compatible snowfall or lightning strike behind it.
            int n=visitors.Count;
            while(n-->0){
                var v=visitors.Dequeue();
                if(v.type=="like"){Submit(v);continue;}
                if(v.type=="gift"){Submit(v);break;}
                if(v.effect==3||CanLayer(v.effect)||BodyReady(v.effect)&&time>=nextArrival){
                    if(plaza.Theme!="moon"&&bodyAct==2&&time>=freeAfter){
                        stings.Clear();
                        for(int k=0;k<slots.Length;k++)if(slots[k]?.type=="chat"&&slots[k].effect==2)Release(k);
                    }
                    Trigger(v);
                    if(!Overlay(v.effect))nextArrival=time+.15f;
                }else visitors.Enqueue(v);
            }
        }
        // Shared five-like boxes have room under the podium. The solo
        // medallion and both variants of the 50-like parade use that space.
        bool headerBusy=(plaza.Theme=="plaza"?GiftLive&&life[2]<=0:Reserved) || reward!=null && (reward.tier!=1 || reward.Count==1);
        boardLift=MoveTowards(boardLift,headerBusy?1:0,dt*4.2f);
    }
    float vaultAt=-100;
    float VaultGrip=>fastLanding==8?SmoothStep(0,1,InverseLerp(WinterAct.VaultCatch-.08f,WinterAct.VaultCatch,time-vaultAt))
        *SmoothStep(1,0,InverseLerp(WinterAct.VaultRelease,WinterAct.VaultRelease+.115f,time-vaultAt)):0;
    Vector3 VaultHands=>santa.GripCentre;
    float VaultTilt=>-Atan2(santa.Right.y-santa.Left.y,santa.Right.x-santa.Left.x)*Rad2Deg;
    void Jump(){
        bodyAct=2;vaultAt=time;freeAfter=time+WinterAct.Get(2).length;
        plaza.Flick(2,time);santa.ClearSpill();santa.Stunt(8,time);velocity=lift=0;fastLanding=8;
        stings.Add((time+WinterAct.VaultLaunch,"Whoosh",.46f,0,false));
        stings.Add((time+WinterAct.VaultCatch,"Clapper",.46f,.21f,false));
        stings.Add((time+WinterAct.VaultCatch+.09f,"HangOn",.5f,0,true));
        stings.Add((time+WinterAct.VaultRelease,"Whoosh",.57f,0,false));
        stings.Add((time+WinterAct.VaultLand+.04f,"Rock",.67f,1.38f,false));
    }
    // The same clock drives hand contact, the two pendulum cycles and the
    // final touchdown. A skipped frame still crosses the impact exactly once.
    void VaultArc(float t){
        if(t<WinterAct.VaultCatch){
            const float span=WinterAct.VaultCatch-WinterAct.VaultLaunch;
            float u=Clamp01((t-WinterAct.VaultLaunch)/span);
            lift=.90f*u*(2-u);
            velocity=u>0?1.8f*(1-u)/span:0;
        }else if(t<WinterAct.VaultRelease){
            float swing=Sin(WinterAct.VaultPhase(t));
            lift=.9f-.125f*SmoothStep(0,1,InverseLerp(WinterAct.VaultCatch,WinterAct.VaultCatch+.15f,t))
                +.05f*swing*swing+.19f*SmoothStep(0,1,InverseLerp(WinterAct.VaultRelease-.18f,WinterAct.VaultRelease,t));
            velocity=0;
        }else{
            const float span=WinterAct.VaultLand-WinterAct.VaultRelease;
            float u=Clamp01((t-WinterAct.VaultRelease)/span);
            lift=(1-u)*(.965f+3.5f*u);
            velocity=(2.535f-7*u)/span;
        }
    }
}
}
