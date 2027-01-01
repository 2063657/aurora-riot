using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Hud {
    static readonly Color iceBeam=new Color(.42f,.928f,1),coolWhite=new Color(.934f,.983f,1);
    static readonly Color[] starTint={new Color(.35f,.914f,1),new Color(1,.791f,.361f),
        new Color(.384f,1,.795f),new Color(.795f,.678f,1),new Color(1,.534f,.682f)};
    Texture2D glassTile,missionRing;
    Texture2D FlightPanel(){
        if(glassTile)return glassTile;
        return glassTile=Tex(648,160,(u,v)=>{
            float x=Abs(u-.5f)*648,y=Abs(v-.5f)*160;
            float edge=Min(Min(324-x,80-y),.707f*(379-x-y));
            if(edge<0)return Color.clear;
            Color blue=Color.Lerp(new Color(.009f,.038f,.089f),new Color(.047f,.172f,.245f),v*v);
            blue+=new Color(.005f,.038f,.061f)*Exp(-y*.083f);
            if(edge<2.75f)blue=Color.Lerp(new Color(.092f,.457f,.615f),iceBeam,v);
            if(x>292&&edge<5||y>74&&x<45)blue=coolWhite;
            return Tint(blue,.864f*Clamp01(edge));
        });
    }
    Texture2D Hatch(){
        if(missionRing)return missionRing;
        return missionRing=Tex(236,236,(u,v)=>{
            float x=2*u-1,y=2*v-1,r=Sqrt(x*x+y*y);
            if(r>=1)return Color.clear;
            float a=Atan2(y,x)/(2*PI);
            float shine=.5f+.5f*Sin(2*PI*(3*a+.295f));
            Color color=new Color(.016f,.06f,.139f);
            if(r>=.78f)color=Color.Lerp(new Color(.28f,.42f,.56f),Color.white,shine*shine);
            if(r>.819f&&r<.923f)color=Repeat(a*8+.46f,1)<.865f?Color.white:new Color(.05f,.14f,.21f);
            if(r>.939f)color=Color.Lerp(new Color(.034f,.091f,.196f),Color.white,Repeat(a*48,1)<.35f?.61f:0);
            if(r>.968f)color=Color.white;
            return Tint(color,Clamp01((1-r)*107));
        });
    }
    void LunarBoard(int k,float x,float y,float d,Color enamel){
        var e=k<board.Count?board[k]:null;
        Texture p=e==null?blank:e.image!=null?e.image:e.icon>=0?portraits[e.icon]:blank;
        Color color=k==0?gold:k==1?iceBeam:new Color(.837f,.729f,1);
        Stamp(aura,x,y,d*1.91f,Tint(color,.37f));
        Stamp(Hatch(),x,y,d,color*enamel);
        Stamp(p,x,y,d*.768f,Color.white);
        if(p==blank)Text(e==null?"?":System.Globalization.StringInfo.GetNextTextElement(e.name),x,y,.42f*d,color,.63f*d);
        float rx=x-d*.582f,ry=y-.294f*d;
        Picture(FlightPanel(),Box(rx,ry,117,52),Color.white);
        Text("TOP "+(k+1),rx,ry,29,color,109,false);
        float py=k==0?238:259;
        Picture(FlightPanel(),Box(x,py,265,69),Color.white);
        Text(e==null?(en?"Join in":"等你上榜"):"@"+e.name,x,py,35,coolWhite,239,false);
        float theta=clock*.96f+k*2.094f;
        Stamp(flare,x+.453f*d*Cos(theta),y+.453f*d*Sin(theta),d*.376f,color);
        if(k==0){
            float q=Clamp01((clock-crownAt)*2.1f);
            float sx=x+crownFrom*(1-q)*296,sy=y-96+78*(1-q)-39*Sin(q*PI);
            Stamp(aura,sx,sy,129,Tint(gold,.74f));
            Stamp(topper,sx,sy,69,Color.white);
        }
        float scan=weather.bolt-.14f*(1+Side(k));
        if(scan>=0&&scan<.77f){
            float u=scan/.77f;
            Picture(hairline,Box(x,y+(u-.5f)*d,d*1.46f,17),Tint(Mint,Sin(u*PI)));
        }
    }
    void LunarGuidance(float cx,int chat,int prize,bool saved,bool danger,float rate,bool full,string count){
        string msg=saved?(en?"Back at the lunar base":"已安全返回月球基地"):
            danger?(en?"Mission in progress · Likes still count":"任务进行中，点赞照常累计"):
            (en?"Chat “":"弹幕输入“")+LunarCue.Chat(chat,en)+(en?"” ":"”，")+LunarCue.ChatHint(chat,en);
        string gift=(en?"Send “":"送礼“")+LunarCue.Gift(prize,en)+(en?"” to ":"”，")+LunarCue.GiftHint(prize,en);
        string status=en?"5 likes for a gift    Light up Earth  "+count:"5 赞开礼盒      50 赞点亮地球    "+count;
        if(Award!=null)return;
        const float y=1746;
        float width=Min(w*.956f,934);
        Picture(FlightPanel(),Box(cx,y,width,200),Tint(Color.white,.84f));
        for(int j=-1;j<=1;j+=2){
            Picture(hairline,Box(cx,y+j*26,width*.93f,3),Tint(iceBeam,.69f));
            Picture(hairline,Box(cx,y+j*97,width*.8f,4),Tint(iceBeam,.78f));
        }
        PromptRow(cx,y-53,status,33,iceBeam,Min(w*.89f,742));
        PromptRow(cx,y,msg,37,saved?Mint:coolWhite,Min(w*.92f,841));
        PromptRow(cx,y+51,gift,36,gold,Min(w*.93f,839));
        float bar=Min(w*.52f,505);
        float length=bar*(full?1:Clamp01(rate));
        Picture(hairline,Box(cx,y+85,bar,5),Tint(Ice,.35f));
        if(length>0){
            Picture(Texture2D.whiteTexture,Box(cx-.5f*(bar-length),y+85,length,3),iceBeam);
            Stamp(flare,cx-.5f*bar+length,y+85,22,ivory);
        }
    }
    void Astronaut(Applause.Reward a,float x,float y,float d,Color color,float alpha){
        Texture p=a.photo!=null?a.photo:a.icon>=0&&a.icon<portraits.Length?portraits[a.icon]:blank;
        Stamp(Hatch(),x,y,d,Tint(color,alpha));
        Stamp(p,x,y,d*.76f,Tint(Color.white,alpha));
        if(p==blank&&!string.IsNullOrEmpty(a.name))
            Text(System.Globalization.StringInfo.GetNextTextElement(a.name),x,y,d*.36f,Tint(ivory,alpha),d*.65f,false);
    }
    void MissionThanks(Applause.Reward a,float cx,float f){
        if(a.tier==1){
            int count=a.Count;
            bool solo=count==1;
            string text=solo?(en?"5 likes! Your Moon gift has arrived":"集满 5 赞，月球车给你送礼啦！"):
                (en?"Thank you! Open your Moon gifts":"谢谢大家！一起打开月球礼盒");
            Picture(backing,Box(cx,458,728,86),Tint(Color.white,.74f*f));
            Text(text,cx,457,43,Tint(coolWhite,f),682,false);
            for(int j=0;j<count;j++){
                float u=SmoothStep(0,1,(Age-.421f-.041f*j)/.39f);
                if(u<=0)continue;
                var seat=Plaza.SupplySeat(j,count);
                var person=a.At(j);
                float x=w*seat.x,y=seat.y*1920+(solo?146:94)+34*(1-u);
                float d=(solo?139:107)*(land?1.17f:1),width=solo?325:Min(245,w*.179f);
                Astronaut(person,x,y,d,starTint[j],f*u);
                Picture(backing,Box(x,y+d*.626f,width,53),Tint(Color.white,.88f*f*u));
                Text(person.name,x,y+d*.616f,solo?39:35,Tint(coolWhite,f*u),width-12,false);
            }
            return;
        }
        if(Age>=Applause.Gala-TreeSpan&&a.supporters?.Length>0){
            DrawLunarOrbit(a.supporters,Age-Applause.Gala+TreeSpan,f,cx);
            return;
        }
        if(Age>6.49f&&a.supporters?.Length>0){
            float shade=.496f*SmoothStep(0,1,(Age-6.49f)/.69f);
            Picture(Texture2D.whiteTexture,new Rect(0,0,w,1920),Tint(new Color(.004f,.016f,.081f),shade));
        }
        string phase=Age<2?(en?"50 likes! Powering up":"全场 50 赞！月球基地准备就绪"):Age<5.9f?
            (en?"Sending your light to Earth":"把大家的星光送回地球！"):(en?"Thank you for lighting up Earth!":"谢谢你们，从月球点亮了地球！");
        Picture(backing,Box(cx,153,792,92),Tint(Color.white,f));
        Text(phase,cx,152,46,Tint(iceBeam,f),671);
    }

    void DrawLunarOrbit(Applause.Reward[] guests,float t,float alpha,float cx){
        if(treeGuests!=guests)ArrangeTree(guests);
        int n=guests.Length;
        // Keep the stars anchored. The orbital signal travels between them, never
        // sweeping their labels, so the viewer can read a name even in a full room.
        float dim=alpha*SmoothStep(0,1,t/.32f);
        Picture(Texture2D.whiteTexture,new Rect(0,0,w,1920),Tint(new Color(.004f,.016f,.081f),.496f*alpha));
        Stamp(aura,cx,950,1740,Tint(new Color(.09f,.318f,.518f),.247f*dim));
        bool full=n==Applause.Group;
        int cols=Min(land?10:6,CeilToInt(Sqrt(n*(land?1.91f:.66f))));
        if(full&&!land)cols=5;
        int rows=(n+cols-1)/cols;
        float pitchY=Min(790,1500f/rows);
        float pitchX=Min(Min(w*.958f,land?2630:1150)/cols,pitchY*1.54f);
        float d=Min(Min(.716f*pitchX,pitchY*(full?.638f:.523f)),415);
        Text(en?"50 LIKES    /    LUNAR CREW":"全场 50 赞    月球信号已送达",cx,115,45,Tint(iceBeam,dim),780);
        Text(en?"Thank you for lighting up Earth!":(n>1?"谢谢你们":"谢谢你")+"，从月球点亮了地球！",cx,196,58,Tint(coolWhite,dim),911);
        if(n<=8){
            float size=n==1?447:n<=3?253:n<=5?219:183;
            float rx=Min(w*.327f,493),ry=n<=2?338:484;
            for(int j=0;j<n;j++){
                float elapsed=t-.051f-j*Min(.227f,1.18f/n);
                float rise=SmoothStep(0,1,elapsed/.418f);
                if(rise<=0)continue;
                float theta=(j*PI*2/n-PI*.5f+(n==2?PI*.5f:0))-.74f*(1-rise);
                float x=cx+(n==1?0:rx*Cos(theta))*rise;
                float y=(n==1?885:962)+(n==1?0:ry*Sin(theta))*rise;
                float diameter=size*(rise+.095f*Sin(PI*rise)),f=dim*rise;
                var c=starTint[j%starTint.Length];
                Stamp(aura,x,y,diameter*(2+.19f*Sin(11*t+j)),Tint(c,f*.66f));
                Astronaut(guests[j],x,y,diameter,c,f);
                float spin=elapsed*3.48f;
                Stamp(flare,x+diameter*.487f*Cos(spin),y+diameter*.487f*Sin(spin),diameter*.413f,Tint(ivory,f));
                float line=y+size*.56f+25;
                Text(treeLabels[j],x,line,Min(67,size*.227f),Tint(ivory,f),size*1.42f);
                Text(en?guests[j].votes+" likes":"贡献 "+guests[j].votes+" 赞",x,line+Min(79,size*.311f),Min(54,size*.187f),Tint(gold,f),size*1.36f);
            }
            return;
        }
        float sweep=Clamp01((t-TreeStar)/.73f);
        for(int j=0;j<n;j++){
            int row=j/cols,slot=j%cols,items=Min(cols,n-row*cols);
            float x=cx+pitchX*(slot-(items-1)*.5f),y=1004+pitchY*(row-(rows-1)*.5f);
            float beat=full?TreeFirst+TreeBeat*clipOrder[j]:.193f+Min(.24f,1.24f/n)*j;
            float elapsed=t-beat;
            float enter=Clamp01(1+elapsed/.184f),shine=Envelope(elapsed,-.14f,-.03f,.066f,.25f);
            var tint=starTint[(j+row*2)%starTint.Length];
            if(items>1&&slot<items-1){
                Picture(hairline,Box(x+.5f*pitchX,y,pitchX,6),Tint(iceBeam,dim*.46f));
                if(sweep>0&&sweep<1)Stamp(flare,x+pitchX*sweep,y,38,Tint(ivory,dim*Sin(PI*sweep)));
            }
            Stamp(flare,x,y,27,Tint(tint,dim));
            if(enter<=0)continue;
            float h=Max(0,elapsed);
            float wave=Sin(h*22)*Exp(-h*7);
            float turn=.52f*d*(1-enter);
            float px=x+turn*Sin(2.4f*j),py=y+turn*Cos(2.4f*j)+14*wave;
            float diam=d*(enter+.106f*wave);
            float f=alpha*enter;
            Stamp(aura,px,py,diam*(1.81f+shine),Tint(tint,f*(.28f+.64f*shine)));
            Astronaut(guests[j],px,py,diam,tint,f);
            float a=.95f*h+2.4f*j;
            Stamp(flare,px+.495f*diam*Cos(a),py+.495f*diam*Sin(a),diam*(.16f+.47f*shine),Tint(ivory,f));
            if(enter<.7f)continue;
            float width=Min(pitchX*.937f,d*2.09f);
            float fontSize=Min(54f,full?pitchY*.238f:pitchY*.201f);
            float lineY=y+d*.512f+.48f*fontSize;
            Picture(backing,Box(x,lineY,width,fontSize*1.25f),Tint(Color.white,.71f*f));
            Text(treeLabels[j],x,lineY,fontSize,Tint(coolWhite,f),width-11,false);
            if(!full){
                int votes=guests[j].votes;
                Text(en?votes+" likes":"贡献 "+votes+" 赞",x,lineY+1.11f*fontSize,.88f*fontSize,Tint(gold,f),width-11);
            }
        }
        float halo=Envelope(t,TreeStar-.18f,TreeStar,TreeStar+.15f,TreeStar+.91f);
        if(halo>0){
            Picture(hairline,Box(cx,258,958,17),Tint(iceBeam,halo));
            Stamp(flare,cx,258,168,Tint(ivory,halo));
        }
    }
}
}
