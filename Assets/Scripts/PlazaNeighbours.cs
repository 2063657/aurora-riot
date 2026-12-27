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

    Transform snowman,snowShade;
    readonly Transform[] ornament=new Transform[2];
    ArcticAnimal penguin,cub;

    static Mould MakeSnowman(){
        var m=new Mould();
        Color white=new Color(.95f,.978f,1,.245f),coal=Mould.black,orange=new Color(1,.28f,.018f,.25f);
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
        for(int s=-1;s<=1;s+=2){
            m.Block(Mould.cake,s*.399f,.492f,0,.034f,.36f,.034f,-s*53);
            m.Block(Mould.cake,s*.47f,.595f,0,.028f,.142f,.028f,s*9);
            m.Bead(coal,s*.091f,.771f,-.229f,.035f);
            m.Bead(white,s*.091f-.008f,.781f,-.259f,.01f);
        }
        return m;
    }

    // Both rigs face local -Z. The trunk can roll without rotating the sole
    // contacts. A profile describes successive cross sections (axis, centre,
    // width, thickness), with a cubic interpolation between the sections.
    sealed class ArcticAnimal {
        static readonly Color down=new Color(.975f,.962f,.904f),mid=new Color(.77f,.8f,.82f),
            mantle=new Color(.058f,.098f,.151f),ink=new Color(.012f,.016f,.028f),
            bill=new Color(.99f,.38f,.054f),web=new Color(.93f,.259f,.037f);
        readonly bool bird;
        readonly float size;
        readonly Transform root,body,head,shadow;
        readonly Transform[] eyes=new Transform[2],limbs=new Transform[4],feet=new Transform[4],prints=new Transform[4];
        float lastTime=-1,steps;
        Vector3 lastPoint;

        static Vector4 Profile(Vector4[] rows,float v){
            float f=Clamp01(v)*(rows.Length-1);
            int i=Min(rows.Length-2,(int)f);
            Vector4 a=rows[Max(0,i-1)],b=rows[i],c=rows[i+1],d=rows[Min(rows.Length-1,i+2)];
            f-=i;
            return b+.5f*f*((c-a)+f*((2*a-5*b+4*c-d)+f*(3*(b-c)+d-a)));
        }
        static void Coat(Mould m,Color c,bool alongBack,params Vector4[] rows){
            m.work.Patch(28,(rows.Length-1)*3,c,(u,v)=>{
                Vector4 r=Profile(rows,v);
                float a=u*PI*2,x=r.z*Sin(a),q=r.y+r.w*Cos(a);
                return alongBack?new Vector3(x,q,r.x):new Vector3(x,r.x,q);
            });
        }
        // Head and chest markings lie on the curved feather surface.
        static void Bib(Mould m,Vector4[] profile,bool face){
            m.work.Patch(32,20,down,(u,v)=>{
                float w=2*u-1;
                float limit=face?.81f+.13f*Sin(PI*Abs(w)):.93f;
                Vector4 r=Profile(profile,Lerp(.06f,limit,v));
                float a=w*(face?1.54f:1.21f)*Pow(Max(0,Sin(PI*v)),.29f);
                return new Vector3((r.z+.004f)*Sin(a),r.x,r.y-(r.w+.004f)*Cos(a));
            });
        }
        void Eyes(Transform parent,Material gloss,float x,float y,float z,float radius){
            for(int j=0;j<2;j++){
                int s=2*j-1;
                var eye=new Mould();
                eye.Oval(ink,0,0,0,radius,radius*1.1f,.84f*radius);
                eye.Bead(Color.white,-radius*.23f,radius*.32f,-radius*.79f,.27f*radius);
                eyes[j]=eye.Attach(parent,gloss,"Eyes",s*x,y,z);
                eyes[j].localRotation=Quaternion.Euler(0,-s*28,0);
            }
        }
        Transform BuildPenguin(Material coat,Material gloss){
            var m=new Mould();
            Vector4[] trunk={
                new Vector4(-.36f,.04f,0,0),new Vector4(-.324f,.03f,.17f,.172f),
                new Vector4(-.22f,.025f,.259f,.254f),new Vector4(-.035f,0,.281f,.257f),
                new Vector4(.135f,-.014f,.247f,.219f),new Vector4(.26f,-.034f,.191f,.172f),
                new Vector4(.343f,-.058f,.14f,.137f),new Vector4(.382f,-.061f,0,0)};
            Coat(m,mantle,false,trunk);
            Bib(m,trunk,false);
            Coat(m,mantle,true,new Vector4(.13f,-.19f,.108f,.081f),new Vector4(.265f,-.23f,.093f,.055f),
                new Vector4(.389f,-.27f,.025f,.016f),new Vector4(.402f,-.27f,0,0));
            m.Attach(body,coat,"Countershaded breast and tail");
            m=new Mould();
            Vector4[] hood={
                new Vector4(-.154f,0,0,0),new Vector4(-.113f,-.012f,.166f,.154f),
                new Vector4(-.021f,-.025f,.226f,.199f),new Vector4(.074f,-.018f,.225f,.195f),
                new Vector4(.15f,-.009f,.194f,.159f),new Vector4(.205f,0,.121f,.108f),
                new Vector4(.228f,0,0,0)};
            Coat(m,ink,false,hood);
            Bib(m,hood,true);
            Coat(m,bill,true,new Vector4(-.182f,-.018f,.072f,.039f),new Vector4(-.244f,-.017f,.082f,.041f),
                new Vector4(-.311f,-.029f,.049f,.021f),new Vector4(-.345f,-.042f,0,0));
            m.Oval(web,0,-.051f,-.253f,.068f,.017f,.069f);
            var h=m.Attach(body,coat,"Hood and bill",0,.371f,-.07f);
            Eyes(h,gloss,.124f,.049f,-.184f,.028f);
            for(int j=0;j<2;j++){
                int s=2*j-1;
                m=new Mould();
                Coat(m,mantle,false,new Vector4(.055f,0,0,0),new Vector4(0,0,.059f,.091f),
                    new Vector4(-.135f,.003f,.053f,.114f),new Vector4(-.302f,.049f,.035f,.081f),
                    new Vector4(-.438f,.125f,0,0));
                limbs[j]=m.Attach(body,coat,"Tapered flipper",.218f*s,.146f,0);
                m=new Mould();
                m.Oval(mantle,0,.108f,.045f,.068f,.096f,.08f);
                Coat(m,web,true,new Vector4(.102f,.04f,0,0),new Vector4(.049f,.043f,.066f,.043f),
                    new Vector4(-.096f,.039f,.099f,.034f),new Vector4(-.163f,.023f,.104f,.02f),
                    new Vector4(-.181f,.022f,0,0));
                for(int k=-1;k<=1;k++)m.Oval(bill,k*.072f,.025f,-.156f+.017f*Abs(k),.039f,.022f,.058f);
                feet[j]=m.Attach(root,coat,"Webbed foot");
            }
            return h;
        }
        Transform BuildCub(Material coat,Material gloss){
            var m=new Mould();
            // A continuous spine across the neck, shoulders, tucked waist and rump.
            Coat(m,down,true,new Vector4(.535f,.488f,0,0),new Vector4(.488f,.495f,.159f,.184f),
                new Vector4(.32f,.507f,.232f,.267f),new Vector4(.126f,.487f,.237f,.262f),
                new Vector4(-.127f,.48f,.228f,.259f),new Vector4(-.278f,.516f,.225f,.269f),
                new Vector4(-.407f,.577f,.199f,.213f),new Vector4(-.536f,.636f,.155f,.175f),
                new Vector4(-.6f,.663f,0,0));
            m.Oval(down,0,.514f,.513f,.068f,.081f,.066f);
            m.Attach(body,coat,"Polar cub coat");
            m=new Mould();
            Coat(m,down,true,new Vector4(.193f,.015f,0,0),new Vector4(.138f,.017f,.18f,.174f),
                new Vector4(.015f,.024f,.242f,.225f),new Vector4(-.096f,.019f,.231f,.202f),
                new Vector4(-.172f,-.004f,.176f,.147f),new Vector4(-.224f,-.041f,.123f,.099f),
                new Vector4(-.307f,-.047f,.098f,.079f),new Vector4(-.342f,-.043f,0,0));
            for(int s=-1;s<=1;s+=2){
                m.Oval(down,s*.167f,.168f,.035f,.08f,.082f,.064f,-s*23);
                m.Oval(new Color(.46f,.359f,.292f),s*.172f,.174f,-.009f,.05f,.054f,.023f,-s*23);
                m.Oval(mid,s*.111f,.046f,-.185f,.045f,.038f,.022f);
                m.work.Pipe(9,.0056f,ink,v=>new Vector3(s*.084f*v,-.077f-.012f*Sin(PI*v),-.329f+.046f*v*v));
            }
            m.Oval(ink,0,-.021f,-.332f,.064f,.043f,.033f);
            m.Oval(new Color(.19f,.204f,.241f),-.013f,-.001f,-.357f,.031f,.009f,.007f);
            var h=m.Attach(body,coat,"Polar cub muzzle",0,.66f,-.542f);
            Eyes(h,gloss,.111f,.046f,-.192f,.03f);
            for(int j=0;j<4;j++){
                bool front=j<2;
                m=new Mould();
                Coat(m,down,false,new Vector4(.119f,0,0,0),new Vector4(.052f,0,.104f,.133f),
                    new Vector4(-.078f,0,.121f,front?.135f:.156f),
                    new Vector4(-.229f,front?.028f:-.039f,.095f,.112f),
                    new Vector4(-.341f,front?.022f:.016f,.079f,.088f),
                    new Vector4(-.421f,0,.076f,.081f),new Vector4(-.471f,0,0,0));
                limbs[j]=m.Attach(root,coat,front?"Foreleg":"Hind leg");
                m=new Mould();
                m.Oval(down,0,.072f,-.026f,.094f,.076f,.144f);
                for(int k=-1;k<=1;k++)m.Oval(mid,k*.05f,.041f,-.122f+.011f*Abs(k),.041f,.037f,.059f);
                feet[j]=m.Attach(root,coat,"Paw");
            }
            return h;
        }

        public ArcticAnimal(bool penguin,Material coat,Material gloss,Material shade){
            bird=penguin;
            size=bird?.654f:.781f;
            root=Sprig(bird?"Penguin":"Polar cub",null);
            root.localScale=Vector3.one*size;
            body=Sprig("Weight shift",root);
            head=bird?BuildPenguin(coat,gloss):BuildCub(coat,gloss);
            shadow=Quad("Soft ground shadow",shade);
            for(int j=0;j<(bird?2:4);j++)prints[j]=Quad("Sole contact",shade);
        }

        void PlaceFeet(float pace,float bob,float lift,float alert){
            float stand=bird?.56f:.627f,span=bird?.113f:.191f;
            for(int j=0;j<(bird?2:4);j++){
                int s=j%2==0?-1:1;
                // Four separate beats for a walking bear. During stance the
                // sole travels backwards at the same speed as the trunk.
                float phase=Repeat(steps+(s>0?.5f:0)+(j>=2?.36f:0),1);
                float swing=InverseLerp(stand,1,phase);
                float reach=span*pace*(phase<stand?Lerp(-1,1,phase/stand):SmoothStep(1,-1,swing));
                float air=Sin(PI*swing)*pace;
                float height=air*(bird?.089f:.103f)+.03f*alert;
                float x=bird?.118f:.139f,z=bird?-.032f:j<2?-.28f:.292f;
                var sole=new Vector3(s*x,height,z+reach);
                feet[j].localPosition=sole;
                feet[j].localRotation=Quaternion.Euler(-13*Sin(2*PI*swing)*air,-s*(bird?18:5),0);
                if(!bird){
                    Vector3 shoulder=body.localPosition+body.localRotation*new Vector3(.141f*s,.503f,z);
                    Vector3 leg=sole+Vector3.up*.086f-shoulder;
                    limbs[j].localPosition=shoulder;
                    limbs[j].localRotation=Quaternion.FromToRotation(Vector3.down,leg);
                    limbs[j].localScale=new Vector3(1,leg.magnitude/.417f,1);
                }else{
                    float spread=16+7*pace+36*alert+8*bob;
                    limbs[j].localRotation=Quaternion.Euler(6+14*s*bob,0,s*spread);
                }
                Vector3 p=root.TransformPoint(sole+Vector3.back*.043f);
                p.y=.007f;
                prints[j].SetPositionAndRotation(p,root.rotation*Quaternion.Euler(90,0,0));
                prints[j].localScale=new Vector3(.405f,.57f,1)*size*Clamp01(1-3*height-3*lift);
            }
        }
        public void Move(Plaza plaza,float t,bool wide,float gust,float sneeze,float rumble,float tremor,float party,float freeze){
            float side=bird?-1:1;
            // Different loops and pauses. Both spend more time approaching
            // the camera than returning along the back edge of the square.
            float clock=t*(bird?.878f:.685f)+(bird?.03f:.99f);
            float u=clock-.34f*Sin(clock-.16f);
            float q=u-.409f*Sin(2*(u-1.47f));
            float dx=(bird?.302f:.327f)*(wide?1.85f:1),dz=bird?.433f:.617f;
            float x=side*((bird?1.333f:1.575f)*(wide?1.73f:1)+dx*Cos(q));
            float z=(bird?3.837f:4.161f)-dz*Sin(q)+.135f*Cos(q);
            Vector3 tangent=new Vector3(-side*dx*Sin(q),0,-dz*Cos(q)-.135f*Sin(q));
            var point=new Vector3(x,0,z);
            if(bird)point.z+=Max(0,.82f-Vector3.Distance(plaza.deer.position,point));
            float delta=t-lastTime;
            float speed=tangent.magnitude*(bird?.878f:.685f)*(1-.34f*Cos(clock-.16f))*(1-.818f*Cos(2*(u-1.47f)));
            if(lastTime>=0&&delta>0&&delta<.25f){
                float distance=Vector3.Distance(lastPoint,point);
                steps=Repeat(steps+distance/(size*(bird?.404f:.609f)),1);
            }
            lastTime=t;
            lastPoint=point;
            float pace=StepAt(speed,.023f,.186f);
            float bob=pace*Sin(steps*2*PI);
            float pulse=pace*Sin(steps*4*PI-.93f);
            float alert=Clamp01(tremor+party+sneeze+gust*.64f);
            float hop=Max(0,Sin(t*(bird?10:8)+side))*(.107f*tremor+.075f*party);
            float lift=hop+.154f*sneeze;
            point.y=lift;
            point.x+=.18f*gust+side*(.105f*sneeze+.224f*rumble)+.025f*tremor*Sin(19*t+side);
            if(bird)point.x+=.19f*freeze*Sin(8*t);
            // The moving slabs only carry the animals outwards.
            point.x=side*Max(side*point.x,1.00f+.49f*rumble);
            float yaw=Atan2(-tangent.x,-tangent.z)*Rad2Deg;
            root.SetPositionAndRotation(point,Quaternion.Euler(0,yaw,0));
            float watch=1-pace;
            float sniff=watch*(.5f+.5f*Cos(t*5))*(1-alert);
            float breath=.006f*Sin(3.47f*t+side);
            float roll=(bird?7.8f:2.7f)*bob+5.2f*tremor*Sin(22*t+side)-9*gust-6*side*sneeze;
            body.localPosition=new Vector3((bird?-.041f:-.018f)*bob,(bird?.47f:0)+breath+.014f*pulse,0);
            body.localRotation=Quaternion.Euler(-3*pace-10*sniff+7*alert,0,roll);
            float look=-Sin(yaw*Deg2Rad)*(bird?44:32)+11*Sin(2.1f*t+side)+side*19*alert;
            float tilt=5+3*Sin(t*3+side)-sniff*(bird?21:32)+13*alert+3*pulse;
            head.localRotation=Quaternion.Euler(tilt,look,-.65f*roll+7*watch*Sin(2.6f*t));
            float blink=Repeat(t+side*.51f,bird?3.74f:4.28f);
            for(int j=0;j<2;j++)eyes[j].localScale=new Vector3(1,1-.955f*GateAt(blink,0,.055f,.09f,.177f),1);

            PlaceFeet(pace,bob,lift,alert);
            shadow.SetPositionAndRotation(new Vector3(point.x,.005f,point.z),root.rotation*Quaternion.Euler(90,0,0));
            shadow.localScale=new Vector3(1.17f,bird?1.14f:2.24f,1)*size*Clamp01(1-lift*1.7f);
            if(delta>0&&delta<.25f&&lift<.05f){
                Vector3 nose=root.TransformPoint(Vector3.back*(bird?.18f:.49f));
                foreach(var item in plaza.stock)Nudge(item,nose,bird?.173f:.205f,Min(delta,.05f));
            }
        }
    }
    void SetNeighbours(Material foil,Material shade){
        snowman=MakeSnowman().Attach(null,foil,"Carrot nose");
        snowman.localScale=Vector3.one*.77f;
        snowShade=Quad("Snowman contact",shade);
        snowShade.rotation=Quaternion.Euler(90,0,0);
        snowShade.localScale=new Vector3(1.36f,.83f,1);
        var coat=Mat("WinterMatter",Color.white);
        coat.mainTexture=Tex(128,128,(u,v)=>{
            float a=PerlinNoise(u*74,v*24),b=PerlinNoise(u*28,v*15);
            return new Color(.22f+.56f*a,.12f+.68f*b,.2f+.56f*b+.12f*a);
        },true);
        var soft=Mat("Shade",new Color(.014f,.027f,.077f,.52f));
        soft.mainTexture=Glow(14);
        penguin=new ArcticAnimal(true,coat,foil,soft);
        cub=new ArcticAnimal(false,coat,foil,soft);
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
        var anchor=new Vector3(-2.10f*(wideView?1.73f:1),0,4.94f);
        snowman.SetPositionAndRotation(anchor,Quaternion.Euler(0,-17,0));
        snowShade.position=anchor+Vector3.up*.005f;
        penguin.Move(this,t,wideView,gust,sneeze,rumble,tremor,party,freeze);
        cub.Move(this,t,wideView,gust,sneeze,rumble,tremor,party,freeze);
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
