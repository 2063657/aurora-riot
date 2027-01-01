using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Plaza {
    // All lengths are relative to the viewport height. The UVs store
    // the signed distance across the bevel, opacity and physical opening.
    static Mesh LensPanes(int seed=7419){
        var v=new List<Vector3>();var uv=new List<Vector3>();var ids=new List<int>();
        var rng=new System.Random(seed);
        float R()=>(float)rng.NextDouble();
        void Cut(Vector3 a,Vector3 b,float w0,float w1,float opacity){
            Vector3 axis=(b-a).normalized;
            Vector3 n=Vector3.Cross(axis,Vector3.forward);
            // A small overlap joins the shoulders at sharp bends.
            a-=axis*(.29f*w0);b+=axis*(.29f*w1);
            int k=v.Count;
            v.Add(a-n*w0);v.Add(a+n*w0);v.Add(b-n*w1);v.Add(b+n*w1);
            uv.Add(new Vector3(-1,opacity,w0));uv.Add(new Vector3(1,opacity,w0));
            uv.Add(new Vector3(-1,opacity,w1));uv.Add(new Vector3(1,opacity,w1));
            ids.Add(k);ids.Add(k+1);ids.Add(k+2);ids.Add(k+2);ids.Add(k+1);ids.Add(k+3);
        }
        // Finer cracks fork only at a change in direction, then peter out.
        void Fork(Vector3 start,float angle,float width,float length,int n){
            Vector3 p=start;
            for(int j=0;j<n;j++){
                float u=(j+1f)/n;
                angle+=.56f*(R()-.5f);
                Vector3 q=p+CircleXY(angle)*(length/n*(.55f+.9f*R()));
                float next=Lerp(width,.00036f,u);
                Cut(p,q,width,next,.88f-.39f*u);
                if(j==1&&n>3&&R()<.52f)
                    Fork(q,angle+Sign(R()-.5f)*.57f,next*.67f,length*.42f,3);
                p=q;width=next;
            }
        }
        const int N=19;
        float[] radius={0,.009f,.02f,.034f,.053f,.08f,.113f,.162f,.222f,.307f,.426f,.57f,.77f};
        var nodes=new Vector3[N,radius.Length];var last=new int[N];
        float axisOffset=R()*2*PI,stretch=.78f+.4f*R();
        for(int i=0;i<N;i++){
            bool main=i%3==1;
            last[i]=main?10+(int)(R()*3):4+(int)(R()*4);
            float angle=axisOffset+(i+.77f*R())*2*PI/N;
            float width=main?.0037f+.00188f*R():.00094f+.00104f*R();
            float previous=width;
            for(int j=1;j<=last[i];j++){
                float theta=angle+(R()-.5f)*(j<4?.12f:.102f);
                Vector3 b=CircleXY(theta)*radius[j]*(.88f+.24f*R());
                b.x*=stretch;nodes[i,j]=b;
                Vector3 a=nodes[i,j-1];
                float taper=1-Pow((float)j/last[i],1.45f);
                float next=.00042f+taper*width*(.55f+.53f*R());
                Cut(a,b,previous,next,main?.96f:.76f);
                previous=next;
                if(main&&j>2&&j<last[i]&&R()<.58f)
                    Fork(b,theta+Sign(R()-.5f)*(.37f+.66f*R()),
                         next*(.33f+.25f*R()),(.022f+.14f*R())*Min(1,j*.18f),3+(int)(R()*5));
            }
        }
        // Interrupted polygonal bridges around the crushed patch. Skip
        // whole cells rather than drawing a uniform set of concentric rings.
        for(int i=0;i<N;i++)for(int j=1;j<=6;j++){
            int k=(i+1)%N;
            if(last[i]<j||last[k]<j||R()<.12f+.115f*j)continue;
            int to=j>1&&R()<.25f?j-1:j;
            Vector3 a=nodes[i,j],b=nodes[k,to];
            Vector3 m=Vector3.Lerp(a,b,.24f+.42f*R())*(.86f+.22f*R());
            float width=.00067f+.00084f*R();
            Cut(a,m,width,.67f*width,.8f);
            Cut(m,b,.67f*width,.89f*width,.79f);
        }
        for(int i=0;i<123;i++){
            float angle=R()*PI*2,r=.023f*Pow(R(),1.38f);
            Vector3 tip=CircleXY(angle)*r;
            Cut(tip,tip+CircleXY(angle+1.84f*(R()-.5f))*(.002f+R()*.011f),
                .00051f+R()*.00135f,.00034f,.49f+.46f*R());
        }
        var mesh=new Mesh{name="Impact fracture bevels"};
        mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(ids,0);return mesh;
    }
    readonly Transform[] cracks=new Transform[5];
    readonly Material[] panes=new Material[5];
    static readonly Vector2[] contactUV={
        new Vector2(.704f,.593f),new Vector2(.249f,.474f),new Vector2(.763f,.313f),
        new Vector2(.317f,.717f),new Vector2(.55f,.42f)
    };
    void Fracture(int i,Vector2 point,float age,float size,float visibility,float extend){
        if(age<0||visibility<=0)return;
        float h=NoelHeight(.306f);
        var shard=cracks[i];
        shard.gameObject.SetActive(true);
        shard.localPosition=P((point.x-.5f)*h*cam.aspect,(point.y-.5f)*h,.306f);
        shard.localScale=Vector3.one*(h*size);
        shard.localRotation=Quaternion.Euler(0,0,137.5f*i);
        panes[i].SetFloat("_Strike",age);
        panes[i].SetFloat("_Extent",extend);
        panes[i].SetColor("_Tint",Tint(Color.white,visibility));
    }
    void GlassStage(){
        cam.cullingMask=1<<8;
        backdrop.SetFloat("_GlassOnly",1);
    }
    void LensImpact(float sec,float end){
        bool live=sec>=0&&sec<end;
        window.gameObject.SetActive(live);if(!live)return;
        float h=NoelHeight(.31f);
        window.localScale=Vector3.one*h*1.29f;
        GlassStage();
        window.localPosition=P((hitPrint.x-.5f)*cam.aspect*h,(hitPrint.y-.5f)*h,.31f);
        glass.SetFloat("_Strike",sec);
        glass.SetFloat("_Extent",.74f+.08f*glassCount);
        if(glassCount>0)ShowBranches(Clamp01((end-sec)*5));
        glass.SetFloat("_Face",1);
    }

    Transform horseshoe;
    float magnetAt=-100;
    public void Magnet(float t){magnetAt=t;}
    void BuildMagnet(){
        // Enamel horseshoe, brass trim and two stepped brushed-steel pole faces.
        var m=new NoelCraft();
        var red=new Color(.86f,.025f,.036f,1);var chrome=new Color(.78f,.88f,.96f,1);
        var band=new Color(.97f,.64f,.18f,1);
        float Round(float v)=>Sign(v)*Pow(Abs(v),.38f);
        Vector3 Tube(float u,float radius){
            float a=u*PI*2;
            return new Vector3(radius*Round(Cos(a)),0,radius*.88f*Round(Sin(a)));
        }
        m.Patch(32,56,red,(u,v)=>{
            float a=PI*v;var t=Tube(u,.149f);float r=.443f+t.x;
            return new Vector3(Cos(a)*r,Sin(a)*r+.19f,t.z);
        });
        for(int side=-1;side<=1;side+=2){
            void Run(float a,float b,float r,float s,Color col){
                m.Patch(32,3,col,(u,v)=>Tube(u,Lerp(r,s,v))+new Vector3(side*.443f,Lerp(a,b,v),0));
            }
            Run(.19f,-.272f,.149f,.149f,red);
            Run(-.272f,-.313f,.154f,.154f,band);
            Run(-.313f,-.544f,.149f,.149f,chrome);
            Run(-.544f,-.563f,.149f,.134f,chrome);
            Run(-.563f,-.564f,.134f,.0001f,chrome);
            for(int k=0;k<3;k++)Run(-.34f-k*.05f,-.35f-k*.05f,.151f,.151f,new Color(.43f,.5f,.57f,1));
            Scoop(m,band,new Vector3(.443f*side,-.089f,-.131f),.036f,.036f,.009f);
        }
        horseshoe=Show("Polar Express • magnetic hoist",m.Finish("Enameled magnet"),SurfacePaint(Color.white,1));
        horseshoe.gameObject.SetActive(false);
    }
    float MagneticPull(float now,Nicholas santa){
        float t=WinterAct.Get(36).Local(now-magnetAt);
        if(Theme=="plaza"){
            if(t>=1.422f&&t<1.92f)SurfaceSpray(new Vector3(0,.02f,-.41f),t-1.422f,1.05f);
            if(t>=1.15f&&t<1.36f){
                var centre=santa.Belt+P(0,0,-.38f);
                float u=(t-1.15f)/.21f;
                for(int i=0;i<27;i++){
                    var dir=CircleXY(i*2.4f);
                    lines.Line(centre+dir*(u*.67f),centre+dir*(.19f+u*.83f),.019f,Tint(i%3==0?Amber:Ice,1-u));
                }
            }
        }
        bool live=t>=0&&t<1.53f;
        horseshoe.gameObject.SetActive(live);if(!live)return 0;
        float enter=EaseFx(0,.34f,t),kick=EaseFx(1.18f,1.49f,t),buzz=EaseFx(.09f,.249f,t)*EaseFx(1.28f,1.146f,t);
        float shove=Nicholas.MagnetThrow(t);
        Vector3 c=new Vector3(.53f*Nicholas.MagnetSwing(t),2.78f+2.4f*(1-enter)+3*kick+.18f*shove+.041f*Sin(45*t)*buzz,1.44f+.83f*shove);
        horseshoe.SetPositionAndRotation(c,Quaternion.Euler(8,14*Sin(7*t),-28*(1-enter)+13*Sin(17*t)*buzz+165*kick));
        horseshoe.localScale=Vector3.one*1.22f;
        for(int side=-1;side<=1;side+=2){
            var pole=horseshoe.TransformPoint(new Vector3(.443f*side,-.56f,0));
            haze.Dot(pole,.79f,Tint(Ice,buzz*.82f));
            for(int i=0;i<5&&buzz>0;i++){
                var p=pole;
                for(int j=1;j<=18;j++){
                    float u=j/18f,a=u*PI,k=Sin(a);
                    var q=Vector3.Lerp(pole,santa.Belt+Vector3.back*.38f,u)+new Vector3(side*k*(.19f*i+.061f*Sin(41*t)),0,.125f*i*k);
                    float power=Pow(Repeat(u+now*2.5f+.25f*i,1),2)*buzz;
                    lines.Line(p,q,.035f,Tint(i%2==0?Ice:Amber,power));
                    if(j%4==0)sparks.Dot(q,.061f,Tint(Color.white,power));
                    p=q;
                }
            }
        }
        if(t>1.375f)haze.Dot(santa.Belt,.97f,Tint(Color.white,.24f));
        return t<1.165f?StepAt(t,.11f,.53f):0;
    }
    void MagnetOrnament(FloorItem item,float pull,int index){
        float side=Sign(item.offset.x);
        bool star=item.kind==1;
        var pole=horseshoe.TransformPoint(new Vector3((star?.30f:.56f)*side,-.72f,0));
        var p=Vector3.Lerp(item.Position,pole,pull);
        item.aloft=true;
        item.airPosition=p;
        item.velocity=new Vector3(side*(star?-.47f:.78f),-.46f,-1.55f-1.11f*SeedFx(index+4))*pull;
        item.model.SetPositionAndRotation(p,item.rotation*Quaternion.Euler(0,0,360*pull));
        item.Contact(p,p.y-item.Support(item.rotation));
    }
}
}
