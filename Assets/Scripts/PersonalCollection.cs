using UnityEngine;
using static UnityEngine.Mathf;

namespace Northlight {
sealed partial class Plaza {
    // All surfaces are baked into the same mesh as the article. Front is -Z.
    static class PersonalCollection {
        static readonly Color gold=Mould.gold,cream=Mould.ivory,ink=Mould.black,
            chrome=new Color(.78f,.92f,1,.77f), navy=new Color(.014f,.065f,.158f,.32f),
            rose=new Color(.98f,.23f,.43f,.41f),berry=new Color(.84f,.019f,.087f,.32f),
            teal=new Color(.019f,.61f,.58f,.3f),leather=new Color(.39f,.11f,.036f,.28f),
            caramel=new Color(.76f,.31f,.086f,.29f),blush=new Color(1,.66f,.69f,.37f);

        public static void Make(Mould m,Keepsake type){
            switch(type){
            case Keepsake.Watch: Watch(m);break;
            case Keepsake.Perfume: Perfume(m);break;
            case Keepsake.Sweater: Sweater(m);break;
            case Keepsake.Wallet: Wallet(m);break;
            case Keepsake.Lipstick: Lipstick(m);break;
            case Keepsake.Speaker: Speaker(m);break;
            case Keepsake.Tablet: Tablet(m);break;
            case Keepsake.Handbag: Handbag(m);break;
            case Keepsake.Sunglasses: Sunglasses(m);break;
            case Keepsake.TravelCup: TravelCup(m);break;
            case Keepsake.Scarf: Scarf(m);break;
            case Keepsake.HairDryer: HairDryer(m);break;
            }
        }

        // Sweep a curved rectangular cross-section through a series of
        // (half width, elevation, half depth) profiles for leather and fabric.
        static void Shape(Mould m,Color c,float power,params Vector3[] sections){
            float Curve(float t)=>Sign(t)*Pow(Abs(t),power);
            m.work.Patch(48,sections.Length-1,c,(u,v)=>{
                var p=sections[RoundToInt(v*(sections.Length-1))];
                return new Vector3(p.x*Curve(Cos(2*PI*u)),p.y,p.z*Curve(Sin(2*PI*u)));
            });
        }
        static void Snowflake(Mould m,float x,float y,float z,float r){
            for(int i=0;i<6;i++){
                float a=i*PI/3;
                Vector3 Ray(float p,float q)=>new Vector3(x+r*(p*Cos(a)+q*Sin(a)),y+r*(p*Sin(a)-q*Cos(a)),z);
                m.work.Pipe(2,r*.068f,cream,u=>Ray(u,0));
                for(int s=-1;s<=1;s+=2)
                    m.work.Pipe(2,r*.059f,cream,u=>Ray(.51f+.25f*u,s*.22f*u));
            }
            m.Bead(gold,x,y,z-.004f,r*.185f);
        }

        static void Watch(Mould m){
            for(int s=-1;s<=1;s+=2)for(int i=0;i<5;i++){
                float y=.62f+s*(.252f+.079f*i),z=i*i*.006f;
                m.Block(chrome,0,y,z,.358f-.013f*i,.078f,.091f);
                m.Block(gold,0,y,z-.033f,.151f-.004f*i,.076f,.061f);
            }
            m.Disk(gold,.345f,.62f,0,.057f,.083f,0);
            m.Disk(chrome,0,.62f,0,.337f,.168f,2);
            m.Disk(gold,0,.62f,-.089f,.327f,.067f,2);
            m.Disk(navy,0,.62f,-.123f,.282f,.027f,2);
            for(int i=0;i<12;i++){
                float a=i*PI/6;
                m.Block(i%3==0?gold:cream,.242f*Sin(a),.62f+.242f*Cos(a),-.14f,.021f,i%3==0?.061f:.033f,.014f,-30*i);
            }
            void Hand(float angle,float length,float thickness,float z,Color c){
                float a=angle*Deg2Rad;
                m.Block(c,-.5f*length*Sin(a),.62f+.5f*length*Cos(a),z,thickness,length,.012f,angle);
            }
            Hand(55,.15f,.033f,-.153f,cream);Hand(-60,.205f,.024f,-.165f,cream);
            Hand(-165,.218f,.013f,-.178f,berry);
            m.Bead(gold,0,.62f,-.19f,.029f);
        }

