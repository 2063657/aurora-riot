using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // The normal credit ledger is shared across themes. The lunar payloads
    // and their local voice lines rotate independently of plaza gifts.
    readonly Transform[] souvenirs=new Transform[8];
    readonly float[] miniatureScale={.375f,.347f,.424f,.34f,.404f,.385f,.628f,.52f};
    int manifest;
    public int TokenNumber=>manifest;
    void StockSouvenirs(){
        for(int i=0;i<souvenirs.Length;i++){
            var root=souvenirs[i]=Sprig("Lunar keepsake",freight);
            Transform Mount(Mesh mesh,float x,float y,float z){
                var m=Show("Miniature",mesh,fieldMetal,root);
                m.localPosition=P(x,y,z);return m;
            }
            switch(i){
                case 0:
                    var copy=Mount(rover.GetComponent<MeshFilter>().sharedMesh,0,-.6f,0);
                    copy.localRotation=Quaternion.Euler(0,-25,0);
                    foreach(var wheel in tyres){
                        var tr=Show("Tyre",wheel.GetComponent<MeshFilter>().sharedMesh,fieldMetal,copy);
                        tr.localPosition=wheel.localPosition;tr.localScale=wheel.localScale;
                    }
                    break;
                case 1:Mount(FieldMesh(Kit.Disc),0,-.08f,0);break;
                case 2:
                    Mount(FieldMesh(Kit.Satellite),0,-.158f,0);
                    for(int j=-1;j<=1;j+=2)Mount(FieldMesh(Kit.Panel),j*.762f,0,0).localScale=Vector3.one*.515f;
                    break;
                case 3:Mount(FieldMesh(Kit.Rocket),0,-.19f,0).localRotation=Quaternion.Euler(0,0,-21);break;
                case 4:{
                    var m=new Mould();
                    m.work.Patch(36,24,Mould.gold,(u,v)=>{
                        float a=2*PI*u,b=v*PI;return .575f*P(Cos(a)*Sin(b),Cos(b),Sin(a)*Sin(b));
                    });
                    for(int k=0;k<4;k++){
                        float r=.739f+.081f*k;
                        m.work.Pipe(54,k==1?.041f:.024f,k%2==0?ceramic:Mould.gold,u=>RadFx(u*2*PI)*r);
                    }
                    m.Attach(root,fieldMetal,"Ringed planet").localRotation=Quaternion.Euler(12,0,-24);break;}
                case 5:Mount(FieldMesh(Kit.Capsule),0,0,0);break;
                case 6:
                    for(int k=-1;k<=1;k++){
                        var tr=Mount(FieldMesh(Kit.Quartz),k*.135f,-.37f,0);
                        tr.localRotation=Quaternion.Euler(-11,23*k,-29*k);
                        tr.localScale=Vector3.one*(k==0?1:.796f);
                    }
                    break;
                case 7:Mount(FieldMesh(Kit.Probe),0,-.54f,0);break;
            }
            root.gameObject.SetActive(false);
        }
    }
    bool lunarDelivery;
    Transform freight;
    readonly NoelParcel[] lunarBoxes=new NoelParcel[5];
    static readonly Color ceramic=new Color(.86f,.90f,.97f,.27f);
    static readonly Color[] charge={new Color(.19f,.89f,1),new Color(1,.61f,.12f),
        new Color(.15f,1,.7f),new Color(.75f,.52f,1),new Color(1,.44f,.58f),new Color(.37f,.68f,1)};
    void BuildFreight(){
        freight=Sprig("Moon courier",null);
        var box=NoelCraft.Case();var lid=NoelCraft.Cover();
        var wraps=new[]{new Color(.74f,.023f,.083f),new Color(.013f,.406f,.385f),
            new Color(.214f,.235f,.692f),new Color(.681f,.085f,.353f),new Color(.258f,.504f,.748f)};
        for(int i=0;i<lunarBoxes.Length;i++)
            lunarBoxes[i]=new NoelParcel(box,lid,Mat("NoelFoil",wraps[i]),freight);
        StockSouvenirs();
    }
    void SupplyMode(bool enabled){
        if(enabled==lunarDelivery)return;
        if(!freight)BuildFreight();
        lunarDelivery=enabled;
        freight.gameObject.SetActive(enabled);
        festivities.gameObject.SetActive(!enabled);
        foreach(var tr in souvenirs)tr.gameObject.SetActive(false);
        foreach(var box in lunarBoxes)box.root.gameObject.SetActive(false);
        if(enabled&&celebrationTier!=2){
            for(int i=0;i<Max(1,fanSize);i++)
                souvenirs[(manifest+i)%souvenirs.Length].SetParent(lunarBoxes[i].root,false);
        }
        Shader.SetGlobalVector("_Noel",Vector4.zero);
        Shader.SetGlobalVector("_Salvo",Vector4.zero);
    }
    void MoonLike(float h){
        if(h<0||h>1.19f)return;
        var from=NoelScreen(.79f,.702f,4.18f);
        var to=antenna.position;
        for(int j=0;j<16;j++){
            float f=Clamp01((h-.013f*j)/.797f);
            var p=Vector3.Lerp(from,to,f)+P(.65f,.89f,0)*Sin(PI*f);
            stars.Dot(p,(j==0?.334f:.17f)*(1+f),Tint(j==0?Color.white:Ice,Sin(PI*f)*(1-j*.055f)),3*h);
        }
        Flash(to,Amber,GateAt(h,.65f,.821f,.849f,1.19f),1.76f);
    }
    public static Vector2 SupplySeat(int i,int count){
        if(count==1)return new Vector2(.5f,.684f);
        if(count<=3)return new Vector2(.5f+(i-(count-1)*.5f)*.287f,.68f);
        if(i<2)return new Vector2(i==0?.182f:.818f,.501f);
        return new Vector2(.5f+(i-2-(count-3)*.5f)*.301f,.743f);
    }
    void DeliverMoonBoxes(float age,Nicholas santa){
        int n=Max(1,fanSize);
        float length=n==1?Applause.Single:Applause.Shared;
        float depart=StepAt(age,length-.329f,length);
        if(age>=length){foreach(var box in lunarBoxes)box.root.gameObject.SetActive(false);return;}
        float ride=GateAt(age,0,.432f,1.22f,2.399f);
        var tail=P(2.216f-2.294f*StepAt(age,0,.499f)-2.41f*StepAt(age,1.18f,2.216f),.031f,-.842f);
        Dispatch(Rig.Hauler,tail,.482f*ride,-tail.x,0,.431f*StepAt(age,.45f,.751f));
        for(int i=0;i<n;i++){
            var box=lunarBoxes[i];
            var seat=SupplySeat(i,n);
            float t=age-.23f-.041f*i,open=age-.783f-.179f*i;
            box.root.gameObject.SetActive(t>0);
            if(t<=0)continue;
            float lift=StepAt(t,.021f,.511f);
            float depth=n==1?3.813f:3.459f;
            float size=NoelHeight(depth)*(n==1?.151f:Min(.122f,cam.aspect*.184f));
            var goal=NoelScreen(seat.x,seat.y,depth);
            var pos=Vector3.Lerp(tail+P(.111f,.38f,0),goal,lift)+Vector3.up*(.393f*Sin(PI*lift)+.018f*Sin(5*t+i));
            box.root.SetPositionAndRotation(pos,cam.transform.rotation*Quaternion.Euler(11,8*Sin(t*3.6f),25*(1-lift)*Sign(seat.x-.5f)));
            box.root.localScale=Vector3.one*(size*StepAt(t,0,.238f)*(1-depart));
            box.FoldBack(StepAt(open,-.04f,.286f));
            int item=(manifest+i)%souvenirs.Length;
            var gift=souvenirs[item];
            float rise=StepAt(open,.032f,.423f);
            gift.gameObject.SetActive(rise>.002f);
            gift.localPosition=P(0,.257f+rise*(.827f+.053f*Sin(open*5))+.149f*Sin(PI*rise),0);
            gift.localScale=Vector3.one*(Max(.001f,rise)*miniatureScale[item]);
            gift.localRotation=Quaternion.Euler(-9,32*Sin(3.33f*open)+138*(1-rise),0);
            var center=box.root.TransformPoint(P(0,.631f,0));
            Flash(center,charge[i],.727f*Sin(PI*rise),size*1.82f);
            for(int j=0;j<14;j++){
                float q=Repeat(1.38f*open+.618f*j,1),angle=2.4f*j+open;
                var star=box.root.TransformPoint(P(.551f*Cos(angle),.51f+q*.922f,.464f*Sin(angle)));
                stars.Dot(star,size*(.076f+.111f*Sin(PI*q)),Tint(j%2==0?charge[i]:Color.white,rise*(1-q)*(1-depart)),angle);
            }
        }
    }
    void LunarStation(float t,Nicholas santa){
        if(t<0)return;
        float send=GateAt(t,1.09f,2.31f,4.67f,5.53f);
        float light=GateAt(t,4.45f,5.62f,10.32f,11.76f);
        var globe=EarthCenter;
        lunarLight.y=light;
        lunarLight.w=.9f*GateAt(t,4.27f,5.68f,7.8f,10.2f);
        antenna.rotation=Quaternion.FromToRotation(Vector3.up,(globe-antenna.position).normalized);
        // Light rises from each real parcel. Santa gathers the stream into
        // a spinning double helix, then releases it toward the distant Earth.
        for(int j=0;j<50;j++){
            var parcel=stock[j%stock.Length];
            var start=parcel.model.position+Vector3.up*(parcel.size*.72f+.064f);
            float k=SeedFx(j+773),birth=.35f+.036f*j;
            float lift=StepAt(t,birth,birth+.74f),throwAt=3.3f+.024f*j;
            float travel=StepAt(t,throwAt,throwAt+1.23f);
            if(lift<=0||travel>=1)continue;
            float theta=j*2.4f+3.7f*t+2.81f*travel;
            float span=(1.32f-.48f*send)*(.88f+.12f*k);
            var dest=santa.Belt+P(Cos(theta)*span,.772f*Sin(theta*.66f)+.36f,Sin(theta)*span);
            var point=Vector3.Lerp(start,dest,lift);
            point=Vector3.Lerp(point,globe,travel)+P(1.56f*Sin(theta),1.63f,1.37f*Cos(theta))*Sin(PI*travel);
            float fade=Clamp01(lift*3)*Clamp01((1-travel)*8);
            var color=j%3==0?Amber:j%3==1?Ice:Mint;
            stars.Dot(point,(.21f+.19f*k)*(1+travel*2.7f),Tint(color,fade),theta);
            haze.Dot(point,.49f+travel,Tint(color,.25f*fade));
            for(int q=1;q<=5;q++){
                var tail=point+P(Sin(theta),-.4f-5*travel,-Cos(theta))*(.046f*q);
                sparks.Dot(tail,.044f,Tint(color,fade*(1-q*.151f)));
            }
        }
        for(int i=0;i<3;i++){
            float pulse=GateAt(t,.41f+.37f*i,.67f+.37f*i,4.76f,5.47f);
            Flash(horizonCars[i].chassis.position+Vector3.up*.184f,i==1?Amber:Mint,.65f*pulse,1.14f);
        }
        Flash(antenna.position,Ice,send,1.52f);
        Flash(globe,Amber,GateAt(t,4.986f,5.586f,5.683f,6.37f),6.49f);
        if(t<4.68f)return;
        float kick=(t-5.56f)/.971f;
        Eject(P(0,.12f,0),kick,2.15f,1.32f,118);
        Eject(P(.341f,0,-.19f),(t-6.38f)/.84f,1.87f,.84f,99);
        for(int j=0;j<182;j++){
            float age=(t-5.15f-.61f*SeedFx(j))*.51f;
            if(age<=0||age>=1)continue;
            var p=globe+CircleXY(2.4f*j)*((.62f+SeedFx(j))*7*age)+Vector3.down*(8*age*age);
            stars.Dot(p,.216f+.38f*SeedFx(j+51),Tint(j%3==0?Amber:Ice,Sin(PI*age)),age*7);
        }
    }
}
sealed partial class Nicholas {
    static void ThankPerformance(ref LunarPose p,bool group,LunaBeat b){
        float u=b.t;
        if(!group){
            p.turn=-22*b.A(.02f,.241f);p.look=-32*b.A(.021f,.253f);
            p.bend=-19*b.A(.067f,.286f);p.nod=-24*b.B(.05f,.183f,.455f,.619f);
            p.Hands(.34f+.438f*b.E(.219f,.37f),.19f+.524f*b.E(.14f,.33f),-.421f);
            p.tilt=14*b.A(.27f,.661f);p.right.y+=.266f*Sin(44*u)*b.B(.528f,.617f,.885f,1);
            p.fear=.47f*b.A(.246f,.453f);
        }else{
            float gather=b.B(.054f,.186f,.464f,.561f),release=b.B(.413f,.559f,.655f,.721f);
            p.x=.31f*Sin(16*u)*gather+.39f*b.B(.76f,.839f,.893f,1);
            p.phase=u*61;p.stride=gather;p.duck=b.A(.364f,.561f);
            p.turn=360*b.E(.249f,.507f);p.tilt=18*Sin(28*u)*gather;
            p.Hands(.32f+.411f*gather,.422f+.741f*release,-.441f);
            p.left.y+=.417f*Sin(24*u)*gather;p.right.y-=.417f*Sin(24*u)*gather;
            p.nod=29*b.B(.49f,.57f,.729f,.807f);p.twist=27*Sin(18*u)*gather;
            float toss=b.A(.715f,.841f);
            p.y=.598f*b.A(.548f,.698f)+.841f*toss;p.flight=Clamp01(p.y*1.8f);
            p.flail=toss;p.bank=39*toss;p.stun=b.A(.72f,.802f);
            p.sit=b.B(.8f,.841f,.88f,.973f);p.Stagger(.84f,.931f,b,-1);
            p.bend=-24*b.A(.902f,.992f);p.right.y+=.72f*b.A(.87f,.99f);
        }
    }
}
}
