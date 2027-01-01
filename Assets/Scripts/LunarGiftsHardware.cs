using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    static class FlightRack {
        static readonly Color Ceramic=new Color(.84f,.87f,.93f,.31f),Gun=new Color(.12f,.157f,.217f,.78f),
            Brass=new Color(.94f,.55f,.11f,.87f),Tire=new Color(.028f,.039f,.069f,.26f),
            Solar=new Color(.036f,.16f,.42f,.75f),Signal=new Color(.99f,.144f,.055f,.45f),
            GlowIce=new Color(.23f,.832f,1,1),GlowRed=new Color(1,.255f,.046f,1),
            Chrome=new Color(.48f,.57f,.676f,.8f),Visor=new Color(.066f,.18f,.246f,.92f);
        public static Mesh Build(Kit kind){
            var m=new Mould();
            void Ring(float radius,float h,Color ink,float gauge=.013f){
                m.work.Pipe(46,gauge,ink,u=>new Vector3(Cos(2*PI*u)*radius,h,radius*Sin(2*PI*u)));
            }
            void Bolt(float radius,float h,int count,Color ink,float r){
                for(int j=0;j<count;++j){
                    float a=j*(PI*2/count);m.Bead(ink,radius*Cos(a),h,radius*Sin(a),r);
                }
            }
            switch(kind){
            case Kit.Disc:
                m.Oval(Visor,0,.18f,0,.54f,.361f,.54f);
                m.Lathe(Gun,0,.125f,0,1.16f,.541f,.236f);
                m.Lathe(Chrome,0,-.052f,0,.58f,1.16f,.166f);
                m.Lathe(Tire,0,-.177f,0,.33f,.645f,.135f);
                Ring(.537f,.246f,Brass,.027f);Ring(1.132f,.025f,GlowIce,.028f);Ring(.838f,.13f,Chrome);
                Bolt(.934f,.093f,16,GlowIce,.047f);Bolt(.571f,-.155f,12,GlowRed,.041f);
                m.Disk(GlowIce,0,-.244f,0,.32f,.029f);break;
            case Kit.Rocket:
                m.Disk(Ceramic,0,0,0,.295f,1.67f);
                m.Lathe(Signal,0,1.092f,0,.305f,.022f,.572f);
                m.Disk(Gun,0,-.713f,0,.305f,.296f);
                m.Disk(Gun,0,.319f,-.305f,.181f,.046f,2);
                m.Disk(Visor,0,.319f,-.341f,.14f,.047f,2);
                foreach(float y in new[]{-.51f,.734f})m.Disk(Brass,0,y,0,.307f,.108f);
                for(int j=-1;j<=1;j+=2){
                    m.Block(Signal,j*.339f,-.563f,0,.18f,.677f,.176f,j*22);
                    m.Disk(Chrome,j*.448f,-.732f,0,.104f,.412f);
                }
                m.Lathe(Gun,0,-.964f,0,.232f,.157f,.222f);
                Ring(.214f,-1.07f,GlowIce,.027f);break;
            case Kit.Quartz:
                for(int k=0;k<6;k++){
                    float a=k*PI/3;
                    m.work.Patch(1,3,k%3==0?new Color(.066f,.256f,.376f,.155f):k%3==1?new Color(.076f,.677f,.651f,.155f):new Color(.184f,.426f,.799f,.155f),(u,v)=>{
                        float y=v>.96f?1:v>.55f?.827f:v>.23f?.27f:0;
                        float r=v>.96f?.008f:v>.56f?.14f:.192f;
                        return new Vector3(r*Cos(a+u*PI/3),y,r*Sin(a+u*PI/3));});
                    m.work.Pipe(2,.005f,GlowIce,q=>new Vector3(.141f*Cos(a)*(1-q),.827f+q*.173f,.141f*Sin(a)*(1-q)));
                }
                break;
            case Kit.Satellite:
                m.Block(Brass,0,0,0,.704f,.727f,.61f);
                m.Disk(Tire,0,0,-.394f,.292f,.25f,2);
                m.Disk(Visor,0,0,-.532f,.24f,.038f,2);
                m.Disk(GlowIce,0,0,-.558f,.098f,.017f,2);
                for(int s=-1;s<=1;s+=2){
                    m.Block(Chrome,s*.344f,0,0,.063f,.759f,.701f);
                    m.Disk(Gun,s*.423f,0,0,.085f,.198f,0);
                }
                m.Disk(Gun,0,.479f,0,.029f,.233f);m.Lathe(Ceramic,0,.615f,0,.064f,.39f,.175f);
                m.Disk(GlowRed,0,.768f,0,.036f,.156f);
                break;
            case Kit.Panel:
                m.Block(Chrome,0,0,0,1.34f,.638f,.063f);
                for(int i=0;i<8;i++)for(int j=0;j<4;j++)
                    m.Block((j+i)%3==0?new Color(.091f,.21f,.51f,.67f):Solar,(i-3.5f)*.164f,(j-1.5f)*.151f,-.044f,.152f,.141f,.028f);
                for(int i=-1;i<=1;i+=2)m.Block(Brass,i*.659f,0,-.044f,.036f,.628f,.055f);break;
            case Kit.Stone:
                m.work.Patch(10,7,new Color(.345f,.331f,.357f,.32f),(u,v)=>{
                    float a=u*PI*2,b=v*PI,r=.89f+.146f*Sin(a*3.0f+b*4)*Sin(b)+.129f*Cos(5*b);
                    return r*new Vector3(Cos(a)*Sin(b),.639f*Cos(b),.787f*Sin(a)*Sin(b));});break;
            }
            return m.work.Finish("Orbital "+kind);
        }
    }
}
}
