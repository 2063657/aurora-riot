using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    enum Kit {
        Stone, Quartz, Disc, Panel, Probe, Capsule, Bolide,
        HareHead, HareEar, HarePaw, HareChest, HareJaw, HareLeg, HareTail, HareEye,
        Satellite, Rocket, Count
    }
    static readonly Color anodized=new Color(.21f,.3f,.45f,.79f),
        torch=new Color(1,.32f,.036f,.6f), cyanLED=new Color(.14f,.87f,1,1), rubber=new Color(.046f,.055f,.078f,.26f);
    readonly Mesh[] fieldMeshes=new Mesh[(int)Kit.Count];
    Material fieldMetal;
    readonly List<Transform> hardware=new List<Transform>();
    int used;
    readonly float[] cueAt=new float[43],lastFrame=new float[43];
    readonly bool[] running=new bool[43];
    Transform expedition;
    // Local kit meshes are shared between the loose inventory and flying props.
    Mesh FieldMesh(Kit type){
        int n=(int)type;
        if(fieldMeshes[n])return fieldMeshes[n];
        if(n<=(int)Kit.Panel||n>=(int)Kit.Satellite)
            return fieldMeshes[n]=FlightRack.Build(type);
        if(n>=(int)Kit.HareHead)return fieldMeshes[n]=CarveHare(type);
        if(type==Kit.Bolide)return fieldMeshes[n]=MoonTool(type);
        var m=new Mould();
        Color rim=anodized,ink=rubber,ice=cyanLED,white=ceramic,orange=torch;
        switch(type){
            case Kit.Probe:
                m.Lathe(rim,0,.138f,0,.456f,.3f,.276f);
                m.Disk(orange,0,.317f,0,.315f,.09f);
                m.Disk(white,0,.639f,0,.267f,.58f);
                m.Disk(ink,0,.813f,0,.277f,.169f);
                m.Disk(ice,0,.822f,0,.28f,.048f);
                m.Disk(rim,0,1.18f,0,.03f,.58f);
                m.Bead(torch,0,1.477f,0,.079f);
                m.Disk(ink,0,1.24f,0,.066f,.111f);
                for(int k=0;k<12;k++){
                    float a=k*PI/6,x=Cos(a),z=Sin(a);
                    m.Block(rim,.236f*x,.552f,.236f*z,.061f,.389f,.063f);
                    m.Bead(ice,.283f*x,.737f,.283f*z,.014f);
                    m.Bead(orange,.322f*x,.17f,.322f*z,.023f);
                }
                m.Block(ink,0,.577f,-.283f,.246f,.218f,.046f);
                for(int k=0;k<3;k++)m.Block(k==2?orange:ice,0,.632f-k*.059f,-.315f,.192f,.024f,.015f);
                for(int i=-1;i<=1;i+=2)m.work.Pipe(18,.016f,rim,v=>P((.113f+.155f*Sin(PI*v))*i,.412f+v*.341f,-.221f));
                for(int i=-1;i<=1;i+=2)m.Block(anodized,.337f*i,.172f,0,.093f,.387f,.19f,-42*i);break;
            case Kit.Capsule:
                m.Lathe(white,0,.02f,0,.866f,.477f,1.24f);
                m.Lathe(rim,0,-.48f,0,.895f,.789f,.306f);
                m.Disk(ink,0,-.648f,0,.884f,.118f);m.Disk(orange,0,-.574f,0,.91f,.092f);
                m.Disk(rim,0,.716f,0,.48f,.218f);m.Disk(ink,0,.856f,0,.37f,.08f);
                m.Disk(rim,0,.114f,-.65f,.277f,.214f,2);m.Disk(ice,0,.114f,-.76f,.22f,.029f,2);
                m.Disk(ink,0,.114f,-.786f,.186f,.035f,2);
                for(int k=0;k<6;k++){
                    var a=RadFx(k*PI/3)*.67f;
                    m.Lathe(rim,a.x,-.64f,a.z,.144f,.077f,.25f);
                    m.Disk(ice,a.x,-.762f,a.z,.132f,.02f);
                }
                break;
        }
        return fieldMeshes[n]=m.work.Finish("Expedition "+type);
    }
    void SetMoonCargo(bool lunar){
        if(lunar){
            twister.gameObject.SetActive(false);coil.gameObject.SetActive(false);
            if(!expedition){
                expedition=new GameObject("Expedition tools").transform;
                fieldMetal=Mat("LunarHull",Color.white);
            }
        }else ClearMoonCues();
        // Keep the actual parcels, toys and their current resting positions.
        snowman.gameObject.SetActive(!lunar);snowShade.gameObject.SetActive(!lunar);
        if(expedition)expedition.gameObject.SetActive(lunar);
    }
    Transform Prop(Kit kind,Vector3 pos,float size,Quaternion q,int layer=0){
        if(size<.001f)return null;
        Mesh mesh=FieldMesh(kind);
        if(used==hardware.Count){
            var model=Show("Mission prop",mesh,fieldMetal,expedition);
            hardware.Add(model);
            if(used<24)casters.Add(model.GetComponent<MeshRenderer>());
        }
        var tr=hardware[used++];var f=tr.GetComponent<MeshFilter>();
        if(f.sharedMesh!=mesh)f.sharedMesh=mesh;
        var draw=tr.GetComponent<MeshRenderer>();
        var coat=(int)kind>=(int)Kit.HareHead&&(int)kind<=(int)Kit.HareEye?HareMaterial:fieldMetal;
        if(draw.sharedMaterial!=coat)draw.sharedMaterial=coat;
        tr.gameObject.layer=layer;
        if(!tr.gameObject.activeSelf)tr.gameObject.SetActive(true);
        tr.SetPositionAndRotation(pos,q);tr.localScale=Vector3.one*size;
        return tr;
    }
    void EndProps(){
        for(int k=used;k<hardware.Count;k++)
            if(hardware[k].gameObject.activeSelf)hardware[k].gameObject.SetActive(false);
        used=0;
    }
    public void BeginMoonCue(int id,float now){
        running[id]=true;cueAt[id]=now;lastFrame[id]=-1;
    }
    float replyAt=-10;
    public void SignalReply(float now){replyAt=now;}
    public void ClearMoonCues(){
        ClearScars();ResetEclipse();replyAt=-10;
        EndLunarProps();ClearTracks();
        System.Array.Clear(running,0,running.Length);used=0;EndProps();Shader.SetGlobalFloat("_StationAlert",0);
    }
    float MoonAge(int id){
        if(!running[id])return -1;
        float elapsed=time-cueAt[id];
        float length=LunarCue.BeatLength(id);
        return elapsed>=length?-1:elapsed/length;
    }
}
}
