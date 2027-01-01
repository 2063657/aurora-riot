using UnityEngine;
using static UnityEngine.Mathf;

namespace Northlight {
sealed partial class Plaza {
    static Mesh MoonTool(Kit type){
        var m=new Mould();
        m.work.Patch(72,44,new Color(.232f,.17f,.12f,.115f),(u,v)=>{
            float a=u*PI*2,h=v*PI;
            var p=P(Cos(a)*Sin(h),Cos(h),Sin(a)*Sin(h));
            float ridges=Abs(Sin(11*p.x+Cos(8*p.z))*Sin(14*p.y+p.x));
            float rough=PerlinNoise(p.x*3+p.z*2+3,p.y*3+4);
            return p*(.718f+.279f*rough+.159f*ridges+.056f*Sin(41*p.y+34*p.x));
        });
        return m.work.Finish(type.ToString());
    }
}
}
