using UnityEngine;
using static Northlight.Art;
using static UnityEngine.Mathf;

namespace Northlight {
sealed partial class Plaza {
    // Each mould makes one rigid piece. These meshes are built once, then the
    // gift is moved between boxes, without instantiation at the time of a like.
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
        // Rounded edges on the moulded parts catch specular light.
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
        // Axis Y by default, X for horizontal parts, Z for dials.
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

    enum Keepsake {
        Watch,Perfume,Sweater,Wallet,Lipstick,Speaker,Tablet,Handbag,Sunglasses,TravelCup,Scarf,HairDryer,
        Headphones,Camera,Basketball,Sneaker,Guitar,Gamepad
    }
    sealed class PresentModel {
        public readonly Keepsake kind;
        public readonly Transform root;
        public readonly float scale;
        public PresentModel(Keepsake type,Transform shelf,Material paint){
            kind=type;root=Sprig(type.ToString(),shelf);
            var m=new Mould();
            switch(type){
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
            default:PersonalCollection.Make(m,type);break;
            }
            // Centre every silhouette over its parcel, including the guitar
            // after tilting it. No transform changes are needed during display.
            var model=m.Attach(root,paint,type.ToString());
            float angle=kind==Keepsake.Guitar?-19:kind==Keepsake.Sneaker?9:kind==Keepsake.Watch?-10:0;
            model.localRotation=Quaternion.AngleAxis(angle,Vector3.forward);
            var bounds=new Bounds();
            bool first=true;
            foreach(Vector3 v in model.GetComponent<MeshFilter>().sharedMesh.vertices){
                var point=model.localRotation*v;
                if(first){bounds=new Bounds(point,Vector3.zero);first=false;}
                else bounds.Encapsulate(point);
            }
            model.localPosition=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z);
            scale=1f/Max(bounds.size.x,bounds.size.y);
            root.gameObject.SetActive(false);
        }
    }
}
}