        static void Perfume(Mould m){
            Shape(m,blush,.64f,new Vector3(0,.01f,0),new Vector3(.286f,.01f,.149f),
                new Vector3(.37f,.117f,.217f),new Vector3(.396f,.424f,.231f),
                new Vector3(.344f,.598f,.191f),new Vector3(.14f,.69f,.112f),new Vector3(0,.69f,0));
            m.Oval(rose,0,.33f,-.082f,.337f,.276f,.179f);
            m.Block(gold,0,.323f,-.244f,.376f,.244f,.045f);
            m.Block(cream,0,.323f,-.264f,.342f,.207f,.021f);
            for(int i=0;i<5;i++){
                float a=i*2*PI/5;
                m.Oval(rose,.045f*Sin(a),.324f+.045f*Cos(a),-.28f,.024f,.044f,.012f,-i*72);
            }
            m.Bead(gold,0,.324f,-.29f,.029f);
            m.Disk(gold,0,.742f,0,.146f,.16f);
            m.Lathe(cream,0,.864f,0,.135f,.231f,.11f);
            m.Lathe(blush,0,.949f,0,.231f,.174f,.061f);
            m.Disk(gold,0,.812f,0,.165f,.033f);
            for(int s=-1;s<=1;s+=2){
                m.Oval(berry,.115f*s,.706f,-.141f,.133f,.072f,.049f,23*s);
                m.Block(berry,.09f*s,.631f,-.175f,.073f,.226f,.028f,s*45);
                m.Oval(cream,.312f*s,.447f,-.174f,.021f,.091f,.017f,s*9);
            }
            m.Bead(gold,0,.694f,-.2f,.06f);
        }

        static void Sweater(Mould m){
            Color pine=Mould.holly;
            Shape(m,berry,.48f,new Vector3(0,.04f,0),new Vector3(.291f,.04f,.104f),
                new Vector3(.323f,.126f,.121f),new Vector3(.309f,.293f,.126f),new Vector3(.326f,.559f,.134f),
                new Vector3(.282f,.69f,.106f),new Vector3(.148f,.744f,.09f),new Vector3(0,.744f,0));
            m.Block(pine,0,.071f,0,.607f,.092f,.221f);
            for(int i=-8;i<=8;i++)m.Block(teal,.032f*i,.071f,-.109f,.009f,.069f,.009f);
            for(int s=-1;s<=1;s+=2){
                Vector3 Sleeve(float t)=>new Vector3(s*(.253f+.278f*t),.601f-.424f*t,.014f*Sin(t*PI));
                m.work.Pipe(16,.108f,berry,Sleeve);
                m.Bead(berry,s*.253f,.601f,0,.108f);
                m.work.Pipe(3,.113f,cream,t=>Sleeve(.644f+.106f*t));
                m.work.Pipe(3,.108f,pine,t=>Sleeve(.776f+.221f*t));
                m.Oval(pine,s*.531f,.177f,0,.108f,.021f,.11f,s*33);
                Snowflake(m,.206f*s,.381f,-.13f,.059f);
            }
            m.Oval(pine,0,.73f,0,.171f,.079f,.119f);
            m.Oval(ink,0,.764f,-.039f,.123f,.035f,.09f);
            Snowflake(m,0,.378f,-.138f,.135f);
            for(int i=-4;i<=4;i++){
                float x=i*.064f;
                for(int s=-1;s<=1;s+=2)
                    m.Block(cream,x,.382f+.182f*s,-.137f,.037f,.037f,.015f,45);
            }
        }

