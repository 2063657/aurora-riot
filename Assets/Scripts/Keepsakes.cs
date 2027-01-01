using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // The winding spindle, the runners and the silk canopy turn as a single piece.
    Transform MusicBox(Transform gift){
        var foil=Mat("NoelFoil",Color.white);
        var m=new Mould();
        m.Disk(Mould.blue,0,.061f,0,.37f,.126f);
        m.Disk(Mould.gold,0,.109f,0,.402f,.048f);
        m.Disk(Mould.gold,0,.423f,0,.039f,.61f);
        m.Disk(Mould.trim,0,.701f,0,.46f,.059f);
        for(int i=0;i<12;i++){
            float a=i*PI/6;
            m.work.Patch(6,6,i%2==0?Mould.red:Mould.ivory,(u,v)=>{
                float theta=a+u*PI/6,rad=.46f*(1-v)+.047f*Sin(PI*u)*(1-v);
                return new Vector3(rad*Sin(theta),.729f+.36f*v-.034f*Sin(PI*v),rad*Cos(theta));
            });
            m.Bead(Mould.yellow,.447f*Sin(a),.682f,.447f*Cos(a),.036f);
        }
        m.Bead(Mould.gold,0,1.096f,0,.084f);
        var roundabout=m.Attach(gift,foil,"Carousel music box",0,.519f,0);
        for(int j=0;j<3;j++){
            var pony=new Mould();
            var paint=j==0?Mould.ivory:j==1?Mould.cake:Mould.sky;
            var mane=j==0?Mould.red:Mould.ivory;
            pony.Disk(Mould.gold,0,.409f,-.277f,.016f,.567f);
            pony.Oval(paint,0,.333f,-.277f,.147f,.076f,.063f,-7);
            pony.Oval(mane,-.115f,.434f,-.277f,.07f,.117f,.058f,23);
            pony.Oval(paint,-.145f,.476f,-.277f,.101f,.057f,.063f,27);
            pony.Bead(Mould.black,-.153f,.494f,-.334f,.017f);
            pony.Oval(mane,.15f,.299f,-.277f,.045f,.108f,.042f,38);
            pony.Oval(Mould.red,0,.386f,-.277f,.077f,.042f,.072f);
            for(int side=-1;side<=1;side+=2)
                pony.Oval(paint,.094f*side,.258f,-.277f,.034f,.082f,.043f,side*42);
            pony.Attach(roundabout,foil,"Carousel pony").localRotation=Quaternion.Euler(0,120*j,0);
        }
        return roundabout;
    }

    Transform dome;
    Mesh flakes;
    const int FlakeCount=44;
    readonly Vector3[] flakeMesh=new Vector3[FlakeCount*6];
    static readonly Vector3[] flakeAxes={Vector3.up,Vector3.down,Vector3.forward,Vector3.right,Vector3.back,Vector3.left};
    Transform SnowDome(Material foil){
        var m=new Mould();
        var cobalt=new Color(.014f,.162f,.39f,.49f);
        m.Lathe(cobalt,0,.096f,0,.378f,.319f,.19f);
        m.Disk(Mould.gold,0,.033f,0,.399f,.051f);
        m.Disk(Mould.trim,0,.177f,0,.356f,.042f);
        for(int i=0;i<16;i++){
            float a=PI*i/8;
            m.Bead(Mould.yellow,.35f*Sin(a),.104f,.35f*Cos(a),.021f);
        }
        Color powder=new Color(.908f,.971f,1,.26f);
        m.Oval(powder,0,.235f,0,.345f,.105f,.343f);
        // Snowman and snowy pine sit behind the curved front of the glass.
        m.Bead(powder,-.128f,.461f,-.035f,.164f);
        m.Bead(powder,-.128f,.685f,-.035f,.121f);
        m.Disk(Mould.red,-.128f,.58f,-.041f,.137f,.066f);
        m.Block(Mould.red,-.049f,.526f,-.178f,.064f,.152f,.026f,25);
        m.Disk(Mould.black,-.128f,.782f,-.035f,.15f,.028f);
        m.Disk(Mould.black,-.128f,.845f,-.035f,.103f,.107f);
        m.Disk(Mould.red,-.128f,.812f,-.035f,.108f,.034f);
        m.Bead(Mould.yellow,-.114f,.676f,-.157f,.032f);
        for(int n=0;n<2;n++){
            m.Bead(Mould.black,-.17f+n*.086f,.715f,-.147f,.017f);
            m.Bead(Mould.black,-.128f,.411f+n*.087f,-.194f,.015f);
        }
        for(int j=0;j<3;j++){
            float r=.172f-.03f*j;
            m.Lathe(Mould.holly,.15f,.473f+.131f*j,.05f,r,.008f,.251f);
            m.Lathe(powder,.15f,.523f+.131f*j,.05f,.77f*r,.003f,.208f);
            m.Bead(j==1?Mould.yellow:Mould.red,.15f+.05f*Cos(j*3),.381f+.13f*j,.05f-r,.033f);
        }
        m.Star(.147f,.891f,.05f,.076f);
        dome=m.Attach(null,foil,"Snow globe");
        var shell=Surface(52,32,(u,v)=>{
            float a=u*2*PI,b=v*PI;
            return new Vector3(Sin(b)*Sin(a),Cos(b),Sin(b)*Cos(a));
        });
        var glass=Show("Blown glass",shell,Mat("SnowDome",Color.white),dome);
        glass.localPosition=Vector3.up*.61f;
        glass.localScale=Vector3.one*.498f;
        // All the suspended flakes share one dynamic mesh, parented to the base
        // so the glass, contents and snow move together through every stunt.
        flakes=new Mesh{name="Snow inside keepsake"};
        flakes.MarkDynamic();
        var tri=new int[FlakeCount*24];var colors=new Color[flakeMesh.Length];
        for(int i=0;i<FlakeCount;i++)for(int j=0;j<4;j++){
            int a=i*6,b=i*24+6*j;
            tri[b]=a;tri[b+1]=tri[b+5]=a+2+j;tri[b+2]=tri[b+4]=a+2+(j+1)%4;tri[b+3]=a+1;
        }
        for(int j=0;j<colors.Length;j++)colors[j]=powder;
        SnowDomeFrame(0,0);
        flakes.triangles=tri;flakes.colors=colors;flakes.RecalculateNormals();
        flakes.bounds=new Bounds(Vector3.up*.61f,Vector3.one*1.02f);
        Show("Dome flurries",flakes,foil,dome);
        return dome;
    }
    void SnowDomeFrame(float t,float impulse){
        for(int i=0;i<FlakeCount;i++){
            float u=Repeat(i*.637f+t*(.191f+.017f*(i%7)),1);
            float a=i*2.4f+t*.63f+u*.97f+impulse;
            float y=.414f-.713f*u;
            float r=Sqrt(.217f-y*y)*(.61f+.37f*Repeat(i*.354f,1));
            float size=(.006f+.003f*(i%4))*Clamp01(Min(u,1-u)*12);
            var p=new Vector3(r*Cos(a),.61f+y,r*Sin(a));
            for(int j=0;j<6;j++)flakeMesh[6*i+j]=p+flakeAxes[j]*size;
        }
        flakes.vertices=flakeMesh;
    }
}
}
