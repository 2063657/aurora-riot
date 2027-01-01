using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Hud {
    public Queue<Visitor> Pending;
    bool HasQueue=>Pending!=null&&Pending.Count>0;
    readonly Visitor[] waitingRows=new Visitor[4];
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
        firstRolling=0;rotateAt=0;
    }
    void DrawQueue(){
        if(!HasQueue){if(waitingRows[0]!=null)ClearRows();return;}
        int n=Pending.Count;
        if(waitingRows[0]==null||n<=3){
            firstRolling=0;rotateAt=clock+2.15f;
        }else if(clock>=rotateAt){
            firstRolling=(firstRolling+2)%(n-1);rotateAt=clock+2.15f;
        }
        firstRolling%=Max(1,n-1);
        int visible=Min(3,n);
        float shift=n>3?SmoothStep(1,0,Clamp01((rotateAt-clock)/.34f)):0;
        int index=0;
        foreach(var entry in Pending){
            if(index==0)BindRow(0,entry);
            else{
                int offset=(index-1-firstRolling+n-1)%(n-1);
                if(offset<3)BindRow(1+offset,entry);
            }
            index++;
        }
        for(int i=Min(n,4);i<4;i++)BindRow(i,null);
        float width=Min(516,w-40),x=22+width*.5f;
        float y=1830-(visible-1)*69;
        string title=en?"Waiting  ·  "+n:"待播礼物  "+n;
        Text(title,x-width*.5f+96,y-67,32,ivory,185);
        Picture(hairline,Box(x+82,y-67,width-179,3),Tint(gold,.73f));
        for(int row=0;row<visible+(shift>0?1:0);row++){
            var v=waitingRows[row];if(v==null)continue;
            int order=row==0?1:2+(firstRolling+row-1)%(n-1);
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
            Text(user,start+231,cy,31,Tint(ivory,alpha),151);
            Text(act,start+width-109,cy,32,Tint(edge,alpha),182);
        }
    }
}
}
