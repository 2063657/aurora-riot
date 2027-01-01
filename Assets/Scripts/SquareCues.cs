using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
public sealed partial class Stage {
    const float ComboRest=3f;
    sealed class Taps {
        public int amount;
        public float last;
    }
    readonly Dictionary<(int,string),Taps> tapRuns=new Dictionary<(int,string),Taps>();
    readonly List<(int,string)> staleRuns=new List<(int,string)>();
    float nextPop,snowReceipt=-10;
    int popNumber,flurry;
    bool ReadyFuse(int id)=>id!=0||plaza.Theme!="plaza"||crackerAt<0&&time>=nextPop;
    bool SubmitWeather(Visitor v){
        bool snow=v.effect==1;
        bool ready=CanLayer(v.effect)&&ReadyFuse(v.effect);
        // Snow can keep falling while fuses are burning. Never overtake a
        // waiting body action, a gift or an older cue on the same track.
        if(ready)foreach(var item in visitors){
            if(item.effect!=(snow?0:1)){ready=false;break;}
        }
        if(!ready&&visitors.Count>=96)return false;
        if(tapRuns.Count>128){
            staleRuns.Clear();
            foreach(var pair in tapRuns)if(time-pair.Value.last>=ComboRest)staleRuns.Add(pair.Key);
            foreach(var expired in staleRuns)tapRuns.Remove(expired);
        }
        var key=(v.effect,v.name);
        if(!tapRuns.TryGetValue(key,out var stream))tapRuns.Add(key,stream=new Taps());
        if(time-stream.last>=ComboRest)stream.amount=0;
        stream.last=time;
        previousGift=-1;chatRun=null;
        v.echo=stream.amount>=(snow?5:10);
        if(!v.echo)stream.amount++;
        v.count=stream.amount;
        if(!snow&&v.echo){
            hud.Score(v,Active(),time);
            return true;
        }
        if(snow){
            if(time-snowReceipt>=ComboRest)flurry=0;
            v.tier=flurry=Min(5,flurry+1);
            snowReceipt=time;
            // A completed storm held behind a gift needs one entry per viewer.
            if(v.echo&&!ready){
                foreach(var item in visitors){
                    if(item.effect!=1||item.name!=v.name||item.count!=5)continue;
                    hud.Score(v,Active(),time);return true;
                }
            }
        }else v.tier=v.count;
        v.series=++series;
        if(ready){Trigger(v);HoldChatSlot(v.effect);}
        else{
            if(!snow&&visitors.Count>0&&CanLayer(0)){
                // No transient queue banner between consecutive short fuses.
                bool pendingBody=false;
                foreach(var item in visitors)if(!Overlay(item.effect))pendingBody=true;
                if(pendingBody)hud.Waiting(v,time,Waiting);
            }else if(!CanLayer(v.effect))hud.Waiting(v,time,Waiting);
            visitors.Enqueue(v);
        }
        return true;
    }
    int paneGoal,paneDone;
    float paneBegin,panePaused,paneFlight;
    void ResetSquareCues(){
        tapRuns.Clear();popNumber=flurry=0;nextPop=0;snowReceipt=-10;
        paneGoal=paneDone=0;santa.bounceGlass=0;santa.paneShift=Vector3.zero;
        plaza.ResetReturns();
    }
    void BeginPane(){
        paneBegin=time;panePaused=paneFlight=0;paneDone=0;
        santa.bounceGlass=0;santa.paneShift=Vector3.zero;
        plaza.ResetReturns();
    }
    // Insert a separate rebound between the original impact and its skid.
    // Delay the skeleton, filmed glass, sound track and reservation together.
    void PaneStep(float dt){
        if(plaza.Theme!="plaza"||bodyAct!=42||paneGoal<=0||time>=freeAfter)return;
        float age=time-paneBegin-panePaused;
        if(paneDone==0&&age>=.88f){
            paneDone=1;
            if(proof!=null)Debug.Log($"NORTH PANE impact 1 at {time:F2}");
        }
        if(paneDone>=paneGoal||age<1.17f)return;
        float cycle=.74f-.037f*paneDone;
        float delta=Min(cycle-paneFlight,dt,age-1.17f);
        paneFlight+=delta;panePaused+=delta;
        plaza.PausePane(delta);santa.PausePane(delta);
        freeAfter+=delta;plazaThrough=Max(plazaThrough,freeAfter);
        for(int k=0;k<stings.Count;k++){
            var cue=stings[k];cue.at+=delta;stings[k]=cue;
        }
        float u=paneFlight/cycle;
        float away=SmoothStep(0,1,u/.54f)*(1-Pow(Clamp01((u-.54f)/.46f),2.3f));
        float side=paneDone%2==1?-1:1;
        float vertical=paneDone<3?.46f:-.37f;
        santa.bounceGlass=away;
        santa.paneShift=new Vector3(side*(.89f+.1f*paneDone),vertical,2.48f+.22f*paneDone)*away;
        if(paneFlight-delta<cycle*.54f&&u>=.54f)chimes.Cue("Whoosh",.51f);
        if(u<.9999f)return;
        paneDone++;paneFlight=0;
        santa.bounceGlass=0;santa.paneShift=Vector3.zero;
        plaza.BranchGlass(paneDone,time);
        shake=Max(shake,1.07f+.115f*(paneDone-1));
        chimes.Cue("Collision",.69f+.052f*paneDone);
        chimes.Cue("Shards",.61f+.06f*paneDone);
        if(proof!=null)Debug.Log($"NORTH PANE impact {paneDone} at {time:F2}");
    }
}
sealed partial class Nicholas {
    public float bounceGlass;
    public Vector3 paneShift;
    public void PausePane(float delta){stuntAt+=delta;}
}
sealed partial class Plaza {
    readonly float[] fractures=new float[4];
    int glassCount;
    public void ResetReturns(){glassCount=0;}
    public void PausePane(float delta){prankTimes[12]+=delta;}
    public void BranchGlass(int strike,float now){
        fractures[strike-2]=now;glassCount=strike-1;
    }
    void ShowBranches(float fade){
        for(int i=0;i<glassCount;i++){
            float s=time-fractures[i],side=i%2==0?-1:1;
            // Branch from the existing web just outside the eyes.
            var p=new Vector2(hitPrint.x+side*(.092f+.008f*i)/cam.aspect,hitPrint.y+(i<2?.083f:-.114f));
            Fracture(i,p,s,.55f+.08f*i,.7f*fade,.14f+.043f*(glassCount-i));
            if(s>.43f)continue;
            for(int j=0;j<22+8*i;j++){
                var dir=CircleXY(j*2.39996f+i);
                var off=dir*(s*(.24f+.55f*SeedFx(91*i+j)))-Vector3.up*s*s*.93f;
                var q=cam.ViewportToWorldPoint(P(p.x+off.x/cam.aspect,p.y+off.y,.54f));
                sparks.Dot(q,.008f+.013f*SeedFx(j),Tint(Color.white,fade*(1-s/.43f)));
            }
        }
    }
}
}
