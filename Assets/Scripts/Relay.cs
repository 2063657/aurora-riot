using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
public sealed partial class Stage {
    // Only the head of the FIFO may take a hand-off. Close that opportunity
    // permanently once the action has passed its last safe beat.
    Visitor leadingGift,chatRun;
    int series,relayCount,beatCount,chatPulses,previousGift=-1;
    const int Giant=10,MaxStamps=3;
    int stampsBooked;
    float giantReadyAt,lastStampRequest;
    int pulseEffect;
    float lastChatAt,chatStart,nextPulse,plazaThrough;
    // Both queues keep their original capacities. Compare only their heads:
    // a later paid effect cannot displace an accepted, waiting plaza action.
    bool ChatFirst=>plaza.Theme=="plaza"&&visitors.Count>0&&
        (gifts.Count==0||visitors.Peek().series<gifts.Peek().series);
    void HoldChatSlot(int id){
        if(id<0||id==3)return;
        plazaThrough=Max(plazaThrough,Overlay(id)?overlayEnd[id]:freeAfter);
    }
    void ClearRelay(){
        leadingGift=chatRun=null;previousGift=-1;
        stampsBooked=0;
        chatPulses=0;plazaThrough=0;ResetSquareCues();
        santa.stampBeat=1;
    }
    bool BookGift(Visitor v){
        bool plazaShow=plaza.Theme=="plaza";
        int n=plazaShow?Max(1,v.count):1;
        if(n>96)return false;
        bool march=plazaShow&&v.effect==Giant;
        int creditOnly=0;
        if(march){
            // Count admitted steps, including those still waiting in the FIFO.
            // A held button cannot enqueue the next march during recovery.
            if(previousGift!=Giant || (time>=giantReadyAt&&time-lastStampRequest>=ComboRest))
                stampsBooked=0;
            creditOnly=Max(0,n-(MaxStamps-stampsBooked));
            n-=creditOnly;
        }
        if(n>96-gifts.Count)return false;
        if(march){
            lastStampRequest=time;
            for(int i=0;i<creditOnly;i++)hud.Score(v,Active(),time);
            if(n==0)return true;
            stampsBooked+=n;
            giantReadyAt=float.PositiveInfinity;
        }
        if(previousGift!=v.effect||march&&stampsBooked==n)series++;
        chatRun=null;previousGift=v.effect;
        v.series=series;
        if(Reserved||plazaShow&&(visitors.Count>0||time<plazaThrough))hud.Waiting(v,time,gifts.Count+(plazaShow?visitors.Count:0));
        if(plazaShow)v.count=1;
        gifts.Enqueue(v);
        for(int i=1;i<n;i++)gifts.Enqueue(v.SingleGift());
        return true;
    }
    // Start and end on matching phases, before the final fall, ejection or
    // recovery. The brief pickup, soundtrack and scenery all use the same clock.
    internal const float FloatHandoff=3.94f;
    static (float cut,float pickup) Window(int id){
        switch(id){
        case 0:return (FloatHandoff,1.15f); // upright between inversions, before any parcel drops
        case 1:return (4.27f,1.77f); // another pass in the funnel
        case 2:return (PlazaArc.Heel,.2f);
        case 4:return (4.02f,.48f);
        case 5:return (3.24f,1.46f);
        case 6:return (3.93f,.15f);
        case 7:return (5.83f,2.21f);
        case 8:return (5.66f,.36f); // release him before pulling him in again
        case 9:return (3.36f,.88f);
        case 10:return (4.88f,3.35f);
        case 11:return (4.94f,2.82f);
        case 12:return (4.88f,3.96f); // motor sputters again while airborne
        case 13:return (5.14f,1.37f); // scatter just as he snaps together
        default:return (0,0);
        }
    }
    void BeginRelay(Visitor v){
        leadingGift=v;relayCount=beatCount=1;
        santa.stampBeat=1;chatPulses=0;
        if(v.effect==Giant)TrackMarch(v,duration[Giant]);
    }
    void TrackMarch(Visitor v,float remaining){
        // Start the cooldown when the last accepted stomp has played
        // through the exit. A later, unrelated series has its own budget.
        if(v.series!=series||previousGift!=Giant)return;
        if(gifts.Count>0&&gifts.Peek().series==v.series)return;
        giantReadyAt=time+remaining+(stampsBooked==MaxStamps?ComboRest:0);
    }
    void CheckRelay(){
        if(leadingGift==null||plaza.Theme!="plaza")return;
        int id=leadingGift.effect;
        var (cut,pickup)=Window(id);
        float age=duration[id]-life[id];
        if(age<cut)return;
        var old=leadingGift;leadingGift=null;
        if(life[id]<=0||gifts.Count==0||cut<=pickup||id==Giant&&beatCount>=MaxStamps)return;
        Visitor next=gifts.Peek();
        if(next.effect!=id||old.series!=next.series)return;
        leadingGift=gifts.Dequeue();hud.Dismiss(next);
        bool same=old.name==next.name;
        relayCount=same?relayCount+1:1;
        beatCount++;
        next.count=relayCount;
        int index=System.Array.IndexOf(slots,old);
        if(index<0)index=nextSlot;
        Release(index);DecodePortrait(next);next.start=time;slots[index]=next;
        hud.Score(next,Max(0,Active()-1),time);
        float extra=cut-pickup;
        life[id]+=extra;protectUntil=time+life[id];next.relayDuration=life[id];
        if(id==Giant)TrackMarch(next,life[id]);
        santa.JoinGift(id,extra);
        plaza.JoinGift(id,extra,pickup,beatCount,same);
        if(id>=7){
            stings.Clear();ScoreSpectacle(id);
            for(int i=stings.Count-1;i>=0;i--){
                var cue=stings[i];cue.at-=pickup;
                if(cue.at<=time)stings.RemoveAt(i);else stings[i]=cue;
            }
        }
        if(id==4){velocity=5.5f;tiltV+=117;dropPower=0;}
        if(id==1){velocity=1.65f;tiltV+=135;dropPower=1.47f;}
        if(id==2){
            stings.Clear();
            stings.Add((time+.35f-pickup,"NotAgain",.56f,0,true));
            stings.Add((time+4.76f-pickup,"Ride",.5f,0,true));
        }
        if(id!=10){
            bool cold=id==5||id==1||id==8||id==9;
            plaza.Burst(santa.center,cold?Ice:Amber,43+Min(beatCount,4)*12,2.59f);
            if(id==6||id==7||id==13)hud.Wash=.39f;
            chimes.Cue(id==12?"Snap":cold?"Frost":id==4?"Lift":"Whoosh",.68f);
            shake=Max(shake,.45f+.125f*Min(beatCount,4));
        }
        if(proof!=null)Debug.Log($"NORTH RELAY id={id} beat={beatCount} same={same} count={relayCount} left={gifts.Count}");
    }

