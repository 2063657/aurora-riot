using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Nicholas {
    // Capture the posed surface once, retaining the rig's actual costume coordinates.
    public SkinnedMeshRenderer BlockSkin=>skin;
    public bool GreenBlocks=>workshop;
    void BlocksPose(int id,float t,ref float w,ref Vector3 p,ref Quaternion q,ref Vector3 spine,
                    ref Vector3 head,ref Vector3 hips,ref Limbs l,ref Limbs r,ref float fluff){
        float A(float a,float b)=>Arc(t,a,b);
        float B(float a,float b,float c,float d)=>Beat(t,a,b,c,d);
        float check=B(.08f,.34f,.59f,.98f);
        float lockUp=B(.58f,.98f,5.24f,5.58f);
        float glitch=Sin(37*t)*B(.25f,.51f,.65f,.91f);
        float lookUp=B(5.16f,5.46f,5.565f,5.66f);
        float bonk=A(5.585f,5.84f);
        float flail=B(5.69f,5.88f,6.13f,6.46f);
        float sit=B(5.95f,6.15f,6.65f,7.16f);
        float rock=Sin((t-6.15f)*14)*B(6.14f,6.26f,6.33f,6.67f);
        float dizzy=B(6.21f,6.46f,7.06f,7.51f);
        float stand=A(6.74f,7.24f),stumble=A(7.06f,7.49f);
        float step=Sin(23*t)*flail;
        float bend=.11f*check+.14f*bonk+.11f*stand;
        p+=V(.025f*glitch+.118f*flail+.19f*stumble,-bend+.095f*flail-.49f*sit+.065f*rock,.245f*sit+.048f*step);
        q=Quaternion.Euler(0,7*check-14*sit,4*glitch+5*flail);
        spine=V(-12*check+7*lockUp-27*bonk+26*flail+23*sit-32*stand,12*glitch,9*step+18*rock-16*stumble);
        head=V(-30*check+7*lockUp+34*lookUp-23*bonk-29*sit,24*check+17*dizzy*Sin(11*t),8*glitch+18*dizzy*Sin(7*t));
        fluff=20*glitch+35*bonk-23*rock+15*flail;
        l.palm=V(-.62f+.28f*check-.28f*lockUp-.19f*flail,.39f+.22f*check+.29f*lockUp+.53f*flail+.28f*step,-.31f-.4f*check-.23f*bonk);
        r.palm=V(.62f-.33f*check+.26f*lockUp+.17f*flail,.35f+.35f*check+.18f*lockUp+.61f*flail-.35f*step,-.29f-.45f*check-.23f*bonk);
        l.palm=Vector3.Lerp(l.palm,V(-.62f,-.23f,.04f),sit);
        r.palm=Vector3.Lerp(r.palm,V(.24f,1.03f,-.21f),dizzy);
        l.foot+=V(-.075f*lockUp,bend+.29f*Max(0,step),-.18f*flail);
        r.foot+=V(.097f*lockUp+.21f*stumble,bend+.29f*Max(0,-step)+.17f*stumble,.13f*flail);
        l.foot=Vector3.Lerp(l.foot,V(-.42f,-.14f+.2f*Max(rock,0),-.53f),sit);
        r.foot=Vector3.Lerp(r.foot,V(.43f,-.14f+.16f*Max(-rock,0),-.57f),sit);
        l.toe.x=r.toe.x=51*sit;
        Feel(lockUp+lookUp+flail,bonk+sit,0,check+dizzy);
    }
}

