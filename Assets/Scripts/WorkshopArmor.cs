using UnityEngine;
using static Northlight.Art;
using static UnityEngine.Mathf;

namespace Northlight {
static class ArmorBeat {
    public const float Lift=3.93f, Failure=4.56f, Dive=5.46f, Pop=6.59f, Rebound=7.16f, Seat=7.34f, Clonk=7.99f, Toss=8.35f, End=9.25f;
    public const float Boost=4.81f, Cutoff=5.17f;
}
sealed partial class Nicholas {
    // Offsets for the shell use the same world-space bind frames as the IK.
    public void SocketFrame(string joint,out Vector3 pos,out Quaternion rot){
        Transform b=joints[joint];
        pos=b.position;
        rot=b.rotation*Quaternion.Inverse(bind[joint]);
    }
    void ArmorPose(int id,float t,ref float w,ref Vector3 p,ref Quaternion q,ref Vector3 spine,
                   ref Vector3 head,ref Vector3 hips,ref Limbs l,ref Limbs r,ref float fluff){
        float E(float a,float b)=>Ease(t,a,b);
        float B(float a,float b,float c,float d)=>Beat(t,a,b,c,d);
        float A(float a,float b)=>Arc(t,a,b);
        float focus=B(.04f,.35f,2.67f,3.06f),fit=B(.42f,1.06f,2.98f,3.34f);
        float clamp=A(.63f,.81f)+A(1.18f,1.37f)+A(1.96f,2.17f)+A(2.99f,3.18f);
        float salute=B(3.22f,3.68f,4.43f,4.71f);
        float coil=B(3.64f,3.81f,3.83f,ArmorBeat.Lift);
        float crouch=.055f*clamp+.13f*A(3.04f,3.47f)+.178f*coil;
        float rise=E(ArmorBeat.Lift,4.52f);
        float glance=B(ArmorBeat.Failure,4.71f,4.83f,5.02f);
        float brace=B(4.65f,4.83f,4.89f,5.11f);
        float surge=B(ArmorBeat.Boost,4.99f,5.1f,5.32f);
        float tuck=B(5.06f,5.26f,5.36f,ArmorBeat.Dive);
        float drop=InverseLerp(5.04f,ArmorBeat.Dive,t);
        float stuck=B(5.36f,ArmorBeat.Dive,ArmorBeat.Pop,6.82f);
        float flop=A(ArmorBeat.Pop,ArmorBeat.Seat);
        float seated=B(7.16f,ArmorBeat.Seat,8.55f,9.07f);
        float bounce=A(ArmorBeat.Seat,7.62f);
        float knock=A(ArmorBeat.Clonk,8.21f);
        float kick=B(5.61f,5.79f,6.48f,6.65f);
        float pedal=kick*Sin((t-5.61f)*18);
        float escape=B(6.61f,6.76f,7.14f,7.38f);
        float panic=B(4.61f,4.85f,5.3f,5.47f)+escape;
        float flail=escape*Sin(t*24)+B(4.91f,5.08f,5.23f,5.37f)*Sin((t-4.91f)*17);
        float rock=B(ArmorBeat.Seat,7.45f,8.73f,9.05f)*Sin(11*(t-ArmorBeat.Seat))*Exp(-Max(0,t-ArmorBeat.Seat)*2);
        float step=E(.045f,.68f);
        float stride=step*(1-E(8.55f,9.05f));
        float air=rise*(1-E(ArmorBeat.Pop,ArmorBeat.Seat));
        // The right pod dies. He catches the list briefly, then the left
        // motor surges. Carry angular velocity right up to the snow contact.
        float turn=InverseLerp(ArmorBeat.Boost,ArmorBeat.Dive,t);
        float tip=15*E(ArmorBeat.Failure,4.73f)-6*E(4.73f,ArmorBeat.Boost);
        float roll=-tip-171*turn*turn*(2.5f-1.5f*turn)+180*E(6.64f,7.29f);
        float wobble=pedal*8+11*A(ArmorBeat.Dive,5.68f);
        float lift=1.165f*rise-.149f*E(ArmorBeat.Failure,4.86f)+.278f*E(4.86f,5.11f)-.907f*drop*drop;
        lift=lift*(1-E(ArmorBeat.Pop,ArmorBeat.Seat))+1.12f*flop;
        float lateral=-.325f*stride+.32f*air+.26f*E(4.88f,ArmorBeat.Dive)*(1-E(6.62f,7.27f))+.155f*E(7.07f,7.45f)*stride;
        p+=V(lateral-.012f*wobble+.063f*rock-.083f*brace-.145f*A(6.64f,7.29f),
             lift-crouch-.115f*A(ArmorBeat.Dive,5.71f)+.052f*kick*Abs(pedal)-.49f*seated+.14f*bounce-.063f*knock,
             .14f*stride-.47f*E(4.38f,5.4f)*stride-.11f*flop);
        q=Quaternion.Euler(-7*surge+8*tuck,8*salute-9*glance+16*surge-8*escape,roll+wobble+9*rock);
        spine=V(-5*focus+6*fit-11*salute-10*coil+8*panic+14*seated-25*bounce-18*knock,6*rock,8*brace-5*surge+4*flail+4*pedal);
        head=V(-12*focus-8*clamp+18*salute-17*glance-13*tuck-22*seated+28*B(7.53f,7.83f,7.96f,8.06f)-15*knock,
               34*Sin(t*6)*focus-39*glance+21*surge-27*B(8.37f,8.65f,8.84f,9.13f),
               6*rock-9*flail+8*brace+9*B(8.02f,8.11f,8.33f,8.52f));
        float wide=.59f+.25f*fit+.14f*panic;
        float arm=.28f+.29f*fit+.57f*panic+.26f*stuck;
        l.palm=V(-wide+.1f*salute,arm+1.04f*salute+.36f*flail-.32f*seated+.27f*pedal,-.26f-.12f*salute-.14f*panic);
        r.palm=V(wide+.06f*salute,arm-.18f*salute-.39f*flail-.32f*seated-.27f*pedal,-.26f-.24f*salute-.13f*panic);
        // Reach for the failing thruster, throw the free arm out as a
        // counterweight, then shield the face as the ground comes round.
        l.palm=Vector3.Lerp(l.palm,V(-1.09f,.48f,-.19f),brace);
        r.palm=Vector3.Lerp(r.palm,V(.83f,.32f,-.09f),glance);
        l.palm=Vector3.Lerp(l.palm,V(-.49f,1.06f,-.56f),tuck);
        r.palm=Vector3.Lerp(r.palm,V(.39f,1.02f,-.59f),tuck);
        float pry=B(8.02f,8.19f,8.46f,8.79f),toss=E(8.27f,8.51f);
        l.palm=Vector3.Lerp(l.palm,V(-.35f+.35f*toss,.78f+.35f*toss,-.24f),pry);
        r.palm=Vector3.Lerp(r.palm,V(.35f+.34f*toss,.78f+.26f*toss,-.24f),pry);
        l.foot+=V(-.073f*pedal,crouch+.15f*air+.22f*pedal+.13f*A(.06f,.45f),.22f*air+.18f*pedal);
        r.foot+=V(.089f*pedal,crouch+.17f*panic+.13f*kick-.22f*pedal+.13f*A(.42f,.73f),-.21f*air+.15f*pedal);
        l.foot+=V(-.17f*brace,.19f*tuck,-.43f*tuck);
        r.foot+=V(.17f*surge,.21f*glance,.36f*surge);
        l.foot=Vector3.Lerp(l.foot,V(-.41f,-.14f+.11f*bounce,-.54f),seated);
        r.foot=Vector3.Lerp(r.foot,V(.44f,-.14f+.19f*bounce,-.51f),seated);
        l.toe.x=49*seated-24*air+27*pedal;r.toe.x=49*seated-13*air-31*pedal;
        fluff=21*bounce-25*panic-24*knock;
        Feel(focus+panic+B(7.54f,7.71f,7.96f,8.02f),clamp+stuck+knock+B(7.31f,7.35f,7.45f,7.53f),
             salute+E(8.18f,8.47f),seated*(1-toss));
    }
}

sealed partial class Plaza {
    sealed class Plate {
        public Transform model;
        public string socket;
        public float at;
        public int side;
        public Vector3 offset,fixedPos;
        public Quaternion fixedRot;
    }
    // Vertex alpha selects one of the finishes in SolsticeMetal.
    static readonly Color mechEnamel=new Color(.115f,.156f,.202f,.74f), mechSteel=new Color(.488f,.536f,.578f),
        mechBrass=new Color(.748f,.529f,.302f,.88f), mechCoal=new Color(.037f,.047f,.061f,.55f),
        mechBerry=new Color(.473f,.059f,.048f,.74f), mechCell=new Color(.158f,.84f,.97f,.18f);
    readonly Plate[] outerSuit=new Plate[10];
    readonly Transform[] rams=new Transform[8],bootMarks=new Transform[2];
    Transform mechSnow;
    Transform chinLink;
    readonly Transform[] mechVanes=new Transform[2];
    readonly Renderer[] podLights=new Renderer[4];
    MaterialPropertyBlock podState;
    Material shellFinish;

