using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Hud {
    public string Theme="plaza";
    readonly Texture2D backing=Tex(396,96,(x,y)=>{
        float d=.5f-new Vector2(Max(0,.5f-4.125f*Min(x,1-x)),y-.5f).magnitude;
        return Tint(new Color(.02f,.045f,.11f),.72f*SmoothStep(0,1,d*18));
    });
    void ActionTag(Visitor v,int column,int count,float alpha){
        bool gift=v.type=="gift";
        var act=gift||v.effect<0?null:WinterAct.Get(v.effect);
        string name=string.IsNullOrEmpty(v.name)?(en?"Crowd":"观众"):v.name;
        string verb=gift?(en?"sent":"送出"):act!=null?(en?"posted":"发弹幕"):"";
        bool lunar=Theme=="moon";
        string action=gift?(lunar?LunarCue.Gift(v.effect,en):(en?giftEN:gifts)[v.effect]):
            act!=null?"“"+(lunar?LunarCue.Chat(v.effect,en):en?act.en:act.cn)+"”"+(v.count>1?" ×"+v.count:""):v.message;
        if(gift&&Theme=="plaza"&&v.count>1)action+=" ×"+v.count;
        // Stack concurrent tags so words remain legible on a phone. Free the
        // center lane for vaults, dives and effects that enter from the sky.
        float x=w*.5f;
        bool low=count>1||(gift?v.effect==4||v.effect==10||v.effect==11:v.effect==41||v.effect==42||v.effect==11||v.effect==30||v.effect==34||v.effect==7||v.effect==2);
        if(Theme=="plaza"&&gift&&(v.effect==2||v.effect==0||v.effect==12))low=true;
        if(Theme=="plaza"&&((!gift&&v.effect==31&&count>1)||(gift&&v.effect==10)))low=false;
        // The Earth, satellites and the facial acting all occupy the upper lane.
        float y=(lunar?1582-87*(count-1-column):low?1504-87*(count-1-column):Award!=null?521:476+87*column)+12*(1-alpha);
        float sz=count>1?38:43,diameter=count>1?77:88;
        float join=en?12:6,verbSize=sz*.88f;
        float mid=verb.Length==0?0:LabelWidth(verb,verbSize)+join;
        float room=Min(w*.94f,735)-diameter-32-mid;
        float l=LabelWidth(name,sz),r=LabelWidth(action,sz);
        if(l+r>room){
            r=Min(r,Max(room*.62f,room-l));
            l=Min(l,room-r);
        }
        float width=diameter+32+l+mid+r;
        float start=x-width*.5f,px=start+diameter*.5f;
        Picture(backing,Box(x,y,width,diameter*.94f),Tint(Color.white,lunar?.56f*alpha:alpha));
        Stamp(lunar?Hatch():medal,px,y,diameter,Tint(lunar?iceBeam:Color.white,alpha));
        Texture photo=v.photo!=null?v.photo:v.icon>=0&&v.icon<4?portraits[v.icon]:blank;
        Stamp(photo,px,y,diameter*(lunar?.76f:.84f),Tint(Color.white,alpha));
        if(photo==blank)Text(System.Globalization.StringInfo.GetNextTextElement(name),px,y,diameter*.38f,Tint(ivory,alpha),diameter*.63f);
        float left=start+diameter+7;
        Text(name,left+.5f*l,y,sz,Tint(ivory,alpha),l);
        left+=l+join;
        if(mid>0)Text(verb,left+(mid-join)*.5f,y,verbSize,Tint(ivory,alpha*.93f),mid-join);
        Text(action,left+mid+.5f*r,y,sz,Tint(lunar?iceBeam:gold,alpha),r);
        Stamp(flare,px+diameter*.296f,y-diameter*.34f,diameter*.46f,Tint(ivory,alpha*.85f));
    }

    // Each portrait is a gilt ornament above an individual velvet ribbon.
    readonly Texture2D wreath=Tex(236,236,(x,y)=>{
        float a=2*x-1,b=2*y-1,r=Sqrt(a*a+b*b),theta=Atan2(b,a);
        float edge=.927f+.046f*Sin(24*theta)+.021f*Sin(84*theta);
        if(r>edge||r<.63f)return Color.clear;
        float sprig=Repeat(theta*24/(2*PI),1);
        float veins=Sin(82*r+22*sprig+19*Sin(theta*26));
        float leaf=.48f+.17f*b+.25f*veins+.17f*Cos(sprig*PI*2);
        var c=Color.Lerp(new Color(.013f,.107f,.084f),new Color(.21f,.65f,.364f),leaf);
        if(r<.707f||Abs(r-.83f-.047f*Sin(8*theta))<.016f)
            c=Color.Lerp(new Color(.71f,.38f,.069f),new Color(1,.985f,.69f),.56f+.42f*Cos(7*theta+87*r));
        float sector=Round(16*theta/(2*PI));
        float dx=Sin(theta-sector*PI/8)*r,dy=r-.836f;
        float radius=Abs(sector%2)<.5f?.105f:.079f;
        float d=Sqrt(dx*dx+dy*dy)/radius;
        if(d<1){
            float shine=Exp(-11*((dx/radius+.28f)*(dx/radius+.28f)+(dy/radius-.37f)*(dy/radius-.37f)));
            c=(radius>.1f?new Color(.95f,.055f,.104f):gold)*(.41f+.68f*Sqrt(1-d*d))+Color.white*shine;
            c.a=1;
        }
        return c;
    });
    readonly Texture2D velvet=Tex(364,106,(u,v)=>{
        float x=Abs(u*2-1);
        float y=v-.06f*x*x;
        if(x>.942f){
            if(y<.016f||y>.689f||x>1-.047f*(1-Abs(y-.35f)/.35f))return Color.clear;
            if(y<.063f||y>.647f)return new Color(.91f,.58f,.15f);
            return new Color(.48f+.27f*Sin(x*55),.018f,.055f);
        }
        if(y<.131f||y>.902f)return Color.clear;
        if(y<.181f||y>.845f)return Color.Lerp(new Color(.89f,.46f,.11f),ivory,.5f+.42f*Sin(x*12));
        return Color.Lerp(new Color(.44f,.011f,.053f),new Color(.89f,.055f,.102f),.32f+.37f*y+.21f*Cos(x*6));
    });
    readonly Texture2D topper=Tex(128,128,(u,v)=>{
        float x=2*u-1,y=2*v-1;
        float a=Atan2(x,y);
        float theta=Abs(Repeat(a+PI/5,2*PI/5)-PI/5);
        float r=Sqrt(x*x+y*y);
        if(r*(Cos(theta)+1.98f*Sin(theta))>1)return Color.clear;
        return Color.Lerp(new Color(1,.54f,.076f),ivory,.49f+.29f*Sin(a*5)+.19f*y);
    });

    readonly Texture2D fir=Resources.Load<Texture2D>("ThankFir");
    readonly Texture2D ringLight=Tex(132,132,(x,y)=>{
        float r=new Vector2(x-.5f,y-.5f).magnitude;
        float delta=Abs(r-.388f);
        return Tint(Color.Lerp(ivory,Amber,delta*48),Clamp01(1.1f-delta*50)+.65f*Exp(-delta*29));
    });
    static readonly int[] tiers={1,2,3,4,4,5,5,6,6,7,7};
    readonly string[] treeLabels=new string[Applause.Group];
    public const int TreeBatches=10;
    public const float TreeFirst=.195f,TreeBeat=.195f,TreeStar=2.17f;
    readonly int[] clipOrder=new int[Applause.Group];
    readonly System.Random treeRandom=new System.Random();
    Applause.Reward[] treeGuests;
    void ArrangeTree(Applause.Reward[] people){
        treeGuests=people;
        for(int i=0;i<people.Length;i++){
            string text=people[i].name;
            var starts=System.Globalization.StringInfo.ParseCombiningCharacters(text);
            treeLabels[i]=starts.Length>4?text.Substring(0,starts[4])+"…":text;
        }
        if(people.Length!=Applause.Group)return;
        // Shuffle the beat assigned to each fixed hook once per celebration.
        // Each beat gets one hook in each of five bands. No collisions
        // or omissions, and the next celebration shuffles the order.
        for(int i=0;i<people.Length;i++){
            int beat=i%TreeBatches;
            int swap=i-treeRandom.Next(beat+1);
            clipOrder[i]=clipOrder[swap];
            clipOrder[swap]=beat;
        }
    }
    void Honour(Applause.Reward person,string label,float x,float y,float pitch,float size,float alpha,float elapsed,int index){
        // A quick downward snap to a brass hook, then a damped pendulum.
        float entry=Clamp01(1+elapsed/.147f);
        if(entry<=0)return;
        float age=Max(0,elapsed),side=(index&1)==0?-1:1;
        float fly=1-entry*entry;
        // The ring starts before contact, holds through the rebound, then
        // fades. Even at low frame rates every badge gets a readable peak.
        float light=SmoothStep(0,1,(elapsed+.075f)/.075f)*SmoothStep(1,0,(age-.092f)/.16f);
        float swing=side*.16f*Sin(age*17)*Exp(-age*5);
        float bounce=Sin(age*29)*Exp(-age*9);
        float d=size*(1-.62f*fly+.17f*bounce);
        alpha*=Clamp01(3*entry);
        float hook=y-.636f*size;
        x+=side*size*.26f*fly;
        y+=size*(.086f*bounce-.42f*fly);
        if(elapsed>=0){
            var matrix=GUI.matrix;
            GUI.matrix*=Matrix4x4.TRS(new Vector3(x,hook,0),Quaternion.Euler(0,0,-swing*Rad2Deg),Vector3.one);
            Picture(Texture2D.whiteTexture,Box(0,.103f*size,2,.206f*size),Tint(gold,alpha));
            GUI.matrix=matrix;
        }
        x+=(y-hook)*Sin(swing);
        y-=(y-hook)*(1-Cos(swing));
        var wash=Tint(Color.white,alpha);
        Picture(Texture2D.whiteTexture,Box(x,y-.46f*d,.16f*d,.095f*d),Tint(Amber,alpha));
        if(light>0)Stamp(aura,x,y,d*2.74f,Tint(Amber,alpha*light));
        Stamp(wreath,x,y,d*1.08f,wash);
        Stamp(medal,x,y,d*.882f,wash);
        Texture photo=person.photo!=null?person.photo:person.icon>=0&&person.icon<portraits.Length?portraits[person.icon]:blank;
        Stamp(photo,x,y,d*.807f,wash);
        if(photo==blank)Text(System.Globalization.StringInfo.GetNextTextElement(label),x,y,d*.34f,wash,d*.59f,false);
        if(light>0){
            float u=Clamp01(age/.26f);
            Stamp(ringLight,x,y,d*1.25f,Tint(ivory,alpha*light));
            Stamp(ringLight,x,y,d*(1.32f+.37f*u),Tint(gold,alpha*light*.74f));
            float sweep=PI*(.88f-.69f*u);
            Stamp(flare,x+side*Cos(sweep)*.49f*d,y-Sin(sweep)*.49f*d,d*1.21f,Tint(ivory,alpha*light));
            for(int i=0;i<5;i++){
                float angle=.43f*index+2*PI*i/5;
                float r=d*(.42f+.36f*u);
                Stamp(flare,x+Cos(angle)*r,y+Sin(angle)*r,d*.34f,Tint(gold,alpha*light));
            }
        }
        // Keep the ribbon level. Leave clear gutters even while neighbors swing.
        float width=Min(pitch*.892f,size*2.1f),nameY=y+.557f*d;
        float ribbon=SmoothStep(0,1,(entry-.52f)/.46f);
        if(ribbon>0){
            Picture(velvet,Box(x,nameY,width,size*.467f),Tint(Color.white,alpha*ribbon));
            Text(label,x,nameY,Min(size*.328f,width*.218f),Tint(ivory,alpha*ribbon),width*.912f,false);
        }
    }
    readonly Texture2D glassBall=Tex(224,224,(u,v)=>{
        float x=u*2-1,y=v*2-1,r=Sqrt(x*x+y*y);
        if(r>1)return Color.clear;
        float rim=Pow(r,9),shine=Exp(-50*((x+.45f)*(x+.45f)+(y-.61f)*(y-.61f)));
        return Tint(Color.Lerp(new Color(.16f,.68f,1),ivory,shine+rim),(.06f+.74f*rim+shine)*Clamp01(80*(1-r)));
    });
    void SnowGlobes(Applause.Reward[] people,float t,float alpha){
        int count=people.Length,cols=Min(7,CeilToInt(Sqrt(count*.87f)));
        int rows=(count+cols-1)/cols;
        float cx=w*.5f,dy=Min(670,1450f/rows),dx=Min(Min(w*.964f,1500)/cols,dy*1.15f);
        float size=Min(.74f*dx,.61f*dy);
        Text(en?(Theme=="plaza"?"Thank you for lighting up the square!":"Thank you for lighting up our world!"):(count==1?"谢谢你点亮":"谢谢你们点亮")+(Theme=="plaza"?"广场":Theme=="moon"||Theme=="mars"?"星空":"这个世界"),cx,266,53,Tint(ivory,alpha*Clamp01(t*4)),822);
        for(int j=0;j<count;j++){
            int row=j/cols,n=Min(cols,count-row*cols);
            float a=t-.1f-(count<=5?.24f*j:1.12f*j/count);
            if(a<=0)continue;
            float u=Clamp01(a/.57f),p=1-Pow(1-u,3),flash=Sin(PI*Clamp01((a-.41f)/.52f));
            float x=cx+(j%cols-(n-1)*.5f)*dx*p+Sin(PI*u)*dx*.19f*Cos(j*3);
            float y=Lerp(1590,982+(row-(rows-1)*.5f)*dy,p)-.37f*dy*Sin(PI*u)+.03f*size*Sin(a*4);
            float d=size*p*(1+.115f*flash),f=alpha*Clamp01(u*3);
            if(d<2)continue;
            var person=people[j];
            Texture pic=person.photo!=null?person.photo:person.icon>=0&&person.icon<portraits.Length?portraits[person.icon]:blank;
            Color tint=j%3==0?Amber:j%3==1?new Color(.42f,.92f,1):new Color(1,.48f,.59f);
            Stamp(aura,x,y,d*(2.1f+flash),Tint(tint,f*(.52f+.45f*flash)));
            Stamp(pic,x,y,d*.85f,Tint(Color.white,f));
            if(pic==blank)Text(System.Globalization.StringInfo.GetNextTextElement(treeLabels[j]),x,y,.38f*d,Tint(ivory,f),d*.7f);
            Stamp(glassBall,x,y,d,Tint(Color.white,f));
            Stamp(ringLight,x,y,1.25f*d,Tint(tint,f));
            for(int k=0;k<8;k++){
                float angle=k*PI*.25f+a*(j%2==0?1:-1);
                float r=d*(.49f+flash*(.17f+.062f*(k%3)));
                Stamp(k%3==0?topper:flare,x+Cos(angle)*r,y+Sin(angle)*r,d*(.065f+.17f*flash),Tint(ivory,f*(.64f+.36f*Sin(5*a+k))));
            }
            float width=Min(dx*.94f,1.64f*d);
            if(u<.43f)continue;
            Picture(backing,Box(x,y+.667f*d,width,.47f*d),Tint(Color.white,f));
            Text(treeLabels[j],x,y+.565f*d,Min(58,.217f*d),Tint(ivory,f),width*.94f,false);
            Text(en?person.votes+" likes":"贡献 "+person.votes+" 赞",x,y+.768f*d,Min(47,.18f*d),Tint(gold,f),width*.93f,false);
        }
    }
    public const float TreeSpan=4.35f;
    void Parade(Applause.Reward[] people,float alpha){
        float t=Age-(Applause.Gala-TreeSpan);
        if(t<=0||alpha<.001f)return;
        if(treeGuests!=people)ArrangeTree(people);
        float cx=w*.5f;
        float fadeIn=alpha*SmoothStep(0,1,t/(people.Length==Applause.Group?.1f:.65f));
        Picture(Texture2D.whiteTexture,new Rect(0,0,w,1920),Tint(navy,.63f*fadeIn));
        if(people.Length!=Applause.Group){
            SnowGlobes(people,t,alpha);
            return;
        }
        float span=Min(w*.994f,1530);
        float top=252,bottom=1829;
        Picture(fir,Box(cx,(top+bottom)*.5f,span,bottom-top),Tint(Color.white,fadeIn));
        float star=SmoothStep(0,1,(t-TreeStar)/.15f);
        float glow=Sin(PI*Clamp01((t-TreeStar)/.45f));
        float gleam=.72f+.2f*Sin(7*clock);
        float tip=top-6;
        Stamp(aura,cx,tip,323+176*glow,Tint(Amber,fadeIn*(.12f+star*.83f)));
        Stamp(topper,cx,tip,142+27*glow,Tint(Color.Lerp(new Color(.52f,.45f,.37f),Color.white,star),fadeIn));
        Stamp(flare,cx,tip,228+200*glow,Tint(ivory,fadeIn*star*gleam));
        // Small points of light fan out either side of the top ornament,
        // keeping the text on the title and the first ribbon unobstructed.
        if(star>0)for(int i=0;i<18;i++){
            float u=Clamp01((t-TreeStar-.029f*(i%5))/(.78f+.1f*(i%4)));
            if(u<=0||u>=1)continue;
            float spread=1-(1-u)*(1-u);
            float dx=(i%2==0?-1:1)*(61+spread*(114+51*(i%5)));
            float dy=spread*(13*(i%7)-61)+u*u*127;
            Stamp(flare,cx+dx,tip+dy,16+38*(1-u),Tint(i%3==0?Amber:ivory,fadeIn*Sin(PI*u)));
        }
        // One uniform size across all tiers, independent of the name length.
        float step=1452f/tiers.Length;
        float pitch=Min(span/tiers[tiers.Length-1],step*1.65f);
        float size=Min(.716f*step,pitch*.72f);
        for(int row=0,j=0;row<tiers.Length;row++){
            int n=tiers[row];
            float y=374+row*step;
            for(int k=0;k<n;k++,j++){
                float elapsed=t-TreeFirst-clipOrder[j]*TreeBeat;
                float x=cx+(k-(n-1)*.5f)*pitch;
                Honour(people[j],treeLabels[j],x,y,pitch,size,alpha,elapsed,j);
            }
        }
    }
}
}
