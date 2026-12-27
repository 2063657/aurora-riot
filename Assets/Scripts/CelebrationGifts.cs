using UnityEngine;
using static Northlight.Art;
using static UnityEngine.Mathf;

namespace Northlight {
sealed partial class Plaza {
    // Each mould makes one rigid piece. These meshes are built once, then the
    // toy is moved between boxes, without instantiation at the time of a like.
    sealed class Mould {
        public readonly NoelCraft work=new NoelCraft();
        public static readonly Color gold=NoelCraft.gold,trim=NoelCraft.braid,red=NoelCraft.ruby;
        public static readonly Color sky=new Color(.17f,.85f,1,.4f),mint=new Color(.025f,.71f,.47f,.3f),
            blue=new Color(.025f,.28f,.69f,.33f),ivory=new Color(.998f,.96f,.85f,.28f),
            yellow=new Color(1,.62f,.044f,.27f),black=new Color(.03f,.045f,.08f,.32f),
            holly=new Color(.014f,.34f,.2f,.28f),cake=new Color(.73f,.29f,.065f,.26f);
        public void Oval(Color c,float x,float y,float z,float rx,float ry,float rz,float tilt=0){
            var p=new Vector3(x,y,z); var r=Quaternion.AngleAxis(tilt,Vector3.forward);
            work.Patch(16,9,c,(u,v)=>{
                float a=u*2*PI,b=v*PI;
                return p+r*new Vector3(rx*Sin(b)*Sin(a),ry*Cos(b),rz*Sin(b)*Cos(a));
            });
        }
        // Rounded edges on the painted timber parts catch specular light.
        public void Block(Color c,float x,float y,float z,float w,float h,float d,float tilt=0){
            var p=new Vector3(x,y,z); var r=Quaternion.AngleAxis(tilt,Vector3.forward);
            var half=new Vector3(w,h,d)*.5f;
            float radius=Min(0.022f,Min(h,Min(d,w))*.28f);
            var core=half-radius*Vector3.one;
            float Rail(float u,float a)=>u<.2f?-a:u<.5f?-a+radius:u<.8f?a-radius:a;
            for(int i=0;i<3;++i){
                int j=(i+1)%3,k=(i+2)%3;
                for(int side=-1;side<=1;side+=2){
                    work.Patch(3,3,c,(u,v)=>{
                        var q=Vector3.zero;
                        q[i]=side*half[i];q[j]=Rail(u,half[j]);q[k]=side*Rail(v,half[k]);
                        var nearest=Vector3.Max(-core,Vector3.Min(core,q));
                        return p+r*(nearest+radius*(q-nearest).normalized);
                    });
                }
            }
        }
        // Axis Y by default, X for boilers/propeller, Z for wheels/dials.
        public void Lathe(Color c,float x,float y,float z,float w,float top,float length,int axis=1){
            var p=new Vector3(x,y,z);
            var q=axis==0?Quaternion.AngleAxis(-90,Vector3.forward):axis==2?Quaternion.AngleAxis(90,Vector3.right):Quaternion.identity;
            work.Patch(28,5,c,(u,v)=>{
                float a=u*2*PI;
                int k=RoundToInt(v*5);
                float side=k<3?-1:1;
                float r=(k<3?w:top)*(k==0||k==5?0:k==1||k==4?.91f:1);
                float depth=side*(length*.5f-(k==2||k==3?Min(.008f,length*.2f):0));
                return p+q*new Vector3(r*Sin(a),depth,r*Cos(a));
            });
        }
        public void Disk(Color c,float x,float y,float z,float r,float length,int axis=1)=>Lathe(c,x,y,z,r,r,length,axis);
        public void Bead(Color c,float x,float y,float z,float r)=>Oval(c,x,y,z,r,r,r);
        public void Star(float x,float y,float z,float r){
            for(int s=-1;s<=1;s+=2)work.Badge(new Vector3(x,y,z),r,s);
        }
        public Transform Attach(Transform root,Material paint,string label,float x=0,float y=0,float z=0){
            Transform a=Show(label,work.Finish(label),paint,root);a.localPosition=new Vector3(x,y,z);
            return a;
        }
    }

