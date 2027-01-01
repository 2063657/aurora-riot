using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    static readonly float[] parcelSizes={.303f,.254f,.249f,.312f,.305f,.295f,.205f,.213f};
    readonly Color[] parcelDyes={
        new Color(.04f,.58f,.50f),new Color(.80f,.52f,.97f),new Color(.22f,.72f,1),
        new Color(.74f,.024f,.068f),new Color(1,.855f,.676f),new Color(1,.335f,.57f),
        new Color(.995f,.843f,.52f),new Color(.265f,.9f,.727f)
    };
    readonly Material[] wrapping=new Material[parcelSizes.Length];
    Transform StreetParcel(int i,float size,Mesh box,Mesh lid){
        var dye=wrapping[i]=Mat("NoelFoil",parcelDyes[i]);
        var gift=Show("Parcel on the cobbles",box,dye);
        var cap=Show("Satin bow",lid,dye,gift);
        if(i==0||i==3){
            // Raise the loose lid around its rear edge. The toy rides with
            // the package during gusts, falls and the jump after a sneeze.
            var hinge=new Vector3(0,.55f,.341f);
            cap.localRotation=Quaternion.Euler(i==0?123:101,i==0?-9:6,i==0?7:-4);
            cap.localPosition=hinge-cap.localRotation*hinge;
            if(i==0)elfToy=Helper(gift);
            else carousel=MusicBox(gift);
        }
        gift.localScale=i==6?new Vector3(.93f,1.28f,.93f)*size:
            i==7?new Vector3(1.14f,.84f,1)*size:new Vector3(i==2?1.06f:1,i==1?1.1f:i==2?.89f:1,1)*size;
        return gift;
    }

    // Rigid toy pivots are at floor height, as for the parcels.
    static bool FloorToy(int i)=>i==4||i==5||i==8||i==11;
    static Transform MakeFloorToy(int i,Material foil){
        var m=new Mould();
        if(i==8){
            // Enamel locomotive with brass smokestack, cab and paired wheels.
            Color lacquer=new Color(.047f,.247f,.226f,.39f),cranberry=new Color(.556f,.038f,.072f,.41f);
            m.Block(Mould.black,0,.202f,0,1.056f,.123f,.397f);
            m.Disk(lacquer,.174f,.4f,0,.181f,.638f,0);
            for(int j=0;j<3;j++)m.Disk(Mould.gold,.013f+.185f*j,.4f,0,.184f,.015f,0);
            m.Disk(Mould.trim,.478f,.4f,0,.19f,.067f,0);
            m.Disk(Mould.black,.513f,.4f,0,.151f,.023f,0);
            m.Disk(Mould.gold,.533f,.405f,0,.069f,.038f,0);
            m.Bead(Mould.ivory,.542f,.405f,0,.049f);
            m.Block(cranberry,-.308f,.468f,0,.359f,.49f,.408f);
            m.Block(Mould.black,-.309f,.728f,0,.453f,.088f,.5f);
            m.Block(Mould.gold,-.309f,.685f,0,.439f,.015f,.49f);
            m.Lathe(Mould.black,.329f,.625f,0,.072f,.119f,.218f);
            m.Disk(Mould.gold,.329f,.733f,0,.119f,.034f);
            m.Disk(Mould.black,.329f,.752f,0,.081f,.006f);
            for(int side=-1;side<=1;side+=2){
                m.Block(Mould.gold,-.31f,.535f,side*.205f,.225f,.197f,.023f);
                m.Block(Mould.black,-.31f,.535f,side*.219f,.195f,.162f,.013f);
                m.Block(Mould.gold,-.31f,.535f,side*.227f,.018f,.171f,.011f);
                for(int j=0;j<3;j++){
                    float x=-.344f+.35f*j;
                    m.Disk(Mould.black,x,.142f,side*.204f,.142f,.091f,2);
                    m.Disk(Mould.red,x,.142f,side*.254f,.117f,.02f,2);
                    m.Disk(Mould.trim,x,.142f,side*.271f,.042f,.023f,2);
                }
                m.Block(Mould.gold,.01f,.17f,side*.292f,.741f,.029f,.023f);
            }
            return m.Attach(null,foil,"Clockwork train");
        }
        if(i==4){
            m.Disk(Mould.red,0,.342f,0,.42f,.62f);
            m.Disk(Mould.ivory,0,.645f,0,.409f,.039f);
            for(int j=0;j<2;j++)m.Disk(Mould.gold,0,.063f+.537f*j,0,.446f,.087f);
            for(int j=0;j<14;j++){
                Vector3 Pin(int p)=>new Vector3(.419f*Cos(p*PI/7),p%2==0?.108f:.56f,.419f*Sin(p*PI/7));
                m.work.Pipe(4,.018f,Mould.ivory,u=>Vector3.Lerp(Pin(j),Pin(j+1),u));
                m.Bead(Mould.trim,Pin(j).x,Pin(j).y,Pin(j).z,.036f);
            }
            for(int side=-1;side<=1;side+=2){
                m.Block(Mould.cake,0,.7f,.089f*side,.782f,.04f,.041f,side*3);
                m.Bead(Mould.gold,.32f*side,.726f,.089f*side,.065f);
            }
            return m.Attach(null,foil,"Marching drum");
        }
        if(i==5){
            m.Oval(Mould.red,0,.373f,0,.398f,.386f,.358f);
            m.Lathe(Mould.red,.036f,.829f,0,.124f,.27f,.226f);
            m.Disk(Mould.trim,.036f,.715f,0,.171f,.075f);
            m.Star(0,.386f,-.359f,.165f);
            for(int j=0;j<3;j++)m.Bead(j==0?Mould.sky:Mould.gold,(j-1)*.15f,.932f,0,.1f);
            return m.Attach(null,foil,"Velvet sack");
        }
        m.Block(Mould.cake,0,.056f,0,.831f,.113f,.553f);
        for(int j=0;j<6;j++){
            float x=(j-2.5f)*.133f;
            var c=j%3==0?Mould.red:j%3==1?Mould.sky:Mould.yellow;
            m.Block(c,x,.135f,0,.116f,.056f,.69f-j*.056f);
            m.Bead(Mould.black,x,.168f,0,.017f);
        }
        return m.Attach(null,foil,"Toy glockenspiel");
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
    ArcticAnimal penguin,chick,cub;
    readonly Transform[] stairGroups=new Transform[4];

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
        readonly bool bird,young;
        readonly Transform root,body,shadow;
        public Transform Caster=>body;
        public void Excursion(Vector3 goal,float heading,float f,float pitch=0){
            root.position=Vector3.Lerp(root.position,goal,f);
            root.rotation=Quaternion.Slerp(root.rotation,Quaternion.Euler(pitch,heading,0),f);
            shadow.position=new Vector3(root.position.x,.006f,root.position.z);
            shadow.localScale*=1-StepAt(root.position.y,.07f,.49f);
        }
        public Transform HeadJoint=>bones[0];
        public Quaternion HeadFrame=>HeadJoint.rotation*Quaternion.Inverse(HeadJoint.parent.rotation*rest[0])
                                     *body.rotation*Quaternion.Euler(0,180,0);
        readonly float size;
        readonly Transform[] bones=new Transform[5];
        readonly Quaternion[] rest=new Quaternion[5];
        bool wasFloating;
        float steps,lastTime=-1,lastBend;
        Vector3 lastPoint;
        public ArcticAnimal(Plaza plaza,bool isPenguin,Material soft,bool chick=false){
            bird=isPenguin;young=chick;
            size=young?.565f:bird?.805f:.57f;
            root=new GameObject(young?"Chick path":bird?"Penguin path":"Cub path").transform;
            body=plaza.Model(bird?"Emperor":"PolarCub",size);
            body.SetParent(root,false);
            var names=new[]{"Head","ForeL","ForeR","HindL","HindR"};
            foreach(var part in body.GetComponentsInChildren<Transform>()){
                int index=System.Array.IndexOf(names,part.name);
                if(index>=0){bones[index]=part;rest[index]=part.localRotation;}
            }
            foreach(var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;
            if(young)DressChick();
            if(!bird){
                // The new cub has a shorter back and much broader cheeks than the old rig.
                body.localScale=Vector3.Scale(body.localScale,new Vector3(1.015f,1,.95f));
                if(bones[0]!=null)bones[0].localScale*=1.105f;
            }
            shadow=Quad("Footfall",soft);
        }
        // Use the original bird's textured skinned mesh, including its beak,
        // claws and eye markings, with separate proportions and softer plumage.
        void DressChick(){
            var down=Mat("PolarFur",Color.white);
            down.mainTexture=Resources.Load<Texture2D>("Emperor_albedo");
            down.SetFloat("_Down",1);
            foreach(var r in body.GetComponentsInChildren<Renderer>())r.sharedMaterial=down;
            if(bones[0]!=null)bones[0].localScale*=1.14f;
            body.localScale=Vector3.Scale(body.localScale,new Vector3(1.085f,.984f,1.034f));
            var scarf=new Mould();
            Color wool=new Color(.62f,.017f,.048f,.24f);
            scarf.Oval(wool,0,.646f,0,.211f,.054f,.196f);
            scarf.Oval(wool,.103f,.622f,.14f,.065f,.052f,.055f);
            scarf.Block(wool,.139f,.551f,.17f,.091f,.185f,.044f,19);
            scarf.Block(Mould.ivory,.156f,.502f,.172f,.092f,.024f,.046f,19);
            for(int j=0;j<4;j++)scarf.Block(wool,.135f+j*.021f,.452f+j*.007f,.17f,.012f,.044f,.023f,19);
            var wrap=scarf.Attach(body,Mat("NoelFoil",Color.white),"Knitted scarf");
            wrap.localScale=Vector3.one*(size/body.localScale.y);
        }
        public Vector3 Pickup=>bones[0]==null?root.position+Vector3.up*.35f:
            bones[0].position+(bird?root.rotation*new Vector3(0,-.053f,-.17f):HeadFrame*new Vector3(0,-.038f,-.232f));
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
            float rate=bird?.878f:.566f;
            float clock=t*rate+(young?.58f:bird?.03f:.99f);
            float u=clock-.34f*Sin(clock-.16f);
            float q=u-.409f*Sin(2*(u-1.47f));
            float dx=wide?(bird?.315f:.44f):(bird?.09f:.098f);
            float dz=wide?(bird?.433f:.617f):(bird?.267f:.323f);
            float lane=wide?(young?1.783f:bird?1.24f:1.504f)*1.73f:(young?1.789f:bird?1.438f:2.072f);
            float x=side*(lane+dx*Cos(q));
            float depthLane=wide?(young?3.04f:bird?3.28f:3.604f):(young?3.881f:bird?4.03f:4.619f);
            float z=depthLane-dz*Sin(q)+.135f*Cos(q);
            Vector3 tangent=new Vector3(-side*dx*Sin(q),0,-dz*Cos(q)-.135f*Sin(q));
            var point=new Vector3(x,0,z);
            if(bird)point.z+=Max(0,.82f-Vector3.Distance(plaza.deer.position,point));
            float delta=t-lastTime;
            float speed=tangent.magnitude*rate*(1-.34f*Cos(clock-.16f))*(1-.818f*Cos(2*(u-1.47f)));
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
            float call=plaza.Reply(bird?(young?2:1):3,t);
            alert=Max(alert,call);
            hop+=call*(bird?.083f:.031f);
            float lift=hop+.154f*sneeze;
            float skip=young?Pow(Max(0,Sin(4.96f*t)),3)*(1-pace):0;
            lift+=.125f*skip;
            point.y=lift;
            point.x+=.18f*gust+side*(.105f*sneeze+.224f*rumble)+.025f*tremor*Sin(19*t+side);
            if(bird)point.x+=.19f*freeze*Sin(8*t);
            // The moving slabs only carry the animals outwards.
            point.x=side*Max(side*point.x,1.00f+.49f*rumble);
            float yaw=Atan2(-tangent.x,-tangent.z)*Rad2Deg;
            if(young)yaw=LerpAngle(yaw,-42+12*Sin(4*t),1-pace);

            float g=plaza.gravityPhase,c=plaza.cyclonePhase;
            float delay=young?.045f:bird?0:.079f;
            float zero=GateAt(g,.104f+delay,.353f+delay,.685f+delay,.837f+delay);
            float fieldTime=g*Stage.EffectTime(0)-delay;
            if(plaza.Theme=="plaza")zero=PlazaArc.Rise(fieldTime);
            float air=GateAt(c,.14f+delay,.362f+delay,.676f+delay,.821f+delay);
            float brace=GateAt(c,.044f,.161f,.174f+delay,.294f+delay);
            float land=Max(GateAt(g,.836f+delay,.864f+delay,.866f+delay,.91f+delay),
                GateAt(c,.818f+delay,.851f+delay,.863f+delay,.912f+delay));
            float flap=Max(air,zero),swirl=(c-.254f)*PI*4.71f+(young?1.27f:0);
            float hemi=wide?1.72f:1;
            float tossing=Sin(t*17+side);
            // Stay on opposite arcs. The near half passes below Santa's face,
            // then climbs back up the far wall of the snow funnel.
            point.x+=brace*(bird?.295f:-.215f);
            if(plaza.Theme=="plaza"&&g>0){
                float wall=PlazaArc.Side(fieldTime);
                float limit=PlazaArc.Tangent*(6+point.z)*plaza.cam.aspect;
                point.x=Lerp(point.x,Sign(wall)*(limit-(bird?.29f:.43f)),Abs(wall));
                point.y+=zero*(young?3.54f:bird?3.16f:2.48f)+.115f*land;
            }else{
                point.x=Lerp(point.x,side*hemi*(1.19f+.096f*Sin(11*g+side)),zero);
                point.y+=zero*((young?.935f:bird?1.86f:1.70f)+.234f*Sin(14*g+side))+.115f*land;
                point.z=Lerp(point.z,bird?.98f:1.26f,zero);
            }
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
            float paradeTime=plaza.celebrationTier<2?-10:t-plaza.celebrationStart-(plaza.celebrationTier==3?.75f:0);
            float fetch=GateAt(paradeTime,5.95f,7.02f,7.45f,8.91f);
            float take=GateAt(paradeTime,6.86f,7.11f,7.34f,7.56f);
            point=Vector3.Lerp(point,young?new Vector3(-1.309f,0,1.27f):new Vector3(side*.956f,0,.43f),fetch);
            float trot=GateAt(paradeTime,5.94f,6.28f,6.86f,7.04f)+GateAt(paradeTime,7.44f,7.62f,8.69f,8.98f);
            bob=Lerp(bob,Sin(paradeTime*20+side),trot);
            point.y+=.056f*trot*Abs(bob);
            yaw=LerpAngle(yaw,side*29,fetch);
            alert=Max(alert,fetch);
            Quaternion facing=Quaternion.Euler(0,yaw+spin,0);
            Quaternion tumble=facing*Quaternion.Euler(pitch,0,sway);
            Vector3 centre=Vector3.up*size*(bird?.486f:.532f);
            root.SetPositionAndRotation(point+centre-tumble*centre,tumble);
            float sniff=(1-pace)*(.5f+.5f*Cos(t*5))*(1-alert);
            float roll=(young?8.1f:bird?6.3f:2.3f)*bob+4*tremor*Sin(22*t+side)-7*gust-5*side*sneeze;
            body.localPosition=new Vector3((bird?-.037f:-.01f)*bob,.005f*Sin(t*3)+.017f*pace*(1+pulse),0);
            body.localRotation=Quaternion.Euler(-1.2f*pace-2*sniff,180,roll);
            float look=-Sin(yaw*Deg2Rad)*(bird?38:23)+11*Sin(2.1f*t+side)+side*18*alert;
            if(!bird){
                float peek=(1-pace)*(1-flap)*(1-fetch)*GateAt(Repeat(t+.8f,5.4f),.08f,.6f,1.51f,2.2f);
                look=Lerp(look,Clamp(Mathf.DeltaAngle(yaw,18),-31,31),peek);
                sniff*=1-.8f*peek;
                body.localPosition=new Vector3(-.008f*bob,-.009f+.006f*pace*pulse,0);
            }
            if(young)look=Lerp(look,-17,1-pace);
            Turn(0,(young?-21:-41)*take+3+3*Sin(t*3+side)-sniff*(bird?19:26)+12*alert+3*pulse+flap*12+14*skip,look,-.65f*roll+6*Cos(2.6f*t));
            for(int j=0;j<2;j++){
                float hand=j==0?1:-1;
                float walk=hand*bob;
                if(bird){
                    Turn(1+j,19*walk+flap*38*tossing,4*hand,
                        hand*(4+8*pace+22*alert+flap*(48+19*Sin(25*t+hand))+45*skip));
                    Turn(3+j,23*walk+hand*flap*32*tossing,3*hand,0);
                }else{
                    float gait=pace*Sin(steps*2*PI-.56f)*hand;
                    Turn(1+j,13*walk+flap*(21+29*hand*tossing),0,hand*flap*14);
                    Turn(3+j,-12*Lerp(gait,walk,trot)+flap*(-14-25*hand*tossing),0,hand*flap*11);
                }
            }
            shadow.SetPositionAndRotation(new Vector3(point.x,.005f,point.z),facing*Quaternion.Euler(90,0,0));
            shadow.localScale=new Vector3(1.12f,bird?.93f:2.16f,1)*size*Clamp01(1-point.y*1.76f);
            plaza.DrawIntoWell(root,shadow,young?.125f:bird?.07f:.21f);
            if(delta>0&&delta<.25f&&point.y<.05f){
                Vector3 nose=root.TransformPoint(Vector3.back*(young?.12f:bird?.18f:.30f));
                foreach(var item in plaza.stock)Nudge(item,nose,young?.13f:bird?.173f:.179f,Min(delta,.05f));
            }
        }
    }
    // The upper steps use the same velvet and folded ribbons as the front
    // parcels. Only the lower two outer groups carry lights.
    Transform StairGroup(int i,Material foil,Mesh box,Mesh bow){
        var m=new Mould();
        Color frame=new Color(.083f,.073f,.13f,.37f),snow=new Color(.87f,.924f,1,.27f);
        float side=i%2==0?1:-1;
        m.Oval(snow,.12f*side,0,0,.66f,.092f,.33f);
        m.Oval(snow,-.32f*side,.038f,0,.26f,.118f,.22f);
        if(i>=2){
            if(i==2){
                m.Disk(Mould.cake,.467f,.165f,.12f,.083f,.244f);
                for(int j=0;j<3;j++){
                    float r=.31f-.054f*j;
                    m.Lathe(Mould.holly,.467f,.339f+.21f*j,.12f,r,.04f,.378f);
                    m.Lathe(snow,.467f,.427f+.21f*j,.12f,.77f*r,.013f,.29f);
                }
                m.Star(.467f,1.054f,.12f,.149f);
            }
            var group=m.Attach(null,foil,"Parcels in snow");
            void Parcel(int dye,float x,float z,float width,float height,float angle){
                var parcel=Show("Wrapped gift",box,wrapping[dye],group);
                Show("Folded ribbon",bow,wrapping[dye],parcel);
                parcel.localPosition=new Vector3(x,.044f,z);
                parcel.localRotation=Quaternion.Euler(0,angle,0);
                parcel.localScale=new Vector3(width,height,width);
            }
            if(i==2){
                Parcel(1,-.283f,.089f,.663f,.796f,-29);
                Parcel(5,.04f,-.327f,.47f,.391f,7);
            }else{
                Parcel(2,-.28f,.093f,.612f,.936f,24);
                Parcel(4,.358f,.069f,.536f,.494f,-13);
                Parcel(1,-.071f,-.413f,.409f,.406f,38);
            }
            return group;
        }
        m.Disk(frame,0,.106f,0,.249f,.104f);
        m.Disk(Mould.gold,0,.173f,0,.219f,.033f);
        m.Block(new Color(1,.69f,.21f,.25f),0,.411f,0,.281f,.455f,.281f);
        for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
            m.Disk(frame,a*.15f,.405f,b*.15f,.023f,.479f);
        m.Disk(Mould.trim,0,.64f,0,.251f,.041f);
        m.Lathe(frame,0,.742f,0,.281f,.088f,.166f);
        m.Oval(snow,0,.799f,0,.207f,.058f,.197f);
        m.Bead(Mould.gold,0,.88f,0,.061f);
        if(i==0){
            // Wooden sled, raised runners and a stray mitten on the seat.
            for(int sign=-1;sign<=1;sign+=2){
                m.work.Pipe(11,.023f,Mould.red,u=>new Vector3(.298f+.93f*u,.043f+.186f*Pow(u,6),sign*.17f+.032f));
                for(int j=0;j<2;j++)m.Block(Mould.trim,.445f+j*.482f,.112f,sign*.17f,.04f,.143f,.051f);
            }
            for(int j=0;j<3;j++)m.Block(Mould.cake,.698f,.193f,j*.149f-.15f,.845f,.061f,.132f);
            m.Oval(Mould.red,.554f,.29f,-.036f,.19f,.065f,.135f,-7);
            m.Oval(Mould.red,.595f,.272f,-.146f,.077f,.046f,.068f);
            m.Block(Mould.ivory,.404f,.316f,-.033f,.074f,.124f,.226f,-8);
        }else{
            m.Oval(Mould.red,-.555f,.31f,.051f,.312f,.304f,.269f,-14);
            m.Lathe(Mould.red,-.599f,.673f,.046f,.112f,.225f,.204f);
            m.Disk(Mould.trim,-.595f,.567f,.044f,.143f,.062f);
            m.Star(-.556f,.295f,-.227f,.153f);
            m.Bead(Mould.blue,-.304f,.121f,-.19f,.117f);
        }
        return m.Attach(null,foil,"Snow lantern");
    }
    void LightSteps(float t,bool wideView){
        for(int i=0;i<stairGroups.Length;i++){
            bool near=i<2;
            float side=i%2==0?-1:1;
            float x=wideView?(near?(i==0?321:267):(i==2?175:182))/1672f:(near?(i==0?372:387):(i==2?232:245))/992f;
            float y=wideView?(near?(i==0?665:654):634)/941f:(near?(i==0?1013:997):(i==2?971:982))/1586f;
            float size=village.localScale.y*(wideView?.047f:.037f)*(near?.91f:1.012f);
            Transform group=stairGroups[i];
            group.SetPositionAndRotation(village.TransformPoint(new Vector3(side*x,.5f-y,0)),Quaternion.Euler(0,-13*side+7*Sin(i*3.7f),0));
            group.localScale=Vector3.one*size;
            if(!near)continue;
            Vector3 flame=group.TransformPoint(new Vector3(0,.41f,-.179f));
            float pulse=.84f+.106f*Sin(5*t+i)+.045f*Sin(13*t+3*i);
            haze.Dot(flame,size*1.34f,Tint(Amber,.41f*pulse));
            stars.Dot(flame,size*.52f,Tint(new Color(1,.86f,.54f),.76f*pulse),.17f);
        }
    }
    void SetNeighbours(Material foil,Material shade,Mesh box,Mesh bow){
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
        chick=new ArcticAnimal(this,true,soft,true);
        cub=new ArcticAnimal(this,false,soft);
        for(int i=0;i<stairGroups.Length;i++)stairGroups[i]=StairGroup(i,foil,box,bow);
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
    public int caller=-1;
    public float calledAt;
    float Reply(int who,float t)=>caller==who?GateAt(t-calledAt,0,.13f,.24f,.51f):0;
    Transform elfToy,mitten,carousel;
    Transform Helper(Transform gift){
        var m=new Mould();
        var felt=Mould.holly;
        var skin=new Color(1,.68f,.46f,.28f);
        var hair=Mould.cake;
        m.Oval(felt,0,.08f,0,.32f,.32f,.24f);
        m.Oval(Mould.red,0,.23f,0,.33f,.097f,.268f);
        m.Bead(Mould.gold,0,.11f,-.242f,.054f);
        m.Oval(hair,0,.57f,.039f,.396f,.38f,.336f);
        m.Oval(skin,0,.49f,-.04f,.37f,.325f,.334f);
        for(int s=-1;s<=1;s+=2){
            m.Oval(skin,s*.397f,.52f,0,.164f,.072f,.062f,36*s);
            m.Oval(hair,s*.316f,.65f,-.136f,.072f,.158f,.091f,16*s);
            m.Oval(Mould.black,s*.145f,.509f,-.351f,.045f,.063f,.031f);
            m.Bead(Mould.ivory,s*.145f-.011f,.532f,-.378f,.014f);
            m.Oval(new Color(.99f,.32f,.25f,.27f),s*.224f,.413f,-.292f,.067f,.037f,.025f);
        }
        m.Bead(skin,0,.445f,-.371f,.058f);
        m.work.Pipe(9,.012f,hair,u=>new Vector3(.164f*(u-.5f),.351f-.035f*Sin(PI*u),-.34f));
        m.Lathe(felt,0,1.035f,0,.41f,.035f,.662f);
        m.Oval(Mould.ivory,0,.74f,0,.427f,.091f,.397f);
        m.Bead(Mould.gold,0,1.36f,0,.09f);
        m.Oval(felt,-.31f,.057f,-.288f,.107f,.113f,.138f);
        var mat=Mat("NoelFoil",Color.white);
        var elf=m.Attach(gift,mat,"Workshop elf",0,.59f,0);
        var hand=new Mould();
        hand.Bead(felt,0,0,0,.12f);
        hand.Block(Mould.cake,0,.116f,0,.048f,.392f,.05f);
        hand.Block(Mould.gold,0,.318f,0,.253f,.13f,.149f);
        mitten=hand.Attach(elf,mat,"Mittens",.401f,.085f,-.31f);
        return elf;
    }
    void NeighbourFrame(float t){
        bool wideView=cam.aspect>1;
        if(Theme=="plaza")LightSteps(t,wideView);
        float gust=prankTimes[5]<0?0:GateAt(WinterAct.Get(12).Local(t-prankTimes[5]),.06f,.37f,.76f,1.24f);
        float sneeze=prankTimes[7]<0?0:GateAt(WinterAct.Get(37).Local(t-prankTimes[7]),1.06f,1.25f,1.44f,1.86f);
        float winterAge=winterId<0?0:WinterAct.Get(winterId).Local(t-winterStart);
        float rumble=winterId==31?GateAt(winterAge,.04f,.34f,1.53f,2.04f):0;
        float freeze=winterId==9?GateAt(winterAge,.05f,.39f,1.68f,2.11f):0;
        float party=celebrationTier==0?0:GateAt(t-celebrationStart,.32f,.77f,1.63f,1.98f);
        float tremor=Max(rumble,fright);
        for(int i=0;i<wrapping.Length;i++)wrapping[i].SetColor("_Tint",Color.Lerp(parcelDyes[i],new Color(.54f,.81f,.98f),freeze*.64f));
        var anchor=new Vector3(wideView?-3.63f:-2.434f,0,5.331f);
        float spin=GateAt(cyclonePhase,.044f,.254f,.728f,.955f);
        float floating=GateAt(gravityPhase,.064f,.26f,.73f,.925f);
        float impulse=Max(spin,Max(gust,tremor));
        snowman.SetPositionAndRotation(anchor,Quaternion.Euler(0,-17+4*Sin(1.78f*t),impulse*9*Sin(14*t)-6*gust));
        var brim=Vector3.up*.916f;
        float arc=cyclonePhase*PI*4;
        topHat.localRotation=Quaternion.Euler(floating*23,0,spin*64*Sin(arc)+360*StepAt(cyclonePhase,.15f,.84f)+12*gust);
        topHat.localPosition=brim-topHat.localRotation*brim+new Vector3(
            spin*(1.02f-.88f*Cos(arc))+.21f*gust,spin*(1.78f+.61f*Cos(arc))+floating*.72f+.12f*gust,spin*Sin(arc));
        if(Theme=="plaza"&&gravityPhase>0){
            float age=gravityPhase*Stage.EffectTime(0)-.06f;
            float side=PlazaArc.Side(age),limit=PlazaArc.Tangent*(6+anchor.z)*cam.aspect-.4f;
            topHat.localPosition=brim-topHat.localRotation*brim+snowman.InverseTransformVector(
                new Vector3((Sign(side)*limit-anchor.x)*Abs(side),3.46f*PlazaArc.Rise(age),0));
        }
        snowShade.position=anchor+Vector3.up*.005f;
        float cycle=t*1.92f;
        float wave=Max(party,Pow(Max(0,Sin(cycle*.37f)),6));
        elfToy.localPosition=Vector3.up*(.61f+.029f*Sin(cycle)+.087f*wave-.245f*impulse);
        elfToy.localRotation=Quaternion.Euler(-6+4*Sin(cycle),13*Sin(.58f*cycle),5*Cos(cycle)+11*gust);
        mitten.localRotation=Quaternion.Euler(0,0,-14-wave*22*Sin(9*t));
        carousel.localRotation=Quaternion.Euler(0,t*26+7*Sin(1.11f*t),0);
        SnowDomeFrame(t,impulse);
        penguin.Move(this,t,wideView,gust,sneeze,rumble,tremor,party,freeze);
        chick.Move(this,t,wideView,gust,sneeze,rumble,tremor,party,freeze);
        cub.Move(this,t,wideView,gust,sneeze,rumble,tremor,party,freeze);
        if(Theme!="plaza")return;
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