    // Aggregate chat at receipt time, not when a blocked command reaches
    // the stage. Track up to three visible names, independently of intensity.
    bool JoinChat(Visitor v){
        previousGift=-1;
        int id=v.effect;
        if(id<0||id==3){chatRun=null;return false;}
        bool joins=chatRun!=null&&chatRun.effect==id&&time-lastChatAt<=2f&&time-chatStart<8f;
        if(joins&&chatRun.launched){
            joins=!Reserved&&(Overlay(id)?CanLayer(id)&&time<overlayEnd[id]:bodyAct==id&&time<freeAfter);
        }
        if(id==42&&joins&&chatRun.launched&&time>=paneBegin+3.1f+panePaused)joins=false;
        lastChatAt=time;
        if(joins&&chatRun.tier>=(id==42?5:3)){hud.Score(v,Active(),time);return true;}
        if(!joins){
            if(visitors.Count>=96){chatRun=null;return false;}
            chatRun=v;chatStart=time;
            v.series=++series;v.tier=1;v.count=1;
            v.credits=new Visitor[2];return false;
        }
        int before=chatRun.tier;
        v.series=chatRun.series;v.tier=chatRun.tier=Min(99,before+1);v.echo=true;
        if(!chatRun.launched){
            if(chatRun.name==v.name)chatRun.count++;
            else{
                var names=chatRun.credits;
                int ix=System.Array.FindIndex(names,x=>x?.name==v.name);
                if(ix>=0)names[ix].count++;
                else {names[1]=names[0];names[0]=v;v.count=1;}
            }
            hud.Waiting(v,time,Max(0,Waiting-1),chatRun);
            hud.Score(v,Active(),time);
        }else{
            v.count=1;
            foreach(var prev in slots)if(prev!=null&&prev.series==v.series&&prev.name==v.name&&prev.type=="chat")
                v.count=Min(999,prev.count+1);
            Trigger(v);
        }
        return true;
    }
    bool ChatResponse(Visitor v){
        v.launched=true;
        if(v.effect==0||v.effect==1)return false;
        if(v.effect==42){
            if(!v.echo)BeginPane();
            paneGoal=Clamp(v.tier,1,5);
            if(v.echo)return true;
        }
        if(v.echo){
            if(v.tier<=3)chatPulses=Min(2,chatPulses+1);
            return true;
        }
        chatPulses=v.effect==42?0:Min(2,Max(0,v.tier-1));
        pulseEffect=v.effect;nextPulse=time+.34f;
        if(v.credits!=null){
            for(int i=1;i>=0;i--)if(v.credits[i]!=null){
                var other=v.credits[i];other.tier=v.tier;
                other.echo=true;other.launched=true;
                // Already credited on receipt. Add only the name here.
                int k=nextSlot;nextSlot=(k+1)%slots.Length;
                Release(k);DecodePortrait(other);other.start=time;slots[k]=other;
            }
            v.credits=null;
        }
        return false;
    }
    void ChatBeat(){
        if(chatPulses<1||time<nextPulse||plaza.Theme!="plaza")return;
        if(GiftLive){chatPulses=0;return;}
        int id=pulseEffect;
        bool floor=id==31||id==32||id==2||id==39||id==38;
        var origin=floor?new Vector3(.54f*(chatPulses==2?1:-1),.12f,0):santa.center;
        if(floor)plaza.GroundHit(origin,.85f);
        if(id==31||id==32){
            plaza.Burst(origin+new Vector3(-origin.x*2,.03f,.64f),Ice,54,2.43f);
            rumbleUntil=time+.21f;
        }else if(id==11){origin=santa.Face;chimes.Cue("Snap",.48f);}
        else if(id==30)origin=santa.HatTop;
        plaza.Burst(origin,floor?Color.white:id==11||id==30?Ice:Amber,floor?56:31,floor?2.57f:1.47f);
        chimes.Cue(floor?"Rock":id==11?"Arc":"Pop",.49f);
        shake=Max(shake,floor?.88f:.32f);tiltV+=chatPulses==1?81:-81;
        nextPulse=time+(floor?.64f:.33f);chatPulses--;
    }
    void SnowLayer(Visitor v,bool overlap){
        int level=Clamp(v.tier,1,5);
        overlayEnd[1]=time+ComboRest;
        v.relayDuration=ComboRest;
        plaza.SnowSeries(time,overlap,overlayEnd[1],level);
        if(overlap&&!v.echo)chimes.Cue("Frost",.18f+.075f*level);
        if(proof!=null)Debug.Log($"NORTH SNOW level={level} count={v.count} left={overlayEnd[1]-time:F2}");
    }
}
sealed partial class Nicholas {
    public int stampBeat=1;
    public float bootLift;
    // Store the outgoing local rig, not a second character or a rendered
    // frame. Shortest-path rotations ease the new contacts into that pose.
    struct PickupJoint {
        public Transform joint;
        public Vector3 position;
        public Quaternion rotation;
    }
    PickupJoint[] pickupJoints;
    float pickupLength,pickupRemaining;
    void CapturePickup(float length){
        if(pickupJoints==null||pickupJoints.Length!=joints.Count)pickupJoints=new PickupJoint[joints.Count];
        int i=0;
        foreach(var tr in joints.Values)
            pickupJoints[i++]=new PickupJoint{joint=tr,position=tr.localPosition,rotation=tr.localRotation};
        pickupLength=pickupRemaining=length;
    }
    void BlendPickup(float dt){
        if(pickupRemaining<=0)return;
        pickupRemaining=Max(0,pickupRemaining-dt);
        float w=SmoothStep(0,1,pickupRemaining/pickupLength);
        foreach(var a in pickupJoints){
            a.joint.localPosition=Vector3.Lerp(a.joint.localPosition,a.position,w);
            a.joint.localRotation=Quaternion.Slerp(a.joint.localRotation,a.rotation,w);
        }
    }
    public void Coat(bool other)=>suit.SetFloat("_Giant",other?2:1);
    public void JoinGift(int id,float delta){
        if(id!=10&&id!=13)CapturePickup(id==12||id==6?.29f:.19f);
        if(id<3)eventStart+=delta;
        if(id>=2)stuntAt+=delta;
        if(id==10)stampBeat++;
    }
}