    enum Keepsake { Train,Plane,FireEngine,Drummer,House,Rocket,Bear,Flurry,Rabbit,Carousel,Books,Tumbler,
        Headphones,Camera,Basketball,Sneaker,Guitar,Gamepad }
    sealed class Clockwork {
        public readonly Keepsake kind;
        public readonly Transform root;
        Transform left,right,rotor;
        public Clockwork(Keepsake type,Transform shelf,Material paint){
            kind=type;root=Sprig(type.ToString(),shelf);
            var m=new Mould();
            switch(type){
            case Keepsake.Rabbit:
                m.Oval(Mould.ivory,0,.34f,0,.224f,.284f,.21f);
                m.Bead(Mould.ivory,0,.658f,0,.267f);
                for(int s=-1;s<=1;s+=2){
                    m.Oval(Mould.ivory,.137f*s,.94f,0,.078f,.211f,.079f,-s*17);
                    m.Oval(Mould.red,.137f*s,.94f,-.061f,.038f,.146f,.026f,-s*17);
                    m.Bead(Mould.black,s*.102f,.68f,-.24f,.03f);
                    m.Oval(Mould.ivory,s*.15f,.102f,-.103f,.129f,.081f,.17f);
                    m.Oval(Mould.sky,s*.228f,.346f,0,.082f,.149f,.08f,-s*34);
                }
                m.Bead(Mould.red,0,.602f,-.261f,.034f);
                m.Disk(Mould.sky,0,.442f,0,.21f,.086f);
                break;
            case Keepsake.Carousel:
                m.Disk(Mould.gold,0,.104f,0,.426f,.083f);
                m.Disk(Mould.red,0,.49f,0,.066f,.77f);
                m.Lathe(Mould.red,0,.882f,0,.468f,.051f,.284f);
                m.Disk(Mould.gold,0,.738f,0,.468f,.062f);
                m.Bead(Mould.gold,0,1.036f,0,.061f);
                for(int i=0;i<5;i++){
                    float a=2*PI*i/5,x=.313f*Cos(a),z=.313f*Sin(a);
                    m.Disk(Mould.gold,x,.422f,z,.018f,.58f);
                    m.Star(x,.441f,z,.134f);
                }
                break;
            case Keepsake.Books:
                for(int j=0;j<3;j++){
                    var color=j==1?Mould.red:j==2?Mould.mint:Mould.blue;
                    float x=.04f*Sin(j*5),y=.176f+j*.219f;
                    m.Block(Mould.ivory,x,y,0,.701f,.161f,.448f);
                    for(int a=-1;a<=1;a+=2)m.Block(color,x,y+.089f*a,0,.749f,.036f,.483f);
                    m.Block(color,x,y,-.225f,.735f,.203f,.068f);
                    m.Block(Mould.gold,x,y,-.264f,.243f,.067f,.018f);
                    for(int a=-1;a<=1;a+=2)m.Block(Mould.gold,x+a*.292f,y,-.264f,.033f,.205f,.018f);
                }
                m.Block(Mould.red,.24f,.62f,-.28f,.081f,.36f,.017f);
                break;
            case Keepsake.Tumbler:
                m.Lathe(Mould.mint,0,.433f,0,.206f,.288f,.789f);
                m.Disk(Mould.gold,0,.049f,0,.21f,.059f);
                m.Disk(Mould.ivory,0,.829f,0,.314f,.076f);
                m.Disk(Mould.blue,0,.884f,0,.276f,.048f);
                m.Block(Mould.red,-.09f,.966f,0,.062f,.282f,.061f,12);
                m.work.Pipe(26,.045f,Mould.mint,q=>new Vector3(.215f+.249f*Sin(q*PI),.491f+.246f*Cos(q*PI),0));
                m.Star(0,.503f,-.261f,.122f);
                break;
            case Keepsake.Headphones:
                m.work.Pipe(34,.06f,Mould.black,q=>new Vector3(.428f*Cos(q*PI),.534f+.421f*Sin(q*PI),0));
                m.work.Pipe(29,.073f,Mould.red,q=>new Vector3(.438f*Cos((.13f+.74f*q)*PI),.57f+.41f*Sin((.13f+.74f*q)*PI),0));
                for(int s=-1;s<=1;s+=2){
                    m.Block(Mould.gold,s*.425f,.468f,0,.075f,.257f,.12f);
                    m.Oval(Mould.black,s*.318f,.277f,0,.113f,.262f,.242f,-s*13);
                    m.Oval(Mould.red,s*.443f,.281f,0,.088f,.227f,.225f,-s*13);
                    m.Disk(Mould.gold,s*.465f,.314f,-.159f,.076f,.05f,2);
                }
                break;
            case Keepsake.Camera:
                m.Block(Mould.sky,0,.36f,0,.97f,.614f,.347f);
                m.Block(Mould.ivory,0,.569f,-.016f,.984f,.24f,.364f);
                m.Block(Mould.black,.314f,.571f,-.213f,.197f,.121f,.055f);
                m.Block(Mould.trim,-.283f,.573f,-.221f,.236f,.137f,.047f);
                m.Disk(Mould.red,-.312f,.703f,0,.077f,.083f);
                m.Disk(Mould.black,0,.334f,-.274f,.264f,.214f,2);
                m.Disk(Mould.ivory,0,.334f,-.395f,.218f,.04f,2);
                m.Disk(Mould.blue,0,.334f,-.424f,.183f,.034f,2);
                m.Disk(Mould.black,0,.334f,-.45f,.132f,.021f,2);
                m.Bead(Mould.sky,-.054f,.393f,-.464f,.044f);
                break;
            case Keepsake.Basketball:
                m.Bead(new Color(.995f,.227f,.027f,.28f),0,.46f,0,.449f);
                for(int i=0;i<4;i++){
                    int seam=i;
                    m.work.Pipe(52,.014f,Mould.black,q=>{
                        float a=q*2*PI;
                        Vector3 p=seam==0?new Vector3(Cos(a),0,Sin(a)):
                            new Vector3(seam==1?0:(seam==2?1:-1)*(.62f+.28f*Sin(a)*Sin(a)),Cos(a),Sin(a));
                        return new Vector3(0,.46f,0)+p.normalized*.451f;
                    });
                }
                break;
            case Keepsake.Sneaker:
                m.Oval(Mould.ivory,0,.139f,0,.562f,.118f,.209f);
                m.Block(Mould.ivory,-.08f,.141f,0,.891f,.152f,.363f);
                m.Block(Mould.red,-.327f,.42f,0,.383f,.536f,.361f);
                m.Block(Mould.red,-.02f,.343f,0,.694f,.317f,.352f,-15);
                m.Oval(Mould.red,.286f,.254f,0,.251f,.114f,.168f);
                m.Oval(Mould.black,-.33f,.673f,0,.161f,.04f,.146f);
                m.Block(Mould.ivory,-.33f,.622f,0,.382f,.068f,.391f);
                for(int i=0;i<4;i++)
                    m.Block(Mould.ivory,.013f+.086f*i,.488f-.029f*i,0,.042f,.046f,.356f,-16);
                m.Star(-.28f,.416f,-.188f,.132f);
                m.Block(Mould.blue,-.073f,.142f,-.185f,.824f,.026f,.017f);
                break;
            case Keepsake.Guitar:
                m.Oval(Mould.cake,0,.267f,0,.314f,.233f,.107f);
                m.Oval(Mould.cake,0,.484f,0,.228f,.168f,.103f);
                m.Oval(Mould.yellow,0,.264f,-.073f,.30f,.214f,.044f);
                m.Oval(Mould.yellow,0,.482f,-.074f,.217f,.151f,.043f);
                m.Disk(Mould.black,0,.412f,-.118f,.089f,.025f,2);
                m.Block(Mould.black,0,.182f,-.117f,.192f,.046f,.021f);
                m.Block(Mould.black,0,.789f,-.103f,.084f,.542f,.064f);
                m.Block(Mould.cake,0,1.088f,-.099f,.135f,.204f,.081f);
                for(int i=0;i<3;i++){
                    for(int a=-1;a<=1;a+=2)m.Bead(Mould.gold,a*.084f,1.02f+.063f*i,-.098f,.023f);
                    m.Block(Mould.ivory,.026f*(i-1),.631f,-.143f,.007f,.881f,.009f);
                }
                break;
            case Keepsake.Gamepad:
                m.Block(Mould.ivory,0,.507f,0,.736f,.346f,.287f);
                for(int s=-1;s<=1;s+=2){
                    m.Oval(Mould.ivory,.331f*s,.393f,0,.184f,.365f,.171f,s*19);
                    m.Block(Mould.black,.284f*s,.699f,0,.189f,.043f,.152f);
                    m.Disk(Mould.black,.136f*s,.394f,-.166f,.086f,.058f,2);
                    m.Disk(Mould.blue,.136f*s,.394f,-.203f,.057f,.023f,2);
                }
                m.Block(Mould.black,-.29f,.552f,-.169f,.207f,.073f,.038f);
                m.Block(Mould.black,-.29f,.552f,-.172f,.075f,.203f,.03f);
                m.Bead(Mould.red,.395f,.554f,-.17f,.047f);
                m.Bead(Mould.blue,.207f,.554f,-.17f,.047f);
                m.Bead(Mould.mint,.3f,.462f,-.175f,.047f);
                m.Bead(Mould.yellow,.3f,.646f,-.163f,.047f);
                break;
            case Keepsake.Train:
                // The wheels sit on one axle group with three working cranks.
                m.Block(Mould.red,0,.241f,0,1.12f,.111f,.429f);
                m.Block(Mould.gold,0,.3f,0,1.102f,.036f,.441f);
                m.Disk(Mould.mint,.165f,.463f,0,.197f,.644f,0);
                for(int j=0;j<3;j++)m.Disk(Mould.gold,-.097f+.273f*j,.463f,0,.2f,.041f,0);
                m.Disk(Mould.black,.5f,.463f,0,.168f,.065f,0);
                m.Disk(Mould.trim,.543f,.463f,0,.083f,.037f,0);
                m.Lathe(Mould.black,.341f,.718f,0,.064f,.125f,.236f);
                m.Disk(Mould.gold,.341f,.839f,0,.132f,.041f);
                m.Oval(Mould.gold,.045f,.673f,0,.079f,.091f,.077f);
                m.Block(Mould.red,-.334f,.543f,0,.398f,.487f,.441f);
                m.Block(Mould.blue,-.334f,.793f,0,.507f,.091f,.567f);
                m.Block(Mould.gold,-.334f,.762f,0,.511f,.031f,.57f);
                for(int i=-1;i<=1;i+=2){
                    m.Block(Mould.gold,-.334f,.579f,i*.225f,.262f,.246f,.026f);
                    m.Block(Mould.sky,-.334f,.579f,i*.236f,.201f,.19f,.034f);
                    m.Block(Mould.trim,-.334f,.579f,i*.256f,.023f,.214f,.013f);
                }
                for(int i=0;i<3;i++){
                    var wheel=new Mould();
                    for(int side=-1;side<=1;side+=2){
                        wheel.Disk(Mould.black,0,0,side*.22f,.159f,.08f,2);
                        wheel.Disk(Mould.gold,0,0,side*.258f,.142f,.028f,2);
                        wheel.Disk(Mould.red,0,0,side*.272f,.113f,.023f,2);
                        for(int a=0;a<3;a++)wheel.Block(Mould.trim,0,0,side*.289f,.213f,.021f,.012f,60*a);
                        wheel.Bead(Mould.gold,0,0,side*.296f,.046f);
                    }
                    var part=wheel.Attach(root,paint,"Painted wheel",.36f*(i-1),.157f);
                    if(i==0)left=part;else if(i==1)rotor=part;else right=part;
                }
                break;
            case Keepsake.Plane:
                // A barnstormer with a visible spinning wooden propeller.
                m.Oval(Mould.red,0,.41f,0,.591f,.169f,.156f);
                m.Oval(Mould.yellow,.452f,.539f,0,.106f,.188f,.041f,-31);
                m.Oval(Mould.yellow,.471f,.412f,0,.127f,.031f,.292f);
                m.Oval(Mould.black,.056f,.56f,0,.103f,.037f,.071f);
                m.Oval(Mould.sky,.006f,.593f,0,.091f,.081f,.081f);
                m.Disk(Mould.gold,-.396f,.41f,0,.153f,.095f,0);
                m.Disk(Mould.black,-.486f,.41f,0,.138f,.102f,0);
                m.Bead(Mould.gold,-.611f,.41f,0,.076f);
                m.Star(.303f,.421f,-.143f,.081f);
                m.Oval(Mould.yellow,-.155f,.278f,0,.194f,.038f,.755f);
                m.Oval(Mould.yellow,-.155f,.665f,0,.194f,.038f,.755f);
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<2;++j)m.Block(Mould.blue,-.258f+j*.199f,.475f,s*.563f,.026f,.393f,.029f);
                    m.Block(Mould.black,-.152f,.21f,s*.129f,.042f,.24f,.04f,19);
                    m.Disk(Mould.black,-.19f,.099f,s*.163f,.102f,.064f,2);
                    m.Disk(Mould.trim,-.19f,.099f,s*.183f,.059f,.061f,2);
                }
                var airscrew=new Mould();
                for(int s=-1;s<=1;s+=2)airscrew.Oval(Mould.ivory,0,s*.144f,0,.025f,.153f,.047f);
                rotor=airscrew.Attach(root,paint,"Propeller",-.577f,.411f);
                break;
            case Keepsake.FireEngine:
                m.Block(Mould.red,0,.316f,0,1.091f,.382f,.424f);
                m.Block(Mould.red,.322f,.511f,0,.427f,.376f,.416f);
                m.Block(Mould.sky,.337f,.542f,0,.352f,.188f,.428f);
                m.Block(Mould.ivory,0,.279f,-.217f,1.082f,.073f,.026f);
                m.Block(Mould.ivory,.33f,.71f,0,.441f,.043f,.461f);
                m.Disk(Mould.blue,.332f,.778f,0,.087f,.106f);
                for(int s=-1;s<=1;s+=2){
                    m.Disk(Mould.black,.337f*s,.151f,0,.148f,.49f,2);
                    m.Disk(Mould.ivory,.337f*s,.151f,-.256f,.076f,.028f,2);
                    m.Block(Mould.gold,-.21f,.742f+s*.055f,0,.739f,.036f,.19f,19);
                }
                for(int j=0;j<6;j++)m.Block(Mould.trim,-.513f+.119f*j,.639f+.041f*j,0,.023f,.117f,.164f,19);
                break;
            case Keepsake.Drummer:
                m.Disk(Mould.red,0,.383f,0,.205f,.379f);
                m.Disk(Mould.gold,0,.536f,0,.214f,.047f);
                m.Disk(new Color(1,.624f,.422f,.25f),0,.683f,0,.204f,.282f);
                m.Lathe(Mould.blue,0,.944f,0,.221f,.249f,.264f);
                m.Disk(Mould.gold,0,.846f,0,.238f,.051f);
                m.Disk(Mould.gold,0,1.069f,0,.26f,.032f);
                m.Star(0,.97f,-.245f,.084f);
                m.Bead(Mould.red,0,.656f,-.204f,.044f);
                m.Disk(Mould.blue,0,.303f,-.257f,.225f,.208f);
                m.Disk(Mould.gold,0,.207f,-.257f,.241f,.032f);
                m.Disk(Mould.gold,0,.403f,-.257f,.241f,.032f);
                m.Disk(Mould.ivory,0,.424f,-.257f,.21f,.012f);
                m.Star(0,.3f,-.487f,.074f);
                for(int s=-1;s<=1;s+=2){
                    m.Block(Mould.black,s*.093f,.136f,0,.15f,.265f,.163f);
                    m.Oval(Mould.black,s*.093f,.048f,-.072f,.095f,.051f,.139f);
                    m.Bead(Mould.black,s*.086f,.727f,-.18f,.028f);
                    m.Oval(Mould.black,s*.077f,.621f,-.194f,.088f,.027f,.033f,s*11);
                    m.Oval(Mould.ivory,s*.211f,.674f,0,.06f,.141f,.112f);
                    m.Bead(Mould.gold,s*.265f,.49f,0,.094f);
                    var arm=new Mould();
                    arm.Block(Mould.red,0,0,-.12f,.122f,.134f,.233f);
                    arm.Bead(Mould.ivory,0,0,-.241f,.078f);
                    arm.Block(Mould.gold,-s*.085f,0,-.254f,.201f,.026f,.026f);
                    arm.Bead(Mould.trim,-s*.176f,0,-.263f,.044f);
                    var mallet=arm.Attach(root,paint,"Marching sleeve",s*.268f,.461f,0);
                    if(s<0)left=mallet;else right=mallet;
                }
                break;
            case Keepsake.House:
                m.Block(Mould.cake,0,.304f,0,.736f,.57f,.524f);
                m.Block(Mould.ivory,0,.046f,0,.856f,.088f,.618f);
                m.work.Patch(1,1,Mould.cake,(u,v)=>new Vector3((2*u-1)*.369f*(1-v),.58f+.344f*v,-.262f));
                m.Block(Mould.red,0,.233f,-.281f,.186f,.337f,.054f);
                m.Bead(Mould.trim,.055f,.224f,-.317f,.022f);
                m.Disk(Mould.ivory,0,.652f,-.264f,.098f,.039f,2);
                m.Disk(Mould.yellow,0,.652f,-.286f,.074f,.024f,2);
                m.Block(Mould.red,.226f,.817f,.089f,.127f,.291f,.146f);
                m.Block(Mould.ivory,.226f,.962f,.089f,.167f,.047f,.179f);
                for(int s=-1;s<=1;s+=2){
                    m.Block(Mould.ivory,s*.229f,.358f,-.268f,.18f,.182f,.064f);
                    m.Block(Mould.yellow,s*.229f,.358f,-.291f,.139f,.14f,.053f);
                    m.Block(Mould.cake,s*.229f,.358f,-.316f,.021f,.138f,.018f);
                    m.Block(Mould.cake,s*.229f,.358f,-.316f,.136f,.019f,.018f);
                    m.Block(Mould.red,s*.219f,.747f,0,.63f,.115f,.692f,-s*41);
                    m.Block(Mould.ivory,s*.218f,.805f,0,.667f,.072f,.704f,-s*41);
                    m.Block(Mould.ivory,s*.349f,.304f,-.259f,.043f,.519f,.035f);
                    for(int j=1;j<=5;j++){
                        float x=j*.079f;
                        m.Bead(j%2==0?Mould.mint:Mould.red,s*x,.975f-.863f*x,-.361f,.048f);
                    }
                }
                break;
            case Keepsake.Rocket:
                m.Oval(Mould.ivory,0,.523f,0,.248f,.428f,.248f);
                m.Lathe(Mould.red,0,.913f,0,.209f,.013f,.318f);
                m.Disk(Mould.gold,0,.755f,0,.219f,.046f);
                m.Disk(Mould.gold,0,.558f,-.22f,.145f,.044f,2);
                m.Disk(Mould.blue,0,.558f,-.246f,.109f,.033f,2);
                m.Bead(Mould.sky,-.043f,.586f,-.258f,.039f);
                m.Lathe(Mould.black,0,.143f,0,.159f,.114f,.117f);
                for(int s=-1;s<=1;s+=2)m.Oval(Mould.red,s*.229f,.236f,0,.086f,.248f,.094f,s*26);
                var fire=new Mould();
                fire.Lathe(Mould.yellow,0,-.123f,0,0,.116f,.246f);
                fire.Lathe(Mould.trim,0,-.076f,-.045f,0,.094f,.152f);
                rotor=fire.Attach(root,paint,"Jet",0,.094f,0);
                break;
            }
            if(kind==Keepsake.Bear||kind==Keepsake.Flurry){
                var wool=kind==Keepsake.Bear?new Color(.551f,.236f,.073f,.25f):Mould.ivory;
                Show("Handmade keepsake",WorkshopToy(kind==Keepsake.Bear),paint,root);
                for(int s=-1;s<=1;s+=2){
                    var paw=new Mould();
                    paw.Oval(wool,.107f*s,.092f,0,.081f,.192f,.094f,-s*46);
                    paw.Bead(kind==Keepsake.Bear?new Color(.91f,.685f,.381f,.25f):Mould.red,s*.202f,.2f,-.009f,.094f);
                    var arm=paw.Attach(root,paint,"Waving paw",.207f*s,.367f,0);
                    if(s<0)left=arm;else right=arm;
                }
            }else m.Attach(root,paint,"Lacquered toy");
            root.gameObject.SetActive(false);
        }

