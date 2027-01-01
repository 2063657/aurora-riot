using UnityEngine;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    public void EndLunarProps(){
        CloseGarage();
        lastSalvo=-1;ResetEclipse();
        if(basin)basin.gameObject.SetActive(false);
        if(dustWall)dustWall.gameObject.SetActive(false);
        openBasin=false;
        Shader.SetGlobalVector("_MoonState",Vector4.zero);
        if(regolith!=null)regolith.Flush();
    }
    void PlasmaLine(Vector3 a,Vector3 b,Color tint,float width,float strength){
        if(strength<.005f)return;
        lines.Line(a,b,width*2.21f,Tint(tint,.22f*strength));
        lines.Line(a,b,width*.92f,Tint(tint,.85f*strength));
        lines.Line(a,b,width*.31f,Tint(Color.white,.74f*strength));
    }
    void Flash(Vector3 p,Color color,float power,float radius){
        if(power<=0)return;
        haze.Dot(p,radius*2,Tint(color,.369f*power));stars.Dot(p,radius,Tint(color,power),time*2);
    }
    void MoonGiftFrame(float t,Nicholas a){
        int id=a.LunarAct;
        if(id<0||Theme!="moon")return;
        float u=a.LunarAge;
        var b=new LunaBeat(u);
        switch(id){
        case 1:Front(b,a);break;
        case 2:Rally(b,a);break;
        case 6:Bolide(b,a);break;
        case 10:MoonVisitor(b,a);break;
        }
    }
}
}