        static void Wallet(Mould m){
            m.Block(leather,0,.316f,.067f,1,.596f,.136f);
            m.Oval(leather,-.451f,.316f,0,.076f,.287f,.118f);
            m.Block(cream,.105f,.612f,.006f,.676f,.284f,.038f,-8);
            m.Block(teal,-.025f,.545f,-.035f,.773f,.359f,.041f,6);
            m.Block(gold,-.259f,.59f,-.062f,.125f,.074f,.013f,6);
            m.Block(leather,.005f,.266f,-.073f,.991f,.501f,.101f);
            m.Block(caramel,0,.244f,-.121f,.965f,.437f,.056f);
            for(int i=0;i<17;i++)for(int s=-1;s<=1;s+=2)
                m.Block(Mould.trim,(i-8)*.053f,.244f+s*.181f,-.153f,.033f,.009f,.007f);
            m.Block(leather,.363f,.248f,-.151f,.318f,.189f,.067f);
            m.Disk(leather,.214f,.248f,-.151f,.094f,.067f,2);
            m.Disk(gold,.214f,.248f,-.188f,.061f,.023f,2);
            m.Disk(Mould.trim,.214f,.248f,-.205f,.03f,.014f,2);
        }

        static void Lipstick(Mould m){
            const float x=-.161f;
            m.Disk(ink,x,.258f,0,.182f,.496f);
            m.Disk(gold,x,.442f,0,.186f,.056f);
            m.Disk(gold,x,.581f,0,.146f,.167f);
            m.Disk(ink,x,.657f,0,.129f,.028f);
            // Slanted cut, rounded along the rim.
            m.work.Patch(36,6,berry,(u,v)=>{
                float a=2*PI*u;
                float r=.111f*(v<.67f?1:v<.9f?.89f:0);
                float h=.658f+.389f*Min(1,v*1.49f)+.018f*Max(0,(v-.67f)*3);
                return new Vector3(x+r*Cos(a),h+r*Cos(a)*.77f*v*1.24f,r*Sin(a));
            });
            m.Oval(blush,x-.063f,.836f,-.093f,.013f,.098f,.009f);
            m.Disk(ink,.231f,.295f,.063f,.179f,.57f);
            m.Disk(gold,.231f,.054f,.063f,.184f,.048f);
            m.Disk(gold,.231f,.581f,.063f,.133f,.023f);
            m.Oval(berry,.231f,.594f,.063f,.098f,.016f,.098f);
        }

        static void Speaker(Mould m){
            m.work.Pipe(28,.041f,caramel,u=>new Vector3(.395f*Cos(PI*u),.477f+.276f*Sin(PI*u),0));
            m.Block(teal,0,.315f,0,.602f,.551f,.369f);
            for(int s=-1;s<=1;s+=2){
                float x=s*.274f;
                m.Disk(teal,x,.315f,0,.276f,.369f,2);
                m.Disk(chrome,x,.315f,-.187f,.236f,.044f,2);
                m.Disk(ink,x,.315f,-.217f,.212f,.047f,2);
                m.Lathe(navy,x,.315f,-.247f,.131f,.184f,.031f,2);
                m.Disk(teal,x,.315f,-.263f,.103f,.023f,2);
                m.Oval(ink,x,.315f,-.284f,.083f,.083f,.035f);
                m.Block(ink,x,.047f,0,.146f,.051f,.218f);
                m.Disk(cream,s*.076f,.6f,0,.042f,.03f);
            }
            for(int i=0;i<3;i++)m.Bead(i==1?Mould.mint:cream,0,.25f+i*.066f,-.2f,.015f);
        }

