using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Plaza {
    Transform deer;
    Transform Model(string name,float height){
        var root=new GameObject(name+" floor").transform;
        var obj=Object.Instantiate(Resources.Load<GameObject>(name),root);
        var rr=obj.GetComponentsInChildren<Renderer>();
        var bounds=rr[0].bounds;
        var mat=name=="PolarCub"?Mat("PolarFur",Color.white):Metal(Color.white,0);mat.mainTexture=Resources.Load<Texture2D>(name+"_albedo");
        foreach(var r in rr){bounds.Encapsulate(r.bounds);r.sharedMaterial=mat;}
        if(name=="PolarCub"){
            // Reuse the same animated vertices and weights for all fur layers.
            // Unity draws surplus material slots on the final submesh.
            var layers=new Material[5];layers[0]=mat;
            for(int i=1;i<layers.Length;i++){
                layers[i]=new Material(mat);layers[i].SetFloat("_Shell",i*.25f);
            }
            foreach(var r in rr){
                var materials=r.sharedMaterials;
                if(materials.Length==1)r.sharedMaterials=layers;
            }
        }
        if(name=="Reindeer"){mat.SetVector("_Animal",new Vector4(bounds.center.x,bounds.min.y,bounds.center.z,bounds.size.y));}
        obj.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        root.localScale=Vector3.one*height/Max(.0001f,bounds.size.y);return root;
    }
    void SetDressing(){
        deer=Model("Reindeer",.86f);
        PlaceProps();
    }
    void Nights(float t,float dt,Nicholas santa){
        GroundStep(dt,santa);
        Shader.SetGlobalFloat("_HoofLift",deer.position.y);
        NeighbourFrame(t);
        if(Theme!="plaza")return;
        Garland(t);
        for(int k=0;k<11;k++){
            float q=Repeat(t*.19f+k*.091f,1);
            var origin=cam.aspect>1?new Vector2(.337f,.581f):new Vector2(.132f,.618f);
            var chimney=village.TransformPoint(new Vector3(origin.x-.5f+.029f*q+.005f*Sin(q*6+t),origin.y-.5f+.105f*q,0));
            haze.Dot(chimney,.45f+q*1.36f,Tint(new Color(.65f,.73f,.94f),.055f*Sin(q*PI)));
        }
        if(t-landed<2.1f)return;
        for(int j=0;j<6;j++){
            float a=j*PI/3+t*.13f;var dir=new Vector3(Cos(a),0,Sin(a));
            float reach=1.15f+.14f*Sin(t*.85f);
            var c=Tint(Ice,.32f+.125f*Sin(t*1.2f));
            Vector3 o=new Vector3(0,.016f,0);
            lines.Line(o+dir*.23f,o+dir*reach,.023f,c);
            for(int k=-1;k<=1;k+=2)lines.Line(o+dir*reach*.64f,o+dir*reach*.64f+Quaternion.Euler(0,k*43,0)*dir*.26f,.012f,c);
            if(Repeat(t,9)<3){
                float u=Repeat(t,9)/3;
                stars.Dot(o+dir*(.2f+u*1.24f),.21f,Tint(Mint,.6f*Sin(PI*u)),a);
            }
        }
    }
}
}
