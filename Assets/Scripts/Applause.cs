using System;
using System.Collections.Generic;
using UnityEngine;

namespace Northlight {
// The local director has no platform id. Names identify simulated viewers for this session.
sealed class Applause {
    public const float Gala=11.8f, Single=2.94f, Shared=3.72f;
    public const int Personal=5, Group=50;
    readonly Dictionary<string,int> balances=new Dictionary<string,int>(StringComparer.Ordinal);
    readonly Dictionary<string,Reward> round=new Dictionary<string,Reward>(StringComparer.Ordinal);
    readonly LinkedList<Reward> pending=new LinkedList<Reward>();
    public int Total {get;private set;}
    public bool GroupOpening=>pending.First?.Value.tier==1&&pending.First.Next?.Value.tier==1;
    public int Queued=>pending.Count;
    public int Credit(string name)=>!string.IsNullOrEmpty(name)&&balances.TryGetValue(name,out int n)?n:0;
    public sealed class Reward {
        public readonly string name;
        public int votes;
        public Reward[] supporters;
        public readonly List<Reward> others=new List<Reward>(4);
        public int Count=>1+others.Count;
        public Reward At(int i)=>i==0?this:others[i-1];
        public readonly int icon,tier;
        public readonly Texture2D photo;
        public Reward(Visitor v,int tier){
            name=v.name;icon=v.icon;this.tier=tier;
            // Awards can outlive the visitor card. Keep just the portrait and release at end of playback.
            if(v.photo!=null){
                photo=new Texture2D(v.photo.width,v.photo.height,TextureFormat.RGBA32,false);
                Graphics.CopyTexture(v.photo,photo);
            }
        }
        public float Duration=>tier==1?(Count==1?Single:Shared):supporters?.Length>0?Gala:9f;
        public void Dispose(){
            if(photo!=null)UnityEngine.Object.Destroy(photo);
            foreach(var item in others)item.Dispose();
            if(supporters!=null)foreach(var item in supporters)item.Dispose();
        }
    }
    // A director preview must show a full roster even with an unfinished
    // live round. Never spend real likes or seed the live leaderboard.
    readonly Dictionary<string,Reward> preview=new Dictionary<string,Reward>();
    string previewId;
    void EndPreview(){
        foreach(var a in preview.Values)a.Dispose();
        preview.Clear();previewId=null;
    }
    public void Preview(Visitor v){
        if(previewId!=v.spell){EndPreview();previewId=v.spell;}
        if(preview.ContainsKey(v.name))return;
        preview.Add(v.name,new Reward(v,0));
        if(preview.Count==Group){
            pending.AddLast(new Reward(v,2){supporters=new List<Reward>(preview.Values).ToArray()});
            preview.Clear();previewId=null;
        }
    }
    public void Reset(){
        EndPreview();
        balances.Clear();foreach(var a in round.Values)a.Dispose();
        round.Clear();Total=0;
        foreach(var a in pending)a.Dispose();
        pending.Clear();
    }
    public void Resume(Reward a)=>pending.AddFirst(a);
    public Reward Next(){
        var a=pending.First.Value;pending.RemoveFirst();
        if(a.tier==1){
            var node=pending.First;
            while(node!=null&&a.Count<5&&node.Value.tier==1){
                var next=node.Next;
                var person=node.Value;
                if(person.Count==1&&person.name!=a.name&&!a.others.Exists(x=>x.name==person.name)){
                    a.others.Add(person);pending.Remove(node);
                }
                node=next;
            }
        }
        return a;
    }
    public void Add(Visitor v){
        string name=v.name;
        bool named=!string.IsNullOrWhiteSpace(name);
        int personal=Credit(name);
        // Walk each tick of a batch: 5th and 50th may be different ticks in the same packet.
        for(int j=0;j<v.count;j++){
            if(named){
                if(!round.TryGetValue(name,out var supporter))round[name]=supporter=new Reward(v,0);
                supporter.votes++;
            }
            bool solo=named&&++personal==Personal;
            bool group=++Total==Group;
            if(solo){pending.AddLast(new Reward(v,1));personal=0;v.combo=true;}
            if(group){
                var people=new List<Reward>(round.Values);
                people.Sort((a,b)=>b.votes.CompareTo(a.votes));
                pending.AddLast(new Reward(v,2){supporters=people.ToArray()});
                Total=0;round.Clear();v.team=true;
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
