using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Northlight {
// Local game clips only.
sealed class Chimes {
    readonly Dictionary<string,AudioClip> bank=new Dictionary<string,AudioClip>();
    readonly Dictionary<string,float> last=new Dictionary<string,float>();
    readonly AudioSource foley,actor,air,music;
    public bool muted;
    float nextLine,duck;
    float[] voice;
    public float now;
    public bool CanSpeak=>now>=nextLine;
    float[] track;
    public Chimes(GameObject host){
        foreach(var clip in Resources.LoadAll<AudioClip>("Audio"))bank[clip.name]=clip;
        Debug.Log("NORTH AUDIO "+string.Join(",",bank.Keys));
        AudioSource Channel(){
            var player=host.AddComponent<AudioSource>();
            player.playOnAwake=false;player.spatialBlend=0;
            return player;
        }
        foley=Channel();actor=Channel();air=Channel();music=Channel();
        if(bank.TryGetValue("Square",out var tune)){music.clip=tune;music.volume=.13f;music.loop=true;music.Play();}
        if(bank.TryGetValue("Gale",out var gust)){air.clip=gust;air.volume=0;air.loop=true;air.Play();}
    }
    public void StopCues(){
        foley.Stop();actor.Stop();nextLine=0;last.Clear();duck=0;
    }
    public void Cue(string name,float gain,bool speech=false){
        if(muted||!bank.TryGetValue(name,out var clip))return;
        if(last.TryGetValue(name,out float at)&&now-at<(name=="Collision"||name=="Bronze"||name=="Clapper"||name=="Latch"?.117f:.23f))return;
        if(speech){
            if(!CanSpeak){
                if(track!=null)Debug.Log($"NORTH BUSY {now:F2} {name}");
                return;
            }
            gain=Clamp(gain*1.21f,.6f,.82f);
            nextLine=now+clip.length+.045f;
        }
        last[name]=now;duck=Max(duck,gain);
        (speech?actor:foley).PlayOneShot(clip,gain);
        if(track!=null){
            MixClip(clip,gain,(int)(now*32000),speech);
            Debug.Log($"NORTH CUE {now:F2} {name}");
        }
    }
    readonly float[] samples=new float[256];
    public float Lips(){
        if(muted||CanSpeak)return 0;
        actor.GetOutputData(samples,0);
        float energy=0;
        foreach(float x in samples)energy+=x*x;
        return Min(.78f,Sqrt(energy/samples.Length)*6.3f);
    }
    public void Prize(int index){
        actor.Stop();nextLine=0;
        Say("Prize"+index);
    }
    public void Say(string name)=>Cue(name,.53f,true);
    public void Ring(int id){
        switch(id){
            case 0:Cue("Whoosh",.45f);Say("Whoa");break;
            case 1:Say("Cold");break;
            case 2:Cue("Whoosh",.43f);break;
            case 3:Cue("Bell",.51f);Say("Ho");break;
            case 4:Cue("Collision",.47f);break;
            case 5:Cue("Bell",.18f);break;
        }
    }
    public void Mix(float wind){
        duck=MoveTowards(duck,0,Time.deltaTime*.81f);
        float speech=now<nextLine?1:0;
        foley.volume=MoveTowards(foley.volume,track==null?1-.53f*speech:0,Time.deltaTime*(speech>0?15:4));
        air.volume=(.26f-.16f*speech)*wind;
        music.volume=.14f-.09f*duck;
        actor.mute=air.mute=music.mute=foley.mute=muted;
    }
    public void Offline(int seconds){
        track=new float[32000*seconds];voice=new float[track.Length];
        music.Stop();air.Stop();foley.volume=actor.volume=0;
    }
    void MixClip(AudioClip clip,float gain,int start,bool speaking=false){
        if(clip==null||start>=track.Length)return;
        float[] audio=new float[clip.channels*clip.samples];
        if(!clip.GetData(audio,0))return;
        int channels=clip.channels,count=clip.samples,rate=clip.frequency;
        for(int i=start;i<track.Length;i++){
            int frame=(int)((i-start)*(double)rate/32000);
            if(frame>=count)break;
            for(int k=0;k<channels;k++)(speaking?voice:track)[i]+=audio[frame*channels+k]*gain/channels;
        }
    }
    public void Save(string path){
        if(!muted && music.clip!=null)
            for(int off=0;off<track.Length;off+=Max(1,RoundToInt(music.clip.length*32000)))MixClip(music.clip,.12f,off);
        using(var f=new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(path,"mix.s16"))))
            {
                float ducking=0;
                for(int i=0;i<track.Length;i++){
                    float target=Min(1,Abs(voice[i])*24);
                    ducking=Max(target,ducking-.00014f);
                    float mix=voice[i]+track[i]*(1-.57f*ducking);
                    f.Write((short)Clamp(mix*32000,-32000,32000));
                }
            }
    }
}
}
