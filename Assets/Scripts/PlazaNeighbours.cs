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

    Transform snowman,snowShade,topHat;
    readonly Transform[] ornament=new Transform[2];
    ArcticAnimal penguin,cub;

    static Mould MakeSnowman(){
        var m=new Mould();
        Color white=new Color(.95f,.978f,1,.245f),coal=Mould.black,orange=new Color(1,.28f,.018f,.25f);
        m.Oval(white,0,.297f,0,.328f,.314f,.316f);
        m.Bead(white,0,.715f,0,.248f);
        m.Disk(Mould.red,0,.524f,0,.258f,.095f);
        m.Block(Mould.red,.14f,.408f,-.224f,.097f,.31f,.081f,17);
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

    // Imported meshes stay in bind space. Offset bones in the animal's axes
    // so the same walk works with different FBX bone rolls.
    sealed class ArcticAnimal {
        readonly bool bird;
        readonly Transform root,body,shadow;
        readonly float size;
        readonly Transform[] bones=new Transform[5];
        readonly Quaternion[] rest=new Quaternion[5];
        bool wasFloating;
        float steps,lastTime=-1,lastBend;
        Vector3 lastPoint;
        public ArcticAnimal(Plaza plaza,bool isPenguin,Material soft){
            bird=isPenguin;
            size=bird?.805f:.857f;
            root=new GameObject(bird?"Penguin path":"Cub path").transform;
            body=plaza.Model(bird?"Emperor":"PolarCub",size);
            body.SetParent(root,false);
            var names=new[]{"Head","ForeL","ForeR","HindL","HindR"};
            foreach(var part in body.GetComponentsInChildren<Transform>()){
                int index=System.Array.IndexOf(names,part.name);
                if(index>=0){bones[index]=part;rest[index]=part.localRotation;}
            }
            foreach(var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;
            shadow=Quad("Footfall",soft);
        }
        void Turn(int i,float x,float y,float z){
            Transform bone=bones[i];
            if(bone==null)return;
            bone.localRotation=rest[i];
            bone.rotation=root.rotation*Quaternion.Euler(x,y,z)*Quaternion.Inverse(root.rotation)*bone.rotation;
        }
        public void Move(Plaza plaza,float t,bool wide,float gust,float sneeze,float rumble,float tremor,float party,float freeze){
            float side=bird?-1:1;
            // Different loops and pauses. Both spend more time approaching
            // the camera than returning along the back edge of the square.
            float clock=t*(bird?.878f:.685f)+(bird?.03f:.99f);
            float u=clock-.34f*Sin(clock-.16f);
            float q=u-.409f*Sin(2*(u-1.47f));
            float dx=(bird?.256f:.238f)*(wide?1.85f:1),dz=bird?.433f:.617f;
            float x=side*((bird?1.389f:1.504f)*(wide?1.73f:1)+dx*Cos(q));
            float z=(bird?3.28f:3.604f)-dz*Sin(q)+.135f*Cos(q);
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

            float g=plaza.gravityPhase,c=plaza.cyclonePhase;
            float delay=bird?0:.079f;
            float zero=GateAt(g,.104f+delay,.353f+delay,.685f+delay,.837f+delay);
            float air=GateAt(c,.14f+delay,.362f+delay,.676f+delay,.821f+delay);
            float brace=GateAt(c,.044f,.161f,.174f+delay,.294f+delay);
            float land=Max(GateAt(g,.836f+delay,.864f+delay,.866f+delay,.91f+delay),
                GateAt(c,.818f+delay,.851f+delay,.863f+delay,.912f+delay));
            float flap=Max(air,zero),swirl=(c-.254f)*PI*4.71f;
            float hemi=wide?1.72f:1;
            float tossing=Sin(t*17+side);
            // Stay on opposite arcs. The near half passes below Santa's face,
            // then climbs back up the far wall of the snow funnel.
            point.x+=brace*(bird?.295f:-.215f);
            point.x=Lerp(point.x,side*hemi*(1.19f+.096f*Sin(11*g+side)),zero);
            point.y+=zero*((bird?1.86f:1.70f)+.234f*Sin(14*g+side))+.115f*land;
            point.z=Lerp(point.z,bird?.98f:1.26f,zero);
            float depth=side*Sin(swirl);
            float radius=hemi*(bird?1.118f:.988f);
            var orbit=new Vector3(side*radius*Cos(swirl),
                (bird?1.39f:1.06f)+.71f*depth+.14f*Sin(3*swirl),.51f+1.78f*depth);
            point=Vector3.Lerp(point,orbit,air);
            float pitch=zero*(bird?(-105+24*Sin(15*g)):19*Sin(13*g)) +air*29*Sin(swirl);
            float spin=StepAt(c,.154f+delay,.815f+delay)*360*side;
            float sway=zero*(bird?27*Sin(16*g):37*Cos(16*g)) +air*side*(39+27*Sin(swirl))+brace*17;
            float headOn=side*(28+13*Sin(14*g));
            // A forced turn must not reverse in midair as the path changes direction.
            float bend=DeltaAngle(yaw,headOn);
            if(zero>.001f){
                float next=bend+360*Round((lastBend-bend)/360);
                lastBend=wasFloating?next:bend;
                yaw+=lastBend*zero;
            }
            wasFloating=zero>.001f;
            Quaternion facing=Quaternion.Euler(0,yaw+spin,0);
            Quaternion tumble=facing*Quaternion.Euler(pitch,0,sway);
            Vector3 centre=Vector3.up*size*(bird?.486f:.532f);
            root.SetPositionAndRotation(point+centre-tumble*centre,tumble);
            float sniff=(1-pace)*(.5f+.5f*Cos(t*5))*(1-alert);
            float roll=(bird?6.3f:2.3f)*bob+4*tremor*Sin(22*t+side)-7*gust-5*side*sneeze;
            body.localPosition=new Vector3((bird?-.037f:-.01f)*bob,.005f*Sin(t*3)+.017f*pace*(1+pulse),0);
            body.localRotation=Quaternion.Euler(-1.2f*pace-2*sniff,180,roll);
            float look=-Sin(yaw*Deg2Rad)*(bird?38:23)+11*Sin(2.1f*t+side)+side*18*alert;
            Turn(0,3+3*Sin(t*3+side)-sniff*(bird?19:26)+12*alert+3*pulse+flap*12,look,-.65f*roll+6*Cos(2.6f*t));
            for(int j=0;j<2;j++){
                float hand=j==0?1:-1;
                float walk=hand*bob;
                if(bird){
                    Turn(1+j,19*walk+flap*38*tossing,4*hand,
                        hand*(4+8*pace+22*alert+flap*(48+19*Sin(25*t+hand))));
                    Turn(3+j,23*walk+hand*flap*32*tossing,3*hand,0);
                }else{
                    Turn(1+j,17*walk+flap*(21+29*hand*tossing),0,hand*flap*14);
                    Turn(3+j,-16*walk+flap*(-14-25*hand*tossing),0,hand*flap*11);
                }
            }
            shadow.SetPositionAndRotation(new Vector3(point.x,.005f,point.z),facing*Quaternion.Euler(90,0,0));
            shadow.localScale=new Vector3(1.12f,bird?.93f:2.57f,1)*size*Clamp01(1-point.y*1.76f);
            if(delta>0&&delta<.25f&&point.y<.05f){
                Vector3 nose=root.TransformPoint(Vector3.back*(bird?.18f:.49f));
                foreach(var item in plaza.stock)Nudge(item,nose,bird?.173f:.205f,Min(delta,.05f));
            }
        }
    }
    void SetNeighbours(Material foil,Material shade){
        snowman=MakeSnowman().Attach(null,foil,"Carrot nose");
        var hat=new Mould();
        hat.Disk(Mould.black,0,.9f,0,.292f,.044f);
        hat.Lathe(Mould.black,0,.997f,0,.176f,.198f,.201f);
        hat.Disk(Mould.holly,0,.948f,0,.187f,.051f);
        hat.Bead(Mould.red,.119f,.946f,-.158f,.039f);
        topHat=hat.Attach(snowman,foil,"Felt top hat");
        snowman.localScale=Vector3.one*.77f;
        snowShade=Quad("Snowman contact",shade);
        snowShade.rotation=Quaternion.Euler(90,0,0);
        snowShade.localScale=new Vector3(1.36f,.83f,1);
        var soft=Mat("Shade",new Color(.014f,.027f,.077f,.52f));
        soft.mainTexture=Glow(14);
        penguin=new ArcticAnimal(this,true,soft);
        cub=new ArcticAnimal(this,false,soft);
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
        float spin=GateAt(cyclonePhase,.044f,.254f,.728f,.955f);
        float floating=GateAt(gravityPhase,.064f,.26f,.73f,.925f);
        float impulse=Max(spin,Max(gust,tremor));
        snowman.SetPositionAndRotation(anchor,Quaternion.Euler(0,-17+4*Sin(1.78f*t),impulse*9*Sin(14*t)-6*gust));
        var brim=Vector3.up*.916f;
        float arc=cyclonePhase*PI*4;
        topHat.localRotation=Quaternion.Euler(floating*23,0,spin*64*Sin(arc)+360*StepAt(cyclonePhase,.15f,.84f)+12*gust);
        topHat.localPosition=brim-topHat.localRotation*brim+new Vector3(
            spin*(1.02f-.88f*Cos(arc))+.21f*gust,spin*(1.78f+.61f*Cos(arc))+floating*.72f+.12f*gust,spin*Sin(arc));
        snowShade.position=anchor+Vector3.up*.005f;
        penguin.Move(this,t,wideView,gust,sneeze,rumble,tremor,party,freeze);
        cub.Move(this,t,wideView,gust,sneeze,rumble,tremor,party,freeze);
        for(int i=0;i<2;i++){
            float side=i==0?-1:1;
            Vector3 hook=village.TransformPoint(new Vector3(side*(wideView?.195f:.454f),wideView?.068f:.094f,0));
            float wind=spin*(34+21*Sin(15*t+i))+floating*side*68+7*Sin(1.83f*t+i)+31*gust+side*24*sneeze+17*tremor*Sin(21*t+i);
            var tr=ornament[i];
            tr.SetPositionAndRotation(hook,Quaternion.Euler(0,13*Cos(1.76f*t+i),wind));
            tr.localScale=Vector3.one*(village.localScale.y*.047f);
            var glint=tr.TransformPoint(new Vector3(0,-.595f,-.33f));
            stars.Dot(glint,.185f,Tint(Amber,.64f+.28f*Sin(4*t+i)),t);
        }
    }
}
}
