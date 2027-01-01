using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Hud {
    readonly Texture2D titles,medal,plate,flare,aura,hairline,fade,button,blank,bar,fill;
    readonly Texture2D[] portraits=new Texture2D[4];
    static readonly string[] gifts={"重力反转","暴雪龙卷","连弹摔坐","救援 · 恢复正常","烟花冲天","冰封炸裂","陨石重击","火山爆发","黑洞吞噬","冰火交锋","巨人降临","宇宙冲击波","机甲觉醒","方块散架"},
        giftEN={"Zero gravity","Blizzard","Tumble","SAVE · Reset","Fireworks","Ice burst","Meteor","Volcano","Black hole","Fire and ice","Giant","Cosmic pulse","Power armor","Pixel scatter"};
    readonly Rect[] hits=new Rect[5];
    readonly Font font;
    GUIStyle style;
    float w,unit,clock;bool en,land;
    static readonly Color ivory=new Color(1,.975f,.88f),gold=new Color(1,.84f,.41f),navy=new Color(.012f,.031f,.106f,.94f);
    static readonly string[] zn={"失重","龙卷","弹跳","救援"},us={"Float","Twister","Bounce","Rescue"};
    public Hud(){
        titles=Resources.Load<Texture2D>("Headlines");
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
    float LabelWidth(string text,float size){
        if(style==null){
            style=new GUIStyle(GUI.skin.label){font=font,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=false,richText=false,clipping=TextClipping.Clip,padding=new RectOffset(),margin=new RectOffset()};
            style.normal.textColor=Color.white;
        }
        style.fontSize=RoundToInt(size);
        return style.CalcSize(new GUIContent(text)).x;
    }
    void Text(string text,float x,float y,float size,Color color,float max=850,bool outline=true){
        float measured=LabelWidth(text,size);
        var label=new GUIContent(text);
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
        if(!wide&&((actor.type=="gift"&&(actor.effect<2||actor.effect>=7))||(actor.type=="chat"&&actor.effect==36))){
            y=1340+6*Sin(2*t);
            x=i==1?.847f:.153f;
        }
        return new Vector2(x,y/1920);
    }
    public bool GroupOpening;
    void VisitorBadge(Visitor v,int i,int column,int columns){
        float age=clock-v.start;
        float alpha=(v.steadyTag?1:Clamp01(age*6))*Clamp01((v.ShowFor-age)*3.4f);
        if(v.type=="like"&&(string.IsNullOrEmpty(v.name)||v.spell=="group5"||v.combo&&GroupOpening))return;
        if(Locked&&v.type!="gift")return;
        if(Award!=null&&(v.type=="like"||Award.tier>1))return;
        if(v.type!="like"){
            if(v.type=="gift")alpha*=Clamp01((3.25f-age)*3.8f);
            if(alpha>.002f)ActionTag(v,column,columns,alpha);
            return;
        }
        if(alpha<.002f)return;
        Vector2 seat=Seat(i,land,clock,v);
        float x=seat.x*w,y=seat.y*1920-28*(1-alpha);
        
        float f=(land?1.16f:1)*(.87f+.13f*alpha+.096f*Sin(age*16)*Exp(-age*6));
        float d=(v.combo?169:139)*f;bool lunar=Theme=="moon";Color c=Tint(lunar?iceBeam:new Color(1,.35f,.29f),alpha);
        Color clear=Tint(Color.white,alpha);
        Stamp(aura,x,y,d*2.05f,Tint(c,.76f*alpha));Stamp(lunar?Hatch():Rim(0),x,y,d,lunar?c:clear);
        Texture tex=v.photo!=null?v.photo:v.icon>=0&&v.icon<4?portraits[v.icon]:blank;
        Stamp(tex,x,y,d*(lunar?.765f:.836f),clear);
        var label=string.IsNullOrEmpty(v.name)?(en?"Crowd":"全场"):v.name;
        if(tex==blank)Text(System.Globalization.StringInfo.GetNextTextElement(label),x,y,d*.39f,Tint(ivory,alpha),d*.67f);
        Stamp(flare,x-.33f*d,y-.29f*d,d*(.59f+.13f*Sin(clock*5+i)),Tint(ivory,alpha));
        Stamp(heart,x+.37f*d,y+.19f*d,49*f,new Color(1,.28f,.41f,alpha));
        float width=Min(298,Max(191,65+label.Length*22))*f;
        Picture(lunar?FlightPanel():plate,Box(x,y+d*.56f,width,60*f),clear);
        Text(string.IsNullOrEmpty(v.name)?label:"@"+label,x,y+d*.56f-1,36*f,Tint(ivory,alpha),width-24,false);
        {
            bool earned=v.combo&&v.personal==0;
            float row=y+d*.56f+54*f;
            var edge=earned?gold:new Color(1,.46f,.55f);
            if(lunar)Picture(FlightPanel(),Box(x,row-3*f,234*f,57*f),clear);
            else{
                Picture(plate,Box(x,row,236*f,60*f),Tint(navy,alpha));
                Picture(button,Box(x,row-3*f,232*f,56*f),Tint(earned?gold:Color.white,alpha));
            }
            int total=earned?Applause.Personal:v.personal;
            int prior=(v.personal+Applause.Personal-v.count%Applause.Personal)%Applause.Personal;
            float swap=SmoothStep(0,1,(age-.14f)/.19f);
            float pop=Sin(PI*Clamp01((age-.19f)/.31f));
            Stamp(heart,x-78*f,row-2*f,36*f,Tint(edge,alpha));
            string hint=earned&&age>.55f?(lunar?(en?"Gift ready!":"礼盒到啦"):(en?"Gift ready!":"礼盒到啦")):(en?"Likes ":"已集 ")+total+(en?"":" 赞");
            if(swap<1)Text((en?"Likes ":"已集 ")+prior+(en?"":" 赞"),x+19*f,row+(-3-27*swap)*f,32*f,Tint(ivory,alpha*(1-swap)),156*f,false);
            Text(hint,x+19*f,row+(-3+24*(1-swap)-6*pop)*f,(32+9*pop)*f,Tint(Color.Lerp(ivory,gold,pop),alpha*swap),162*f,false);
            if(pop>0)Text("+"+v.count,x+107*f,row-(22+33*swap)*f,32*f,Tint(gold,pop*alpha),80*f,false);
            return;
        }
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
    void Relief(string label,float x,float y,float size,Color metal,float width){
        Text(label,x,y+3,size,navy,width,false);
        Text(label,x,y,size,metal,width,false);
    }
    public Applause.Reward Award;
    public float Age;
    public bool Locked,Cinema;
    public float Wash;
    void Medallion(Applause.Reward a,float x,float y,float d,float width,float alpha){
        if(alpha<.01f)return;
        float shimmer=.74f+.18f*Sin(clock*5+x)+.08f*Min(4,a.votes);
        Color light=Tint(Color.white,alpha);
        Stamp(aura,x,y,d*2.5f,Tint(gold,alpha*shimmer*.63f));
        Stamp(medal,x,y,d,light);
        Texture tex=a.photo!=null?a.photo:a.icon>=0&&a.icon<portraits.Length?portraits[a.icon]:blank;
        Stamp(tex,x,y,d*.83f,light);
        if(tex==blank&&!string.IsNullOrEmpty(a.name))
            Text(System.Globalization.StringInfo.GetNextTextElement(a.name),x,y,d*.37f,Tint(ivory,alpha),d*.72f);
        Stamp(flare,x+d*.335f,y-d*.31f,d*.55f,Tint(ivory,alpha*shimmer));
        Picture(plate,Box(x,y+d*.61f,width,d*.46f),light);
        Text("@"+a.name,x,y+d*.61f,d*.32f,Tint(ivory,alpha),width-17,false);
    }
    void Thanks(float cx){
        var a=Award;
        if(a==null)return;
        float f=Clamp01(Age*5)*Clamp01((a.Duration-Age)*4);
        if(Theme=="moon"){MissionThanks(a,cx,f);return;}
        if(a.tier==1){
            if(a.Count==1){
                Medallion(a,cx,295-40*f,138,323,f);
                Text(en?"5 likes · A gift for you!":"集满 5 赞，礼物送给你！",cx,402,46,Tint(gold,f),610);
            }else{
                Text(en?"Gifts for everyone!":"集满 5 赞，一起开礼盒！",cx,406,53,Tint(gold,f),742);
                for(int j=0;j<a.Count;j++){
                    var seat=Plaza.FanSeat(j,a.Count);
                    float u=SmoothStep(0,1,(Age-.23f-j*.105f)/.43f);
                    Medallion(a.At(j),w*seat.x,1920*seat.y+145-23*u,98,Min(196,w*.177f),f*u);
                }
            }
            return;
        }
        if(a.supporters?.Length>0)Parade(a.supporters,f);
        float tree=a.supporters?.Length==Applause.Group
            ?SmoothStep(0,1,(Age-Applause.Gala+TreeSpan+.16f)/.28f):0;
        Text(en?"50 likes · Gift parade":"全场 50 赞 · 圣诞礼物雨",cx,129-63*tree,51-8*tree,Tint(gold,f),805);
        if(tree>0)Text(en?"Thank you for lighting up the tree!":"谢谢你们一起点亮圣诞树！",cx,139,54,Tint(ivory,f*tree),927);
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
    static readonly int[] giftOrder={1,11,7,4,8,12,5,9,0,10,13,6,2};
    static readonly string[] giftHint={"让他失重飘起","卷他上天","把他弹个四脚朝天","","送他上天翻跟头","冻成冰再炸开","把他炸飞","让他躲避火山弹","把他吸进黑洞","让冰火左右夹击","看看谁踩扁了他","让星核爆发掀翻广场","礼盒变身重装战甲","把他变成一地小方块"};
    static readonly string[] giftHelp={"make Santa float","whirl him away","watch Santa tumble","","launch Santa","freeze Santa","blast Santa away","dodge lava bombs","pull Santa in","freeze and scorch him","summon a giant Santa","unleash a starburst","suit Santa up","take Santa apart"};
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
        string msg=saved?(en?"Santa is safe!":"救援成功，圣诞老人已脱险"):danger?(en?"Gift in progress · Likes still count":"专属礼物展示中，点赞照常累计"):en?"Chat “"+act.en+"” "+act.help:"弹幕输入“"+act.cn+"”，"+act.hint;
        bool full=Award!=null&&Award.tier>1;
        string count=(full?Applause.Group:RoundToInt(Applause.Group*fillRate))+"/"+Applause.Group;
        string likes=en?"5 likes · Gift   |   50 likes · Parade ("+count+")":"每人集5赞开礼盒  |  全场集50赞送礼物雨（"+count+"）";
        int k=activeGift>=0?activeGift:giftOrder[FloorToInt(clock/4.1f)%giftOrder.Length];
        if(Theme=="moon"){LunarGuidance(cx,activeCmd>=0?activeCmd:LunarCue.Suggest(clock,false),activeGift>=0?activeGift:LunarCue.Suggest(clock,true),saved,danger,fillRate,full,count);return;}
        string gift=en?"Send “"+giftEN[k]+"” to "+giftHelp[k]:"送礼“"+gifts[k]+"”，"+(k==11&&Theme!="plaza"?"让星核爆发震撼全场":giftHint[k]);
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
    Vector3 gripPoint;
    float gripWeight,gripAngle,release,recoil;
    public void Hang(Vector3 target,float weight,float angle,float after){
        gripPoint=target;gripWeight=weight;
        gripAngle=Clamp(DeltaAngle(0,angle*2)*.5f,-14,14)*weight;
        // The sign springs above the hat while he vaults through its old
        // position, then settles back to its rest height on the descent.
        recoil=SmoothStep(0,1,after/.157f)*SmoothStep(1,0,(after-.32f)/.17f);
        release=after>0&&after<.88f?Sin(after*18)*Exp(-4*after):0;
    }
    public readonly Vector3[] bubble=new Vector3[3];
    void Podium(float cx,float lift){
        float gap=(land?350:296)+72*Max(gripWeight,recoil);
        for(int k=2;k>=0;k--){
            float x=cx+(k==0?0:k==1?-gap:gap),y=k==0?140:171,d=k==0?202:168;
            var saved=GUI.matrix;
            bool lunar=Theme=="moon";
            var force=lunar?LunarMotion(k):bubble[k]+PlaqueMotion(k);
            if(Theme=="plaza"&&springAge>=0)force+=PlazaArc.Knock(springAge,k);
            if(!lunar&&k==0&&(gripWeight>0||recoil>0))force*=1-Max(gripWeight,recoil);
            if(force.sqrMagnitude>.001f){
                var pivot=new Vector3(x,y,0);
                GUI.matrix*=Matrix4x4.TRS(pivot+new Vector3(force.x,-force.y,0),Quaternion.Euler(0,0,force.z),Vector3.one)*Matrix4x4.Translate(-pivot);
            }
            if(!lunar&&k==0&&(gripWeight>0||release!=0)){
                // Inverse of the podium's 80% scale about (cx,480).
                // Rotate the medal, crown, nameplate and rank around the grip.
                Vector3 anchor=new Vector3(cx,275,0);
                var pos=new Vector3(cx+(gripPoint.x-.5f)*w/.8f,((1-gripPoint.y)*1920-96)/.8f,0);
                var grip=Vector3.Lerp(anchor,pos,gripWeight);
                grip.y-=28*release+249*recoil;
                float size=1+.26f*gripWeight-.48f*recoil;
                GUI.matrix*=Matrix4x4.TRS(grip,Quaternion.Euler(0,0,gripAngle+6*release),new Vector3(size,size,1))
                    *Matrix4x4.Translate(-anchor);
            }
            if(lunar){LunarBoard(k,x,y,d,Color.white);GUI.matrix=saved;continue;}
            Color metal=alloy[k];
            var e=k<board.Count?board[k]:null;
            var enamel=PlaqueFinish(k,x,y,d);
            Stamp(aura,x,y,d*2.35f,Tint(metal,.77f*enamel.r));
            Stamp(blank,x+3,y+8,d*.86f,navy);
            
            Texture tex=e==null?blank:e.image!=null?e.image:e.icon>=0?portraits[e.icon]:blank;
            Stamp(tex,x,y,d*.68f,Color.white);Stamp(frames[k],x,y,d,enamel);
            if(tex==blank)Text(e==null?"?":System.Globalization.StringInfo.GetNextTextElement(e.name),x,y,d*.42f,metal,d*.66f);
            Stamp(flare,x+d*.33f,y-d*.32f,67,ivory);
            float rx=x-(k==0?119:94),ry=y-(k==0?43:51);
            Picture(Enamel(k),Box(rx,ry+4,110,43),navy);
            Picture(Enamel(k),Box(rx,ry,110,43),enamel);
            if(force.sqrMagnitude>.001f||k==0&&(gripWeight>0||release!=0))Text("TOP "+(k+1),rx,ry,27,metal,104,false);
            else Rank(k,cx+.8f*(rx-cx),96+.8f*ry-lift);
            float py=k==0?238:259; Picture(Enamel(k),Box(x,py+6,263,74),navy);
            Picture(Enamel(k),Box(x,py,263,74),enamel);
            Text(e==null?(en?"Join in":"等你上榜"):"@"+e.name,x,py-1,35,ivory,239,false);
            if(k==0){
                float q=Clamp01((clock-crownAt)*2.1f);
                // The tilt is painted into the crown. Level its lower band
                // around the contact point, inside the moving medal frame.
                var anchor=new Vector3(cx+gap*crownFrom*(1-q),48+78*(1-q)-39*Sin(q*PI),0);
                var beforeCrown=GUI.matrix;
                GUI.matrix*=Matrix4x4.TRS(anchor,Quaternion.Euler(0,0,16.3f),Vector3.one);
                Picture(jewel,Box(0,0,102,89),enamel);
                GUI.matrix=beforeCrown;
            }
            PlaqueContact(k,x,y,d);
            GUI.matrix=saved;

        }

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
    sealed class Notice {
        public Visitor source;public string words;public Texture2D portrait;public float until;public Visitor eventInfo;public int ahead;public string theme;public bool english;
    }
    readonly System.Collections.Generic.List<Notice> notices=new System.Collections.Generic.List<Notice>();
    void RemoveNotice(int i){
        if(notices[i].portrait!=null)Object.Destroy(notices[i].portrait);
        notices.RemoveAt(i);
    }
    public void Dismiss(Visitor v){
        for(int i=notices.Count-1;i>=0;i--)if(v==null||notices[i].source==v)RemoveNotice(i);
    }
    public void RewardStarted(Applause.Reward a){
        for(int i=notices.Count-1;i>=0;i--){
            var v=notices[i].source;
            if(v.type!="like")continue;
            if(v.team){if(a.tier==2)RemoveNotice(i);continue;}
            if(a.tier==1)for(int k=0;k<a.Count;k++)if(v.name==a.At(k).name){RemoveNotice(i);break;}
        }
    }
    const float NoticeDuration=3.35f;
    string QueueLabel(Visitor v,int ahead){
        bool gift=v.type=="gift";
        string act=gift?(en?giftEN:gifts)[v.effect]:v.type=="like"?(v.team?(en?"50 likes":"全场助力"):(en?"5 likes":"五赞礼物")):(en?WinterAct.Get(v.effect).en:WinterAct.Get(v.effect).cn);
        if(Theme=="moon"){
            if(gift)act=LunarCue.Gift(v.effect,en);
            else if(v.type=="like")act=v.team?(en?"Light up Earth":"点亮地球"):(en?"Moon gift":"月球礼盒");
            else if(v.effect>=0)act=LunarCue.Chat(v.effect,en);
        }
        string status=ahead<=0?(en?"Up next":"即将播放"):(en?"Queued":"已排队");
        string words=status+"  "+v.name+(en?"  ":"的")+act;
        if(gift&&ahead>0)words+=en?"  ("+ahead+" ahead)":"  前面还有"+ahead+"份";
        return words;
    }
    public void Waiting(Visitor v,float now,int ahead,Visitor owner=null){
        if(v.type=="gift")return;
        if(Theme=="plaza"&&v.type=="chat"&&owner!=null){
            for(int i=notices.Count-1;i>=0;i--)
                if(notices[i].source==owner&&notices[i].eventInfo.name==v.name)RemoveNotice(i);
        }
        if(notices.Count>=3)RemoveNotice(0);
        var copy=new Visitor{avatar=v.avatar};
        Stage.DecodePortrait(copy);
        notices.Add(new Notice{source=owner??v,words=QueueLabel(v,ahead),portrait=copy.photo,eventInfo=v,ahead=ahead,theme=Theme,english=en,until=now+NoticeDuration});
    }
    void ShowWaiting(float cx){
        for(int i=notices.Count-1;i>=0;i--)if(clock>=notices[i].until)RemoveNotice(i);
        DrawQueue();
        int row=0;
        foreach(var note in notices){
            if(note.theme!=Theme||note.english!=en){
                note.words=QueueLabel(note.eventInfo,note.ahead);
                note.theme=Theme;note.english=en;
            }
            float left=note.until-clock,f=Clamp01(left*4)*Clamp01((NoticeDuration-left)*10);
            float y=(HasQueue?1443:1762)-80*(notices.Count-1-row++)+12*(1-f);
            float width=Min(w*.92f,LabelWidth(note.words,37)+115);
            Picture(backing,Box(cx,y,width,77),Tint(Color.white,Theme=="moon"?.63f*f:f));
            int id=note.source.icon;
            float x=cx-width*.5f+42;
            Stamp(note.portrait!=null?note.portrait:id>=0&&id<portraits.Length?portraits[id]:topper,x,y,59,Tint(Color.white,f));
            Text(note.words,cx+32,y,37,Tint(ivory,f),width-95);
        }
    }
    public void Show(float t,bool clean,bool eng,bool demo,int title,Visitor[] slots,float[] life,float assist,bool live,bool feed,bool muted,float fps,int paneActor,float podiumLift){
        en=eng;clock=t;
        unit=Screen.height/1920f; w=Screen.width/unit;land=w>1920;
        Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(unit,unit,1));
        float cx=w*.5f;
        if(paneActor>=0){
            if(Wash>0)Picture(Texture2D.whiteTexture,new Rect(0,0,w,1920),Tint(ivory,Wash));
            ShowWaiting(cx);GUI.matrix=old;return;
        }
        if(!Cinema&&podiumLift<1){
            GUIUtility.ScaleAroundPivot(new Vector2(.8f,.8f),new Vector2(cx,480));
            float shift=421*podiumLift;
            GUI.matrix*=Matrix4x4.Translate(Vector3.down*(shift/.8f));
            Podium(cx,shift);
        }
        GUI.matrix=Matrix4x4.Scale(new Vector3(unit,unit,1));

        float latest=t-4.6f;int activeCmd=-1,activeGift=-1;float sent=t-9;
        int columns=0,column=0;
        foreach(var item in slots)if(item!=null&&item.type!="like"&&(!Locked||item.type=="gift"))columns++;
        for(int i=0;i<3;i++)if(slots[i]!=null){
            var v=slots[i];VisitorBadge(v,i,column,columns);
            if(v.type!="like"&&(!Locked||v.type=="gift"))column++;
            if(v.type=="gift"&&v.effect!=3&&v.start>=sent){sent=v.start;activeGift=v.effect;}
            if(v.type=="chat"&&v.start>=latest&&v.effect>=0&&t-v.start<=(Theme=="moon"?v.ShowFor:WinterAct.Get(v.effect).length)){
                activeCmd=v.effect;latest=v.start;
            }
        }
        
        Thanks(cx);
        bool trouble=Theme=="moon"&&Locked;
        for(int i=0;i<life.Length;i++)if(i!=3&&life[i]>.01f)trouble=true;

        bool tree=Award?.supporters?.Length>0&&Age>=Applause.Gala-TreeSpan;
        if(!Cinema&&!clean&&!tree&&activeCmd!=31&&notices.Count==0&&!HasQueue)Prompt(cx,trouble,life[3]>.01f,assist,activeCmd,activeGift);
        if(Wash>0)Picture(Texture2D.whiteTexture,new Rect(0,0,w,1920),Tint(ivory,Wash));
        ShowWaiting(cx);GUI.matrix=old;
    }
}
}
