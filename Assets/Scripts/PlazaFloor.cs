using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // Actual fixture centres in each source texture. Anchor in UVs so a camera
    // jolt never dislodges the glows from branches or window glass.
    static readonly Vector2[] tallBulbs={
        new Vector2(27,853),new Vector2(75,896),new Vector2(85,679),new Vector2(39,706),
        new Vector2(31,646),new Vector2(106,794),new Vector2(120,841),new Vector2(22,792),
        new Vector2(92,734),new Vector2(894,773),new Vector2(902,835),new Vector2(925,892),
        new Vector2(937,676),new Vector2(933,726),new Vector2(973,599),new Vector2(923,600)
    };
    static readonly Vector2[] wideBulbs={
        new Vector2(507,558),new Vector2(489,597),new Vector2(519,406),new Vector2(483,397),
        new Vector2(521,485),new Vector2(535,578),new Vector2(482,520),new Vector2(548,526),
        new Vector2(500,439),new Vector2(1131,573),new Vector2(1169,594),new Vector2(1186,430),
        new Vector2(1164,515),new Vector2(1162,407),new Vector2(1147,544),new Vector2(1163,478)
    };
    void Garland(float t){
        bool panoramic=cam.aspect>1;
        var bulbs=panoramic?wideBulbs:tallBulbs;
        for(int i=0;i<bulbs.Length;i++){
            var uv=bulbs[i];
            var p=village.TransformPoint(new Vector3(uv.x/(panoramic?1672:992)-.5f,.5f-uv.y/(panoramic?941:1586),0));
            float pulse=.5f+.5f*Sin(t*1.58f+2.3f*i+.45f*Sin(.4f*t+i));
            float size=village.localScale.y*(.019f+.034f*pulse);
            haze.Dot(p,size,Tint(Amber,.06f+.23f*pulse));
            stars.Dot(p,size*.47f,Tint(new Color(1,.84f,.52f),.47f*pulse*pulse),.18f);
        }
    }

    // offset.y is the clearance under the object, never the height of its pivot.
    sealed class FloorItem {
        public Transform model,contact;
        public Transform replacement;
        public int dye=-1;
        public int kind;
        public float size,radius,mobility,yaw,clearance;
        public Quaternion rotation;
        public Vector3 offset,velocity,airPosition,beforeFault,dropCentre;
        public Quaternion beforeTurn;
        public float beforeYaw;
        public bool falling,aloft,missing;
        public float snappedAt=-100,burnAt=-100;
        public Vector3 breakPoint;
        public bool scorched;
        public float pivot=>kind==4?.36f*size:0;

        public float Support(Quaternion rot){
            if(kind==4)return clearance; // The imported box has its origin at the base.
            Vector3 down=Quaternion.Inverse(rot)*Vector3.down;
            if(kind==0){
                // Peppermint lies in XY. At rest only the tube radius contributes.
                return size*(.0702f*Abs(down.z)+.283f*Abs(down.x)+.5f*Abs(down.y));
            }
            if(kind==1){
                // The two lower tips touch down first as the ornament tilts.
                float x=Abs(down.x);
                float tips=Max(down.y,Max(.951057f*x+.309017f*down.y,.587785f*x-.809017f*down.y));
                return size*Max(.21f*Abs(down.z),.58f*tips+.023f*Abs(down.z));
            }
            float cap=.578f*down.y+.115f*Sqrt(down.x*down.x+down.z*down.z);
            float wire=.638f*down.y+.104f*Sqrt(down.x*down.x+down.y*down.y)+.018f*Abs(down.z);
            return size*Max(.49f,Max(cap,wire));
        }
        public Vector3 Position=>falling?dropCentre-rotation*(Vector3.up*pivot):offset+Vector3.up*Support(rotation);
        public void Contact(Vector3 p,float air){
            contact.gameObject.SetActive(!missing&&air<.72f);
            p.y=.003f;
            Quaternion angle=Quaternion.Euler(0,yaw,0);
            if(kind==0)p+=angle*(Vector3.left*(.064f*size));
            contact.SetPositionAndRotation(p,angle*Quaternion.Euler(90,0,0));
            float width=kind==0?.72f:kind==4?2.1f:1.85f;
            contact.localScale=new Vector3(width,kind==0?2.21f:width,1)*size*Clamp01(1-air/.72f);
        }
    }
    FloorItem[] stock;
    Transform deerContact;
    float walk=.87f,stride,fright;
    void PlaceProps(){
        // Leave breathing room in the projected silhouette as well as on
        // the ground. Low items lead, tall toys sit further back. Art not
        // currently on display stays in reserve for the next delivery.
        int globeSlot=props.Length+parcelSizes.Length;
        var layout=new (int slot,float x,float depth,float yaw)[]{
            (0,-.433f,-.715f,71), (1,.069f,-.724f,-12),
            (2,-.791f,-.251f,45), (3,1.032f,.697f,17),
            (4,-1.329f,1.533f,16), (5,-1.651f,1.636f,-12),
            (6,.645f,-.624f,48), (8,.925f,2.885f,17),
            (12,-.878f,2.083f,-14), (13,.70f,.591f,13),
            (14,-.883f,.931f,-6), (15,1.488f,1.301f,8),
            (17,1.038f,-.542f,-11), (18,-.566f,-.332f,6),
            (19,1.211f,2.376f,-15), (globeSlot,-1.086f,-.462f,-10)
        };
        var shade=Mat("Shade",new Color(.008f,.014f,.052f,.95f));
        shade.mainTexture=Glow(11);
        deerContact=Quad("Hoof contact",shade);
        stock=new FloorItem[layout.Length];
        var wrap=NoelCraft.Case();var bow=NoelCraft.Cover();
        var starSetting=SetStar();var foil=Mat("NoelFoil",Color.white);
        for(int n=0;n<layout.Length;n++){
            var a=layout[n];
            int i=a.slot;
            bool globe=i==globeSlot,box=i>=props.Length&&!globe;
            float size=globe?.354f:i==5?.266f:box?parcelSizes[i-props.Length]:BaseSize(i);
            int k=globe||box||FloorToy(i)?4:i%4;
            var item=stock[n]=new FloorItem{
                kind=k,size=size,mobility=k==4?.54f:k<2?.75f:1,
                model=globe?SnowDome(foil):box?StreetParcel(i-props.Length,size,wrap,bow):props[i],
                contact=Quad("Ground contact",shade),
                offset=new Vector3(a.x,0,a.depth),yaw=a.yaw,
                radius=size*(k==4?.665f:k==0?.55f:k==1?.58f:.5f),
                rotation=Quaternion.Euler(0,a.yaw,0)*Quaternion.Euler(k==0?90:k==1?43.5f:0,0,k==4||k<2?0:i*31-60)
            };
            if(k==1){
                item.model.GetComponent<MeshFilter>().sharedMesh=starSetting;
                item.model.GetComponent<MeshRenderer>().sharedMaterial=foil;
            }
            if(box)item.dye=i-props.Length;
            switch(i){
                case 1:
                    item.replacement=props[9];
                    item.replacement.GetComponent<MeshRenderer>().sharedMaterial=Metal(new Color(.49f,.82f,1),.62f);
                    break;
                case 2:
                    item.model.GetComponent<MeshRenderer>().sharedMaterial=Metal(new Color(.99f,.46f,.56f),.72f);
                    item.replacement=props[7];break;
                case 4:item.replacement=props[11];break;
                case 5:item.replacement=item.model;item.model=PlushRabbit(foil);break;
                case 6:
                    item.replacement=props[10];
                    item.replacement.GetComponent<MeshRenderer>().sharedMaterial=Metal(new Color(.67f,.43f,.96f),.75f);
                    break;
                case 8:item.replacement=ClockworkBot(foil);break;
                // Keep at least one ribboned box present even when several
                // fall through the fault together.
                case 13:item.replacement=StreetParcel(4,size,wrap,bow);break;
                case 14:item.replacement=RocketToy(foil);break;
            }
            if(item.replacement!=null){
                item.replacement.localScale=Vector3.one*size;
                item.replacement.gameObject.SetActive(false);
            }
            if(!box)item.model.localScale=Vector3.one*size;
            item.airPosition=item.Position;
            item.model.SetPositionAndRotation(item.Position,item.rotation);
            item.Contact(item.Position,0);
        }
        SetNeighbours(foil,shade,wrap,bow);
    }
    public void GroundHit(Vector3 where,float strength){
        strength=Clamp01(strength);
        if(Theme=="moon"&&strength>.12f)KickDust(where,strength);
        fright=Max(fright,strength);
        foreach(var a in stock){
            if(a.missing||a.falling||a.aloft||a.model.position.y-a.Support(a.rotation)>.38f)continue;
            Vector3 delta=a.offset-where;delta.y=0;
            float amplitude=strength*Clamp01(1-delta.magnitude/2.55f)*a.mobility;
            a.velocity+=amplitude*(delta.normalized*1.26f+Vector3.up*3.2f);
        }
    }
    static void Nudge(FloorItem item,Vector3 source,float r,float dt){
        if(item.missing||item.falling||item.aloft||item.offset.y>.15f)return;
        var separation=item.offset-source;separation.y=0;
        float overlap=r+item.radius-separation.magnitude;
        if(overlap>0)item.velocity+=separation.normalized*(overlap*87*dt);
    }
    static void Separate(FloorItem a,FloorItem b){
        if(a.missing||b.missing||a.falling||b.falling||a.aloft||b.aloft||Abs(a.offset.y-b.offset.y)>.24f)return;
        Vector3 n=a.offset-b.offset;n.y=0;
        float range=a.radius+b.radius;
        if(n.sqrMagnitude>=range*range)return;
        float d=n.magnitude;
        n=d<.0001f?Vector3.right:n/d;
        float inv=1/(a.mobility+b.mobility);
        Vector3 fix=n*((range-d)*inv);
        a.offset+=fix*a.mobility;b.offset-=fix*b.mobility;
        float close=Vector3.Dot(a.velocity-b.velocity,n);
        if(close>=0)return;
        Vector3 impulse=n*(-1.34f*close*inv);
        a.velocity+=impulse*a.mobility;b.velocity-=impulse*b.mobility;
    }
    // Advance the two physical lips before the contact solve. The fault mesh
    // and its support test use the very same sample spacing and displacement.
    float faultSlide,faultVisibility,deerBank;
    bool faultLive;
    Vector3 leftBank,rightBank;
    void MoveBanks(float t){
        if(!faultLive){
            faultLive=true;
            deerBank=Sign(Sin(walk));
            foreach(var item in stock){
                item.beforeFault=item.offset;
                item.beforeFault.y=0;
                item.beforeTurn=item.rotation;
                item.beforeYaw=item.yaw;
            }
        }
        float rupture=StepAt(t,.074f,.79f),second=StepAt(t,1.217f,1.32f);
        float shake=GateAt(t,.03f,.21f,1.37f,1.91f);
        faultSlide=rupture*(.833f+.167f*second+.035f*Sin(t*51)*shake);
        faultSlide*=1-StepAt(t,2.52f,2.82f);
        faultVisibility=1-StepAt(t,2.73f,2.87f);
        for(int i=0;i<2;i++){
            int side=2*i-1;
            var delta=new Vector3(side*faultSlide*.648f,.012f*Sin((t+i)*49)*shake,
                side*shake*(.083f*Sin(t*29)+.11f*second));
            slidingStones[i].position=delta;
            if(i==0)leftBank=delta;else rightBank=delta;
        }
        foot.gameObject.SetActive(faultSlide<.025f||faultVisibility<.02f);
    }
    static float LipX(Vector3 shift,float z){
        float row=Clamp01((z-shift.z+4.96f)/13.46f)*144;
        int k=Min(143,FloorToInt(row));
        return shift.x+Lerp(BreakEdge(k/144f),BreakEdge((k+1)/144f),row-k);
    }
    bool Unsupported(Vector3 p,float clearance){
        if(!faultLive||faultSlide<.025f||faultVisibility<.02f)return false;
        return p.x>LipX(leftBank,p.z)+clearance&&p.x<LipX(rightBank,p.z)-clearance;
    }
    // The two shocks throw a nearby loose parcel and then a lighter bauble
    // inwards. They follow the ordinary drag, gravity and landing checks.
    void QuakeImpulse(bool second){
        FloorItem nearest=null;
        float best=float.PositiveInfinity;
        foreach(var a in stock){
            if(a.missing||a.falling||a.offset.y>.13f||(second?a.kind!=2&&a.kind!=3:a.kind!=4))continue;
            float distance=Abs(a.offset.x)+.63f*Abs(a.offset.z+.55f);
            if(distance<best){nearest=a;best=distance;}
        }
        if(nearest==null)return;
        Vector3 p=nearest.offset;
        float duration=second?.52f:.735f;
        float travel=(1-Exp(-.35f*duration))/.35f;
        float z=Clamp(p.z-1.27f,-.66f,.84f);
        float x=(LipX(leftBank,z)+LipX(rightBank,z))*.5f;
        nearest.velocity=new Vector3((x-p.x)/travel,6.5f*duration-p.y/duration,(z-p.z)/travel);
    }
    void Descend(FloorItem item,float dt){
        // From the instant of support loss the pivot follows the centre of
        // mass, so a tumbling box no longer rotates around its bottom corner.
        if(!item.falling){
            item.dropCentre=item.Position+Vector3.up*item.pivot;
            item.falling=true;
            item.contact.gameObject.SetActive(false);
        }
        if(item.dropCentre.y< -3.1f)return;
        item.velocity.y-=13*dt;
        Vector3 p=item.dropCentre+item.velocity*dt;
        float low=LipX(leftBank,p.z)+.8f*item.radius;
        float high=LipX(rightBank,p.z)-.8f*item.radius;
        if(low<high&&(p.x<low||p.x>high)){
            p.x=Clamp(p.x,low,high);
            item.velocity.x*=-.21f;
        }
        item.dropCentre=p;
        item.rotation=Quaternion.Euler(dt*131,dt*68,dt*Sign(item.beforeFault.x)*189)*item.rotation;
        if(p.y< -3.1f)item.model.gameObject.SetActive(false);
    }
    // Parcels lost completely out of sight get a new delivery trajectory.
    // The existing solver handles other parcels, the edge of the ice and boots.
    void ScatterDelivery(FloorItem item){
        float Drift()=>(float)parcelRng.NextDouble()*2-1;
        float r=item.radius;
        item.offset.z=Clamp(item.offset.z+.62f*Drift(),-.74f,cam.aspect>1?2.18f:3.09f);
        float edge=.238f*(6+item.offset.z)-r;
        item.offset.x=Clamp(.81f*item.offset.x+.71f*Drift(),-edge,edge);
        item.velocity=new Vector3(Drift(),0,Drift())*(.58f*item.mobility);
    }
    void RestoreFloor(bool redeliver=false){
        if(!faultLive)return;
        faultLive=false;
        foot.gameObject.SetActive(true);
        foreach(var item in stock){
            if(!item.falling)continue;
            item.offset=item.beforeFault;
            // The returning mail falls from above the frame, with staggered
            // heights. Rescue instead restores the supported pose immediately.
            item.velocity=Vector3.zero;
            if(redeliver&&Theme=="plaza"){
                item.rotation=item.beforeTurn;item.yaw=item.beforeYaw;
                item.falling=false;
                QueueParcel(item);
                continue;
            }
            if(redeliver){
                Restock(item);
                ScatterDelivery(item);
                item.offset.y=5.8f+1.63f*Abs(item.offset.x);
                item.velocity.y=-3.4f;
            }
            item.rotation=item.beforeTurn;
            item.yaw=item.beforeYaw;
            item.falling=false;
            item.airPosition=item.Position;
            item.model.SetPositionAndRotation(item.Position,item.rotation);
            item.model.gameObject.SetActive(true);
            item.Contact(item.Position,0);
        }
    }
    readonly System.Random parcelRng=new System.Random();
    bool swappedInWell;
    void Restock(FloorItem item){
        // Reuse meshes of the same support class, retaining the solver's
        // collision radius, velocity and contact shadow. Never swap in view.
        if(item.dye>=0){
            int i=item.dye;
            var choice=parcelDyes[i];
            int start=parcelRng.Next(wrapPalette.Length);
            for(int j=0;j<wrapPalette.Length;j++){
                var next=wrapPalette[(start+j)%wrapPalette.Length];
                if(next==choice)continue;
                bool repeated=false;
                foreach(var other in stock){
                    if(other.dye<0||other==item)continue;
                    Color c=parcelDyes[other.dye];
                    if(Abs(c.r-next.r)+Abs(c.g-next.g)+Abs(c.b-next.b)<.32f){repeated=true;break;}
                }
                if(repeated)continue;
                parcelDyes[i]=next;
                break;
            }
        }
        if(item.replacement==null)return;
        Transform previous=item.model;
        previous.gameObject.SetActive(false);
        item.model=item.replacement;
        item.replacement=previous;
        item.model.gameObject.SetActive(true);
    }
    void GroundStep(float dt,Nicholas santa){
        RefillFloor(dt);
        // Other themes still shuffle their hidden stock. The plaza lets the
        // actual objects land from the black hole before resuming physics.
        bool inside=Theme!="plaza"&&spectacle==8&&time-began>2.3f&&time-began<4.6f;
        if(inside&&!swappedInWell)foreach(var item in stock){
            if(item.falling)continue;
            if(parcelRng.Next(3)==0)Restock(item);
            ScatterDelivery(item);
        }
        swappedInWell=inside;
        if(winterId==31){
            float age=WinterAct.Get(31).Local(time-winterStart);
            if(age<2.88f)MoveBanks(age);
            else if(faultLive){
                MoveBanks(2.91f);
                RestoreFloor(true);
            }
        }
        Vector3 left=santa.BootL,right=santa.BootR;
        float gust=prankTimes[5]<0?0:GateAt(WinterAct.Get(12).Local(time-prankTimes[5]),.05f,.34f,.72f,.98f);
        float brace=GateAt(cyclonePhase,.036f,.187f,.692f,.911f);
        float fall=InverseLerp(.68f,.843f,gravityPhase);
        float floating=StepAt(gravityPhase,.223f,.46f)*(1-fall*fall);
        float fieldTime=gravityPhase*Stage.EffectTime(0)-.08f;
        if(Theme=="plaza")floating=PlazaArc.Rise(fieldTime);
        // Hold the route during liftoff and when planting the hooves against
        // the storm. Keep the heading continuous when normal walking resumes.
        float rate=faultLive?0:(.36f+.66f*fright)*(1-Max(floating,Max(brace,.8f*gust)));
        walk+=dt*rate;
        // Keep the outer footpaths clear for the cub and penguins.
        float reach=cam.aspect>1?1.39f:.992f;
        float x=reach*Sin(walk)+(cam.aspect>1?0:.168f),z=2.29f-.32f*Sin(walk)-.53f*Cos(walk);
        if(faultLive){
            // Keep the deer on its original bank, clear of the spreading gap.
            float outwards=StepAt(faultSlide,0,.54f)*faultVisibility;
            x=Lerp(x,deerBank*Max(Abs(x),1.33f),outwards);
        }
        if(cam.aspect>1)z=1.7f+.66f*(z-2.38f);
        var tangent=new Vector3(reach*Cos(walk),0,-.32f*Cos(walk)+.53f*Sin(walk));
        stride+=dt*(rate*tangent.magnitude*13.4f+floating*13.6f+brace*2.2f);
        Shader.SetGlobalFloat("_Stride",stride);
        fright=MoveTowards(fright,0,dt*.83f);
        var facing=Quaternion.LookRotation(tangent,Vector3.up);
        float lift=0;
        var body=Quaternion.identity;
        if(floating>0){
            // Legs keep paddling after the light objects rise. A separate
            // oscillation in pitch and bank keeps the torso from looking rigid.
            float beat=gravityPhase*PI*4;
            if(Theme=="plaza"){
                float side=PlazaArc.Side(fieldTime);
                x=Lerp(x,side*(PlazaArc.Tangent*(6+z)*cam.aspect-.62f),Abs(side));
            }else x=Lerp(x,flightBank*(1.19f+.16f*Sin(beat)),floating);
            z+=floating*(.44f+.23f*Cos(beat));
            lift=floating*(Theme=="plaza"?2.81f:.75f+.19f*Sin(beat)+.046f*Sin(stride));
            body=Quaternion.Euler(floating*(-13+19*Cos(beat)),0,floating*flightBank*23*Sin(beat));
        }else if(brace>0||gust>0){
            // The tornado pulls inwards. The crosswind blows from the left.
            float tug=Max(brace,gust);
            float side=brace>0?flightBank:-1;
            float flutter=Sin(time*19)+.48f*Cos(time*29);
            x=Lerp(x,flightBank*1.24f,brace)+.28f*gust-side*tug*(.056f+.027f*flutter);
            z+=.23f*tug;
            var intoWind=Quaternion.LookRotation(new Vector3(-side,0,-.45f),Vector3.up);
            facing=Quaternion.Slerp(facing,intoWind,tug);
            body=Quaternion.Euler(tug*(4+1.55f*flutter),0,side*tug*3.5f);
            lift=.034f*tug;
        }
        deer.SetPositionAndRotation(new Vector3(x,lift,z),facing*body*Quaternion.Euler(8*Reply(0,time),0,0));
        deerContact.SetPositionAndRotation(new Vector3(x,.002f,z),facing*Quaternion.Euler(90,0,0));
        float shade=Unsupported(deer.position,-.36f)?0:1-StepAt(lift,.03f,.56f);
        deerContact.localScale=new Vector3(.79f,1.5f,1)*shade;
        int steps=Max(1,CeilToInt(dt*90));
        float h=dt/steps;
        for(int step=0;step<steps;step++){
            foreach(var item in stock){
                if(item.missing||item.aloft)continue;
                if(item.falling){Descend(item,h);continue;}
                if(lift<.17f)Nudge(item,deer.position,.205f,h);
                // Only a boot at prop height can push it. The spine and head
                // never participate, so lifting the avatar cannot displace gifts.
                float top=item.kind==4?item.size:2*item.Support(item.rotation);
                if(left.y<=.16f+top)Nudge(item,left,.18f,h);
                if(right.y<=.16f+top)Nudge(item,right,.18f,h);
                var v=item.velocity;
                // Gusts roll loose ornaments. Heavier parcels merely skid, and
                // the normal contact solver keeps them clear of each other.
                if(gust>0)v.x+=h*gust*item.mobility*(1.24f+.39f*Sin(time*16+item.offset.z*4));
                bool up=item.offset.y>0||v.y>0;
                float friction=Exp(-h*(up?.35f:item.kind==2||item.kind==3?2.1f:4.8f));
                v.x*=friction;v.z*=friction;
                if(up)v.y-=(Theme=="moon"?5.2f:13)*h;
                var p=item.offset+v*h;
                if(p.y<=0&&Unsupported(p,.14f*item.radius)){
                    item.velocity=v;
                    Descend(item,h);
                    continue;
                }
                if(p.y<=0){p.y=0;v.y=v.y<-.72f?-v.y*.24f:0;}
                float edge=.238f*(6+p.z)-item.radius;
                if(Abs(p.x)>edge){p.x=Sign(p.x)*edge;v.x=-Sign(p.x)*Abs(v.x)*.30f;}
                float backEdge=cam.aspect>1?2.21f:3.14f;
                if(p.z<-.76f||p.z>backEdge){p.z=Clamp(p.z,-.76f,backEdge);v.z*=-.35f;}
                var delta=p-item.offset;delta.y=0;
                if(delta.sqrMagnitude>1e-10f){
                    if(item.kind==2||item.kind==3){
                        var roll=Quaternion.AngleAxis(delta.magnitude*Rad2Deg/item.radius,Vector3.Cross(Vector3.up,delta));
                        var axis=roll*item.rotation*Vector3.up;
                        // A bauble cannot balance on its wire loop.
                        if(axis.y<-.53f){
                            var horizontal=new Vector3(axis.x,0,axis.z).normalized;
                            roll=Quaternion.FromToRotation(axis,horizontal*.848f-Vector3.up*.53f)*roll;
                        }
                        item.rotation=roll*item.rotation;
                    }
                    else{
                        float yaw=(delta.x*.83f-delta.z*.43f)*72;
                        item.yaw+=yaw;item.rotation=Quaternion.AngleAxis(yaw,Vector3.up)*item.rotation;
                    }
                }
                item.offset=p;item.velocity=v.sqrMagnitude<.000005f?Vector3.zero:v;
            }
            for(int i=0;i<stock.Length;i++)
                for(int j=i+1;j<stock.Length;j++)Separate(stock[i],stock[j]);
        }
        foreach(var a in stock){
            if(a.missing||a.aloft)continue;
            var position=a.Position;
            a.model.SetPositionAndRotation(position,a.rotation);
            if(a.kind!=4)a.model.localScale=Vector3.one*a.size;
            if(a.falling||Unsupported(position,-.72f*a.radius))a.contact.gameObject.SetActive(false);
            else a.Contact(position,a.offset.y);
        }
    }
}
}