    // Forged shell built from concentric chamfered cross sections.
    static void Carapace(Mould m,Color paint,float y,float bottom,float top,float depth,float h){
        m.work.Patch(24,6,paint,(u,v)=>{
            float angle=(u+.5f/24)*PI*2;
            int k=RoundToInt(v*6);
            float radius=k==0||k==6?0:k==1||k==5?.84f:1;
            float f=k<=1?0:k==2?.112f:k==3?.61f:k==4?.91f:1;
            return P(Sin(angle)*Lerp(bottom,top,f)*radius,y+(f-.5f)*h,
                     -Cos(angle)*depth*radius*(.96f+.04f*Sin(PI*f)));
        });
    }
    // Roll a clipped, bevelled sheet around the underlying shell. The four
    // edges return into the backing plate, even on a foreshortened panel.
    static void Lamina(Mould m,Color finish,int side,float rx,float rz,float start,float span,
                       float y,float rise,float height){
        float bevel=Min(.012f,.23f*height);
        m.work.Patch(12,6,finish,(u,v)=>{
            float across=Clamp01((12*u-1)*.1f),up=Clamp01((6*v-1)*.25f);
            float edge=Min(Min(u,1-u)*12,Min(v,1-v)*6);
            float depth=edge<.5f?-.042f:edge<1.5f?0:bevel;
            float corner=Abs(2*up-1)*Max(0,1-10*Min(across,1-across));
            float angle=(start+span*(across+.056f*corner*(1-2*across)))*Deg2Rad;
            return P(side*(rx+depth)*Sin(angle),y+rise*across+height*(up-.5f)*(1-.18f*corner),-(rz+depth)*Cos(angle));
        });
    }
    static Mould Reactor(){
        var m=new Mould();
        // The lower plates overlap the fur hem, leaving a narrow band of
        // red between the plates and the hydraulic boots.
        Carapace(m,mechCoal,-.385f,.462f,.415f,.454f,.186f);
        Carapace(m,mechSteel,-.397f,.479f,.446f,.469f,.067f);
        Carapace(m,mechBrass,-.443f,.475f,.475f,.475f,.026f);
        m.Block(mechEnamel,0,-.38f,-.462f,.225f,.144f,.073f);
        for(int j=-1;j<=1;j++)m.Block(mechCell,j*.054f,-.38f,-.506f,.019f,.071f,.013f,-16);
        Carapace(m,mechCoal,-.176f,.456f,.436f,.476f,.323f);
        Carapace(m,mechEnamel,.068f,.434f,.55f,.483f,.405f);
        Carapace(m,mechBrass,-.236f,.465f,.465f,.478f,.065f);
        for(int side=-1;side<=1;side+=2){
            Lamina(m,mechCoal,side,.539f,.497f,10,59,.049f,.106f,.202f);
            Lamina(m,mechBerry,side,.556f,.517f,11,56,.058f,.106f,.167f);
            Lamina(m,mechBrass,side,.571f,.532f,14,50,.003f,.092f,.023f);
            Lamina(m,mechSteel,side,.568f,.532f,19,34,.153f,.062f,.029f);
            m.Disk(mechSteel,side*.399f,.153f,-.38f,.018f,.031f,2);
            m.Disk(mechCoal,side*.399f,.153f,-.396f,.009f,.008f,2);
            for(int n=0;n<5;n++){
                float start=27+n*5.36f;
                Lamina(m,mechCoal,side,.577f,.539f,start,2.66f,.077f+.01f*n,.027f,.063f);
            }
            for(int j=0;j<3;j++){
                float level=-.067f-j*.062f;
                Lamina(m,mechSteel,side,.477f,.499f,18,49,level,.052f,.046f);
                Lamina(m,mechEnamel,side,.489f,.51f,19,47,level-.011f,.05f,.029f);
            }
            Lamina(m,mechEnamel,side,.482f,.494f,13,64,-.287f,.052f,.081f);
        }
        m.Disk(mechCoal,0,0,-.463f,.191f,.077f,2);
        m.Disk(mechBrass,0,0,-.507f,.169f,.03f,2);
        m.Disk(mechSteel,0,0,-.529f,.146f,.019f,2);
        m.Disk(mechCell,0,0,-.546f,.119f,.023f,2);
        m.Disk(mechEnamel,0,0,-.561f,.091f,.017f,2);
        for(int j=0;j<6;j++){
            float a=PI*j/3;
            m.Block(mechCell,.046f*Cos(a),.046f*Sin(a),-.578f,.097f,.027f,.018f,60*j);
            m.Disk(mechCoal,.156f*Cos(a),.156f*Sin(a),-.527f,.013f,.016f,2);
            m.Disk(mechSteel,.156f*Cos(a),.156f*Sin(a),-.536f,.007f,.007f,2);
        }
        return m;
    }
    static Mould Sabaton(int s){
        var m=new Mould();
        m.Block(mechCoal,0,-.096f,-.094f,.349f,.133f,.493f);
        m.Block(mechEnamel,0,-.033f,-.112f,.342f,.181f,.493f);
        m.Block(mechSteel,0,-.041f,-.335f,.342f,.103f,.085f);
        m.Block(mechBrass,0,-.085f,-.361f,.34f,.027f,.054f);
        for(int i=-1;i<=1;i++)m.Block(mechCoal,i*.078f,-.13f,-.339f,.042f,.057f,.035f);
        Carapace(m,mechSteel,.114f,.185f,.213f,.196f,.247f);
        Carapace(m,mechBrass,.231f,.22f,.225f,.201f,.053f);
        m.Block(mechBerry,0,.147f,-.18f,.223f,.202f,.081f);
        m.Block(mechCell,0,.147f,-.225f,.127f,.028f,.02f);
        m.Disk(mechSteel,.166f*s,.03f,.026f,.091f,.071f,0);
        m.Disk(mechCoal,.206f*s,.03f,.026f,.063f,.025f,0);
        m.Disk(mechBrass,.22f*s,.03f,.026f,.032f,.017f,0);
        return m;
    }
    static Mould Gauntlet(int s){
        var m=new Mould();
        // Local x is the bind-pose forearm axis; the cuff and fingers rotate together.
        m.Lathe(mechSteel,-.043f*s,0,0,.166f,.154f,.25f,0);
        m.Disk(mechBrass,-.135f*s,0,0,.177f,.062f,0);
        m.Block(mechEnamel,.109f*s,0,0,.235f,.269f,.266f);
        for(int j=0;j<4;j++){
            m.Block(mechBrass,.206f*s,.098f-j*.065f,-.031f,.111f,.058f,.203f);
            m.Block(mechSteel,.19f*s,.098f-j*.065f,-.132f,.104f,.054f,.089f);
        }
        m.Block(mechBerry,.062f*s,.094f,-.127f,.176f,.103f,.103f,s*16);
        m.Disk(mechCoal,.063f*s,0,-.145f,.091f,.032f,2);
        m.Disk(mechCell,.063f*s,0,-.166f,.064f,.024f,2);
        return m;
    }
    static Mould Pauldron(int s){
        var m=new Mould();
        Carapace(m,mechCoal,-.055f,.251f,.274f,.318f,.205f);
        Carapace(m,mechEnamel,.043f,.294f,.211f,.322f,.245f);
        Carapace(m,mechBrass,-.042f,.301f,.301f,.33f,.047f);
        m.Disk(mechBerry,s*.253f,.004f,0,.163f,.11f,0);
        m.Disk(mechBrass,s*.312f,.004f,0,.122f,.033f,0);
        m.Disk(mechCell,s*.327f,.004f,0,.074f,.026f,0);
        Lamina(m,mechSteel,s,.289f,.33f,-43,100,.037f,.02f,.133f);
        Lamina(m,mechBerry,s,.298f,.348f,-42,98,.045f,.02f,.104f);
        for(int i=-1;i<=1;i++)Lamina(m,mechCoal,s,.31f,.362f,6+12*i,7,.05f,0,.064f);
        return m;
    }
    // A forged plate with a proud mid-rib and a rolled, recessed return.
    // The face tapers at the chin, leaving the hinge free on either side.
    static void JawPlate(Mould m,Color metal,float breadth,float front,float height){
        m.work.Patch(30,12,metal,(u,v)=>{
            float x=2*u-1,ax=Abs(x),z=x*x;
            float edge=Min(15*(1-ax),12*Min(v,1-v));
            float lip=SmoothStep(0,1,edge);
            float bevel=1-SmoothStep(0,1,edge-.92f);
            float y=height*(v-.56f)+.044f*z-.012f*Cos(PI*x);
            return P(x*breadth*(.76f+.33f*v),y-.101f,
              front+.117f*z+.019f*ax+.023f*Sin(v*PI+.9f)+.027f*bevel+.03f*(1-lip));
        });
    }
    static Mould Visor(){
        var m=new Mould();
        Carapace(m,mechEnamel,0,.232f,.33f,.39f,.378f);
        Carapace(m,mechSteel,.23f,.305f,.19f,.343f,.174f);
        Carapace(m,mechCoal,.314f,.19f,.153f,.197f,.037f);
        for(int j=-2;j<=2;j++)m.Block(mechCoal,j*.049f,.235f,-.325f,.022f,.055f,.028f,0);
        Carapace(m,mechBrass,.163f,.33f,.301f,.399f,.073f);
        Lamina(m,mechCoal,1,.313f,.416f,-55,110,.044f,0,.163f);
        JawPlate(m,mechCoal,.27f,-.461f,.21f);
        JawPlate(m,mechSteel,.247f,-.478f,.188f);
        for(int k=0;k<3;k++){
            float y=-.086f-.031f*k;
            m.Block(mechCoal,0,y,-.475f-.006f*k,.156f-.027f*k,.019f,.017f);
        }
        for(int s=-1;s<=1;s+=2){
            Lamina(m,mechBrass,s,.338f,.438f,0,52,.101f,.047f,.049f);
            Lamina(m,mechCell,s,.321f,.439f,5,34,.036f,.028f,.037f);
            m.Block(mechEnamel,s*.179f,-.073f,-.383f,.099f,.19f,.078f,-s*29);
            m.Disk(mechCoal,s*.282f,.008f,0,.123f,.089f,0);
            m.Disk(mechBrass,s*.328f,.008f,0,.097f,.037f,0);
            m.Disk(mechCell,s*.353f,.008f,0,.05f,.022f,0);
            // Curved laminated cheek plates meeting the temples.
            m.Block(mechSteel,s*.21f,.004f,-.32f,.091f,.153f,.134f,-21*s);
            m.Block(mechSteel,s*.24f,.139f,-.283f,.046f,.15f,.112f,-19*s);
            m.Disk(mechSteel,s*.236f,.027f,-.392f,.013f,.027f,2);
            for(int n=0;n<4;n++)m.Block(mechCoal,s*.251f,.099f-.034f*n,-.253f,.087f,.013f,.097f,-21*s);
        }
        // The anodized crown follows the curvature of the head.
        for(int side=-1;side<=1;side+=2){
            Lamina(m,mechBerry,side,.315f,.374f,3,51,.224f,-.032f,.092f);
            Lamina(m,mechSteel,side,.323f,.388f,6,47,.244f,-.031f,.016f);
            Lamina(m,mechBrass,side,.338f,.446f,7,33,-.003f,.021f,.013f);
            m.Disk(mechBrass,.14f*side,-.102f,-.427f,.019f,.014f,2);
        }
        return m;
    }
    void BuildArmor(Transform parent){
        shellFinish=Mat("SolsticeMetal",Color.white);
        podState=new MaterialPropertyBlock();
        // The helmet bolts to a separate articulated neck ring. Shutter
        // slats and a dark centre remain after the mask pops off.
        var column=new Mould();
        for(int n=0;n<6;n++)column.Disk(n%2==0?mechCoal:mechSteel,0,.281f+n*.051f,0,.172f-.007f*n,.053f);
        chinLink=column.Attach(parent,shellFinish,"Neck bellows");
        for(int i=0;i<rams.Length;i++){
            var cylinder=new Mould();
            float r=i<4?.116f:.148f;
            cylinder.Disk(mechCoal,0,0,0,r*.86f,.97f);
            cylinder.Disk(mechSteel,0,.15f,0,r*.95f,.56f);
            cylinder.Disk(mechEnamel,0,-.18f,0,r*1.09f,.63f);
            cylinder.Disk(mechBrass,0,.109f,0,r*1.11f,.047f);
            cylinder.Bead(mechSteel,0,-.43f,0,r*1.08f);
            for(int side=-1;side<=1;side+=2){
                cylinder.Disk(mechCoal,side*r*.54f,-.19f,-r*.87f,.037f,.54f);
                cylinder.Disk(mechSteel,side*r*.54f,.237f,-r*.87f,.023f,.33f);
                cylinder.Disk(mechBrass,side*r*.54f,.07f,-r*.87f,.042f,.053f);
            }
            rams[i]=cylinder.Attach(parent,shellFinish,"Hydraulic link");
        }
        var powder=new Mould();
        // A displaced snow bank, hollow under the landing and feathered
        // into the ice. Keep the near edge low enough to read his boots.
        powder.work.Patch(72,18,Color.white,(u,v)=>{
            float angle=2*PI*u;
            float ridge=1+.094f*Cos(7*angle)+.045f*Sin(13*angle);
            float r=v*ridge;
            float pile=Exp(-19*(v-.61f)*(v-.61f));
            float lip=.166f+.029f*Sin(5*angle)+.019f*Cos(11*angle)+.042f*Cos(angle);
            float grains=.013f*Sin(31*angle+v*45)+.008f*Cos(17*angle-55*v);
            return P(.74f*r*Sin(angle),(.024f+lip*pile+grains*v)*(1-StepAt(v,.84f,1)),.638f*r*Cos(angle));
        });
        mechSnow=powder.Attach(parent,snowCrustMat,"Impact drift");
        void Panel(int index,Mould m,string label,string joint,float lockAt,int side,Vector3 shift){
            outerSuit[index]=new Plate{model=m.Attach(parent,shellFinish,label),socket=joint,at=lockAt,side=side,offset=shift};
        }
        for(int j=0;j<2;j++){
            int s=j==0?-1:1;
            string hand=j==0?"L":"R";
            bootMarks[j]=GagShadow("Boot depression",parent);
            Panel(j,Sabaton(s),"Gilt sabaton","Boot"+hand,.63f+.21f*j,s,Vector3.zero);
            Panel(3+j,Pauldron(s),"Segmented pauldron","Chest",1.47f+.21f*j,s,P(.49f*s,.224f,0));
            Panel(5+j,Gauntlet(s),"Servo gauntlet","Glove"+hand,1.96f+.19f*j,s,Vector3.zero);
            var pod=new Mould();
            pod.Block(mechSteel,-.315f*s,.032f,0,.71f,.216f,.178f);
            pod.Lathe(mechEnamel,0,0,0,.208f,.133f,.812f);
            pod.Disk(mechSteel,0,-.303f,0,.213f,.095f);
            pod.Disk(mechBrass,0,-.334f,0,.222f,.028f);
            pod.Lathe(mechCoal,0,-.431f,0,.193f,.149f,.12f);
            pod.Disk(mechCell,0,-.484f,0,.169f,.043f);
            for(int n=0;n<8;n++)
                Lamina(pod,mechSteel,1,.199f,.199f,n*45+2,41,-.43f,0,.122f);
            pod.Disk(mechBrass,0,.351f,0,.164f,.062f);
            pod.Block(mechCoal,0,.046f,-.166f,.103f,.381f,.065f);
            pod.Block(mechCell,0,.046f,-.178f,.065f,.321f,.046f);
            Panel(7+j,pod,"Solstice jet","Chest",2.43f+.27f*j,s,P(.736f*s,.202f,.28f));
            var fin=new Mould();
            for(int k=0;k<3;k++){
                float reach=.337f-.062f*k;
                fin.Block(mechSteel,s*reach,.112f-k*.113f,0,reach*1.92f,.121f,.131f,23*s);
                fin.Block(k==0?mechBrass:mechCell,s*reach,.106f-k*.113f,-.07f,reach*1.87f,.033f,.028f,23*s);
            }
            mechVanes[j]=fin.Attach(outerSuit[7+j].model,shellFinish,"Folding fins",0,.124f,0);
            podLights[j]=outerSuit[7+j].model.GetComponent<Renderer>();
            podLights[j+2]=mechVanes[j].GetComponent<Renderer>();
        }
        Panel(2,Reactor(),"Polar star reactor","Chest",1.18f,-1,P(0,-.057f,0));
        Panel(9,Visor(),"Graphite faceplate","Head",2.99f,1,P(0,.122f,-.049f));
    }

