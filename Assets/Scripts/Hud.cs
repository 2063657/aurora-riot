using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed class Hud {
    readonly Texture2D titles,icons,medal,plate,flare,aura,hairline,fade,button,blank,bar,fill;
    readonly Texture2D[] portraits=new Texture2D[4];
    static readonly string[] gifts={"重力反转","暴雪龙卷","连弹摔坐","救援 · 恢复正常","烟花冲天","冰封炸裂","陨石重击"},
        giftEN={"Zero gravity","Blizzard","Tumble","SAVE · Reset","Fireworks","Ice burst","Meteor"};
    readonly Rect[] hits=new Rect[5];
    readonly Font font;
    GUIStyle style;
    float w,unit,clock;bool en,land;
    static readonly Color ivory=new Color(1,.975f,.88f),gold=new Color(1,.84f,.41f),navy=new Color(.012f,.031f,.106f,.94f);
    static readonly Color[] tones={Ice,new Color(.84f,.56f,1),new Color(1,.35f,.29f),Mint};
    static readonly string[] zn={"失重","龙卷","弹跳","救援"},us={"Float","Twister","Bounce","Rescue"};
    public Hud(){
        icons=Resources.Load<Texture2D>("Spells");titles=Resources.Load<Texture2D>("Headlines");
        font=Font.CreateDynamicFontFromOSFont(new[]{"PingFang SC","Heiti SC","Hiragino Sans GB","Microsoft YaHei","Arial Unicode MS","Arial"},44);
        var atlas=Resources.Load<Texture2D>("Faces");
        for(int i=0;i<4;i++)portraits[i]=Portrait(atlas,i);
        aura=Glow(20);
        blank=Tex(128,128,(x,y)=>Tint(new Color(.07f,.16f,.27f),Clamp01((.5f-Vector2.Distance(new Vector2(x,y),Vector2.one*.5f))*160)));
        medal=Tex(256,256,(x,y)=>{
            x-=.5f;y-=.5f;float r=Sqrt(x*x+y*y);
            float light=.48f+.42f*Sin(Atan2(y,x)*4.0f+.3f)+.25f*Cos(Atan2(y,x)*9);
            float power=light+.25f*Sin(188*r);
            Color c=Color.Lerp(new Color(.41f,.19f,.065f),gold,power);
            if(r>.473f||r<.428f)c=Color.Lerp(ivory,gold,light);
            if(r<.415f)c=navy;
            if(r>.485f)c=new Color(.41f,.21f,.07f);
            return Tint(c,Clamp01((.493f-r)*176));
        });
        flare=Tex(112,112,(x,y)=>{
            x=Abs(x-.5f);y=Abs(y-.5f);return Tint(Color.white,Clamp01((.5f-Sqrt(x*x+y*y))*2)*(Exp(-200*x*y)+.48f*Exp(-32*(x*x+y*y))));
        });
        hairline=Tex(512,8,(x,y)=>Tint(Color.white,Sin(x*PI)*Clamp01(1-Abs(y-.5f)*2)));
        plate=Capsule(368,78,true);button=Capsule(260,76,false);bar=Capsule(450,25,false);fill=Capsule(448,19,true);
        fade=Tex(4,128,(x,y)=>Tint(new Color(.004f,.017f,.062f),.86f*Pow(1-y,2.3f)));
    }
    static Texture2D Capsule(int width,int height,bool gloss){
        return Tex(width,height,(x,y)=>{
            float d=(Abs(x-.5f)-.5f)*width/height+.5f;
            float edge=.5f-new Vector2(Max(0,d),y-.5f).magnitude;
            Color c=Color.Lerp(new Color(.045f,.093f,.22f),new Color(.17f,.3f,.44f),y);
            if(gloss&&y>.54f)c+=Color.white*.113f;
            if(edge<.053f)c=gloss?Color.Lerp(new Color(.77f,.45f,.12f),new Color(1,.95f,.65f),y):new Color(.63f,.76f,.89f);
            if(edge<.024f)c=gold;
            return Tint(c,Clamp01(edge*height)*.965f);
        });
    }
    public static Texture2D Portrait(Texture2D src,int id){
        float f=id<0?1f:.5f,ox=id<0?0:(id%2)*.5f,oy=id<0?0:id>1?0:.5f;
        return Tex(160,160,(x,y)=>{
            Color c=src.GetPixelBilinear(ox+f*x,oy+f*y);
            float r=Vector2.Distance(new Vector2(x,y),Vector2.one*.5f);
            return Tint(c,Clamp01((.5f-r)*165));
        });
    }
    static Rect Box(float x,float y,float width,float height)=>new Rect(x-width*.5f,y-height*.5f,width,height);
    void Picture(Texture tex,Rect r,Color c){
        GUI.color=c;GUI.DrawTexture(r,tex);GUI.color=Color.white;
    }
    void Stamp(Texture tex,float x,float y,float width,Color c)=>Picture(tex,Box(x,y,width,width),c);
    void Spell(int id,float x,float y,float size,Color c){
        GUI.color=c;GUI.DrawTextureWithTexCoords(Box(x,y,size,size),icons,new Rect(id%2*.5f,id<2?.5f:0,.5f,.5f));GUI.color=Color.white;
    }
    void Text(string text,float x,float y,float size,Color color,float max=850,bool outline=true){
        if(style==null){
            style=new GUIStyle(GUI.skin.label){font=font,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=false,richText=false,clipping=TextClipping.Clip,padding=new RectOffset(),margin=new RectOffset()};
            style.normal.textColor=Color.white;
        }
        style.fontSize=RoundToInt(size);
        var label=new GUIContent(text);
        float measured=style.CalcSize(label).x;
        if(measured>max)style.fontSize=Max(13,FloorToInt(style.fontSize*max/measured));
        var r=Box(x,y,max+12,size*1.9f);
        if(outline){
            GUI.color=Tint(navy,.94f*color.a);GUI.Label(new Rect(r.x+2,r.y+3,r.width,r.height),label,style);
            GUI.Label(new Rect(r.x-1,r.y-1,r.width,r.height),label,style);
        }
        GUI.color=color;GUI.Label(r,label,style);GUI.color=Color.white;
    }
    public static Vector2 Seat(int i,bool wide,float t,Visitor actor){
        float x=i==0?.166f:i==1?.834f:.166f;
        float y=(i==0?542:i==1?579:1050)+8*Sin(t*2.36f+i*2.2f);
        if(wide){x=i==0?.208f:i==1?.792f:.316f;y=i==0?710:i==1?523:348;}
        // Leave the mid-air lanes clear during a pull or a full-square lift.
        if(!wide&&((actor.type=="gift"&&actor.effect<2)||(actor.type=="chat"&&actor.effect==36))){
            y=1340+6*Sin(2*t);
            x=i==1?.847f:.153f;
        }
        return new Vector2(x,y/1920);
    }
    void VisitorBadge(Visitor v,int i){
        float age=clock-v.start;
        float alpha=Clamp01(age*6)*Clamp01((v.ShowFor-age)*3.4f);
        if(v.type=="like"&&string.IsNullOrEmpty(v.name))return;
        if(v.type=="like"&&Award!=null&&Award.tier!=2&&v.name==Award.name&&v.start<=clock-Age+.01f)
            alpha*=1-SmoothStep(0,1,(Age-.57f)/.18f);
        if(alpha<.002f)return;
        Vector2 seat=Seat(i,land,clock,v);
        float x=seat.x*w,y=seat.y*1920-28*(1-alpha);
        
        float f=(land?1.16f:1)*(.87f+.13f*alpha+.096f*Sin(age*16)*Exp(-age*6));
        float d=(v.combo?169:139)*f;Color c=Tint(v.effect<0?gold:v.effect>6?Ice:v.effect>=4?alloy[v.effect-4]:tones[v.effect],alpha);
        Color clear=Tint(Color.white,alpha);
        Stamp(aura,x,y,d*2.05f,Tint(c,.76f*alpha));Stamp(Rim(0),x,y,d,clear);
        Texture tex=v.photo!=null?v.photo:v.icon>=0&&v.icon<4?portraits[v.icon]:blank;
        Stamp(tex,x,y,d*.836f,clear);
        var label=string.IsNullOrEmpty(v.name)?(en?"Crowd":"全场"):v.name;
        if(tex==blank)Text(System.Globalization.StringInfo.GetNextTextElement(label),x,y,d*.39f,Tint(ivory,alpha),d*.67f);
        Stamp(flare,x-.33f*d,y-.29f*d,d*(.59f+.13f*Sin(clock*5+i)),Tint(ivory,alpha));
        if(v.type=="like")Stamp(heart,x+.37f*d,y+.19f*d,49*f,new Color(1,.28f,.41f,alpha));
        else if(v.effect>=4)Stamp(flare,x+.36f*d,y+.24f*d,d*.67f,c);
        else if(v.type=="gift"&&v.effect>=0)Spell(v.effect,x+.38f*d,y+.211f*d,d*.42f,clear);
        float width=Min(298,Max(191,65+label.Length*22))*f;
        Picture(plate,Box(x,y+d*.56f,width,60*f),clear);
        Text(string.IsNullOrEmpty(v.name)?label:"@"+label,x,y+d*.56f-1,36*f,Tint(ivory,alpha),width-24,false);
        string msg;
        if(v.type=="like"){
            bool earned=v.combo&&v.personal==0;
            float row=y+d*.56f+54*f;
            var edge=earned?gold:new Color(1,.46f,.55f);
            Picture(plate,Box(x,row,236*f,60*f),Tint(navy,alpha));
            Picture(button,Box(x,row-3*f,232*f,56*f),Tint(earned?gold:Color.white,alpha));
            int total=earned?Applause.Personal:v.personal;
            int prior=(v.personal+Applause.Personal-v.count%Applause.Personal)%Applause.Personal;
            float swap=SmoothStep(0,1,(age-.14f)/.19f);
            float pop=Sin(PI*Clamp01((age-.19f)/.31f));
            Stamp(heart,x-78*f,row-2*f,36*f,Tint(edge,alpha));
            string hint=earned&&age>.55f?(en?"Gift ready!":"礼盒到啦"):(en?"Likes ":"已集 ")+total+(en?"":" 赞");
            if(swap<1)Text((en?"Likes ":"已集 ")+prior+(en?"":" 赞"),x+19*f,row+(-3-27*swap)*f,32*f,Tint(ivory,alpha*(1-swap)),156*f,false);
            Text(hint,x+19*f,row+(-3+24*(1-swap)-6*pop)*f,(32+9*pop)*f,Tint(Color.Lerp(ivory,gold,pop),alpha*swap),162*f,false);
            if(pop>0)Text("+"+v.count,x+107*f,row-(22+33*swap)*f,32*f,Tint(gold,pop*alpha),80*f,false);
            return;
        }
        else if(v.type=="gift")msg=(en?"Gift · ":"送礼 · ")+(en?giftEN:gifts)[v.effect];
        else msg=(en?"Chat · ":"弹幕 · ")+(v.effect>=0?(en?WinterAct.Get(v.effect).en:WinterAct.Get(v.effect).cn):v.message);
        Picture(v.combo?brass:button,Box(x,y+d*.56f+55*f,(v.combo?307:273)*f,55*f),Tint(v.combo?gold:Color.white,.97f*alpha));
        Text(msg,x,y+d*.56f+53*f,34*f,Tint(v.combo?navy:ivory,alpha),(v.combo?284:255)*f,false);
    }
    sealed class Entry {
        public string name; public int score,icon; public Texture2D image;
    }
    readonly System.Collections.Generic.List<Entry> board=new System.Collections.Generic.List<Entry>();
    bool simulated; float crownAt=-2,crownFrom;
    public void ClearBoard(){
        foreach(var e in board)if(e.image!=null)Object.Destroy(e.image);
        board.Clear();crownAt=-2;
    }
    public void Score(Visitor v,int active,float now){
        if(string.IsNullOrWhiteSpace(v.name))return;
        if((v.icon>=0)!=simulated){ClearBoard();simulated=v.icon>=0;}
        var e=board.Find(z=>z.name==v.name);
        if(e==null){
            if(board.Count>=512){var last=board[board.Count-1];if(last.image!=null)Object.Destroy(last.image);board.RemoveAt(board.Count-1);}
            e=new Entry{name=v.name,icon=v.icon};board.Add(e);
        }
        int old=board.IndexOf(e),previous=old;
        if(v.photo!=null){if(e.image!=null)Object.Destroy(e.image);e.image=new Texture2D(v.photo.width,v.photo.height,TextureFormat.RGBA32,false);
            Graphics.CopyTexture(v.photo,e.image);}
        e.score+=v.type=="gift"?100+active*50:v.type=="like"?v.count*5:15;
        while(old>0&&board[old-1].score<e.score){
            board[old]=board[old-1];board[--old]=e;
            if(old==0){crownAt=now;crownFrom=previous==1?-1:1;}
        }
    }
    readonly Texture2D crown=Tex(160,92,(x,y)=>{
        float t=Abs(x-.5f)*2;
        float top=t<.53f?1-t*1.03f:.45f+(t-.53f)*.72f;
        if(y>top||t>.77f+.32f*y)return Color.clear;
        float l=.62f+.24f*Sin(x*26)+.12f*Cos(12*y);
        if(y<.06f||Abs(y-.20f)<.024f||y>top-.06f)l=1;
        return Color.Lerp(new Color(.71f,.26f,.01f),new Color(1,.98f,.58f),l);
    });
    readonly Texture2D glass=Tex(840,106,(x,y)=>{
        float d=.5f-new Vector2(Max(0,(Abs(x-.5f)-.5f)*7.92f+.5f),y-.5f).magnitude;
        Color baseGlass=Color.Lerp(new Color(.025f,.06f,.17f),new Color(.15f,.39f,.54f),y*y);
        if(y>.6f)baseGlass+=new Color(.13f,.17f,.19f)*Pow((y-.6f)*2.5f,2);
        if(d<.055f)baseGlass=Color.Lerp(new Color(.35f,.14f,.03f),new Color(1,.83f,.44f),y);
        if(d<.023f)baseGlass=Color.Lerp(gold,ivory,y);
        return Tint(baseGlass,Clamp01(d*115));
    });
    static readonly Color[] alloy={new Color(1,.82f,.31f),new Color(.77f,.91f,1),new Color(1,.64f,.38f)};
    readonly Texture2D[] rims=new Texture2D[3];
    Texture2D Rim(int k){
        if(rims[k]!=null)return rims[k];
        return rims[k]=Tex(224,224,(x,y)=>{
            x-=.5f;y-=.5f;float r=Sqrt(x*x+y*y);
            var tint=alloy[k];
            float l=.45f+.38f*Sin(Atan2(y,x)*3+.8f)+.23f*Cos(157*r);
            Color c=Color.Lerp(tint*.28f,tint,Clamp01(.42f+l));
            c=Color.Lerp(c,ivory,Clamp01((l-.64f)*2.3f));
            if(r<.417f)c=navy;
            if(r>.48f||Abs(r-.436f)<.006f)c=Color.Lerp(tint,Color.white,.54f+y);
            return Tint(c,Clamp01((.497f-r)*210));
        });
    }
    readonly Texture2D brass=Tex(288,96,(x,y)=>{
        float d=.5f-new Vector2(Max(0,(Abs(x-.5f)-.5f)*3+.5f),y-.5f).magnitude;
        float light=.45f+.46f*y+.17f*Cos((x-y*.25f)*10);
        var c=Color.Lerp(new Color(.81f,.68f,.50f),Color.white,light);
        if(d<.075f)c=Color.Lerp(new Color(.36f,.27f,.17f),Color.white,y);
        if(d<.024f)c=Color.white;
        return Tint(c,Clamp01(d*96));
    });
    void Relief(string label,float x,float y,float size,Color metal,float width){
        Text(label,x,y+3,size,navy,width,false);
        Text(label,x,y,size,metal,width,false);
    }
    public Applause.Reward Award;
    public float Age;
    void Thanks(float cx){
        var a=Award;
        if(a==null)return;
        if(a.tier!=2&&Age>=.70f&&Age<(a.tier==1?2.18f:1.55f)){
            // Rise from the box, clear the eyes and hold the name steady at reading height.
            float u=Clamp01((Age-.70f)/.235f),ease=1-Pow(1-u,3);
            float alpha=Clamp01(u*2.1f)*Clamp01(((a.tier==1?2.18f:1.55f)-Age)*6.2f);
            float y=Lerp(1025,477,ease),d=213*(.48f+.52f*ease+.095f*Sin(PI*u));
            Color light=Tint(Color.white,alpha);
            for(int j=0;j<16;j++){
                float angle=j*PI/8+.32f*Age;
                float r=(.56f+.21f*Sin(8*Age+j))*d;
                Stamp(flare,cx+Cos(angle)*r,y+Sin(angle)*r,27+11*Cos(9*Age+j),Tint(gold,alpha));
            }
            Stamp(aura,cx,y,2.67f*d,Tint(gold,alpha*.83f));
            Texture tex=a.photo!=null?a.photo:a.icon>=0&&a.icon<portraits.Length?portraits[a.icon]:blank;
            Stamp(tex,cx,y,.7f*d,light);Stamp(frames[0],cx,y,d,light);
            if(tex==blank)Text(System.Globalization.StringInfo.GetNextTextElement(a.name),cx,y,.38f*d,Tint(ivory,alpha),d*.5f);
            Stamp(flare,cx+.33f*d,y-.27f*d,d*.53f,Tint(ivory,alpha));
            float py=y+d*.49f;
            Picture(Enamel(0),Box(cx,py+5,392,84),Tint(navy,alpha));
            Picture(Enamel(0),Box(cx,py,392,84),light);
            Text("@"+a.name,cx,py-1,45,Tint(ivory,alpha),352,false);
            Text(en?"Merry Christmas!":"圣诞快乐！送你惊喜",cx,py+63,35,Tint(gold,alpha),356);
        }
        float s=Age-(a.tier==3?.75f:0);
        if(a.tier==1||s<.8f&&a.tier==3)return;
        float entry=a.tier==3?.8f:0;
        float f=Clamp01((s-entry)*5)*Clamp01((7.28f-s)*3.5f);
        float yy=403+(1-f)*30;
        if(s>2.58f||s<1.34f){
            f*=s<1.34f?Clamp01((1.34f-s)*4):Clamp01((s-2.58f)*4);
            string headline=en?"50 likes · Gift parade":"全场 50 赞 · 圣诞礼物雨";
            string credit=string.IsNullOrEmpty(a.name)?(en?"Thank you, everyone!":"谢谢每一位观众！"):(en?"Final like by @":"最后一赞来自 @")+a.name;
            if(s>2.58f&&!string.IsNullOrEmpty(a.contributors))credit=(en?"With ":"一起点亮  ")+a.contributors;
            Picture(aura,Box(cx,yy,774,277),Tint(gold,f*.57f));
            Picture(glass,Box(cx,yy,522,79),Tint(Color.white,f));
            Text(headline,cx,yy-2,42,Tint(gold,f),469,false);
            Text(credit,cx,yy+68,34,Tint(ivory,f),land?800:508);
        }
    }
    // Lay out directly on the output pixel grid, with extra tracking for short CJK labels.
    GUIStyle pixel;
    void ClearType(string label,float x,float y,float size,Color ink,float spacing=0){
        if(pixel==null){
            pixel=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter,
                fontStyle=FontStyle.Bold,wordWrap=false,richText=false,padding=new RectOffset(),margin=new RectOffset()};
            pixel.normal.textColor=Color.white;
        }
        var matrix=GUI.matrix;GUI.matrix=Matrix4x4.identity;
        pixel.fontSize=RoundToInt(size*unit);
        GUI.color=ink;
        float cx=Round(x*unit),cy=Round(y*unit);
        if(spacing>0&&!en){
            float step=Round((size+spacing)*unit);
            for(int i=0;i<label.Length;i++){
                float mid=Round(cx+(i-(label.Length-1)*.5f)*step);
                GUI.Label(Box(mid,cy,pixel.fontSize*2,2*pixel.fontSize),label[i].ToString(),pixel);
            }
        }else GUI.Label(Box(cx,cy,Round(500*unit)*2,2*pixel.fontSize),label,pixel);
        GUI.color=Color.white;GUI.matrix=matrix;
    }
    readonly Texture2D heart=Tex(96,96,(x,y)=>{
        x=(x-.5f)*2.45f;y=(y-.44f)*2.45f;
        float d=x*x+y*y-1;
        float h=x*x*y*y*y-d*d*d;
        float light=.4f+.54f*Clamp01(.49f+y*.48f)+.36f*Exp(-18*((x+.48f)*(x+.48f)+(y-.61f)*(y-.61f)));
        return Tint(Color.white*light,Clamp01(h*170+.5f));
    });
    static readonly int[] giftOrder={1,4,5,0,6,2};
    static readonly string[] giftHint={"让他失重飘起","卷他上天","把他弹个四脚朝天","","送他上天翻跟头","冻成冰再炸开","把他炸飞"};
    static readonly string[] giftHelp={"make Santa float","whirl him away","watch Santa tumble","","launch Santa","freeze Santa","blast Santa away"};
    // A single open plaque. Its dividers taper to zero before the rounded rim.
    readonly Texture2D guide=Tex(800,192,(x,y)=>{
        float u=Abs(x-.5f)*800,v=Abs(y-.5f)*192;
        float edge=34-new Vector2(Max(0,u-360),Max(0,v-56)).magnitude;
        float sheen=.48f+.25f*Sin(x*18+y*3)+.25f*Cos(x*41-y*3);
        Color rim=Color.Lerp(new Color(.67f,.33f,.08f),new Color(1,.93f,.62f),sheen);
        if(edge<0)return Tint(navy,.91f*Exp(edge*.5f));
        if(edge<2.6f)return Tint(rim,1);
        if(edge<4.5f)return Tint(navy,.91f);
        if(edge<5.7f)return Tint(rim,.55f);
        if(Abs(v-29)<1.25f)return Tint(rim,.72f*Clamp01((380-u)*.018f));
        return Tint(navy,.36f+.30f*Exp(-(edge-5.7f)*.13f));
    });
    void PromptRow(float x,float y,string label,float size,Color ink,float width=726){
        if(pixel==null)ClearType("",x,y,size,ink);
        pixel.fontSize=Max(1,RoundToInt(size*unit));
        var c=new GUIContent(label);
        while(pixel.fontSize>10&&pixel.CalcSize(c).x>width*unit)pixel.fontSize--;
        float real=pixel.fontSize/unit;
        
        ClearType(label,x,y+2.5f,real,Tint(navy,1));
        ClearType(label,x,y,real,ink);
    }
    void Prompt(float cx,bool danger,bool saved,float fillRate,int activeCmd,int activeGift){
        var act=activeCmd>=0?WinterAct.Get(activeCmd):WinterAct.Acts[FloorToInt(clock/3.6f)%WinterAct.Acts.Length];
        string msg=saved?(en?"Santa is safe!":"救援成功，圣诞老人已脱险"):danger?(en?"Chat “SAVE” to rescue Santa":"弹幕输入“救援”，让圣诞老人脱险"):en?"Chat “"+act.en+"” "+act.help:"弹幕输入“"+act.cn+"”，"+act.hint;
        bool full=Award!=null&&Award.tier>1&&fillRate<.001f;
        string count=(full?Applause.Group:RoundToInt(Applause.Group*fillRate))+"/"+Applause.Group;
        string likes=en?"5 likes · Gift   |   50 likes · Parade ("+count+")":"每人集5赞开礼盒  |  全场集50赞送礼物雨（"+count+"）";
        int k=activeGift>=0?activeGift:giftOrder[FloorToInt(clock/4.1f)%giftOrder.Length];
        string gift=en?"Send “"+giftEN[k]+"” to "+giftHelp[k]:"送礼“"+gifts[k]+"”，"+giftHint[k];
        const float y=1700;
        Picture(guide,Box(cx,y,800,192),Color.white);
        Stamp(flare,cx-335,y-88,38,Tint(ivory,.8f));
        Stamp(heart,cx-348,y-54,39,navy);
        Stamp(heart,cx-348,y-57,38,new Color(1,.31f,.38f));
        PromptRow(cx+22,y-59,likes,34,full?gold:ivory,656);
        PromptRow(cx,y,msg,36,saved?Mint:ivory);
        PromptRow(cx,y+58,gift,35,new Color(1,.87f,.54f));
    }
    readonly Texture2D jewel=Resources.Load<Texture2D>("CrownGold3D");
    readonly Texture2D[] frames={Resources.Load<Texture2D>("MedalFrameGold3D"),Resources.Load<Texture2D>("MedalFrameSilver3D"),Resources.Load<Texture2D>("MedalFrameBronze3D")};
    readonly Texture2D[] enamel=new Texture2D[3];
    Texture2D Enamel(int k){
        if(enamel[k]!=null)return enamel[k];
        return enamel[k]=Tex(520,144,(x,y)=>{
            float d=.495f-new Vector2(Max(0,Abs(x-.5f)*3.61f-1.29f),y-.5f).magnitude;
            float v=Clamp01(d/.095f);
            Color c=Color.Lerp(new Color(.018f,.033f,.084f),new Color(.09f,.15f,.24f),y*y);
            c+=alloy[k]*(.09f+.14f*SmoothStep(0,1,(y-.54f)*19)+.18f*Exp(-220*(y-.83f)*(y-.83f)));
            if(d<.089f)c=alloy[k]*(.35f+.35f*y+.52f*Sin(v*PI)+.25f*Cos(x*19+y*4))+Color.white*.53f*Exp(-150*(v-.52f)*(v-.52f));
            return Tint(c,Clamp01(d*144));
        });
    }
    GUIStyle rank;
    void Rank(int k,float x,float y){
        if(rank==null){rank=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,font=Font.CreateDynamicFontFromOSFont(new[]{"Avenir Next","Helvetica Neue","Arial"},42),fontStyle=FontStyle.Bold,richText=false,padding=new RectOffset()};rank.normal.textColor=Color.white;}
        var old=GUI.matrix;GUI.matrix=Matrix4x4.identity;rank.fontSize=Max(10,RoundToInt(21*unit));
        var rect=Box(Round(x*unit),Round(y*unit)+1,132*unit,54*unit);
        GUI.color=Color.black;GUI.Label(rect,"TOP "+(k+1),rank);rect.y-=1;
        GUI.color=Color.Lerp(alloy[k],Color.white,.42f);GUI.Label(rect,"TOP "+(k+1),rank);
        GUI.color=Color.white;GUI.matrix=old;
    }
    void Podium(float cx,float lift){
        float gap=land?350:296;
        for(int k=2;k>=0;k--){
            float x=cx+(k==0?0:k==1?-gap:gap),y=k==0?140:171,d=k==0?202:168;
            Color metal=alloy[k];
            var e=k<board.Count?board[k]:null;
            Stamp(aura,x,y,d*2.35f,Tint(metal,.77f));
            Stamp(blank,x+3,y+8,d*.86f,navy);
            
            Texture tex=e==null?blank:e.image!=null?e.image:e.icon>=0?portraits[e.icon]:blank;
            Stamp(tex,x,y,d*.68f,Color.white);Stamp(frames[k],x,y,d,Color.white);
            if(tex==blank)Text(e==null?"?":System.Globalization.StringInfo.GetNextTextElement(e.name),x,y,d*.42f,metal,d*.66f);
            Stamp(flare,x+d*.33f,y-d*.32f,67,ivory);
            float rx=x-(k==0?119:94),ry=y-(k==0?43:51);
            Picture(Enamel(k),Box(rx,ry+4,110,43),navy);
            Picture(Enamel(k),Box(rx,ry,110,43),Color.white);
            Rank(k,cx+.8f*(rx-cx),96+.8f*ry-lift);
            float py=k==0?238:259; Picture(Enamel(k),Box(x,py+6,263,74),navy);
            Picture(Enamel(k),Box(x,py,263,74),Color.white);
            Text(e==null?(en?"Join in":"等你上榜"):"@"+e.name,x,py-1,35,ivory,239,false);

        }
        float q=Clamp01((clock-crownAt)*2.1f);
        Picture(jewel,Box(cx+gap*crownFrom*(1-q),58+78*(1-q)-39*Sin(q*PI),94,82),Color.white);

        
    }
    public void CloseUp(string text,bool en,bool clean,bool side=false,bool hands=false){
        float k=Screen.height/1920f;
        var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(k,k,1));
        float center=Screen.width/(2*k);
        if(!clean)Picture(fade,new Rect(0,1570,2*center,350),Color.white);
        if(!clean){
            Text(text,center,1722,63,gold);
            Text(hands?(en?"G  Gestures    J  Hands    R  Back":"G  手势演示    J  手部特写    R  返回"):side?(en?"Elbow angle     V  Front":"肘部角度     V  返回正面"):(en?"P  Expressions     F  Close-up":"P  表情演示     F  切换特写"),center,1834,35,ivory);
        }
        if(!clean)Text(Stage.Version,2*center-96,1860,31,gold,170);GUI.matrix=old;
    }
    public int Pick(Vector3 mouse){
        if(unit<=0)return -1;
        var point=new Vector2(mouse.x/unit,(Screen.height-mouse.y)/unit);
        for(int i=0;i<hits.Length;i++)if(hits[i].Contains(point))return i;return -1;
    }
    public void Show(float t,bool clean,bool eng,bool demo,int title,Visitor[] slots,float[] life,float assist,bool live,bool feed,bool muted,float fps,int paneActor,float podiumLift){
        en=eng;clock=t;
        unit=Screen.height/1920f; w=Screen.width/unit;land=w>1920;
        Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(unit,unit,1));
        float cx=w*.5f;
        if(paneActor>=0){
            foreach(var v in slots)if(v!=null&&v.type=="chat"&&v.effect==paneActor){
                VisitorBadge(v,0);
                break;
            }
            GUI.matrix=old;
            return;
        }
        if(podiumLift<1){
            GUIUtility.ScaleAroundPivot(new Vector2(.8f,.8f),new Vector2(cx,480));
            float shift=421*podiumLift;
            GUI.matrix*=Matrix4x4.Translate(Vector3.down*(shift/.8f));
            Podium(cx,shift);
        }
        GUI.matrix=Matrix4x4.Scale(new Vector3(unit,unit,1));
        float latest=t-4.6f;int activeCmd=-1,activeGift=-1;float sent=t-9;
        for(int i=0;i<3;i++)if(slots[i]!=null){
            var v=slots[i];VisitorBadge(v,i);
            if(v.type=="gift"&&v.effect!=3&&v.start>=sent){sent=v.start;activeGift=v.effect;}
            if(v.type=="chat"&&v.start>=latest&&v.effect>=0&&t-v.start<=WinterAct.Get(v.effect).length){
                activeCmd=v.effect;latest=v.start;
            }
        }
        
        Thanks(cx);
        bool trouble=life[0]+life[1]+life[2]+life[4]+life[5]+life[6]>.01f;

        if(!clean)Prompt(cx,trouble,life[3]>.01f,assist,activeCmd,activeGift);
        GUI.matrix=old;
    }
}
}
