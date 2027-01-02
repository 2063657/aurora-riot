using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Hud {
    public Queue<Visitor> Pending;
    bool HasQueue=>Pending!=null&&Pending.Count>0;
    readonly Visitor[] waitingRows=new Visitor[4];
    readonly List<(Visitor item,int order,int amount)> pendingGroups=new List<(Visitor,int,int)>();
    readonly int[] orders=new int[4],amounts=new int[4];
    readonly Texture2D[] waitingPhotos=new Texture2D[4];
    int firstRolling;
    float rotateAt;
    void BindRow(int row,Visitor entry){
        if(entry==waitingRows[row])return;
        if(waitingPhotos[row])Object.Destroy(waitingPhotos[row]);
        waitingRows[row]=entry;waitingPhotos[row]=null;
        if(entry==null||string.IsNullOrEmpty(entry.avatar))return;
        var copy=new Visitor{avatar=entry.avatar};
        Stage.DecodePortrait(copy);waitingPhotos[row]=copy.photo;
    }
    public void ClearRows(){
        for(int i=0;i<4;i++)BindRow(i,null);
        pendingGroups.Clear();
        firstRolling=0;rotateAt=0;
    }
    void GroupQueue(){
        // Adjacent steps from one viewer occupy one line. Keep the underlying
        // FIFO and its order numbers intact for the other viewers.
        pendingGroups.Clear();
        int place=0;
        foreach(var entry in Pending){
            place++;
            int last=pendingGroups.Count-1;
            if(Theme=="plaza"&&entry.effect==10&&last>=0){
                var group=pendingGroups[last];
                if(group.item.effect==10&&group.item.series==entry.series&&group.item.name==entry.name){
                    pendingGroups[last]=(group.item,group.order,group.amount+1);
                    continue;
                }
            }
            pendingGroups.Add((entry,place,1));
        }
    }
    void DrawQueue(){
        if(!HasQueue){if(waitingRows[0]!=null)ClearRows();return;}
        GroupQueue();
        int n=pendingGroups.Count;
        if(waitingRows[0]==null||n<=3){
            firstRolling=0;rotateAt=clock+2.15f;
        }else if(clock>=rotateAt){
            firstRolling=(firstRolling+2)%(n-1);rotateAt=clock+2.15f;
        }
        firstRolling%=Max(1,n-1);
        int visible=Min(3,n);
        float shift=n>3?SmoothStep(1,0,Clamp01((rotateAt-clock)/.34f)):0;
        for(int row=0;row<Min(4,n);row++){
            int index=row==0?0:1+(firstRolling+row-1)%(n-1);
            var group=pendingGroups[index];
            BindRow(row,group.item);
            orders[row]=group.order;amounts[row]=group.amount;
        }
        for(int i=Min(n,4);i<4;i++)BindRow(i,null);
        float width=Min(516,w-40),x=22+width*.5f;
        float y=1830-(visible-1)*69;
        string title=en?"Waiting  ·  "+Pending.Count:"待播礼物  "+Pending.Count;
        Text(title,x-width*.5f+96,y-67,32,ivory,185);
        Picture(hairline,Box(x+82,y-67,width-179,3),Tint(gold,.73f));
        for(int row=0;row<visible+(shift>0?1:0);row++){
            var v=waitingRows[row];if(v==null)continue;
            int order=orders[row];
            float alpha=row==3?shift:row==1?1-shift:1;
            float cy=y+69*(row-(row==0?0:shift));
            Color edge=row==0?gold:ivory;
            Picture(backing,Box(x,cy,width,68),Tint(Color.white,alpha*(row==0?.81f:.6f)));
            float start=x-width*.5f;
            Text(order==1?(en?"Next":"下一位"):order.ToString("00"),start+53,cy,28,Tint(edge,alpha),68);
            Texture2D icon=waitingPhotos[row];
            if(!icon)icon=v.icon>=0&&v.icon<portraits.Length?portraits[v.icon]:topper;
            Stamp(icon,start+121,cy,52,Tint(Color.white,alpha));
            string user=v.name;
            if(string.IsNullOrEmpty(user))user=en?"Viewer":"观众";
            var chars=new System.Globalization.StringInfo(user);
            if(chars.LengthInTextElements>6)user=chars.SubstringByTextElements(0,5)+"…";
            string act=Theme=="moon"?LunarCue.Gift(v.effect,en):(en?giftEN:gifts)[v.effect];
            if(amounts[row]>1)act+=" ×"+amounts[row];
            Text(user,start+231,cy,31,Tint(ivory,alpha),151);
            Text(act,start+width-109,cy,32,Tint(edge,alpha),182);
        }
    }
}
}
