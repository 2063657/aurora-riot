using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Northlight {
sealed partial class Nicholas {
    // Split only the index buffer. Retain the rig, finger weights, face shapes,
    // bind poses and UV seams for every triangle that stays on the actor.
    Mesh winterSuit, gustSuit, coatMesh, windPose;
    Transform bareParts, jacket, belly, neckSkin, beltSkin, waistSkin, navel;
    readonly Transform[] shoulders=new Transform[2], biceps=new Transform[2], forearms=new Transform[2], breeches=new Transform[2];
    readonly List<Vector3> currentPose=new List<Vector3>();
    Vector3[] coatBind, coatPoints;
    int[] coatRemap;
    bool coatOut;

    static bool OnJacket(Vector3 p){
        // World coordinates of the T pose. The white beard overlaps the coat
        // in front; its lower tip follows a different contour from the lapel.
        float x=Abs(p.x);
        // The fur dips down in front of the thighs (y=.771 in the bind
        // pose). Follow its curved lower edge, including the underside.
        float hem=.752f+.042f*InverseLerp(-.27f,-.10f,p.z);
        if(p.y<hem||p.y>1.809f||x>.859f)return false;
        if(x>.315f)return true;
        if(p.y>1.727f-.095f*(1-Clamp01(x/.28f)) && p.z<.214f)return false;
        if(p.y>1.76f)return false;
        float beard=Max(0,p.y-1.419f);
        if(p.y>1.335f && x<.095f+beard*.58f && p.z<-.306f+.57f*beard+.25f*x)return false;
        return true;
    }
    void TailorJacket(Vector3[] pos,Vector2[] uv,int[] triangles){
        winterSuit=skin.sharedMesh;
        if(!winterSuit.isReadable||winterSuit.vertexCount!=pos.Length){
            Debug.LogWarning("Wind costume requires the readable Nicholas mesh.");
            return;
        }
        var keep=new List<int>(triangles.Length);
        var cloth=new List<int>();
        var ids=new List<int>();
        var coords=new List<Vector2>();
        var remap=new int[pos.Length];
        for(int i=0;i<triangles.Length;i+=3){
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            if(!OnJacket((pos[a]+pos[b]+pos[c])/3f)){
                keep.Add(a);keep.Add(b);keep.Add(c);continue;
            }
            for(int j=0;j<3;j++){
                int v=triangles[i+j];
                if(remap[v]==0){ids.Add(v);coords.Add(uv[v]);remap[v]=ids.Count;}
                cloth.Add(remap[v]-1);
            }
        }
        if(cloth.Count<500||keep.Count<500)return;
        gustSuit=Object.Instantiate(winterSuit);
        gustSuit.name="Nicholas • bare shoulders";
        gustSuit.SetTriangles(keep,0,false);
        coatRemap=ids.ToArray();
        coatBind=new Vector3[ids.Count];coatPoints=new Vector3[ids.Count];
        for(int i=0;i<ids.Count;i++)coatBind[i]=pos[ids[i]]-V(0,1.34f,.032f);
        coatMesh=new Mesh{name="Windblown velvet coat",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        coatMesh.MarkDynamic();
        coatMesh.vertices=coatBind;coatMesh.SetUVs(0,coords);coatMesh.SetTriangles(cloth,0);
        windPose=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        currentPose.Capacity=pos.Length;
        var velvet=new Material(suit);
        velvet.SetFloat("_Fabric",0);
        jacket=Art.Show("Loose jacket",coatMesh,velvet);
        jacket.gameObject.SetActive(false);

        // Smooth, rounded underlayer shaped to the actor's pear-shaped trunk.
        bareParts=new GameObject("Gust silhouette").transform;
        bareParts.gameObject.SetActive(false);
        var warm=Art.Mat("VelvetLight",new Color(1,.647f,.494f));
        var wool=Art.Mat("VelvetLight",new Color(.576f,.021f,.043f));
        var ribbing=Art.Mat("VelvetLight",new Color(.38f,.014f,.041f));
        var brass=Art.Metal(new Color(.96f,.61f,.18f),.78f);
        var shade=Art.Mat("VelvetLight",new Color(.68f,.337f,.21f));
        var oval=Art.Surface(32,24,(u,v)=>{
            float a=u*PI*2;
            return V(Cos(a)*Sin(v*PI),-Cos(v*PI),Sin(a)*Sin(v*PI));
        });
        Transform Piece(string label,Material mat)=>Art.Show(label,oval,mat,bareParts);
        belly=Art.Show("Round tummy",Art.Surface(48,36,(u,v)=>{
            float a=u*PI*2;
            float y=.941f+.830f*v;
            float pear=Pow(Max(.000001f,Sin(v*PI)),.46f);
            float w=.385f-.084f*v+.031f*Cos(2*PI*v);
            float z=.34f-.077f*v+.021f*Cos(PI*v);
            return V(w*pear*Cos(a),y-1.39f,z*pear*Sin(a)-.036f*pear);
        }),warm,bareParts);
        neckSkin=Piece("Neck",warm);
        // A closed trouser seat overlaps the two upper legs and narrows into
        // the waistband at the spine. The raised welts hide the joining edge.
        waistSkin=Art.Show("Velvet breeches",Art.Surface(48,32,(u,v)=>{
            float a=u*2*PI;
            float cut=Pow(Max(0,Sin(PI*v)),.32f);
            float fold=.006f*Sin(14*a+.6f*Sin(9*v))*v;
            float width=.397f+.021f*Sin(PI*v)-.023f*v+fold;
            float depth=.229f+.127f*v+fold;
            return V(width*cut*Cos(a),.52f*v-.204f,depth*cut*Sin(a)-.075f*v);
        }),wool,bareParts);
        beltSkin=Art.Show("Ribbed waistband",Art.Surface(72,16,(u,v)=>{
            float a=u*2*PI;
            float rim=1-.17f*Pow(Abs(2*v-1),8)+.014f*Cos(4*PI*v)+.004f*Cos(32*a);
            return V(.387f*Cos(a)*rim,.092f*(v-.5f),.319f*Sin(a)*rim);
        }),ribbing,bareParts);
        var button=Art.Show("Brass trouser button",oval,brass,beltSkin);
        button.localPosition=V(0,0,-.321f);
        button.localScale=V(.029f,.029f,.011f);
        for(int side=-1;side<=1;side+=2){
            var loop=Art.Show("Waistband loop",oval,wool,beltSkin);
            loop.localPosition=V(side*.217f,0,-.260f);
            loop.localScale=V(.021f,.062f,.018f);
        }
        navel=Piece("Navel",shade);navel.localScale=V(.018f,.012f,.008f);
        for(int i=0;i<arms.Length;i++){
            breeches[i]=Piece("Trouser yoke",wool);
            shoulders[i]=Piece("Shoulder",warm);
            biceps[i]=Piece("Upper arm",warm);forearms[i]=Piece("Forearm",warm);
        }
    }
    static void WindLimb(Transform part,Vector3 from,Vector3 to,float radius,float overlap){
        var d=to-from;
        part.SetPositionAndRotation((from+to)*.5f,Quaternion.FromToRotation(Vector3.up,d));
        part.localScale=V(radius,d.magnitude*.5f+overlap,radius);
    }
    void GustCostume(float age){
        if(jacket==null)return;
        bool show=stunt==15&&age>.354f&&age<1.68f;
        if(show!=coatOut){
            coatOut=show;
            skin.sharedMesh=show?gustSuit:winterSuit;
            suit.SetFloat("_LooseCollar",show?1:0);
            jacket.gameObject.SetActive(show);bareParts.gameObject.SetActive(show);
        }
        if(!show)return;
        var chest=joints["Chest"];
        var body=chest.rotation*Quaternion.Inverse(bind["Chest"]);
        var waist=joints["Pelvis"];
        var low=waist.rotation*Quaternion.Inverse(bind["Pelvis"]);
        // Share the bend around the lumbar joint. Rotating the entire belly
        // about the chest used to swing its lower end out of the trousers.
        var hinge=joints["Spine"].position;
        var waistband=Quaternion.Slerp(low,body,.37f);
        var trunk=Quaternion.Slerp(low,body,.77f);
        belly.SetPositionAndRotation(hinge+trunk*V(0,.314f,-.021f),trunk);
        beltSkin.SetPositionAndRotation(hinge+waistband*V(0,.003f,-.058f),waistband);
        waistSkin.SetPositionAndRotation(waist.position,low);
        // The buckle travels with the jacket. The red waistband tucks
        // under its hem as the arms extend through the sleeves.
        float dressing=Ease(age,1.614f,1.675f);
        beltSkin.localScale=Vector3.one*(1-.37f*dressing);
        waistSkin.localScale=Vector3.one*(1-.28f*dressing);
        belly.localScale=Vector3.one*(1-.29f*dressing);
        navel.SetPositionAndRotation(belly.TransformPoint(V(0,-.158f,-.348f)),trunk);
        WindLimb(neckSkin,chest.position+body*Vector3.up*.183f,joints["Head"].position,.173f,.123f);
        for(int i=0;i<arms.Length;i++){
            var arm=arms[i];
            var thigh=joints[arm.thigh].position;
            var leg=Vector3.Lerp(thigh,joints[arm.calf].position,.24f);
            WindLimb(breeches[i],leg,thigh+low*V(0,.094f,-.009f),.19f,.082f);
            breeches[i].localScale*=1-.21f*dressing;
            var joint=joints[arm.upper].position;
            var elbow=joints[arm.fore].position;
            WindLimb(shoulders[i],joints[arm.clav].position-body*Vector3.up*.056f,joint,.137f,.114f);
            WindLimb(biceps[i],joint,elbow,.111f,.095f);
            WindLimb(forearms[i],elbow,joints[arm.glove].position,.091f,.09f);
        }

        // During liftoff and re-entry blend from the exact moving sleeve pose.
        // The two armholes then collapse and the loose cuffs flap in the gust.
        float fly=Beat(age,.354f,.542f,1.572f,1.672f);
        float u=InverseLerp(.354f,1.085f,Min(.819f,age));
        float fall=InverseLerp(.819f,1.13f,age);
        float settle=Ease(age,1.08f,1.16f),grip=Ease(age,1.391f,1.507f);
        float lift=Ease(age,1.45f,1.601f);
        float rest=settle*(1-lift);
        var airborne=V(1.14f*Sin(PI*2*u+.12f),2.59f+.42f*Sin(u*PI),-.53f);
        var ground=V(-.414f,.09f,-.651f);
        var free=Vector3.Lerp(airborne,ground,fall*fall);
        free.y+=.072f*Arc(age,1.13f,1.226f);
        var hands=(Left+Right)*.5f;
        var picked=hands+body*V(0,-.041f-.19f*lift,-.026f+.13f*lift);
        var centre=Vector3.Lerp(chest.position,Vector3.Lerp(free,picked,grip),fly);
        var spin=Quaternion.Euler(13*Sin(PI*u),29*Sin(11*u),-360*u-33);
        spin=Quaternion.Slerp(spin,Quaternion.Euler(90,12,0),Ease(age,.819f,1.113f));
        spin=Quaternion.Slerp(spin,body*Quaternion.Euler(2,0,-13),lift);
        Quaternion turn=Quaternion.Slerp(body,spin,fly);
        Matrix4x4 toLocal=Matrix4x4.TRS(centre,turn,Vector3.one).inverse*skin.transform.localToWorldMatrix;
        if(fly<.9999f){
            skin.BakeMesh(windPose);
            windPose.GetVertices(currentPose);
        }
        for(int i=0;i<coatBind.Length;i++){
            Vector3 p=coatBind[i];
            float seam=Max(0,Abs(p.x)-.31f);
            float flap=1-settle;
            p.y+=seam*(-.6f+.31f*flap*Sin(31*age+p.x*6));
            p.z=Lerp(.56f*p.z+.082f*flap*Sin(25*age+p.x*8+p.y*4),
                .139f*p.z+.023f*Sin(23*p.x+11*p.y),rest);
            p.x+=.102f*flap*Sin(17*age-p.y*5);
            p.x*=1-.32f*rest;
            p*=.82f;
            if(fly<.9999f){
                // Shift the animated surface with the coat before releasing it.
                Vector3 bodyLocal=toLocal.MultiplyPoint3x4(currentPose[coatRemap[i]]);
                p=Vector3.Lerp(bodyLocal,p,fly);
            }
            coatPoints[i]=p;
        }
        coatMesh.vertices=coatPoints;
        coatMesh.RecalculateBounds();coatMesh.RecalculateNormals();
        jacket.SetPositionAndRotation(centre,turn);
    }
}
}
