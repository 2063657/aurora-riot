using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Plaza {
    // Resource names and panel commands share one index. Zero is the original square.
    static readonly string[] keys={"plaza","moon","ocean","mars","ancient","basalt","airship"};
    static readonly string[] plates={"","Luna","Ocean","Mars","Ancient","Basalt","Airship"};
    readonly Texture[,] views=new Texture[keys.Length,2];
    int theme;
    public static bool IsTheme(string name)=>System.Array.IndexOf(keys,name)>=0;
    public string Theme=>keys[theme];
    Texture SceneTexture(bool landscape){
        if(theme==0)return landscape?wide:tall;
        int n=landscape?1:0;
        if(!views[theme,n])views[theme,n]=Resources.Load<Texture>(plates[theme]+(landscape?"Wide":""));
        return views[theme,n];
    }
    public void SetTheme(string name,Nicholas actor){
        int idx=System.Array.IndexOf(keys,name);
        if(idx<0||idx==theme)return;
        theme=idx;
        // Refresh here as well as in Draw: another panel event can start in this frame.
        backdrop.mainTexture=SceneTexture(cam.aspect>1);
        bool lunar=name=="moon",local=name=="plaza";
        if(lunar&&rover==null)BuildExpedition();
        if(!local&&projected==null)SetupShadows(actor);
        SetMoonCargo(lunar);
        DisplayLunarParcels(lunar);
        Shader.SetGlobalFloat("_Lunar",lunar?1:0);
        Shader.SetGlobalFloat("_Away",idx);
        foreach(var obj in stairGroups)obj.gameObject.SetActive(local);
        foreach(var obj in ornament)obj.gameObject.SetActive(local);
        if(rover!=null){
            foreach(var vehicle in horizonCars)vehicle.chassis.gameObject.SetActive(lunar);
            if(!lunar)CloseGarage();
            receiver.gameObject.SetActive(lunar);
        }
        projected?.Clear();
        System.Array.Clear(traces,0,traces.Length);
        Vector4 key=Vector4.zero,rim=Vector4.zero;
        float strength=.59f;
        Vector2 slope=new Vector2(-.94f,.42f);
        switch(name){
            case "ocean":key=new Vector4(.81f,.97f,1,1);rim=new Vector4(.02f,.21f,.28f,1);strength=.21f;slope=new Vector2(.28f,.08f);break;
            case "mars":key=new Vector4(1,.887f,.81f,1);rim=new Vector4(.29f,.116f,.048f,0);strength=.42f;slope=new Vector2(.52f,-.51f);break;
            case "ancient":key=new Vector4(.988f,.962f,.862f,1);rim=new Vector4(.205f,.161f,.073f,0);strength=.29f;slope=new Vector2(.53f,-.14f);break;
            case "basalt":key=new Vector4(.934f,.819f,.827f,1);rim=new Vector4(.52f,.133f,.018f,0);strength=.49f;slope=new Vector2(.91f,-.4f);break;
            case "airship":key=new Vector4(.968f,.901f,1,1);rim=new Vector4(.222f,.139f,.095f,0);strength=.36f;slope=new Vector2(.4f,.36f);break;
        }
        Shader.SetGlobalVector("_SceneLight",key);
        Shader.SetGlobalVector("_Bounce",rim);
        Shader.SetGlobalVector("_SunSlope",new Vector4(slope.x,slope.y,0,0));
        if(umbra)umbra.SetColor("_Tint",new Color(.014f,.022f,.056f,strength));
        if(name=="ocean"&&!shoal)MakeShoal();
        if(shoal)shoal.gameObject.SetActive(name=="ocean");
    }

    void SceneFrame(float t,Nicholas actor){
        if(theme==0)return;
        if(Theme=="moon"){MoonFrame(t,actor);return;}
        bool water=Theme=="ocean",lava=Theme=="basalt",sand=Theme=="mars",cloud=Theme=="airship";
        if(water)Swim(t);
        float height=village.localScale.y;
        for(int i=0;i<(water?84:sand?48:31);i++){
            float a=Repeat(i*.618f,1),b=Repeat(i*.413f,1);
            float q=Repeat(t*(.043f+.072f*b)*(lava?2:1)+i*.754f,1);
            float fade=Sin(PI*q);
            float x=water?(i%2==0?.12f:.83f)+.156f*(b-.5f)+.013f*Sin(q*12+i):lava?.12f+.32f*a+.068f*q:sand?q:a;
            float y=water?.12f+.934f*q:lava?.546f+.43f*q:sand?.39f+.13f*b+.013f*Sin(i+q*12):.31f+.55f*q;
            var p=village.TransformPoint(new Vector3(x-.5f,y-.5f,-.09f));
            if(water){
                float r=height*(.001f+.006f*a*a);
                sparks.Dot(p,r,Tint(Ice,.31f*fade));
                sparks.Dot(p+new Vector3(.097f,.132f,0)*r,r*.4f,Tint(Color.white,.73f*fade));
            }else if(sand)haze.Dot(p,height*.12f,Tint(new Color(.9f,.44f,.17f),.061f*fade),0,.13f);
            else if(cloud)stars.Dot(p,height*.009f,Tint(Amber,.47f*fade*fade),t*.38f+i);
            else{
                float size=height*(.002f+.004f*b);
                Color c=Tint(lava?new Color(1,.29f,.029f):new Color(.99f,.89f,.42f),fade*.68f);
                sparks.Dot(p,size,c);haze.Dot(p,size*3,Tint(c,.19f*fade));
            }
        }
    }

    Transform shoal;
    readonly Transform[] swimmers=new Transform[11],fins=new Transform[11];
    void MakeShoal(){
        shoal=new GameObject("Reef shoal").transform;
        shoal.SetParent(cam.transform,false);
        var mat=Mat("NoelFoil",Color.white);
        var m=new Mould();
        m.Oval(new Color(.14f,.61f,.82f,.48f),0,0,0,.39f,.164f,.089f);
        m.Oval(new Color(.93f,.86f,.48f,.29f),.036f,-.046f,0,.322f,.116f,.091f);
        for(int side=-1;side<=1;side+=2){
            m.Bead(Mould.black,.222f,.046f,side*.069f,.032f);
            m.Oval(Mould.yellow,-.038f,0,side*.085f,.114f,.034f,.018f,27);
        }
        swimmers[0]=m.Attach(shoal,mat,"Sunfish");
        m=new Mould();
        for(int side=-1;side<=1;side+=2)m.Oval(Mould.yellow,-.089f,.053f*side,0,.149f,.048f,.016f,side*-37);
        fins[0]=m.Attach(swimmers[0],mat,"Caudal fin",-.314f);
        for(int i=1;i<swimmers.Length;i++){
            swimmers[i]=Object.Instantiate(swimmers[0],shoal);
            fins[i]=swimmers[i].GetChild(0);
        }
    }
    void Swim(float t){
        for(int i=0;i<swimmers.Length;i++){
            float id=i*2.39f;
            float q=Repeat(t*.041f+.5f+i*.026f,1);
            float x=q*1.56f-.3f;
            float y=.659f+.053f*Sin(id)+.054f*Sin(q*7)+.006f*Sin(t*2+id);
            var fish=swimmers[i];
            fish.localPosition=cam.transform.InverseTransformPoint(village.TransformPoint(new Vector3(x-.5f,y-.5f,0)))*.64f;
            fish.localScale=Vector3.one*village.localScale.y*(.019f+.005f*Sin(id));
            fish.localRotation=village.localRotation*Quaternion.Euler(0,13*Sin(6*t+id),11*Cos(q*7));
            fins[i].localRotation=Quaternion.Euler(0,38*Sin(6*t+id-.76f),0);
        }
    }
}
}
