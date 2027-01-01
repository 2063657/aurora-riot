using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    readonly PresentModel[] personalGifts=new PresentModel[(int)Keepsake.Headphones];
    readonly PresentModel[] parade=new PresentModel[6];
    readonly Transform[] sweets=new Transform[14];
    int soloCursor,teamCursor;
    void StockGifts(){
        var satin=Mat("NoelFoil",Color.white);
        for(int i=0;i<personalGifts.Length;i++)personalGifts[i]=new PresentModel((Keepsake)i,festivities,satin);
        for(int i=0;i<parade.Length;i++)parade[i]=new PresentModel((Keepsake)((int)Keepsake.Headphones+i),festivities,satin);
        // Striped, pinched foil bonbons follow separate ballistic arcs.
        for(int i=0;i<sweets.Length;i++){
            var sweet=new Mould();
            var colour=i%3==0?Mould.mint:i%3==1?Mould.red:Mould.blue;
            if(i>=8)sweet.Star(0,0,0,.149f);else sweet.Oval(colour,0,0,0,.147f,.111f,.111f);
            for(int s=-1;s<=1;s+=2){
                if(i>=8)break;
                for(int j=0;j<8;j++){
                    int n=j;
                    sweet.work.Patch(5,5,j%2==0?colour:Mould.trim,(u,v)=>{
                        float a=(u+n)*PI*.25f;
                        float r=.024f+(.089f+.021f*Sin(8*a))*v;
                        return new Vector3(s*(.134f+v*.108f),r*Cos(a+v),r*Sin(a+v));
                    });
                }
                sweet.Disk(Mould.gold,s*.133f,0,0,.064f,.037f,0);
                sweet.Disk(Mould.ivory,s*.053f,0,0,.108f,.031f,0);
            }
            sweets[i]=sweet.Attach(favour.root,satin,"Peppermint");
            sweets[i].gameObject.SetActive(false);
        }
    }
    void ChooseGifts(int tier){
        foreach(var special in parade)special.root.gameObject.SetActive(false);
        foreach(var gift in personalGifts)gift.root.gameObject.SetActive(false);
        foreach(var sweet in sweets)sweet.gameObject.SetActive(false);
        void Pack(NoelParcel box, PresentModel gift){
            box.surprise=gift;
            gift.root.SetParent(box.root,false);
        }
        // Individual gifts rotate through every design. When milestones coincide
        // no global delivery duplicates the named viewer's keepsake.
        if(tier!=2){
            for(int k=0;k<Max(1,fanSize);k++){
                Pack(fanSize==0?favour:fan[k],personalGifts[soloCursor]);
                soloCursor=(soloCursor+1)%personalGifts.Length;
            }
        }
        if(tier==1)return;
        int n=teamCursor;
        for(int i=0;i<deliveries.Length;i++){
            Pack(deliveries[i],parade[n]);
            n=(n+1)%parade.Length;
        }
        teamCursor=(teamCursor+1)%parade.Length;
    }
    void SweetShower(float elapsed){
        for(int i=0;i<sweets.Length;i++){
            Transform candy=sweets[i];
            int side=i%2==0?-1:1;
            float age=elapsed-.068f-i*.031f;
            bool active=age>0&&age<.679f;
            candy.gameObject.SetActive(active);
            if(!active)continue;
            float vel=5.84f-.41f*(i/2);
            var pos=new Vector3(side*(.056f+age*(2.85f+.18f*(i%6))),.544f+age*(vel-8*age),-.15f-.75f*age);
            float w=SmoothStep(0,1,age*8)*(1-SmoothStep(0,1,(age-.413f)/.266f));
            candy.localScale=Vector3.one*(.733f*w);
            candy.localPosition=pos;
            candy.localRotation=Quaternion.Euler(38*Sin(age*6+i),24*Sin(age*9),side*(i*75+597*age));
        }
    }
    void PresentToViewer(NoelParcel item,float elapsed,float height){
        var gift=item.surprise;
        if(elapsed<=.055f||height<.01f){gift.root.gameObject.SetActive(false);return;}
        gift.root.gameObject.SetActive(true);
        float t=elapsed-.055f;
        float enter=SmoothStep(0,1,t/.209f);
        float swing=Sin(11*t)*Exp(-t*3.45f);
        float rise=SmoothStep(0,1,t/.282f);
        var root=gift.root;
        root.localPosition=new Vector3(0,.26f+rise*(.44f+.028f*Sin(6*t))+.19f*swing,-.036f);
        root.localScale=Vector3.one*Max(.001f,gift.scale*height*enter);
        root.localRotation=Quaternion.Euler(-6,-7+10*Sin(5*t),4*Sin(6*t)+9*swing);
        float size=item.root.lossyScale.x;
        var centre=item.root.TransformPoint(new Vector3(0,.592f,-.1f));
        haze.Dot(centre,size*1.53f,Tint(Amber,.46f*Exp(-4*t)+.08f));
        for(int i=0;i<6;i++){
            float a=PI*i/3+2*t;
            Vector3 pos=centre+size*new Vector3(.61f*Cos(a),.4f+.62f*Sin(a),.06f);
            stars.Dot(pos,size*.1f,Tint(ivorySpark,enter*Pow(.5f+.5f*Cos(13*t+i),4)),a);
        }
    }

    // Rise, hover, return. The six articles never leave their own local
    // vertical axes. The final size stays constant while they are on view.
    void OpenGroupGift(NoelParcel item,float open){
        var gift=item.surprise;
        var root=gift.root;
        float t=open-.09f;
        bool visible=t>0&&t<2.37f;
        root.gameObject.SetActive(visible);
        if(!visible)return;
        float rise=SmoothStep(0,1,t/.33f);
        float settle=SmoothStep(0,1,(t-1.97f)/.4f);
        float hover=rise*(1-settle);
        // Start and finish inside the velvet lining.
        float appear=SmoothStep(0,1,t/.215f)*(1-SmoothStep(0,1,(t-2.14f)/.23f));
        root.localPosition=Vector3.up*(.18f+hover*(.546f+.023f*Sin(5*t)));
        root.localScale=Vector3.one*Max(.001f,gift.scale*.966f*appear);
        root.rotation=Quaternion.Euler(-5,5*Sin(3*t),0);
    }
}
}
