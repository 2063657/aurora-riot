using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    static readonly float[] parcelSizes={.382f,.414f,.356f,.308f,.255f};
    static readonly Color[] parcelDyes={
        new Color(.013f,.55f,.44f),new Color(.73f,.018f,.051f),new Color(.065f,.23f,.86f),
        new Color(.56f,.064f,.71f),new Color(.852f,.35f,.064f)
    };
    readonly Material[] wrapping=new Material[5];
    Transform StreetParcel(int i,float size,Mesh box,Mesh lid){
        var dye=wrapping[i]=Mat("NoelFoil",parcelDyes[i]);
        var gift=Show("Parcel on the cobbles",box,dye);
        Show("Satin bow",lid,dye,gift);
        gift.localScale=new Vector3(1,i%2==0?1.13f:.96f,1)*size;
        return gift;
    }

    // Two fluted faces, raised gold trim and a little faceted ruby on each side.
    static Mesh SetStar(){
        var jewel=new Mould();
        var form=jewel.work;
        Vector3 Point(int i){
            float a=i*PI/5;
            return new Vector3(Sin(a),Cos(a),0)*(i%2==0?.58f:.29f);
        }
        for(int i=0;i<10;i++){
            Vector3 a=Point(i),b=Point(i+1);
            form.Patch(4,1,Mould.gold,(u,v)=>Vector3.Lerp(a,b,u)+Vector3.forward*(.046f*v-.023f));
            for(int s=-1;s<=1;s+=2){
                var lift=Vector3.forward*s;
                form.Patch(4,4,i%2==0?Mould.gold:Mould.trim,(u,v)=>
                    Vector3.Lerp(lift*.18f,Vector3.Lerp(a,b,u)+lift*.023f,v));
                form.Pipe(6,.013f,Mould.trim,u=>Vector3.Lerp(a,b,u)*.937f+lift*.043f);
            }
        }
        jewel.Bead(Mould.red,0,0,0,.209f);
        return form.Finish("Garnet and champagne gold");
    }

    readonly Transform[] residents=new Transform[3],residentShade=new Transform[3],ornament=new Transform[2];
    static readonly float[] residentSize={.77f,.55f,.705f};
    static readonly Vector2[] rearStage={new Vector2(-2.10f,4.94f),new Vector2(-1.46f,4.12f),new Vector2(1.96f,4.47f)};
    static Mould MakeResident(int kind){
        var m=new Mould();
        Color white=new Color(.95f,.978f,1,.245f),coal=Mould.black,orange=new Color(1,.28f,.018f,.25f);
        // The snowman's twigs, the penguin's flippers and the cub's front paws
        // are part of one mesh each. Tiny catchlights keep the eyes legible.
        if(kind==0){
            m.Oval(white,0,.297f,0,.328f,.314f,.316f);
            m.Bead(white,0,.715f,0,.248f);
            m.Disk(Mould.red,0,.524f,0,.258f,.095f);
            m.Block(Mould.red,.14f,.408f,-.224f,.097f,.31f,.081f,17);
            m.Disk(coal,0,.9f,0,.292f,.044f);
            m.Lathe(coal,0,.997f,0,.176f,.198f,.201f);
            m.Disk(Mould.holly,0,.948f,0,.187f,.051f);
            m.Bead(Mould.red,.119f,.946f,-.158f,.039f);
            for(int j=0;j<3;j++)m.Bead(coal,0,.18f+.102f*j,-.30f,.029f);
            m.Lathe(orange,0,.705f,-.343f,.004f,.05f,.237f,2);
            for(int j=-2;j<=2;j++)m.Bead(coal,j*.036f,.617f+j*j*.008f,-.223f,.014f);
        }else if(kind==1){
            m.Oval(coal,0,.47f,0,.34f,.438f,.305f);
            m.Bead(coal,0,.762f,0,.321f);
            m.Oval(white,0,.42f,-.156f,.264f,.33f,.181f);
            m.Oval(orange,0,.679f,-.328f,.11f,.051f,.109f);
            m.Disk(Mould.red,0,.558f,0,.319f,.069f);
            m.Bead(Mould.red,0,1.055f,0,.066f);
            m.Disk(Mould.mint,0,.963f,0,.274f,.081f);
        }else{
            m.Oval(white,0,.407f,0,.318f,.376f,.273f);
            m.Oval(white,0,.78f,0,.367f,.281f,.297f);
            m.Disk(Mould.blue,0,.556f,0,.297f,.091f);
            m.Oval(Mould.ivory,0,.712f,-.244f,.171f,.122f,.12f);
            m.Oval(coal,0,.754f,-.355f,.074f,.051f,.032f);
        }
        for(int s=-1;s<=1;s+=2){
            if(kind==0){
                m.Block(Mould.cake,s*.399f,.492f,0,.034f,.36f,.034f,-s*53);
                m.Block(Mould.cake,s*.47f,.595f,0,.028f,.142f,.028f,s*9);
            }else if(kind==1){
                m.Oval(white,s*.113f,.773f,-.231f,.149f,.155f,.101f);
                m.Oval(coal,s*.348f,.404f,0,.089f,.224f,.126f,s*26);
                m.Oval(orange,s*.151f,.073f,-.104f,.132f,.065f,.194f);
            }else{
                m.Bead(white,s*.254f,.951f,0,.113f);
                m.Bead(Mould.cake,s*.254f,.96f,-.073f,.053f);
                m.Oval(white,s*.191f,.106f,-.138f,.143f,.11f,.156f);
                m.Oval(white,s*.314f,.373f,-.103f,.109f,.214f,.136f,s*34);
            }
            float x=s*(kind==0?.091f:.119f),y=kind==0?.771f:.81f,z=kind==0?-.229f:kind==1?-.323f:-.278f;
            m.Bead(coal,x,y,z,.035f);
            m.Bead(white,x-.008f,y+.01f,z-.03f,.01f);
        }
        return m;
    }
    void SetNeighbours(Material foil,Material shade){
        string[] names={"Carrot nose","Ice penguin","Polar cub"};
        for(int i=0;i<3;i++){
            residents[i]=MakeResident(i).Attach(null,foil,names[i]);
            residentShade[i]=Quad("Footprint",shade);
            residentShade[i].rotation=Quaternion.Euler(90,0,0);
        }
        // Hang from existing branches. The origin is the knot, so the cord
        // stays attached as the fixture responds to impacts and wind.
        for(int i=0;i<2;i++){
            var m=new Mould();
            m.Disk(Mould.gold,0,-.15f,0,.015f,.31f);
            if(i==0){
                m.Disk(Mould.gold,0,-.344f,0,.176f,.081f);
                m.Oval(Mould.red,0,-.595f,0,.327f,.269f,.313f);
                for(int j=0;j<10;j++){
                    float theta=j*PI/5;
                    m.work.Pipe(12,.011f,Mould.gold,v=>new Vector3(.328f*Sin(PI*v)*Cos(theta),-.595f+.27f*Cos(v*PI),.314f*Sin(PI*v)*Sin(theta)));
                }
                m.Disk(Mould.gold,0,-.852f,0,.154f,.088f);
                m.Disk(Mould.yellow,0,-.965f,0,.033f,.18f);
            }else{
                m.Bead(Mould.gold,0,-.47f,0,.219f);
                m.Lathe(Mould.gold,0,-.582f,0,.309f,.216f,.317f);
                m.Disk(Mould.trim,0,-.769f,0,.354f,.078f);
                m.Bead(Mould.red,0,-.854f,0,.106f);
                for(int s=-1;s<=1;s++)if(s!=0)m.Oval(Mould.red,.138f*s,-.304f,0,.189f,.076f,.098f,24*s);
            }
            ornament[i]=m.Attach(null,foil,i==0?"Festive lantern":"Bough bell");
        }
    }
    void NeighbourFrame(float t){
        bool wideView=cam.aspect>1;
        float gust=prankTimes[5]<0?0:GateAt(WinterAct.Get(12).Local(t-prankTimes[5]),.06f,.37f,.76f,1.24f);
        float sneeze=prankTimes[7]<0?0:GateAt(WinterAct.Get(37).Local(t-prankTimes[7]),1.06f,1.25f,1.44f,1.86f);
        float winterAge=winterId<0?0:WinterAct.Get(winterId).Local(t-winterStart);
        float rumble=winterId==31?GateAt(winterAge,.04f,.34f,1.53f,2.04f):0;
        float freeze=winterId==9?GateAt(winterAge,.05f,.39f,1.68f,2.11f):0;
        float party=celebrationTier==0?0:GateAt(t-celebrationStart,.32f,.77f,1.63f,1.98f);
        float tremor=Max(rumble,fright);
        for(int i=0;i<wrapping.Length;i++)wrapping[i].SetColor("_Tint",Color.Lerp(parcelDyes[i],new Color(.54f,.81f,.98f),freeze*.64f));
        for(int i=0;i<3;i++){
            var actor=residents[i];
            float side=Sign(rearStage[i].x);
            float lift=Abs(Sin(t*9+i))*(.094f*tremor+.081f*party)+.164f*sneeze;
            float lean=2.56f*Sin(t*2+i)+12*tremor*Sin(t*19+i)-26*gust-17*side*sneeze;
            float glance=12*Sin(t*1.36f+2*i)-side*17;
            float push=.295f*gust+side*.18f*sneeze+.052f*tremor*Sin(i+19*t);
            if(i==1)push+=freeze*.372f*Sin(8*t);
            float size=residentSize[i];
            var home=new Vector3(rearStage[i].x*(wideView?1.73f:1)+push,lift,rearStage[i].y);
            actor.SetPositionAndRotation(home,Quaternion.Euler(0,-glance,lean));
            actor.localScale=Vector3.one*size;
            residentShade[i].position=new Vector3(home.x,.005f,home.z);
            residentShade[i].localScale=new Vector3(1.78f,1.07f,1)*size*Clamp01(1-lift*2);
        }
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            Vector3 hook=village.TransformPoint(new Vector3(side*(wideView?.195f:.454f),wideView?.068f:.094f,0));
            float wind=7*Sin(1.83f*t+i)+31*gust+side*24*sneeze+17*tremor*Sin(21*t+i);
            var tr=ornament[i];
            tr.SetPositionAndRotation(hook,Quaternion.Euler(0,13*Cos(1.76f*t+i),wind));
            tr.localScale=Vector3.one*(village.localScale.y*.047f);
            var glint=tr.TransformPoint(new Vector3(0,-.595f,-.33f));
            stars.Dot(glint,.185f,Tint(Amber,.64f+.28f*Sin(4*t+i)),t);
        }
    }
}
}