        static void Tablet(Mould m){
            m.Block(chrome,0,.526f,0,.792f,1.04f,.074f);
            m.Block(ink,0,.526f,-.031f,.766f,1.016f,.045f);
            // A tiny sunset wallpaper with overlapping hills and an app dock.
            for(int i=0;i<24;i++){
                var c=Color.Lerp(rose,Mould.blue,i/23f);
                m.work.Patch(1,1,c,(u,v)=>new Vector3((u-.5f)*.69f,.078f+.037f*(i+v),-.056f));
            }
            m.Disk(Mould.trim,.123f,.557f,-.061f,.152f,.009f,2);
            for(int i=0;i<3;i++)
                m.work.Patch(32,1,i==0?Mould.blue:i==1?navy:teal,(u,v)=>
                    new Vector3((u-.5f)*.69f,.078f+v*(.477f-i*.113f+.091f*Sin(6*u+i*2)),-.068f-.006f*i));
            for(int i=0;i<5;i++)
                m.Block(i==0?Mould.mint:i==1?rose:i==2?Mould.yellow:i==3?cream:Mould.sky,(i-2)*.121f,.162f,-.093f,.087f,.087f,.022f);
            m.Disk(Mould.sky,0,.999f,-.055f,.013f,.008f,2);
            m.Block(cream,0,.054f,-.059f,.164f,.009f,.008f);
            m.Disk(cream,.432f,.589f,0,.031f,.866f);
            m.Lathe(chrome,.432f,.118f,0,.005f,.031f,.083f);
        }

        static void Handbag(Mould m){
            Shape(m,berry,.34f,new Vector3(0,.03f,0),new Vector3(.434f,.03f,.152f),
                new Vector3(.484f,.103f,.196f),new Vector3(.412f,.594f,.152f),
                new Vector3(.38f,.668f,.108f),new Vector3(0,.668f,0));
            for(int s=-1;s<=1;s+=2){
                m.work.Pipe(32,.033f,leather,t=>new Vector3(.216f*Cos(t*PI),.628f+.333f*Sin(t*PI),s*.109f));
                m.Block(leather,.216f*s,.573f,-.146f,.087f,.189f,.043f);
                m.Disk(gold,s*.216f,.622f,-.168f,.048f,.036f,2);
                m.Disk(gold,s*.337f,.027f,0,.042f,.042f);
                m.work.Pipe(16,.013f,caramel,u=>new Vector3(s*(.391f-.056f*u),.107f+.477f*u,-.173f+.043f*u));
            }
            m.work.Patch(36,6,leather,(u,v)=>new Vector3((u-.5f)*.77f,.411f-.107f*Sin(PI*u)+v*.193f,-.205f+.042f*v));
            m.work.Pipe(36,.012f,gold,u=>new Vector3((u-.5f)*.77f,.411f-.107f*Sin(PI*u),-.207f));
            m.Block(gold,0,.31f,-.217f,.199f,.127f,.054f);
            m.Block(leather,0,.31f,-.242f,.123f,.061f,.022f);
            m.Oval(Mould.trim,0,.31f,-.261f,.043f,.019f,.021f);
        }

        static void Sunglasses(Mould m){
            for(int s=-1;s<=1;s+=2){
                Vector3 Lens(float a,float r){
                    float x=Cos(a),y=Sin(a);
                    return new Vector3(s*(.309f+r*(.241f+.038f*y)*x),
                        .292f+r*(.221f*y+.031f*x),-.061f+.057f*r*r+.031f*x*r);
                }
                m.work.Patch(48,9,navy,(u,v)=>Lens(2*PI*u,v));
                m.work.Pipe(48,.024f,gold,u=>Lens(u*2*PI,1));
                m.work.Pipe(20,.024f,ink,t=>new Vector3(s*(.553f-.092f*t),.426f-.177f*Pow(t,4),.039f+.563f*t));
                m.Oval(Mould.sky,s*.299f-.051f,.341f,-.065f,.025f,.123f,.011f,-31);
                m.Oval(chrome,s*.299f+.002f,.319f,-.068f,.009f,.094f,.008f,-31);
                m.Bead(gold,s*.551f,.427f,.016f,.039f);
            }
            m.work.Pipe(13,.019f,gold,u=>new Vector3((u-.5f)*.168f,.313f+.049f*Sin(u*PI),-.021f));
            m.Block(gold,0,.43f,-.021f,.293f,.024f,.029f);
        }

