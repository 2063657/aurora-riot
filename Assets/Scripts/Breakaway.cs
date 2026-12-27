using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Plaza {
    // Each ribbon has a lit and a shadow bevel. Only a few radial
    // fractures survive beyond the broken central patch.
    static Mesh LensPanes(int seed=7419){
        var v=new List<Vector3>();var uv=new List<Vector2>();var ids=new List<int>();
        var rng=new System.Random(seed);
        float R()=>(float)rng.NextDouble();
        void Cut(Vector3 a,Vector3 b,float width,float opacity){
            Vector3 n=Vector3.Cross(b-a,Vector3.forward).normalized*width;
            int k=v.Count;
            v.Add(a-n);v.Add(a+n);v.Add(b-n*.84f);v.Add(b+n*.84f);
            uv.Add(new Vector2(-1,opacity));uv.Add(new Vector2(1,opacity));
            uv.Add(new Vector2(-1,opacity*.88f));uv.Add(new Vector2(1,opacity*.88f));
            ids.Add(k);ids.Add(k+1);ids.Add(k+2);ids.Add(k+2);ids.Add(k+1);ids.Add(k+3);
        }
        const int N=33;
        float[] radii={0,.006f,.013f,.021f,.032f,.048f,.071f,.102f,.15f,.22f,.34f,.54f,.78f};
        var grid=new Vector3[N,radii.Length];var last=new int[N];
        for(int i=0;i<N;i++){
            last[i]=i%7==2?12:4+(int)(6*R());
            float theta=i+.81f*R();
            for(int j=1;j<=last[i];j++){
                var b=grid[i,j]=CircleXY((theta+.18f*(R()-.5f))*2*PI/N)*radii[j]*(.86f+.28f*R());
                var a=grid[i,j-1];
                float w=(.00104f+.00121f*R())*(j<4?1.33f:j>8?.64f:1);
                Cut(a,b,w,j<7?.96f:.71f);
                if(R()<.29f)Cut(a,Vector3.Lerp(a,b,.73f)+CircleXY(theta)*.006f,w*.62f,.56f);
            }
        }
        for(int j=1;j<=8;j++)for(int i=0;i<N;i++){
            if(last[i]<j||R()<.18f+j*.048f)continue;
            int n=1;while(n<5&&last[(i+n)%N]<j)n++;
            if(n>=5)continue;
            var a=grid[i,j];var b=grid[(i+n)%N,j];
            var c=(a+b)*(.5f+.018f*R());
            Cut(a,c,.0015f+R()*.0012f,.87f);Cut(c,b,.0017f,.91f);
            if(R()<.35f)Cut(a,c*1.08f,.001f,.72f);
        }
        // Short crushed edges and glass needles inside the contact patch.
        for(int i=0;i<142;i++){
            float angle=R()*PI*2,r=.027f*Pow(R(),1.6f);
            Vector3 tip=CircleXY(angle)*r;
            Cut(tip,tip+CircleXY(angle+1.84f*(R()-.5f))*(.002f+R()*.012f),.00051f+R()*.00136f,.59f+.36f*R());
        }
        var mesh=new Mesh{name="Impact fracture bevels"};
        mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(ids,0);return mesh;
    }
    Transform secondPane;
    Material secondGlass;
    void SecondFracture(float age,float remaining){
        secondPane.gameObject.SetActive(true);
        float h=NoelHeight(.31f);
        secondPane.localScale=Vector3.one*h*1.58f;
        secondPane.localPosition=new Vector3(-.162f*cam.aspect*h,.023f*h,.309f);
        secondPane.localRotation=Quaternion.Euler(0,0,-28);
        secondGlass.SetFloat("_Strike",age);
        secondGlass.SetColor("_Tint",Tint(Color.white,EaseFx(0,.39f,remaining)));
    }
    void LensImpact(float sec,float end,bool face){
        bool live=sec>=0&&sec<end;
        window.gameObject.SetActive(live);if(!live)return;
        float h=NoelHeight(.31f);
        window.localScale=Vector3.one*h*(face?1.76f:1.91f);
        float isolate=face?1:EaseFx(end-.03f,end-.48f,sec);
        if(isolate>.6f)cam.cullingMask=1<<8;
        backdrop.SetFloat("_GlassOnly",isolate);
        window.localPosition=face?new Vector3((hitPrint.x-.5f)*cam.aspect*h,(hitPrint.y-.5f)*h,.31f):
            new Vector3(h*.079f*cam.aspect,h*.106f,.31f);
        glass.SetFloat("_Strike",sec);
        glass.SetFloat("_Face",face?1:0);
        glass.SetColor("_Tint",Tint(Color.white,face?1:EaseFx(end,end-.39f,sec)));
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
    void MagneticPull(float now,Nicholas santa){
        float t=WinterAct.Get(36).Local(now-magnetAt);
        bool live=t>=0&&t<1.53f;
        horseshoe.gameObject.SetActive(live);if(!live)return;
        float enter=EaseFx(0,.34f,t),kick=EaseFx(1.18f,1.49f,t),buzz=EaseFx(.09f,.249f,t)*EaseFx(1.28f,1.146f,t);
        float shove=Nicholas.MagnetThrow(t);
        Vector3 c=new Vector3(.53f*Nicholas.MagnetSwing(t),2.78f+2.4f*(1-enter)+3*kick+.18f*shove+.041f*Sin(45*t)*buzz,1.44f+.83f*shove);
        horseshoe.SetPositionAndRotation(c,Quaternion.Euler(8,14*Sin(7*t),-28*(1-enter)+13*Sin(17*t)*buzz+165*kick));
        horseshoe.localScale=Vector3.one*1.22f;
        foreach(var item in stock){
            if(item.kind!=1&&item.kind!=2)continue;
            float pull=GateAt(t,.11f,.53f,1.165f,1.507f);
            var sidePoint=horseshoe.TransformPoint(new Vector3(.46f*Sign(item.Position.x),-.72f,0));
            item.model.position=Vector3.Lerp(item.Position,sidePoint,pull);
            item.model.Rotate(0,0,360*pull);
            item.contact.localScale*=1-pull;
        }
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
    }
}
}
