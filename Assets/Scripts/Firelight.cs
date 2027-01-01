using UnityEngine;
using static Northlight.Art;
using static UnityEngine.Mathf;
namespace Northlight {
sealed partial class Plaza {
    // Small moving sheets are attached to hot surfaces. The base stays attached
    // while the tip leans away from the direction of travel.
    const int maxFlames=96;
    readonly Vector3[] flamePts=new Vector3[4*maxFlames],flameFlow=new Vector3[4*maxFlames];
    readonly int[] flameIds=new int[6*maxFlames];
    int flames;
    Mesh fireMesh;
    void BuildFire(){
        fireMesh=new Mesh{name="Fire fronts"};fireMesh.MarkDynamic();
        var uv=new Vector2[maxFlames*4];
        for(int i=0;i<maxFlames;i++){
            int k=4*i,s=6*i;
            uv[k]=Vector2.zero;uv[k+1]=Vector2.right;uv[k+2]=Vector2.one;uv[k+3]=Vector2.up;
            flameIds[s]=k;flameIds[s+1]=k+1;flameIds[s+2]=k+2;
            flameIds[s+3]=k;flameIds[s+4]=k+2;flameIds[s+5]=k+3;
        }
        fireMesh.vertices=flamePts;fireMesh.uv=uv;
        var mat=Mat("LivingFire",Color.white);mat.mainTexture=storm.mainTexture;
        Show("Fire",fireMesh,mat).gameObject.layer=9;
    }
    void Flame(Vector3 basePoint,Vector3 trail,float width,float strength,int seed){
        if(flames>=maxFlames||strength<.002f||width<=0)return;
        int k=4*flames++;
        var across=Vector3.Cross(trail,(basePoint-cam.transform.position).normalized);
        across=(across.sqrMagnitude>.0001f?across.normalized:Vector3.right)*(width*.5f);
        var bottom=basePoint-trail*.12f;
        var top=basePoint+trail+across*(.29f*Sin(time*11+seed));
        flamePts[k]=bottom-across;flamePts[k+1]=bottom+across;
        flamePts[k+2]=top+across;flamePts[k+3]=top-across;
        var flow=P(SeedFx(seed),Clamp01(strength),.72f+.54f*SeedFx(seed+67));
        for(int i=0;i<4;i++)flameFlow[k+i]=flow;
    }
    void SubmitFire(){
        if(flames>0){fireMesh.vertices=flamePts;fireMesh.SetUVs(1,flameFlow);}
        fireMesh.SetIndices(flameIds,0,flames*6,MeshTopology.Triangles,0,false);
        fireMesh.bounds=new Bounds(Vector3.zero,Vector3.one*56);
    }
}
}
