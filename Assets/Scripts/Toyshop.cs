using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // Each keepsake has an independent pivot at the bottom of its base. Keep
    // the draw calls per present small by combining all the sewn parts.
    static Mesh WorkshopToy(bool bear) {
        var m=new NoelCraft();
        Color cream=new Color(.995f,.847f,.643f,.25f), cocoa=new Color(.551f,.236f,.073f,.25f);
        Color fur=bear?cocoa:new Color(.946f,.98f,1,.25f);
        Color onyx=new Color(.048f,.02f,.015f,.25f), holly=new Color(.031f,.383f,.236f,.25f);
        Color wool=bear?holly:NoelCraft.ruby;
        void Piece(Color ink,float x,float y,float z,float sx,float sy,float sz,float angle=0){
            var pos=new Vector3(x,y,z);
            var rot=Quaternion.Euler(0,0,angle);
            m.Patch(20,12,ink,(u,v)=>{
                float a=u*PI*2,b=v*PI;
                return pos+rot*new Vector3(sx*Sin(b)*Sin(a),sy*Cos(b),sz*Sin(b)*Cos(a));
            });
        }
        Piece(fur,0,.279f,0,.246f,.287f,.235f);
        Piece(bear?cream:fur,0,.274f,-.075f,.177f,.206f,.183f);
        for(int s=-1;s<=1;s+=2){
            if(bear){
                Piece(fur,.194f*s,.837f,0,.115f,.111f,.074f);
                Piece(cream,.194f*s,.837f,-.044f,.076f,.077f,.042f);
            }
            Piece(fur,.183f*s,.11f,-.126f,.119f,.117f,.135f);
            if(bear)Piece(cream,.183f*s,.109f,-.225f,.081f,.084f,.044f);
        }
        Piece(fur,0,.673f,0,.266f,.245f,.247f);
        Piece(wool,0,.48f,0,.264f,.057f,.243f);
        Piece(wool,.15f,.34f,-.224f,.061f,.16f,.037f,14);
        for(int j=0;j<3;j++)Piece(NoelCraft.gold,.178f-j*.01f,.229f+.035f*j,-.257f,.06f,.011f,.008f,14);
        for(int s=-1;s<=1;s+=2){
            Piece(onyx,.115f*s,.713f,-.224f,.033f,.041f,.027f);
            Piece(Color.white,.115f*s-.008f,.727f,-.248f,.011f,.011f,.007f);
            Piece(new Color(.947f,.34f,.196f,.25f),.166f*s,.632f,-.189f,.049f,.024f,.021f);
        }
        if(bear){
            Piece(cream,0,.606f,-.209f,.128f,.091f,.081f);
            Piece(onyx,0,.645f,-.283f,.052f,.031f,.024f);
            for(int s=-1;s<=1;s+=2)
                m.Pipe(13,.007f,onyx,t=>new Vector3(t*s*.062f,.608f-.022f*Sin(t*PI),-.292f+t*.013f));
        } else {
            m.Patch(16,6,new Color(.998f,.299f,.038f,.25f),(u,v)=>new Vector3(
                .054f*Cos(u*PI*2)*(1-v)+v*.071f,.65f+.05f*Sin(u*PI*2)*(1-v),-.22f-v*.163f));
            for(int j=-2;j<=2;j++)Piece(onyx,.048f*j,.556f+.011f*j*j,-.222f,.012f,.013f,.014f);
            Piece(wool,0,.881f,0,.227f,.156f,.22f);
            Piece(wool,.093f,1,0,.106f,.106f,.106f);
            Piece(cream,0,.826f,0,.249f,.055f,.235f);
            Piece(cream,.185f,1.055f,-.015f,.091f,.091f,.091f);
        }
        return m.Finish(bear?"Velvet bear with a knitted scarf":"Snowman in a bobble hat");
    }

    readonly Clockwork[] toys=new Clockwork[(int)Keepsake.Headphones];
    readonly Clockwork[] parade=new Clockwork[6];
    readonly Transform[] sweets=new Transform[14];
    int soloCursor,teamCursor;
    void StockToys(){
        var satin=Mat("NoelFoil",Color.white);
        for(int i=0;i<toys.Length;i++)toys[i]=new Clockwork((Keepsake)i,festivities,satin);
        for(int i=0;i<parade.Length;i++)parade[i]=new Clockwork((Keepsake)((int)Keepsake.Headphones+i),festivities,satin);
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
    void ChooseToys(int tier){
        foreach(var special in parade)special.root.gameObject.SetActive(false);
        foreach(var toy in toys)toy.root.gameObject.SetActive(false);
        foreach(var sweet in sweets)sweet.gameObject.SetActive(false);
        void Pack(NoelParcel box, Clockwork toy){
            box.surprise=toy;
            box.prize=toy.root;
            toy.root.SetParent(box.root,false);
        }
        // Individual gifts rotate through every design. When milestones coincide
        // no global delivery duplicates the named viewer's keepsake.
        if(tier!=2){
            Pack(favour,toys[soloCursor]);
            soloCursor=(soloCursor+1)%toys.Length;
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
    void RevealToy(NoelParcel item,float elapsed,float height,int variant){
        if(elapsed<=.055f||height<.01f){item.prize.gameObject.SetActive(false);return;}
        item.prize.gameObject.SetActive(true);
        bool single=variant==0;
        int row=Min(variant-1,6-variant);
        float t=elapsed-.055f;
        float enter=SmoothStep(0,1,t/.166f);
        // The rear presents lift on traces of magic, so a nearer lid can never
        // cover a rear toy. Each parcel has a slightly different launch impulse.
        float lift=single?0:row==0?1.267f:row==1?.468f:.034f;
        float flight=single?.444f:.54f+.028f*row;
        float h=single?.69f:.618f+.046f*row;
        float air=Clamp01(t/flight);
        float bounce=h*4*air*(1-air);
        float since=t-flight, squash=0;
        for(int i=0;i<3&&since>=0;i++){
            squash+=Exp(-since*27)*Sin(since*43);
            flight*=.484f;
            h*=.484f*.484f;
            float phase=Clamp01(since/flight);
            bounce+=h*4*phase*(1-phase);
            since-=flight;
        }
        float spring=Sin(t*16)*Exp(-t*3.25f);
        float bob=.032f*Sin(6*t+variant);
        var toy=item.prize;
        float growth=height*enter;
        float rise=SmoothStep(0,1,air*1.61f)*lift;
        float rock=.072f*Sin(7*t)*enter;
        toy.localPosition=new Vector3(rock,.28f+enter*(.261f+bob)+rise+bounce,-.011f-.168f*Sin(PI*air));
        toy.localScale=new Vector3(1-.091f*spring+.135f*squash,1+.18f*spring-.318f*squash,1+.081f*squash)*Max(.001f,growth);
        toy.localRotation=Quaternion.Euler(-6-7*Sin(PI*air),11*Sin(t*7+variant)-6,7*Sin(6*t+variant)+15*spring);
        if(!single){
            // Give each pair a clear, nearly front-facing beat at the sides of
            // the portrait frame. Move in depth too, so the lids cannot clip it.
            float spotlight=GateAt(elapsed-row*.875f,.44f,.72f,1.29f,1.56f);
            if(spotlight>.001f){
                int side=variant<=3?-1:1;
                float depth=4.36f;
                float span=NoelHeight(depth)*Min(.188f,.31f*cam.aspect);
                float offset=Min(.325f,.495f/cam.aspect);
                var target=NoelScreen(.5f+side*offset,.52f+.008f*Sin(t*8),depth);
                toy.position=Vector3.Lerp(toy.position,target,spotlight);
                toy.rotation=Quaternion.Slerp(toy.rotation,Quaternion.Euler(-4,8*Sin(4*t),4*Cos(5*t)),spotlight);
                toy.localScale=Vector3.Lerp(toy.localScale,Vector3.one*(span/item.root.lossyScale.x),spotlight);
                haze.Dot(target+Vector3.up*(span*.46f),span*1.76f,Tint(Amber,.42f*spotlight));
                for(int j=0;j<22;j++){
                    float a=2.4f*j+t*1.72f;
                    var glow=target+span*new Vector3(.61f*Cos(a),.454f+.64f*Sin(a),.26f);
                    stars.Dot(glow,span*.123f,Tint(ivorySpark,spotlight*(.55f+.44f*Sin(a*7))),a);
                }
            }
        }
        item.surprise.Animate(t,this);
        float size=item.root.lossyScale.x;
        var centre=item.root.TransformPoint(new Vector3(0,.592f+rise,-.1f));
        if(rise>.06f){
            // Iridescent gift ribbons spiral up from the open box, fading
            // into points of light at the base of each hovering toy.
            for(int j=0;j<2;j++){
                Vector3 prev=Vector3.zero;
                for(int i=0;i<=25;i++){
                    float q=i/25f, theta=PI*(.49f+q*1.4f+j)+t*5.74f;
                    var pos=item.root.TransformPoint(new Vector3(.236f*Sin(theta),.48f+rise*q,.214f*Cos(theta)));
                    if(i>0)lines.Line(prev,pos,.062f*size,Tint(j==0?Amber:ivorySpark,.73f*Sin(q*PI)));
                    if(i%5==2)sparks.Dot(pos,.052f*size,Tint(ivorySpark,.9f));
                    prev=pos;
                }
            }
        }
        haze.Dot(centre,size*1.73f,Tint(Amber,.62f*Exp(-3*t)+.107f));
        for(int i=0;i<8;i++){
            float a=PI*i*.25f+2*t;
            Vector3 pos=centre+size*new Vector3(.53f*Cos(a),.35f+.58f*Sin(a),-.29f*Cos(3*a));
            stars.Dot(pos,size*.12f,Tint(ivorySpark,enter*Pow(.5f+.5f*Cos(13*t+i),4)),a);
        }
    }
}
}