sealed partial class Plaza {
    // A compact grid of textured solids, not a cloud of camera-facing sprites.
    // Shared draw and deterministic ballistic arcs avoid hundreds of rigidbodies.
    sealed class BlockSet {
        const float Grid=.089f, Half=Grid*.485f;
        const int Stride=12;
        struct Cell {
            public Vector3 start,stop,axis;
            public Quaternion rest;
            public Vector2 uv;
            public float error,launch,flight,rebound,spin,recall,bend,snap;
        }
        readonly Dictionary<Vector3Int,int> grid=new Dictionary<Vector3Int,int>(1536);
        readonly List<Vector3> positions=new List<Vector3>();
        readonly List<Vector2> coords=new List<Vector2>();
        readonly List<int> ids=new List<int>();
        readonly Mesh pose=new Mesh{name="Capture of Santa",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        readonly Mesh mesh=new Mesh{name="Christmas mosaics",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        readonly Material material=Mat("PixelEnamel",Color.white);
        static readonly int[] cube={0,1,3,0,3,2,4,6,7,4,7,5,0,4,5,0,5,1,2,3,7,2,7,6,0,2,6,0,6,4,1,5,7,1,7,3,8,9,11,8,11,10};
        Cell[] cells=new Cell[2048];
        Vector3[] centers;
        Vector4[] paint,rotation;
        readonly float[] heights=new float[33*42];
        int count;
        SkinnedMeshRenderer subject;
        bool wasHidden;
        public BlockSet(Transform parent){
            mesh.MarkDynamic();
            material.mainTexture=Resources.Load<Texture>("Velvet");
            Show("Little pieces of Santa",mesh,material,parent);
        }
        public void Clear(){
            if(subject!=null)subject.forceRenderingOff=wasHidden;
            subject=null;
            count=0;
            if(centers!=null)mesh.SetSubMesh(0,new UnityEngine.Rendering.SubMeshDescriptor(0,0));
        }
        void Sample(Vector3 p,Vector2 uv){
            var key=Vector3Int.FloorToInt(p/Grid);
            if(key.y<0)return;
            Vector3 center=((Vector3)key+Vector3.one*.5f)*Grid;
            float err=(p-center).sqrMagnitude+.047f*(p.z-center.z);
            if(!grid.TryGetValue(key,out int i)){
                if(count==cells.Length)System.Array.Resize(ref cells,count*2);
                i=count++;grid.Add(key,i);
                cells[i].start=center;
            }else if(cells[i].error<=err)return;
            cells[i].error=err;cells[i].uv=uv;
        }
        void Capture(Nicholas santa){
            subject=santa.BlockSkin;wasHidden=subject.forceRenderingOff;
            material.SetFloat("_Green",santa.GreenBlocks?1:0);
            subject.BakeMesh(pose);
            pose.GetVertices(positions);pose.GetUVs(0,coords);
            Matrix4x4 world=subject.transform.localToWorldMatrix;
            grid.Clear();count=0;
            for(int i=0;i<positions.Count;i++)positions[i]=world.MultiplyPoint3x4(positions[i]);
            // Subdivide only the long triangles so the large coat panels do not leave holes.
            for(int g=0;g<pose.subMeshCount;g++){
                pose.GetTriangles(ids,g);
                for(int k=0;k<ids.Count;k+=3){
                    int a=ids[k],b=ids[k+1],c=ids[k+2];
                    Vector3 x=positions[a],y=positions[b]-x,z=positions[c]-x;
                    float width=Max(y.sqrMagnitude,Max(z.sqrMagnitude,(z-y).sqrMagnitude));
                    int n=Clamp(CeilToInt(Sqrt(width)/(Grid*.51f)),1,16);
                    for(int i=0;i<n;i++)for(int j=0;j<n-i;j++){
                        float u=(i+.3333f)/n,v=(j+.3333f)/n;
                        Sample(x+y*u+z*v,coords[a]*(1-u-v)+coords[b]*u+coords[c]*v);
                    }
                }
            }
            if(count==0)return;
            // Scatter toward low spots in a lumpy heap. A coarse height map
            // supports later arrivals without simulating a thousand rigid bodies.
            int last=0;
            for(int i=1;i<count;i++)if(cells[i].start.y>cells[last].start.y)last=i;
            var top=cells[last];cells[last]=cells[0];cells[0]=top;
            System.Array.Clear(heights,0,heights.Length);
            for(int seat=0;seat<count;seat++){
                int tile=0;
                float best=99,x=0,z=0;
                for(int pick=0;pick<5;pick++){
                    int key=seat*101+pick*3;
                    float a=6.283185f*SeedFx(key+528);
                    float r=Pow(SeedFx(key+529),.72f);
                    float dz=.11f+1.82f*r*Sin(a);
                    float dx=(1.11f+.185f*dz)*r*Cos(a);
                    int pos=RoundToInt(dx/.103f+16)+33*RoundToInt(dz/.103f+20);
                    float energy=heights[pos]+.136f*SeedFx(key+530)+.43f*r*r+.075f*Sin(dx*6+dz*3);
                    if(energy>=best)continue;
                    best=energy;tile=pos;x=dx;z=dz;
                }
                ref var block=ref cells[seat];
                float lift=SeedFx(seat+690),jitter=SeedFx(seat+354);
                float baseY=heights[tile];
                float tip=baseY<.01f?0:1;
                float angle=Signed(seat+177)*45;
                block.rest=Quaternion.Euler(tip*Signed(seat+57)*29,angle,tip*Signed(seat+633)*31);
                block.stop=P(x,baseY+Half+.005f+tip*.013f,z);
                heights[tile]+=Grid*(1+.09f*jitter);
                block.axis=P(Signed(seat+544),Signed(seat+988),Signed(seat+6)).normalized;
                block.launch=1.417f+.123f*jitter+.48f*baseY;
                float speed=1.62f+lift*2.37f;
                block.flight=(speed+Sqrt(Max(.01f,speed*speed+32*(block.start.y-block.stop.y))))/16;
                block.rebound=.118f+.121f*lift;
                block.spin=(seat%2==0?1:-1)*(360+360*Round(jitter));
                block.snap=4.073f+.399f*block.start.y+.087f*jitter;
                block.recall=block.snap-.59f-.23f*lift;
                block.bend=.25f*Signed(seat+43);
            }
            if(centers==null||centers.Length<count*Stride){
                int capacity=Max(1024,Mathf.NextPowerOfTwo(count));
                centers=new Vector3[capacity*Stride];paint=new Vector4[centers.Length];rotation=new Vector4[centers.Length];
                var shape=new Vector4[centers.Length];
                var indices=new int[capacity*cube.Length];
                for(int i=0;i<capacity;i++){
                    for(int j=0;j<Stride;j++){
                        int x=(j&1)*2-1,y=(j&2)-1,z=(j&4)/2-1;
                        shape[i*Stride+j]=j<8?new Vector4(x,y,z,0):new Vector4(x,0,y,1);
                    }
                    for(int j=0;j<cube.Length;j++)indices[i*cube.Length+j]=i*Stride+cube[j];
                }
                mesh.Clear();mesh.vertices=centers;mesh.SetUVs(0,shape);mesh.triangles=indices;
            }
            mesh.SetSubMesh(0,new UnityEngine.Rendering.SubMeshDescriptor(0,count*cube.Length));
            mesh.bounds=new Bounds(Vector3.up,Vector3.one*12);
        }
        public void Render(float t,Nicholas santa,Plaza plaza){
            if(subject==null)Capture(santa);
            if(count==0)return;
            subject.forceRenderingOff=t>=1.047f&&t<5.195f;
            float grow=GateAt(t,.93f,1.05f,5.195f,5.30f);
            for(int i=0;i<count;i++){
                ref var b=ref cells[i];
                Vector3 p=b.start;
                float age=t-b.launch;
                Quaternion q=Quaternion.identity;
                float pulse=GateAt(t,.96f,1.056f,1.084f,1.28f);
                if(t>=b.recall){
                    float u=InverseLerp(b.recall,b.snap,t),rise=SmoothStep(0,1,u);
                    p=Vector3.Lerp(b.stop,b.start,rise);
                    p.y+=.46f*Sin(PI*u);
                    p.x+=b.bend*Sin(PI*u*2);
                    p.z-=.26f*Sin(PI*u);
                    q=Quaternion.AngleAxis(b.spin*(1-rise),b.axis)*Quaternion.Slerp(b.rest,Quaternion.identity,rise);
                    pulse=GateAt(u,0,.27f,.52f,.9f)*.55f+GateAt(t,b.snap-.051f,b.snap,b.snap+.02f,b.snap+.14f);
                    if(i%7==0&&u>0&&u<1)plaza.stars.Dot(p,.16f,Tint(Ice,.65f*Sin(PI*u)),u*2);
                }else if(age>0){
                    float land=age-b.flight;
                    float u=Clamp01(age/b.flight),bounce=Clamp01(land/b.rebound);
                    p=Vector3.Lerp(b.start,b.stop,.86f*u+.14f*bounce);
                    p.y=Lerp(b.start.y,b.stop.y,u)+8*b.flight*b.flight*u*(1-u);
                    float rebound=b.rebound;
                    for(int k=0;k<3&&land>0;k++){
                        if(land<rebound){p.y+=8*land*(rebound-land);break;}
                        land-=rebound;rebound*=.46f;
                    }
                    q=Quaternion.AngleAxis(b.spin*(u+.19f*Sin(PI*bounce)),b.axis)*Quaternion.Slerp(Quaternion.identity,b.rest,bounce);
                    pulse=.55f*(1-StepAt(age,.014f,.18f))+.41f*GateAt(age-b.flight,-.044f,.014f,.042f,.146f);
                }
                if(i==0){
                    // The last misbehaving brick hangs above the hat for a comic beat.
                    if(t>5.2f)p=santa.HatTop;
                    float stray=GateAt(t,4.02f,4.74f,5.44f,5.59f);
                    p=Vector3.Lerp(p,santa.HatTop+P(.17f*Sin(t*7),1.03f,-.085f),stray);
                    q*=Quaternion.Euler(0,390*t*stray,0);
                    pulse+=stray*.8f;
                }
                float size=i==0?Lerp(grow,2.1f,GateAt(t,4.12f,4.72f,5.56f,5.63f)):grow;
                var shade=new Vector4(b.uv.x,b.uv.y,pulse,Half*size);
                var spin=new Vector4(q.x,q.y,q.z,q.w);
                for(int j=i*Stride;j<(i+1)*Stride;j++){
                    centers[j]=p;paint[j]=shade;rotation[j]=spin;
                }
            }
            mesh.vertices=centers;mesh.SetUVs(1,paint);mesh.SetUVs(2,rotation);
            mesh.bounds=new Bounds(Vector3.up,Vector3.one*12);
        }
    }
    BlockSet mosaic;
    void BuildBlocks(Transform parent){mosaic=new BlockSet(parent);}
    void StopBlocks(){mosaic?.Clear();}
    void BlocksFrame(float t,Nicholas santa){
        if(t>=.93f&&t<5.64f)mosaic.Render(t,santa,this);
        else if(previous<5.64f&&t>=5.64f)mosaic.Clear();
        if(t<1.17f||t>=3.16f&&t<5.26f){
            float height=t<1.17f?2.52f*StepAt(t,.09f,1.04f):2.55f*StepAt(t,3.59f,5.21f);
            float f=t<1.17f?GateAt(t,.04f,.19f,1.01f,1.17f):GateAt(t,3.27f,3.69f,5.03f,5.26f);
            if(f>0)for(int i=0;i<42;i++){
                float angle=(float)i/42*PI*2+t*5;
                float r=.73f+.35f*Sin(height*1.1f);
                var a=P(r*Cos(angle),height,.61f*Sin(angle));
                var b=P(r*Cos(angle+.096f),height,.61f*Sin(angle+.096f));
                lines.Line(a,b,.022f,Tint(Ice,.83f*f));
                if(i%4==0)stars.Dot(a,.166f,Tint(Color.white,.91f*f),angle);
                haze.Dot(a,.235f,Tint(Ice,.21f*f));
            }
        }
        if(t>=1.42f&&previous<1.42f){Burst(santa.center,Ice,46,2.44f);GroundHit(Vector3.zero,.78f);}
        if(t>=5.2f&&previous<5.2f)Burst(santa.center,Amber,37,1.3f);
        if(t>=5.585f&&previous<5.585f)Burst(santa.HatTop,Ice,22,1.11f);
        if(t>=6.15f&&previous<6.15f)GroundHit(Vector3.zero,.78f);
    }
}
}