        public void Animate(float t, Plaza stage) {
            float w=Sin(t*14);
            switch(kind){
            case Keepsake.Carousel:root.Rotate(0,146*t,0);break;
            case Keepsake.Guitar:root.Rotate(0,0,-27+6*Sin(4*t));break;
            case Keepsake.Basketball:
                root.Rotate(0,0,t*144);
                root.localPosition+=root.localRotation*Vector3.down*(.46f*root.localScale.y)+Vector3.up*(.46f*root.localScale.y+.126f*Abs(Sin(5*t)));break;
            case Keepsake.Sneaker:root.Rotate(0,0,12);break;
            case Keepsake.Camera:
                float gleam=Pow(Max(0,Cos(6*t)),28);
                stage.stars.Dot(root.TransformPoint(new Vector3(-.28f,.573f,-.27f)),root.lossyScale.x*.68f,Tint(ivorySpark,gleam),t);
                break;
            case Keepsake.Rabbit:root.Rotate(0,0,13*w);break;
            case Keepsake.Train:
                left.localRotation=right.localRotation=rotor.localRotation=Quaternion.Euler(0,0,-739*t);
                root.localRotation*=Quaternion.Euler(0,21,0);
                root.localPosition+=new Vector3(.095f*Sin(8*t),.025f*Abs(w),0);
                break;
            case Keepsake.Plane:
                root.localRotation*=Quaternion.Euler(28+17*Sin(t*6),-31,6-7*w);
                root.localPosition+=new Vector3(-.084f*Sin(t*8),.135f+.089f*Sin(t*9),0);
                rotor.localRotation=Quaternion.Euler(1873*t,0,0);
                break;
            case Keepsake.FireEngine:
                stage.stars.Dot(root.TransformPoint(new Vector3(.332f,.78f,-.11f)),root.lossyScale.x*.38f,Tint(Ice,.54f+.44f*w),t);
                break;
            case Keepsake.Drummer:
                left.localRotation=Quaternion.Euler((1+w)*23,0,0);
                right.localRotation=Quaternion.Euler((1-w)*23,0,0);
                break;
            case Keepsake.Rocket:
                rotor.localScale=new Vector3(1,1+w*.45f,1);
                root.localPosition+=Vector3.up*(.115f+.108f*Sin(t*10));
                stage.haze.Dot(rotor.position,root.lossyScale.x*.67f,Tint(Amber,.7f));
                break;
            case Keepsake.Bear: case Keepsake.Flurry:
                left.localRotation=Quaternion.Euler(0,0,36*w);
                right.localRotation=Quaternion.Euler(0,0,36*Cos(11*t));
                break;
            }
            if(kind==Keepsake.Train||kind==Keepsake.House){
                var pipe=kind==Keepsake.Train?new Vector3(.344f,.852f,0):new Vector3(.222f,.983f,.089f);
                for(int i=0;i<4;i++){
                    float a=Repeat(t*2.4f+.25f*i,1);
                    var spot=pipe+new Vector3(-.183f*a,.412f*a,-.01f);
                    stage.haze.Dot(root.TransformPoint(spot),(.242f+.364f*a)*root.lossyScale.x,Tint(Color.white,(1-a)*.88f));
                }
            }
        }
    }
}
}