        static void TravelCup(Mould m){
            m.Lathe(teal,0,.239f,0,.167f,.191f,.454f);
            m.Lathe(teal,0,.447f,0,.191f,.255f,.115f);
            m.Lathe(teal,0,.646f,0,.255f,.271f,.299f);
            m.Disk(chrome,0,.797f,0,.279f,.055f);
            m.Disk(cream,0,.844f,0,.286f,.053f);
            m.Disk(teal,0,.875f,0,.237f,.031f);
            m.work.Pipe(6,.029f,blush,t=>new Vector3(-.115f-.046f*t,.879f+.301f*t,0));
            m.work.Pipe(34,.045f,teal,t=>new Vector3(.18f+.268f*Pow(Max(0,Sin(PI*t)),.47f),.521f+.209f*Cos(t*PI),0));
            Snowflake(m,0,.637f,-.266f,.104f);
        }

        static void Scarf(Mould m){
            for(int side=-1;side<=1;side+=2){
                float length=side<0?.751f:.553f;
                Vector3 Fold(float u,float v)=>new Vector3(side*(.101f+.157f*v)+.148f*(2*u-1)+.031f*Sin(v*7),
                    .891f-length*v+.014f*Sin(PI*u),side*.059f-.047f*Sin(5*v)-.019f*Cos(11*u));
                for(int i=0;i<19;i++){
                    var c=i==17||i==14?cream:i%5==0?pineStripe:berry;
                    m.work.Patch(16,3,c,(u,v)=>Fold(u,(i+v)/19));
                }
                for(int i=0;i<9;i++){
                    float x=(i+.5f)/9;
                    var p=Fold(x,1);
                    m.work.Pipe(6,.012f,i%3==0?cream:berry,t=>p+new Vector3(.016f*Sin(t*4+i),-.113f*t,.022f*t*t));
                }
                for(int i=0;i<2;i++)m.work.Pipe(32,.009f,i==0?cream:pineStripe,v=>Fold(.16f+.66f*i,v)-.008f*Vector3.forward);
            }
            for(int j=0;j<3;j++)
                m.work.Pipe(42,.098f,j==1?pineStripe:berry,t=>new Vector3(.346f*Cos(t*2*PI),.777f+.073f*j+.071f*Sin(t*2*PI)+.038f*Cos(2*PI*t),.194f*Sin(2*PI*t)));
        }
        static readonly Color pineStripe=new Color(.02f,.25f,.18f,.25f);

        static void HairDryer(Mould m){
            m.Block(rose,-.18f,.322f,0,.204f,.589f,.195f,13);
            m.Block(ink,-.119f,.061f,0,.153f,.086f,.123f,13);
            m.Block(cream,-.189f,.35f,-.102f,.065f,.166f,.029f,13);
            m.Block(berry,-.203f,.382f,-.118f,.053f,.071f,.027f,13);
            m.Lathe(rose,-.052f,.684f,0,.254f,.152f,.623f,0);
            m.Oval(rose,-.349f,.684f,0,.164f,.249f,.249f);
            m.Disk(chrome,-.389f,.684f,0,.249f,.037f,0);
            for(int i=0;i<4;i++)m.Block(ink,-.311f+.051f*i,.684f,-.243f+.008f*i,.021f,.131f,.021f,-12);
            m.Disk(gold,.236f,.684f,0,.164f,.051f,0);
            m.Lathe(ink,.337f,.684f,0,.147f,.097f,.166f,0);
            m.Block(ink,.461f,.684f,0,.109f,.158f,.271f);
            m.Disk(chrome,-.212f,.517f,-.16f,.052f,.068f,2);
        }
    }
}
}
