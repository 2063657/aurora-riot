using System;
using System.Collections.Generic;
using UnityEngine;

namespace Northlight {
// The local director has no platform id. Names identify simulated viewers for this session.
sealed class Applause {
    public const int Personal=5, Group=50;
    readonly Dictionary<string,int> balances=new Dictionary<string,int>(StringComparer.Ordinal);
    readonly Dictionary<string,int> round=new Dictionary<string,int>(StringComparer.Ordinal);
    readonly Queue<Reward> pending=new Queue<Reward>();
    public int Total {get;private set;}
    public int Queued=>pending.Count;
    public int Credit(string name)=>!string.IsNullOrEmpty(name)&&balances.TryGetValue(name,out int n)?n:0;
    public sealed class Reward {
        public readonly string name,contributors;
        public readonly int icon,tier;
        public readonly Texture2D photo;
        public Reward(Visitor v,int tier,string contributors){
            name=v.name;icon=v.icon;this.tier=tier;this.contributors=contributors;
            // Awards can outlive the visitor card. Keep just the portrait and release at end of playback.
            if(v.photo!=null){
                photo=new Texture2D(v.photo.width,v.photo.height,TextureFormat.RGBA32,false);
                Graphics.CopyTexture(v.photo,photo);
            }
        }
        public float Duration=>tier==1?2.18f:tier==2?7.28f:8.03f;
        public void Dispose(){if(photo!=null)UnityEngine.Object.Destroy(photo);}
    }
    public void Reset(){
        balances.Clear();round.Clear();Total=0;
        while(pending.Count>0)pending.Dequeue().Dispose();
    }
    public Reward Next()=>pending.Dequeue();
    string OtherContributors(string last){
        var names=new List<string>(round.Keys);
        names.Remove(last);
        names.Sort((a,b)=>round[b]!=round[a]?round[b].CompareTo(round[a]):string.CompareOrdinal(a,b));
        if(names.Count>3)names.RemoveRange(3,names.Count-3);
        return names.Count==0?"":"@"+string.Join("  ·  @",names);
    }
    public void Add(Visitor v){
        string name=v.name;
        bool named=!string.IsNullOrWhiteSpace(name);
        int personal=Credit(name);
        // Walk each tick of a batch: 5th and 50th may be different ticks in the same packet.
        for(int j=0;j<v.count;j++){
            if(named){round.TryGetValue(name,out var n);round[name]=n+1;}
            bool solo=named&&++personal==Personal;
            bool group=++Total==Group;
            if(solo||group){
                pending.Enqueue(new Reward(v,(solo?1:0)+(group?2:0),group?OtherContributors(name):""));
                if(solo){personal=0;v.combo=true;}
                if(group){Total=0;round.Clear();v.team=true;}
            }
        }
        if(named){
            if(personal>0)balances[name]=personal;
            else balances.Remove(name);
        }
        v.personal=personal;
    }
}
}
