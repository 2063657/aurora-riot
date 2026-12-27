using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Northlight {
// Local, pre-rendered Sound clips only. No microphone, platform feed or streaming playback.
sealed class Chimes {
    readonly Dictionary<string,AudioClip> bank=new Dictionary<string,AudioClip>();
    readonly Dictionary<string,float> last=new Dictionary<string,float>();
    readonly AudioSource foley,actor,air,music;
    public bool muted;
    float nextLine,duck;
    public float now;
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
        if(last.TryGetValue(name,out float at)&&now-at<(name=="Collision"||name=="Bronze"||name=="Clapper"?.117f:.23f))return;
        if(speech){
            if(now<nextLine)return;
            nextLine=now+Max(clip.length,.87f);
        }
        last[name]=now;duck=Max(duck,gain);
        (speech?actor:foley).PlayOneShot(clip,gain);
        if(track!=null){
            MixClip(clip,gain,(int)(now*32000));
            Debug.Log($"NORTH CUE {now:F2} {name}");
        }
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
        air.volume=.26f*wind;
        music.volume=.14f-.09f*duck;
        actor.mute=air.mute=music.mute=foley.mute=muted;
    }
    public void Offline(int seconds){
        track=new float[32000*seconds];
        music.Stop();air.Stop();foley.volume=actor.volume=0;
    }
    void MixClip(AudioClip clip,float gain,int start){
        if(clip==null||start>=track.Length)return;
        float[] audio=new float[clip.channels*clip.samples];
        if(!clip.GetData(audio,0))return;
        int channels=clip.channels,count=clip.samples,rate=clip.frequency;
        for(int i=start;i<track.Length;i++){
            int frame=(int)((i-start)*(double)rate/32000);
            if(frame>=count)break;
            for(int k=0;k<channels;k++)track[i]+=audio[frame*channels+k]*gain/channels;
        }
    }
    public void Save(string path){
        if(!muted && music.clip!=null)
            for(int off=0;off<track.Length;off+=Max(1,RoundToInt(music.clip.length*32000)))MixClip(music.clip,.12f,off);
        using(var f=new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(path,"mix.s16"))))
            foreach(var v in track) f.Write((short)Clamp(v*32000,-32000,32000));
    }
}
}
