using UnityEngine;
namespace Northlight {
// Keep the village in view, but soften only the camera image. The audience
// ornaments are drawn at display resolution after this pass.
sealed class TreeFocus : MonoBehaviour {
    Material filter,pulse;
    Vector4 origin;
    float amount;
    public void Set(float weight,float age=-1,Vector3 center=default) {
        origin=new Vector4(center.x,center.y,age,0);
        amount=weight;
        enabled=weight>0||age>=0&&age<4.7f;
    }
    void OnRenderImage(RenderTexture source,RenderTexture destination) {
        if(origin.z>=0){
            if(!pulse)pulse=new Material(Resources.Load<Shader>("StarPulse"));
            pulse.SetVector("_Origin",origin);
            Graphics.Blit(source,destination,pulse);
            return;
        }
        if(!filter)filter=new Material(Resources.Load<Shader>("TreeFocus"));
        filter.SetFloat("_Mix",amount);
        Graphics.Blit(source,destination,filter);
    }
    void OnDestroy(){if(filter)Destroy(filter);if(pulse)Destroy(pulse);}
}
}
