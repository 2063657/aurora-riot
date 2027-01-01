using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Plaza {
    Material apparition;
    float shadowAlpha,shadowX;
    bool wasDark;
    void ResetEclipse(){
        shadowAlpha=0;
        if(!wasDark)return;
        wasDark=false;
        Shader.SetGlobalFloat("_UmbraPhase",0);
        Shader.SetGlobalVector("_SceneLight",Vector4.zero);
    }
    Vector3 EarthCenter=>village.TransformPoint(cam.aspect>1?P(.238f,.305f,0):P(.311f,.327f,0));
    void Eclipse(LunaBeat b,Nicholas actor){
        wasDark=true;
        float u=b.t,black=b.B(.13f,.29f,.75f,.93f);
        lunarLight.z=black;
        Shader.SetGlobalFloat("_UmbraPhase",u);
        Shader.SetGlobalVector("_SceneLight",Vector4.Lerp(Vector4.one,new Vector4(.41f,.55f,.859f,1),black));
        shadowAlpha=b.B(.28f,.34f,.826f,.912f);
        shadowX=-.66f+1.24f*b.E(.439f,.516f)-1.12f*b.E(.603f,.684f);
        // Two different lamp angles swing the actual skinned silhouette across the ridge.
        for(int j=0;j<2;j++){
            float k=shadowAlpha*Clamp01(.49f+(j==0?1:-1)*shadowX);
            if(k<.002f)continue;
            Vector3 lamp=horizonCars[j].chassis.position+Vector3.up*.097f;
            Flash(lamp,new Color(.74f,.851f,1),k,2.87f);
            for(int m=0;m<22;m++){
                float f=m/22f;
                var at=Vector3.Lerp(lamp,actor.Belt,f);
                haze.Dot(at,.43f+f*2.39f,Tint(Ice,.032f*(1-f)*k));
            }
        }
        Eject(P(.42f,.06f,0),(u-.624f)/.196f,1.41f,.843f,89,71);
    }
}
}
