using UnityEngine;
using System;
using System.Collections.Generic;
namespace Northlight {
// One cue sheet for the HUD, live chat parser and the local director.
internal static class LunarCue {
    public static readonly string Sheet=Resources.Load<TextAsset>("MoonCommands").text;
    static readonly Dictionary<int,string[]> chat=new Dictionary<int,string[]>();
    static readonly Dictionary<int,string[]> gifts=new Dictionary<int,string[]>();
    static readonly int[] cast={31,1,0,2,41,30},prizes={1,2,6,10};
    public static int Shortcut(int index,bool gift)=>(gift?prizes:cast)[index];
    public static int Suggest(float t,bool gift){var ids=gift?prizes:cast;return ids[(int)(t/(gift?4.8f:4.1f))%ids.Length];}
    public static bool Allows(int id,bool gift)=>gift?gifts.ContainsKey(id):chat.ContainsKey(id);
    static readonly Dictionary<string,int> commands=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
    // The numeric ids are the transport protocol shared with the console.
    // Timings belong to the lunar choreography, including the rescue beacon.
    static readonly Dictionary<int,float> beats=new Dictionary<int,float> {
        {31,5.31f},{1,4.87f},{0,5.26f},{2,4.81f},{41,5.14f},{30,4.47f},{3,1.25f}
    };
    static readonly float[] missions={0,8.46f,8.12f,1.25f,0,0,8.73f,0,0,0,8.41f};
    public static float BeatLength(int id)=>beats.TryGetValue(id,out float length)?length:2.08f;
    public static float FilmLength(int id)=>id>=0&&id<missions.Length?missions[id]:0;
    static LunarCue(){
        foreach(var line in Sheet.Split('\n')){
            var a=line.Trim().Split('|');if(a.Length!=5)continue;
            if(int.TryParse(a[0],out int id)){
                chat.Add(id,a);commands[a[1]]=commands[a[2]]=id;
            }else gifts.Add(a[0]=="storm"?1:a[0]=="spring"?2:a[0]=="meteor"?6:a[0]=="giant"?10:3,a);
        }
        commands["踢石头"]=30;commands["月食"]=0;commands["滑坡"]=2;
        commands["救"]=commands["救我"]=commands["救援"]=commands["拯救"]=commands["RESCUE"]=3;
        commands["流星"]=1;
    }
    // An unrelated plaza keyword must not dispatch the lunar action with the same wire id.
    public static int Map(string message)=>commands.TryGetValue(message??"",out int id)?id:-1;
    public static string Chat(int id,bool en=false)=>chat.TryGetValue(id,out var a)?a[en?2:1]:(en?"CHAT":"弹幕");
    public static string Gift(int id,bool en=false)=>gifts.ContainsKey(id)?gifts[id][en?2:1]:"";
    public static string ChatHint(int id,bool en=false)=>chat.TryGetValue(id,out var a)?a[en?4:3]:"";
    public static string GiftHint(int id,bool en=false)=>gifts.ContainsKey(id)?gifts[id][en?4:3]:"";
}
}