sealed partial class Plaza {
    float snowStart,snowStop,snowClock,snowSlip,snowLast,snowTarget;
    public void SnowSeries(float now,bool overlap,float end,int level){
        if(!overlap||now>=snowStop){
            snowStart=taps[1]=snowLast=now;snowClock=snowSlip=snowBoost=0;
        }
        snowTarget=(level-1)*.25f;snowStop=end;
    }
    int stampLevel;
    bool giantAlternate,passingBaton;
    Nicholas leaving;
    Transform leavingRoot;
    void EndMarch(){
        if(giantEntry){
            giantEntry.localPosition=Vector3.zero;giantEntry.localScale=Vector3.one;
            giant.bootLift=0;giant.Coat(false);
        }
        if(leavingRoot)leavingRoot.gameObject.SetActive(false);
        giantAlternate=passingBaton=false;stampLevel=0;
    }
    public void JoinGift(int id,float extra,float start,int beat,bool same){
        if(id<3){
            giftAt+=extra;
            if(id==1)flightBank=-flightBank;
        }else if(id<7)startFx[id-4]+=extra;
        else {began+=extra;previous=start-.001f;}
        if(id!=10)return;
        stampLevel=beat-1;
        passingBaton=!same;
        if(same)return;
        if(leaving==null){
            leavingRoot=Sprig("Second marcher",stageSets[3]);
            leaving=new Nicholas();leaving.MakeGiant(leavingRoot);
        }
        (giant,leaving)=(leaving,giant);
        (giantEntry,leavingRoot)=(leavingRoot,giantEntry);
        giantAlternate=!giantAlternate;
        giant.Coat(giantAlternate);
    }
    void GiantMarch(float t){
        float dt=previous<0?.033f:Max(.001f,t-previous);
        // Solve in the original rig's coordinates. Reflect the solved rig
        // only for display, so the IK targets keep the same handedness.
        void Render(Nicholas who,Transform node,float age,bool mirror,float x,float lift){
            node.gameObject.SetActive(true);
            node.localScale=Vector3.one;node.localPosition=Vector3.zero;
            who.bootLift=lift;
            who.GiantFrame(age,dt);
            if(mirror)node.localScale=P(-1,1,1);
            node.localPosition=P(x,0,0);
        }
        if(leavingRoot){
            if(passingBaton&&t<4.54f){
                float pass=InverseLerp(3.35f,4.54f,t);
                Render(leaving,leavingRoot,4.88f+2.71f*pass,!giantAlternate,
                    (giantAlternate?-1:1)*5*StepAt(pass,0,.84f),0);
            }else leavingRoot.gameObject.SetActive(false);
        }
        if(t>=7.53f){giantEntry.gameObject.SetActive(false);return;}
        float age=t,offset=0,lift=0;
        if(stampLevel>0&&t<4.53f){
            if(passingBaton){
                age=Lerp(1.19f,4.53f,InverseLerp(3.35f,4.53f,t));
                offset=(giantAlternate?1:-1)*4.9f*(1-StepAt(t,3.35f,4.34f));
            }else{
                // Anchor both footprints and raise only the stamping leg.
                age=Lerp(4.88f,4.53f,StepAt(t,3.35f,3.94f));
                lift=(.47f+.048f*stampLevel)*GateAt(t,3.35f,3.98f,4.245f,4.53f);
            }
        }
        Render(giant,giantEntry,age,giantAlternate,offset,lift);
    }
}
}
