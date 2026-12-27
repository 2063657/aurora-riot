using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Northlight {
sealed partial class Nicholas {
    // Bake once in the bind pose, so the
    // two shoes retain the original cloth UVs and seam normals.
    readonly Transform[] looseBoot=new Transform[2];
    static readonly int costumeId=Shader.PropertyToID("_Costume");
    static readonly int sockLId=Shader.PropertyToID("_SockL");
    static readonly int sockRId=Shader.PropertyToID("_SockR");

    void FitCostume(){
        var baked=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        try {
            skin.BakeMesh(baked);
            Vector3[] v=baked.vertices,n=baked.normals;
            Vector2[] uv=baked.uv;
            int[] tris=baked.triangles;
            if(v.Length==0||uv.Length!=v.Length||n.Length!=v.Length||tris.Length==0)return;
            Matrix4x4 world=skin.transform.localToWorldMatrix;
            for(int i=0;i<v.Length;i++){
                v[i]=world.MultiplyPoint3x4(v[i]);
                n[i]=world.MultiplyVector(n[i]).normalized;
            }
            if(skin.sharedMesh.isReadable)skin.sharedMesh.SetUVs(3,new List<Vector3>(v));
            TailorJacket(v,uv,tris);
            Material velvet=new Material(suit);
            var trim=Art.Mat("VelvetLight",new Color(.16f,.063f,.042f));
            var parts=new List<int>[]{new List<int>(),new List<int>()};
            for(int i=0;i<tris.Length;i+=3){
                int a=tris[i],b=tris[i+1],c=tris[i+2];
                Vector3 centre=(v[a]+v[b]+v[c])/3;
                if(centre.y>=.333f)continue;
                int piece=centre.x<0?0:1;
                parts[piece].Add(a);parts[piece].Add(b);parts[piece].Add(c);
            }
            for(int j=0;j<parts.Length;j++){
                if(parts[j].Count<90)continue;
                var indices=parts[j];
                var map=new Dictionary<int,int>();
                var xyz=new List<Vector3>();var normals=new List<Vector3>();var tex=new List<Vector2>();
                Vector3 pivot=joints[arms[j].boot].position;
                for(int k=0;k<indices.Count;k++){
                    int id=indices[k];
                    if(!map.TryGetValue(id,out int target)){
                        map[id]=target=xyz.Count;
                        xyz.Add(v[id]-pivot);normals.Add(n[id]);tex.Add(uv[id]);
                    }
                    indices[k]=target;
                }
                Mesh part=new Mesh{name="Sugar boot",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                part.SetVertices(xyz);part.SetNormals(normals);part.SetUVs(0,tex);
                part.SetTriangles(indices,0);part.RecalculateTangents();
                Transform item=Art.Show(part.name,part,velvet);
                item.gameObject.SetActive(false);
                looseBoot[j]=item;
                Art.Show("Lined cuff",Art.Surface(32,6,(u,r)=>
                    V(.104f*r*Cos(u*PI*2),.128f+.034f*r,.107f*r*Sin(u*PI*2))),trim,item);
                item.SetPositionAndRotation(V(arms[j].s*.323f,.165f,.07f),Quaternion.Euler(0,-8*arms[j].s,0));
            }
        }catch(UnityException error){
            Debug.LogWarning("Costume parts unavailable: "+error.Message);
        }finally{Object.Destroy(baked);}
    }
    void Dress(float age){
        float off=0;
        if(looseBoot[0]!=null&&looseBoot[1]!=null){
            // Restore each boot when that ankle reaches its own cuff.
            Vector4 gain=Vector4.zero;
            for(int i=0;i<2;i++){
                float delay=.165f*i;
                gain[i]=stunt==40?Beat(age,1.087f,1.167f,2.269f+delay,2.31f+delay):0;
                bool detached=gain[i]>.001f;
                if(looseBoot[i].gameObject.activeSelf!=detached)looseBoot[i].gameObject.SetActive(detached);
                if(!detached)continue;
                string key=arms[i].boot;
                var inv=Matrix4x4.TRS(joints[key].position,joints[key].rotation*Quaternion.Inverse(bind[key]),Vector3.one).inverse;
                suit.SetMatrix(i==0?sockLId:sockRId,inv);
                off=1;
            }
            if(off>0)suit.SetVector("_SockGain",gain);
        }
        GustCostume(age);
        suit.SetVector(costumeId,new Vector4(press,charge,0,off));
    }
}
}
