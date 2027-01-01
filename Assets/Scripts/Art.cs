using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
namespace Northlight {
static class Art {
    public static readonly Color Ice=new Color(.24f,.78f,1), Lilac=new Color(.62f,.37f,1), Amber=new Color(1,.6f,.15f), Mint=new Color(.2f,1,.67f), Rose=new Color(1,.19f,.15f);
    public static Color Tint(Color c,float alpha){c.a=alpha;return c;}
    public static Material Mat(string shader,Color c){
        var mat=new Material(Resources.Load<Shader>(shader));mat.SetColor("_Tint",c);return mat;
    }
    public static Material Metal(Color c,float amount=1){
        var m=Mat("VelvetLight",c);m.SetFloat("_Metal",amount);return m;
    }
    public static Texture2D Tex(int w,int h,System.Func<float,float,Color> sample, bool tile=false){
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);var rgb=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)rgb[x+y*w]=sample((x+.5f)/w,(y+.5f)/h);
        tex.SetPixels32(rgb);tex.wrapMode=tile?TextureWrapMode.Repeat:TextureWrapMode.Clamp;tex.Apply(false,true);return tex;
    }
    public static Texture2D Glow(float k) => Tex(128,128,(x,y)=>Tint(Color.white,Exp(-k*((x-.5f)*(x-.5f)+(y-.5f)*(y-.5f)))));
    public static Transform Show(string name,Mesh mesh,Material mat,Transform parent=null){
        var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
        var t=obj.transform;t.SetParent(parent,false);return t;
    }
    public static Transform Quad(string name, Material m){
        var obj=GameObject.CreatePrimitive(PrimitiveType.Quad);Object.Destroy(obj.GetComponent<Collider>());
        obj.name=name;obj.GetComponent<MeshRenderer>().sharedMaterial=m;return obj.transform;
    }
    public static Mesh Surface(int nx,int ny,System.Func<float,float,Vector3> point){
        Mesh mesh=new Mesh();var vs=new Vector3[(nx+1)*(ny+1)];var uv=new Vector2[vs.Length];var tri=new int[nx*ny*6];
        int j=0;
        for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++){
            int i=y*(nx+1)+x;float u=(float)x/nx,v=(float)y/ny;
            vs[i]=point(u,v);uv[i]=new Vector2(u,v);
            if(y==ny||x==nx)continue;
            tri[j++]=i;tri[j++]=i+nx+1;tri[j++]=i+1;
            tri[j++]=i+nx+1;tri[j++]=i+nx+2;tri[j++]=i+1;
        }
        mesh.vertices=vs;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();return mesh;
    }
    public static Mesh Star(){
        var v=new List<Vector3>();var ids=new List<int>();
        for(int j=-1;j<=1;j+=2)for(int i=0;i<10;i++){
            int n=v.Count;v.Add(new Vector3(0,0,.21f*j));
            for(int k=0;k<2;k++){
                float a=(i+k)*PI/5,r=(i+k)%2==0?.58f:.27f;v.Add(new Vector3(Sin(a),Cos(a),0)*r);
            }
            ids.Add(n);ids.Add(j>0?n+2:n+1);ids.Add(j>0?n+1:n+2);
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(ids,0);mesh.RecalculateNormals();return mesh;
    }
    public static Mesh Cane(){
        return Surface(14,54,(u,v)=>{
            float a=2*PI*u;
            float b=Max(0,v-.59f)*PI/.41f;
            float r=.072f*Min(1,Min(v,1-v)*50+.04f);
            float d=.163f+r*Cos(a);
            return new Vector3(.044f-d*Cos(b),-.5f+Min(.59f,v)*1.26f+d*Sin(b),r*Sin(a));
        });
    }
    public static Texture2D Peppermint(){
        return Tex(256,512,(u,v)=>{
            float p=Repeat(v*8+u,1);
            return p<.39f||p>.63f&&p<.72f?new Color(.91f,.042f,.065f):new Color(1,.97f,.87f);
        },true);
    }
}

// A single preallocated quad batch per texture. Coordinates are world-space, so ribbons
// and particles in the back half of a spiral disappear behind the skinned character.
sealed class Brush {
    readonly Vector3[] pos;
    readonly Color32[] colors;
    readonly Mesh mesh;
    readonly int[] indices;
    int count;
    public Brush(Texture2D stamp,int capacity,string name,string shader="Streak"){
        pos=new Vector3[4*capacity];colors=new Color32[pos.Length];
        var uv=new Vector2[pos.Length];indices=new int[capacity*6];
        for(int k=0;k<capacity;k++){
            int i=k*4,j=k*6;
            uv[i]=Vector2.zero;uv[i+1]=Vector2.right;uv[i+2]=Vector2.one;uv[i+3]=Vector2.up;
            indices[j]=i;indices[j+1]=i+1;indices[j+2]=i+2;indices[j+3]=i;indices[j+4]=i+2;indices[j+5]=i+3;
        }
        mesh=new Mesh();mesh.MarkDynamic();mesh.vertices=pos;mesh.uv=uv;
        var m=Art.Mat(shader,Color.white);m.mainTexture=stamp;
        Art.Show(name,mesh,m);
    }
    public void Add(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color col){
        if(count>=pos.Length||col.a<.002f)return;
        pos[count]=a;pos[count+1]=b;pos[count+2]=c;pos[count+3]=d;
        Color32 ink=col;
        colors[count]=colors[count+1]=colors[count+2]=colors[count+3]=ink;count+=4;
    }
    public void Dot(Vector3 p,float size,Color c,float angle=0,float squash=1){
        float r=size*.5f;Vector3 a=new Vector3(Cos(angle)*r,Sin(angle)*r,0),b=new Vector3(-a.y,a.x,0)*squash;
        Add(p-a-b,p+a-b,p+a+b,p-a+b,c);
    }
    public void Line(Vector3 a,Vector3 b,float width,Color c){
        Vector3 v=(b-a);var d=new Vector3(-v.y,v.x,0).normalized*width;
        Add(a-d,b-d,b+d,a+d,c);
    }
    public void Flush(){
        mesh.vertices=pos;mesh.colors32=colors;mesh.SetIndices(indices,0,count/4*6,MeshTopology.Triangles,0,false);
        mesh.bounds=new Bounds(Vector3.zero,Vector3.one*80);count=0;
    }
}
}
