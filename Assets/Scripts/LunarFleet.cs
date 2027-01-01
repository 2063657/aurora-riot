using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // All dimensions are in the chassis frame: +X is aft, -Z is the near side.
    // The vehicle in the distance and the one in a close-up share the same wheel,
    // suspension and instrument geometry. Only the close-up casts into world space.
    enum Rig { Scout, Buggy, Hauler }
    sealed class LunarCar {
        public readonly Transform chassis,pan,bin;
        public readonly Transform[] wheels;
        public readonly Transform shade;
        public readonly float radius;
        readonly Rig kind;
        static readonly Color paint=new Color(.86f,.839f,.773f,.25f),rail=new Color(.6f,.65f,.69f,.77f),
            black=new Color(.068f,.071f,.078f,.216f),carbon=new Color(.145f,.182f,.21f,.51f),
            mesh=new Color(.32f,.32f,.33f,.64f),optic=new Color(.023f,.09f,.21f,.92f),
            copper=new Color(.87f,.36f,.036f,.45f),foil=new Color(.955f,.624f,.171f,.957f),
            lamp=new Color(.79f,.947f,1,1),stop=new Color(.862f,.093f,.016f,1),
            primer=new Color(.311f,.329f,.345f,.303f),slate=new Color(.236f,.297f,.348f,.699f),
            nickel=new Color(.721f,.745f,.718f,.869f),brass=new Color(.781f,.578f,.258f,.751f);
        static void Tube(Mould m,Vector3 a,Vector3 b,float r,Color c){
            m.work.Pipe(2,r,c,v=>Vector3.Lerp(a,b,v));
        }
        // Creased multi-layer insulation, with lapped seams and edge tape.
        static void Blanket(Mould m,Vector3 middle,Vector3 size){
            for(int face=0;face<3;face++){
                int axis=face,a=(face+1)%3,b=(face+2)%3;
                for(int s=-1;s<=1;s+=2){
                    int side=s;
                    m.work.Patch(22,13,foil,(u,v)=>{
                        var x=Vector3.zero;
                        x[a]=(u-.5f)*size[a];x[b]=(v-.5f)*size[b];
                        float folds=Abs(Sin(17*u+9*v+1.8f*Sin(v*11)))+.62f*Abs(Sin(34*v-16*u+Sin(31*u)));
                        float edge=Clamp01(22*Min(Min(u,v),Min(1-u,1-v)));
                        x[axis]=side*(size[axis]*.5f+edge*(folds-.6f)*.017f);
                        return middle+x;
                    });
                }
            }
            for(int j=-1;j<=1;j+=2){
                m.Block(carbon,middle.x+j*size.x*.405f,middle.y,middle.z,.026f,size.y+.036f,size.z+.036f);
                m.Block(copper,middle.x,middle.y+size.y*.46f,middle.z+j*size.z*.5f,size.x,.017f,.028f);
            }
        }
        public static Mesh Tyre(bool lattice){
            var m=new Mould();
            // Hub, light alloy spokes, perforated tread, alternating chevrons.
            m.Disk(carbon,0,0,0,.39f,.58f,2);
            m.Disk(rail,0,0,0,.289f,.728f,2);
            m.Disk(copper,0,0,0,.157f,.749f,2);
            m.Disk(black,0,0,0,.114f,.787f,2);
            m.Disk(nickel,0,0,0,.068f,.807f,2);
            for(int s=-1;s<=1;s+=2){
                int sign=s;
                m.work.Pipe(36,.046f,rail,u=>CircleXY(2*PI*u)*.798f+Vector3.forward*(.326f*sign));
                m.work.Pipe(36,.027f,carbon,u=>CircleXY(2*PI*u)*.58f+Vector3.forward*(.279f*sign));
                // A woven wheel stays open between the spokes. Load tyres have
                // a reinforced end cap, bead seat, bead lock and lug nuts.
                if(!lattice){
                    m.work.Patch(36,6,black,(u,v)=>CircleXY(u*2*PI)*(.495f+.386f*v)
                        +Vector3.forward*(sign*(.318f+.068f*Sin(v*PI))));
                    m.work.Pipe(36,.036f,mesh,u=>CircleXY(2*PI*u)*.542f+Vector3.forward*(.356f*sign));
                    m.work.Pipe(36,.026f,primer,u=>CircleXY(2*PI*u)*.747f+Vector3.forward*(.369f*sign));
                }
                for(int j=0;j<8;j++){
                    var nut=CircleXY(j*PI*.25f)*.229f;
                    m.work.Patch(6,2,carbon,(u,v)=>nut+CircleXY(2*PI*u)*.041f*Min(1,(1-v)*2)
                        +Vector3.forward*(sign*(.362f+.061f*Min(1,v*2))));
                }
                for(int j=0;j<12;j++){
                    float a=j*PI/6;
                    Tube(m,CircleXY(a)*.268f+Vector3.forward*(s*.32f),CircleXY(a+.154f)*.817f+Vector3.forward*(s*.311f),.028f,mesh);
                }
            }
            m.work.Patch(48,8,lattice?mesh:black,(u,v)=>CircleXY(u*2*PI)*(.796f+.138f*Sin(v*PI))+Vector3.forward*((v-.5f)*.65f));
            for(int j=0;j<32;j++){
                float a=j*PI/16;
                m.work.Pipe(6,lattice?.021f:.047f,lattice?rail:j%4==0?mesh:carbon,v=>
                    CircleXY(a+.086f*Abs(2*v-1))*(.813f+.149f*Sin(PI*v))+Vector3.forward*((v-.5f)*.694f));
            }
            return m.work.Finish("Wire drive wheel");
        }
        public LunarCar(Rig model,Transform parent,Material finish,Material shadow,Mesh tyre){
            kind=model;
            bool scout=model==Rig.Scout,buggy=model==Rig.Buggy;
            float wide=buggy?.627f:scout?.458f:.609f,half=scout?.53f:.808f;
            radius=scout?.212f:buggy?.317f:.287f;
            var m=new Mould();
            m.Block(carbon,0,.374f,0,2*half+.29f,.115f,wide*1.41f);
            for(int s=-1;s<=1;s+=2){
                m.Block(rail,0,.441f,s*wide*.68f,half*2+.34f,.075f,.068f);
                for(int i=-1;i<=1;i++){
                    if(i==0&&buggy)continue;
                    float x=i*half;
                    for(int j=-1;j<=1;j+=2)
                        Tube(m,P(x,.014f+radius,s*wide*.95f),P(x+.261f*j,.44f,s*wide*.53f),.028f,rail);
                    m.Disk(carbon,x,radius,s*wide*.88f,radius*.36f,wide*.29f,2);
                    var hub=P(x,radius,s*wide*.843f);
                    var anchor=P(x-(i>0?.152f:-.152f),.442f,wide*.755f*s);
                    Tube(m,anchor,hub,.043f,black);
                    Tube(m,anchor,Vector3.Lerp(anchor,hub,.64f),.057f,i==0?brass:slate);
                    m.Disk(nickel,anchor.x,anchor.y,anchor.z,.053f,.071f,2);
                    if(!scout){
                        float at=x;
                        m.work.Patch(12,2,buggy?copper:paint,(u,v)=>{
                            float angle=.6f+u*1.92f;
                            return P(at+(radius+.055f)*Cos(angle),radius+(radius+.055f)*Sin(angle),wide*s+(v-.5f)*radius);
                        });
                    }
                }
                if(!scout){
                    // Braced near-side rock guard. Cable looms curve behind it
                    // instead of floating between the suspension and the bed.
                    float z=wide*s;
                    for(int j=0;j<3;j++){
                        int wire=j;
                        m.work.Pipe(18,.009f,j==1?copper:black,v=>
                            P(-.811f+1.616f*v,.425f+.036f*Cos(v*4*PI)+.018f*wire,z*.727f));
                    }
                    Tube(m,P(-.721f,.475f,z*.759f),P(.721f,.475f,z*.759f),.028f,nickel);
                }
                m.Block(black,-half-.172f,.396f,wide*s*.5f,.058f,.126f,.163f);
                m.Block(lamp,-half-.206f,.414f,wide*s*.5f,.022f,.064f,.12f);
            }
            Vector3 mast;
            if(scout){
                m.Block(paint,0,.506f,0,1.13f,.197f,.642f);
                Blanket(m,P(.288f,.664f,0),P(.512f,.177f,.46f));
                m.Block(black,.054f,.796f,0,1.13f,.046f,.76f);
                for(int x=-3;x<=3;x++)for(int y=-1;y<=1;y++)
                    m.Block(optic,.054f+x*.159f,.825f,y*.243f,.149f,.012f,.235f);
                mast=P(-.641f,1.205f,0);
            }else if(buggy){
                m.Block(rail,-.061f,.482f,0,1.741f,.055f,.873f);
                for(int s=-1;s<=1;s+=2){
                    float z=.228f*s;
                    m.Block(black,.134f,.568f,z,.476f,.106f,.397f);
                    m.Block(paint,.385f,.847f,z,.081f,.61f,.373f,-11);
                    m.Block(carbon,.387f,.915f,z,.127f,.056f,.411f,-11);
                    Tube(m,P(-.51f,.52f,z),P(-.633f,.782f,z),.023f,rail);
                    Tube(m,P(-.633f,.782f,z),P(-.426f,.899f,z),.022f,rail);
                }
                m.Block(carbon,-.55f,.816f,0,.218f,.19f,.428f,-27);
                for(int i=0;i<5;i++)m.Disk(i%2==0?lamp:copper,-.56f,.89f,-.222f+i*.08f,.022f,.068f);
                Blanket(m,P(.79f,.72f,0),P(.39f,.41f,.759f));
                mast=P(-.833f,1.345f,.267f);
            }else{
                m.Block(carbon,-.656f,.716f,0,.721f,.49f,.866f);
                Blanket(m,P(-.699f,.759f,0),P(.776f,.471f,.937f));
                m.Block(paint,-.699f,1.046f,0,.811f,.087f,.971f);
                // The pressurised electronics pod projects through blanket
                // cutouts. Gold foil remains visible around both service bays.
                m.Block(black,-.749f,1.086f,0,.587f,.025f,.827f);
                for(int j=0;j<9;j++)m.Block(rail,-.996f+.058f*j,1.107f,0,.032f,.027f,.789f);
                for(int s=-1;s<=1;s+=2){
                    m.Block(black,-.779f,.817f,s*.479f,.415f,.287f,.028f);
                    m.Block(paint,-.779f,.817f,s*.503f,.389f,.268f,.037f);
                    m.Block(slate,-.784f,.821f,s*.527f,.191f,.144f,.034f);
                    for(int j=-2;j<=2;j++)m.Block(black,-.784f,.821f+.027f*j,s*.549f,.174f,.014f,.018f);
                    for(int j=-1;j<=1;j+=2){
                        m.Block(rail,-.779f+j*.161f,.821f,s*.525f,.027f,.194f,.021f);
                        for(int v=-1;v<=1;v+=2)m.Disk(carbon,-.779f+j*.161f,.821f+v*.097f,s*.539f,.014f,.012f,2);
                    }
                    // Stressed flanges, floodlight housings, impact tubes.
                    Tube(m,P(-1.063f,.493f,.48f*s),P(-1.108f,1.073f,.48f*s),.027f,rail);
                    Tube(m,P(-1.109f,1.071f,.48f*s),P(-.907f,1.071f,.48f*s),.026f,nickel);
                    m.Block(carbon,-1.117f,.646f,.33f*s,.092f,.174f,.247f);
                    m.Disk(brass,-1.147f,.652f,.33f*s,.089f,.044f,0);
                    m.Disk(lamp,-1.174f,.652f,.33f*s,.065f,.025f,0);
                    m.Block(copper,-1.081f,.662f,.473f*s,.114f,.049f,.063f);
                    m.Block(black,1.079f,.487f,.385f*s,.087f,.12f,.187f);
                    m.Block(stop,1.125f,.492f,.385f*s,.026f,.067f,.137f);
                    Tube(m,P(-.3f,.483f,.513f*s),P(-.338f,1.075f,.501f*s),.022f,nickel);
                    for(int j=0;j<2;j++){
                        int channel=j;
                        m.work.Pipe(14,.014f,channel==0?black:copper,v=>
                            P(-.493f+.212f*v,.897f-.388f*v+.063f*Sin(2*PI*v),s*(.502f+.032f*channel)));
                    }
                    // Yellow lashing loops, hydraulic pivot and secondary ram.
                    m.Disk(carbon,.946f,.578f,s*.564f,.084f,.087f,2);
                    m.Disk(brass,.946f,.578f,s*.614f,.048f,.022f,2);
                    m.Disk(nickel,.946f,.578f,s*.631f,.032f,.024f,2);
                    Tube(m,P(.217f,.4f,.494f*s),P(.552f,.598f,.516f*s),.024f,nickel);
                    Tube(m,P(.217f,.4f,.494f*s),P(.392f,.503f,.513f*s),.036f,copper);
                }
                Tube(m,P(-1.141f,.491f,-.492f),P(-1.141f,.491f,.492f),.043f,rail);
                Tube(m,P(-1.119f,1.093f,-.486f),P(-1.119f,1.093f,.486f),.024f,rail);
                Tube(m,P(-.559f,1.074f,0),P(-.343f,1.416f,0),.009f,carbon);
                m.Bead(copper,-.343f,1.416f,0,.032f);
                m.Block(optic,-1.095f,.813f,0,.065f,.188f,.729f);
                Tube(m,P(1.062f,.501f,-.436f),P(1.062f,.501f,.436f),.04f,rail);
                // Two steel stanchions, a vertical grip and a wraparound bar
                // stay on the chassis while the bin tips independently.
                for(int s=-1;s<=1;s+=2){
                    Tube(m,P(1.104f,.44f,.475f*s),P(1.104f,1.021f,.475f*s),.026f,rail);
                    Tube(m,P(1.104f,.766f,.475f*s),P(1.104f,.991f,.475f*s),.038f,copper);
                    Tube(m,P(1.104f,.44f,.475f*s),P(.883f,.44f,.475f*s),.025f,rail);
                }
                Tube(m,P(1.104f,1.021f,-.475f),P(1.104f,1.021f,.475f),.029f,copper);
                mast=P(-.627f,1.482f,.182f);
                var shovel=new Mould();
                shovel.Block(mesh,-.65f,0,0,1.335f,.091f,1.141f);
                shovel.Block(paint,-1.266f,.271f,0,.062f,.54f,1.127f,-8);
                for(int s=-1;s<=1;s+=2){
                    shovel.Block(paint,-.62f,.166f,s*.544f,1.35f,.278f,.05f);
                    shovel.Block(copper,-.62f,.295f,s*.552f,1.35f,.05f,.059f);
                    shovel.Block(carbon,-.62f,.039f,s*.562f,1.35f,.055f,.057f);
                    for(int n=0;n<5;n++){
                        float x=-.098f-n*.257f;
                        if(n<4){
                            shovel.Block(n==2?primer:slate,x-.119f,.161f,s*.571f,.186f,.187f,.019f,-4);
                            shovel.Block(black,x-.119f,.199f,s*.588f,.137f,.031f,.019f);
                            shovel.Block(n==1?copper:rail,x-.119f,.115f,s*.588f,.137f,.027f,.019f);
                        }
                        shovel.Block(nickel,x,.164f,s*.591f,.042f,.25f,.034f,-19);
                        for(int j=-1;j<=1;j+=2)shovel.Disk(carbon,x-.031f*j,.164f+.091f*j,s*.612f,.015f,.018f,2);
                    }
                    for(int n=0;n<4;n++){
                        float x=-.082f-.083f*n;
                        shovel.Block(n%2==0?black:brass,x,.285f,s*.594f,.057f,.053f,.021f,-28);
                    }
                }
                bin=shovel.Attach(null,finish,"Powered tip bed",1.038f,.575f);
            }
            m.Disk(rail,mast.x,(mast.y+.443f)*.5f,mast.z,.023f,mast.y-.443f);
            m.Disk(black,mast.x,mast.y-.122f,mast.z,.048f,.111f);
            chassis=m.Attach(parent,finish,"Lunar "+model);
            if(bin)bin.SetParent(chassis,false);
            m=new Mould();
            if(buggy){
                m.work.Patch(32,8,paint,(u,v)=>P(.112f*v*v,.211f*v*Cos(u*2*PI),.211f*v*Sin(u*2*PI)));
                m.Disk(carbon,-.069f,0,0,.018f,.256f,0);
                m.Bead(copper,-.192f,0,0,.027f);
            }else{
                m.Block(paint,0,0,0,.176f,.166f,.422f);
                for(int s=-1;s<=1;s+=2){
                    m.Disk(black,-.093f,0,.115f*s,.067f,.081f,0);
                    m.Disk(optic,-.141f,0,.115f*s,.049f,.021f,0);
                }
                m.Bead(copper,.054f,.09f,0,.032f);
            }
            pan=m.Attach(chassis,finish,"Azimuth head",mast.x,mast.y,mast.z);
            wheels=new Transform[buggy?4:6];
            for(int j=0;j<wheels.Length;j++){
                var tr=wheels[j]=Show("Drive wheel",tyre,finish,chassis);
                tr.localScale=Vector3.one*radius;
                tr.localPosition=P((buggy?(j%2)*2-1:(j%3-1))*half,radius,(j<wheels.Length/2?-1:1)*wide);
            }
            shade=Quad("Lunar contact",shadow);shade.SetParent(chassis,false);
        }
        public void Drive(float distance,float seconds,float dump,bool far){
            float spin=distance/radius*Rad2Deg;
            for(int j=0;j<wheels.Length;j++){
                var wheel=wheels[j];
                var pos=wheel.localPosition;
                pos.y=radius+.012f*Sin(distance*8+j*2.32f);
                wheel.localPosition=pos;wheel.localRotation=Quaternion.Euler(0,0,spin);
            }
            pan.localRotation=Quaternion.Euler(0,-36+26*Sin(seconds*1.9f),kind==Rig.Buggy?-34:4*Sin(seconds*2));
            if(bin)bin.localRotation=Quaternion.Euler(0,0,-58*dump);
            shade.localPosition=far?P(-.25f,.006f,.756f):P(-.15f,.023f,0);
            shade.localRotation=Quaternion.Euler(far?15:90,0,0);
            shade.localScale=far?P(3.6f,.59f,1):P(3.8f,2.242f,1);
        }
    }

    readonly LunarCar[] horizonCars=new LunarCar[3],actionCars=new LunarCar[3];
    readonly bool[] drove=new bool[3];
    void CreateFleet(){
        var patch=Mat("Shade",new Color(.009f,.012f,.022f,.86f));patch.mainTexture=Glow(14);
        var wire=LunarCar.Tyre(true);
        var tread=LunarCar.Tyre(false);
        for(int k=0;k<3;k++){
            var type=(Rig)k;
            var mat=Mat("LunarHull",Color.white);
            mat.SetFloat("_FleetWear",k==0?.28f:k==1?.53f:.859f);
            var tyre=k==1?wire:tread;
            horizonCars[k]=new LunarCar(type,cam.transform,mat,patch,tyre);
            var vehicle=actionCars[k]=new LunarCar(type,null,mat,patch,tyre);
            vehicle.chassis.gameObject.SetActive(false);
            foreach(var r in vehicle.chassis.GetComponentsInChildren<MeshRenderer>(true))
                if(r.transform!=vehicle.shade)casters.Add(r);
        }
        rover=horizonCars[0].chassis;
        tyres=horizonCars[0].wheels;
    }
    void CloseGarage(){
        if(!rover)return;
        for(int j=0;j<3;j++)actionCars[j].chassis.gameObject.SetActive(false);
    }
    void Dispatch(Rig model,Vector3 p,float size,float distance,float turn=0,float tip=0,float roll=0){
        int k=(int)model;
        var car=actionCars[k];
        drove[k]=size>.003f;
        if(!drove[k])return;
        var root=car.chassis;
        if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
        root.SetPositionAndRotation(p,Quaternion.Euler(0,turn,roll));
        root.localScale=Vector3.one*size;
        car.Drive(distance/size,time,tip,false);
        TrackVehicle(k,root,car.wheels[0].localScale.x);
        if(p.y>.14f)car.shade.gameObject.SetActive(false);
        else car.shade.gameObject.SetActive(true);
    }
    void ParkFleet(){
        for(int k=0;k<3;k++){
            if(!drove[k]&&actionCars[k].chassis.gameObject.activeSelf)
                actionCars[k].chassis.gameObject.SetActive(false);
            drove[k]=false;
        }
    }
}
}
