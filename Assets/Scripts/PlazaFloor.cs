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
        public int kind;
        public float size,radius,mobility,yaw;
        public Quaternion rotation;
        public Vector3 offset,velocity,airPosition;

        public float Support(Quaternion rot){
            if(kind==4)return 0; // The imported box has its origin at the base.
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
        public Vector3 Position=>offset+Vector3.up*Support(rotation);
        public void Contact(Vector3 p,float air){
            contact.gameObject.SetActive(air<.72f);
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
        // X, depth, yaw. Keep the front of the stage open for the avatar.
        var layout=new Vector3[]{
            new Vector3(-.89f,-.57f,65),new Vector3(1.10f,-.35f,23),
            new Vector3(-.76f,.28f,45),new Vector3(1.36f,1.24f,15),
            new Vector3(1.24f,1.90f,54),new Vector3(-1.36f,1.26f,-38),
            new Vector3(.73f,-.49f,48),new Vector3(-1.25f,.05f,-9),
            new Vector3(-.90f,1.58f,116),new Vector3(.76f,.80f,-24),
            new Vector3(-1.44f,2.15f,-63),new Vector3(.89f,2.38f,33),
            new Vector3(-1.06f,.78f,24),new Vector3(1.08f,.36f,-28),new Vector3(-1.17f,2.68f,13),
            new Vector3(1.63f,2.53f,-19),new Vector3(-1.54f,1.79f,-11)
        };
        var shade=Mat("Shade",new Color(.008f,.014f,.052f,.95f));
        shade.mainTexture=Glow(11);
        deerContact=Quad("Hoof contact",shade);
        stock=new FloorItem[layout.Length];
        var wrap=NoelCraft.Case();var bow=NoelCraft.Cover();
        var starSetting=SetStar();var foil=Mat("NoelFoil",Color.white);
        for(int i=0;i<layout.Length;i++){
            bool box=i>=props.Length;
            float size=box?parcelSizes[i-props.Length]:BaseSize(i);
            int k=box?4:i%4;
            var a=layout[i];
            var item=stock[i]=new FloorItem{
                kind=k,size=size,mobility=box?.54f:k<2?.75f:1,
                model=box?StreetParcel(i-props.Length,size,wrap,bow):props[i],
                contact=Quad("Ground contact",shade),
                offset=new Vector3(a.x,0,a.y),yaw=a.z,
                radius=size*(box?.665f:k==0?.55f:k==1?.58f:.5f),
                rotation=Quaternion.Euler(0,a.z,0)*Quaternion.Euler(k==0?90:k==1?43.5f:0,0,box||k<2?0:i*31-60)
            };
            if(k==1){
                item.model.GetComponent<MeshFilter>().sharedMesh=starSetting;
                item.model.GetComponent<MeshRenderer>().sharedMaterial=foil;
            }
            item.airPosition=item.Position;
            item.model.SetPositionAndRotation(item.Position,item.rotation);
            item.Contact(item.Position,0);
        }
        SetNeighbours(foil,shade);
    }
    public void GroundHit(Vector3 where,float strength){
        strength=Clamp01(strength);
        fright=Max(fright,strength);
        foreach(var a in stock){
            if(a.model.position.y-a.Support(a.rotation)>.38f)continue;
            Vector3 delta=a.offset-where;delta.y=0;
            float amplitude=strength*Clamp01(1-delta.magnitude/2.55f)*a.mobility;
            a.velocity+=amplitude*(delta.normalized*1.26f+Vector3.up*3.2f);
        }
    }
    static void Nudge(FloorItem item,Vector3 source,float r,float dt){
        if(item.offset.y>.15f)return;
        var separation=item.offset-source;separation.y=0;
        float overlap=r+item.radius-separation.magnitude;
        if(overlap>0)item.velocity+=separation.normalized*(overlap*87*dt);
    }
    static void Separate(FloorItem a,FloorItem b){
        if(Abs(a.offset.y-b.offset.y)>.24f)return;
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
    void GroundStep(float dt,Nicholas santa){
        Vector3 left=santa.BootL,right=santa.BootR;
        // Follow the path tangent, keeping hooves on the stones throughout a turn.
        float rate=.36f+.66f*fright;
        walk+=dt*rate;
        float x=1.39f*Sin(walk),z=2.38f-.40f*Sin(walk)-.61f*Cos(walk);
        if(cam.aspect>1)z=1.7f+.66f*(z-2.38f);
        var tangent=new Vector3(1.39f*Cos(walk),0,-.40f*Cos(walk)+.61f*Sin(walk));
        stride+=dt*rate*tangent.magnitude*13.4f;
        Shader.SetGlobalFloat("_Stride",stride);
        fright=MoveTowards(fright,0,dt*.83f);
        var facing=Quaternion.LookRotation(tangent,Vector3.up);
        deer.SetPositionAndRotation(new Vector3(x,0,z),facing);
        deerContact.SetPositionAndRotation(new Vector3(x,.002f,z),facing*Quaternion.Euler(90,0,0));
        deerContact.localScale=new Vector3(.79f,1.5f,1);
        int steps=Max(1,CeilToInt(dt*90));
        float h=dt/steps;
        for(int step=0;step<steps;step++){
            foreach(var item in stock){
                Nudge(item,deer.position,.205f,h);
                // Only a boot at prop height can push it. The spine and head
                // never participate, so lifting the avatar cannot displace gifts.
                float top=item.kind==4?item.size:2*item.Support(item.rotation);
                if(left.y<=.16f+top)Nudge(item,left,.18f,h);
                if(right.y<=.16f+top)Nudge(item,right,.18f,h);
                var v=item.velocity;
                bool up=item.offset.y>0||v.y>0;
                float friction=Exp(-h*(up?.35f:item.kind==2||item.kind==3?2.1f:4.8f));
                v.x*=friction;v.z*=friction;
                if(up)v.y-=13*h;
                var p=item.offset+v*h;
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
            var position=a.Position;
            a.model.SetPositionAndRotation(position,a.rotation);
            if(a.kind!=4)a.model.localScale=Vector3.one*a.size;
            a.Contact(position,a.offset.y);
        }
    }
}
}