    // Each rigid shell enters on its own tangent, including two from
    // behind the shoulders and one up from just in front of the lens.
    static Vector3 Arrival(int k,int side){
        switch(k){
            case 0:case 1:return P(side*2.88f,.31f,-1.07f);
            case 2:return P(.49f,-1.12f,-3.3f);
            case 3:case 4:return P(side*2.81f,3.51f,.4f);
            case 5:case 6:return P(side*2.63f,1.47f,-1.9f);
            case 7:case 8:return P(side*3.91f,2.8f,3.26f);
            default:return P(-.48f,4.64f,-1.72f);
        }
    }
    // The faceplate gets stuck in the drift. Let the wearer clear it before
    // it springs free and comes down, crooked, over his eyes.
    void LooseHelmet(Plate plate,float t,Nicholas santa){
        var node=plate.model;
        santa.SocketFrame("Head",out var head,out var facing);
        var onHead=head+facing*(plate.offset+P(0,-.055f,-.04f));
        var crooked=facing*Quaternion.Euler(7,4,-19);
        float wait=StepAt(t,ArmorBeat.Pop,ArmorBeat.Rebound);
        float u=InverseLerp(ArmorBeat.Rebound,ArmorBeat.Clonk,t);
        var target=Vector3.Lerp(P(-.17f,1.21f,-.34f),onHead,StepAt(t,7.79f,ArmorBeat.Clonk));
        var atRest=Vector3.Lerp(plate.fixedPos,P(.68f,.322f,-.27f),wait);
        var pos=Vector3.Lerp(atRest,target,u)+Vector3.up*(10.7f*u*(1-u));
        float spin=180+540*u;
        var rot=Quaternion.Slerp(plate.fixedRot,Quaternion.Euler(0,0,-180),wait);
        if(u>0)rot=Quaternion.Slerp(Quaternion.Euler(0,180*Sin(PI*u),-spin),crooked,StepAt(t,7.87f,ArmorBeat.Clonk));
        if(t>=ArmorBeat.Clonk){
            float unseat=StepAt(t,8.21f,ArmorBeat.Toss);
            pos+=P(.096f*unseat,.12f*unseat+Bounce(t-ArmorBeat.Clonk,.88f,13),-.08f*unseat);
            rot*=Quaternion.Euler(-13*unseat,0,16*unseat);
        }
        if(t>=ArmorBeat.Toss){
            float toss=InverseLerp(ArmorBeat.Toss,8.86f,t);
            pos=Vector3.Lerp(P(-.074f,1.31f,-.38f),P(.92f,.357f,.34f),toss);
            pos.y+=3.11f*toss*(1-toss)+Bounce(Max(0,t-8.86f),1.32f,14);
            float skip=Max(0,t-8.86f);
            pos.x+=skip*2.92f;
            rot=Quaternion.Euler(-12+31*toss,72*toss,-394*toss-260*skip);
        }
        node.SetPositionAndRotation(pos,rot);
        node.localScale=Vector3.one*(1-StepAt(t,9.16f,9.24f));
        float contact=1-StepAt(pos.y,.34f,.85f);
        SetShade(bootMarks[0],pos,contact,contact);
    }
    void ArmorFrame(float t,Nicholas santa){
        float E(float a,float b)=>StepAt(t,a,b);
        float B(float a,float b,float c,float d)=>GateAt(t,a,b,c,d);
        shellFinish.SetTexture("_Square",backdrop.mainTexture);
        float fault=B(ArmorBeat.Failure,4.66f,5.56f,5.88f);
        float boost=B(ArmorBeat.Boost,4.93f,5.07f,ArmorBeat.Cutoff);
        float charge=B(2.97f,3.5f,ArmorBeat.Dive,5.72f)*(1-.42f*fault*Pow(Sin(31*t),2));
        float jets=B(3.83f,ArmorBeat.Lift,ArmorBeat.Cutoff,5.27f);
        float unfold=B(2.97f,3.43f,5.13f,5.47f);
        foot.localScale*=1-.71f*B(ArmorBeat.Lift,4.45f,5.09f,ArmorBeat.Dive)-.59f*B(6.62f,6.86f,7.13f,ArmorBeat.Seat);
        shellFinish.SetFloat("_Charge",charge*(.962f+.038f*Sin(t*26)));
        for(int j=0;j<2;j++){
            int side=j==0?-1:1;
            podState.SetFloat("_Engine",j==1?-fault:boost);
            podLights[j].SetPropertyBlock(podState);
            podLights[j+2].SetPropertyBlock(podState);
            float fold=j==1?fault*(.66f+.06f*Sin(t*48)):0;
            mechVanes[j].localRotation=Quaternion.Euler(0,side*83*(1-unfold+unfold*fold),side*(5*unfold-32*fold+8*boost));
            mechVanes[j].localScale=Vector3.one*(.2f+.8f*unfold);
        }
        // Track each joint through the flip and lock only that part's
        // last socket pose on release, so kicking legs shed separate boots.
        for(int k=0;k<outerSuit.Length;k++){
            var plate=outerSuit[k];
            var node=plate.model;
            float outAt=k==9?ArmorBeat.Pop:k>=7?5.66f+.17f*(k-7):k<2?5.96f+.26f*k:
                k>=5?6.24f+.09f*(k-5):6.54f-.056f*(k-2);
            float u=InverseLerp(plate.at-.545f,plate.at,t);
            float back=k==9?0:InverseLerp(outAt,outAt+.46f,t);
            bool live=u>0&&back<1;
            if(live!=node.gameObject.activeSelf)node.gameObject.SetActive(live);
            if(!live)continue;
            Vector3 from=Arrival(k,plate.side);
            if(t<=outAt||previous<0){
                santa.SocketFrame(plate.socket,out var anchor,out var basis);
                plate.fixedPos=anchor+basis*plate.offset;
                plate.fixedRot=basis;
            }
            Vector3 locked=plate.fixedPos;
            Quaternion rot=plate.fixedRot;
            if(k==9){
                if(t>=ArmorBeat.Pop){LooseHelmet(plate,t,santa);continue;}
                float close=E(2.79f,2.99f);
                locked+=rot*P(0,.239f,-.19f)*(1-close);
                rot*=Quaternion.Euler(45*(1-close),0,0);
            }
            if(k==7||k==8){
                // Tilt about the inboard hinge, keeping the support on the pack.
                float cant=k==7?-9*boost:-(13+3*Sin(49*t))*fault;
                Vector3 hinge=P(-.315f*plate.side,.032f,0);
                locked+=rot*hinge;
                rot*=Quaternion.Euler(0,0,cant);
                locked-=rot*hinge;
            }
            if(back>0){
                float side=k==2?1:Sign(locked.x-.26f);
                from=k<2?P(side*1.48f,4.71f,.08f):P(side*(2.65f+.26f*k),.87f+.32f*k,1.5f);
            }
            float travel=u*(1.58f-.58f*u)-back*(1.61f-.61f*back);
            float arc=4*travel*(1-travel);
            var pt=Vector3.Lerp(from,locked,travel);
            pt+=arc*P(plate.side*.35f,k<2?.41f:k==2?.68f:.23f,-.42f);
            node.SetPositionAndRotation(pt,rot*Quaternion.Euler(-60*arc,plate.side*170*(1-travel),plate.side*25*arc));
            node.localScale=Vector3.one*SmoothStep(0,1,Min(travel*4.2f,1));
            float snap=GateAt(t-plate.at,-.05f,0,.034f,.195f);
            var light=pt-Vector3.forward*(k==2||k==9?.58f:.205f);
            if(arc>.02f){
                haze.Dot(light,.93f,Tint(Ice,.41f*arc));
                for(int i=0;i<7;i++){
                    float age=Repeat(3.2f*t+.155f*i,1);
                    var spark=light+P(.17f*Signed(i),.11f*Signed(i+9)-age*.45f,0);
                    sparks.Dot(spark,.054f,Tint(ivorySpark,arc*(1-age)));
                }
            }
            if(snap>.004f){
                stars.Dot(light,.93f,Tint(Amber,snap),t);
                for(int n=0;n<18;n++){
                    var ray=P(Cos(n*2.4f),Sin(n*2.4f),0);
                    var end=light+ray*(t-plate.at+.049f)*(1.5f+SeedFx(n));
                    lines.Line(end,end-.126f*ray,.019f,Tint(ivorySpark,snap));
                }
            }
        }
        var chest=outerSuit[2].model;
        chinLink.SetPositionAndRotation(chest.position,chest.rotation);
        chinLink.localScale=Vector3.one*B(2.32f,2.71f,6.36f,6.54f);
        for(int j=0;j<2;j++){
            var shoulder=outerSuit[3+j].model.position;
            var fist=outerSuit[5+j].model.position;
            var boot=outerSuit[j].model.position;
            santa.SocketFrame(j==0?"ForeL":"ForeR",out var elbow,out _);
            santa.SocketFrame(j==0?"ThighL":"ThighR",out var hip,out _);
            santa.SocketFrame(j==0?"CalfL":"CalfR",out var knee,out _);
            float arm=B(1.91f+.19f*j,2.07f+.19f*j,6.11f+.09f*j,6.24f+.09f*j);
            float leg=B(1.13f,1.32f,5.83f+.26f*j,5.96f+.26f*j);
            void Link(int idx,Vector3 start,Vector3 end,float extend){
                var tr=rams[idx];
                Vector3 delta=end-start;
                Vector3 front=Vector3.ProjectOnPlane(chest.forward,delta);
                Quaternion axis=front.sqrMagnitude<.001f||delta.sqrMagnitude<.00001f?
                    chest.rotation:Quaternion.LookRotation(front,delta);
                tr.SetPositionAndRotation(start+.5f*delta,axis);
                tr.localScale=P(1,delta.magnitude+.068f,1)*extend;
            }
            Link(j,shoulder,elbow,arm);Link(2+j,elbow,fist,arm);
            Link(4+j,hip,knee,leg);Link(6+j,knee,boot,leg);
            float contact=B(.63f+.21f*j,.75f+.21f*j,ArmorBeat.Lift,4.28f);
            if(t<ArmorBeat.Pop)SetShade(bootMarks[j],boot,.99f*contact,1.26f*contact);
        }
        var core=chest.TransformPoint(P(0,0,-.611f));
        if(charge>0){
            float gleam=B(3.15f,3.81f,3.91f,4.17f);
            haze.Dot(core,1.38f,Tint(Ice,.34f*charge));
            stars.Dot(core,.48f+.62f*gleam,Tint(Color.white,charge*.84f),t*.73f);
            lines.Line(core-Vector3.right*1.43f,core+Vector3.right*1.43f,.065f,Tint(Ice,gleam));
            for(int i=0;i<85;i++){
                float a=i*2.39996f-.94f*t;
                float u=Repeat((t-3.15f)*1.25f+SeedFx(i+793),1);
                var v=P(Cos(a),Sin(a),.025f);
                var stop=core+(1-u)*v*1.68f;
                lines.Line(stop,stop+v*.147f,.014f,Tint(Ice,gleam*Sin(u*PI)));
            }
        }
        // The raised gauntlet focuses a narrow lance up through a stack
        // of expanding ion rings. Thrust follows the sockets on the back.
        float lance=B(3.80f,3.95f,4.16f,4.55f);
        if(lance>0){
            var origin=outerSuit[5].model.position+P(0,.15f,-.085f);
            var dir=P(.32f,1,0);
            Vector3 end=origin+dir*4.7f;
            haze.Dot(origin,2.8f,Tint(Ice,lance*.69f));
            stars.Dot(origin,1.76f,Tint(Color.white,lance),2*t);
            lines.Line(origin,end,.31f*lance,Tint(Ice,.93f*lance));
            lines.Line(origin,end,.122f*lance,Tint(Color.white,lance));
            for(int i=0;i<4;i++){
                float phase=Repeat((t-3.8f)*2.1f+.25f*i,1);
                float rad=(.17f+.58f*phase)*lance;
                var center=origin+dir*(phase*1.56f);
                Vector3 last=center+Vector3.right*rad;
                for(int n=1;n<=24;n++){
                    float a=PI*n/12;
                    var tip=center+rad*P(Cos(a),-.31f*Cos(a)+.23f*Sin(a),Sin(a));
                    lines.Line(last,tip,.016f,Tint(ivorySpark,lance*(1-phase)));
                    last=tip;
                }
            }
        }
        if(jets>0){
            for(int j=0;j<2;j++){
                var pod=outerSuit[j+7].model;
                var vent=pod.TransformPoint(P(0,-.521f,0));
                var dir=(-pod.up+pod.right*(j==0?-.143f:.143f)).normalized;
                float thrust=j==0?boost:0;
                float power=jets*(1+.07f*Sin(57*t+3*j));
                if(j==1&&t>ArmorBeat.Failure){
                    float failure=t-ArmorBeat.Failure;
                    power*=1-StepAt(failure,0,.064f)+.39f*GateAt(failure,.11f,.15f,.16f,.24f);
                    float smoke=1-StepAt(failure,.28f,.57f);
                    var alarm=pod.TransformPoint(P(0,.043f,-.212f));
                    haze.Dot(vent,1.02f,Tint(Rose,smoke*.67f));
                    stars.Dot(alarm,.54f,Tint(Amber,smoke*(.7f+.3f*Sin(t*48))),t);
                    for(int n=0;n<28;n++){
                        float a=(failure-.17f*SeedFx(n))/.39f;
                        if(a<0||a>1)continue;
                        var v=P(.69f+.55f*Signed(n),Signed(n+73)-.34f,-.28f);
                        var p=vent+v*a;
                        p.y-=a*a*.72f;
                        lines.Line(p,p-v*.067f,.026f,Tint(Amber,smoke*(1-a)));
                        if(n%3==0)Puff(vent+v*a*.57f+Vector3.up*(.48f*a),.25f+a*.76f,smoke*(1-a)*.89f,n,0,.12f);
                    }
                }
                if(power<.01f)continue;
                float length=Min((1.64f+1.18f*thrust)*power,Max(.14f,vent.y)/Max(.05f,-dir.y));
                var jet=vent+dir*length;
                Color flame=Color.Lerp(Ice,Amber,thrust);
                float width=.31f+.23f*thrust;
                lines.Line(vent,jet,width,Tint(flame,.76f*power));
                lines.Line(vent,Vector3.Lerp(vent,jet,.72f),width*.41f,Tint(Color.white,power));
                stars.Dot(vent,(.73f+.49f*thrust)*power,Color.white,4*t);
                if(thrust>0)haze.Dot(vent,1.45f,Tint(Amber,.76f*thrust));
                for(int n=0;n<39;n++){
                    float a=Repeat(t*3.8f+SeedFx(n+231),1);
                    var streak=vent+dir*(a*length)+RadFx(n)*width*(.23f+SeedFx(n)*.26f)*(1-.63f*a);
                    lines.Line(streak,streak-dir*Min(.32f,a*length),.027f,Tint(n%2==0?flame:Color.white,power*(1-a)));
                }
                if(jet.y<.41f)haze.Dot(jet,1.7f,Tint(flame,.68f*power));
            }
        }
        var launch=P(-.32f,0,.19f);
        var drift=P(.255f,0,-.27f);
        var seat=P(-.17f,0,-.27f);
        if(previous<ArmorBeat.Lift&&t>=ArmorBeat.Lift)GroundHit(launch,.78f);
        if(previous<ArmorBeat.Dive&&t>=ArmorBeat.Dive){
            GroundHit(drift,1);Landing(time);
            Burst(drift+Vector3.up*.15f,Color.white,86,3.14f);
        }
        if(previous<ArmorBeat.Pop&&t>=ArmorBeat.Pop)Burst(drift+Vector3.up*.27f,Color.white,57,2.9f);
        if(previous<ArmorBeat.Seat&&t>=ArmorBeat.Seat){
            GroundHit(seat,.76f);Landing(time);
        }
        if(previous<ArmorBeat.Rebound&&t>=ArmorBeat.Rebound)Burst(P(.68f,.32f,-.27f),Color.white,29,1.74f);
        if(previous<ArmorBeat.Clonk&&t>=ArmorBeat.Clonk)Burst(santa.HatTop,Amber,21,1.46f);
        if(previous<8.86f&&t>=8.86f)GroundHit(P(.92f,0,.34f),.34f);
        float bank=B(5.34f,5.59f,6.65f,7.39f);
        mechSnow.position=drift;
        mechSnow.localScale=P(1.25f*bank,bank*(2.46f+.56f*B(ArmorBeat.Dive,5.58f,5.61f,5.86f)),1.29f*bank);
        if(bank>.01f)foreach(var item in stock)Nudge(item,drift,.66f*bank,Min(t-previous,.06f));
        // The low jet wash fans outwards. The head plant and release throw
        // a much taller crown of powder from the same patch of ground.
        float washAge=t-ArmorBeat.Lift;
        var source=launch;
        if(t>=ArmorBeat.Seat){washAge=t-ArmorBeat.Seat;source=seat;}
        else if(t>=ArmorBeat.Pop){washAge=t-ArmorBeat.Pop;source=drift;}
        else if(t>=ArmorBeat.Dive){washAge=t-ArmorBeat.Dive;source=drift;}
        float scatterSpeed=t>=ArmorBeat.Dive&&t<ArmorBeat.Seat?1:.53f;
        if(washAge>=0&&washAge<.92f)for(int i=0;i<156;i++){
            float a=washAge-.112f*SeedFx(81+i);
            if(a<=0||a>.81f)continue;
            var v=RadFx(2.4f*i);
            var pt=source+v*(.26f+a*(1.63f+2.1f*SeedFx(i+373)));
            pt.y=.026f+a*(scatterSpeed*(1.56f+5.06f*SeedFx(i))-8*a);
            if(pt.y<=0||pt.z< -3)continue;
            sparks.Dot(pt,.044f+.064f*SeedFx(31+i),Tint(ivorySpark,1-a/.81f));
            if(i%5==0)Puff(pt,.39f+a*.94f,.59f*(1-a/.81f),i,0,1.41f);
        }
        float daze=B(7.39f,7.53f,7.82f,7.97f)+B(ArmorBeat.Clonk,8.09f,8.31f,8.67f);
        if(daze>.001f)for(int i=0;i<5;i++){
            float a=t*6.1f+2*PI*i/5;
            var p=santa.HatTop+P(.416f*Cos(a),.085f*Sin(2*a),.396f*Sin(a));
            stars.Dot(p,.31f,Tint(Amber,daze),a);
            sparks.Dot(p,.094f,Tint(ivorySpark,daze));
        }
    }
}
}
