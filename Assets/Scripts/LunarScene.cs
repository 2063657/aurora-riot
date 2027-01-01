using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    Transform rover,receiver,antenna;
    Transform[] tyres;
    readonly List<Renderer> casters=new List<Renderer>();
    CommandBuffer projected;
    Material umbra;

    void BuildExpedition(){
        backdrop.SetTexture("_EarthAtlas",Resources.Load<Texture>("EarthAtlas"));
        var alloy=Mat("NoelFoil",Color.white);
        var chalk=new Color(.61f,.64f,.69f,.38f);
        var steel=new Color(.44f,.48f,.57f,.66f);
        var tyre=new Color(.073f,.08f,.098f,.28f);
        var foil=new Color(.82f,.49f,.14f,.75f);
        CreateFleet();PrepareSurface();
        var m=new Mould();
        m.Disk(steel,0,.21f,0,.047f,.48f);
        m.Disk(chalk,0,.09f,0,.1f,.15f);
        m.Disk(tyre,0,.41f,0,.13f,.22f,2);
        receiver=m.Attach(cam.transform,alloy,"Station bearing");
        m=new Mould();
        m.work.Patch(48,9,chalk,(u,v)=>new Vector3(.53f*v*Cos(u*PI*2),.14f*v*v,.53f*v*Sin(u*PI*2)));
        m.work.Pipe(48,.015f,steel,u=>new Vector3(.53f*Cos(u*PI*2),.14f,.53f*Sin(u*PI*2)));
        for(int j=0;j<3;j++){
            float a=j*2*PI/3;
            m.work.Pipe(5,.009f,steel,u=>new Vector3(.52f*Cos(a)*u,.5f-.36f*u,.52f*Sin(a)*u));
        }
        m.Disk(foil,0,.489f,0,.043f,.14f);
        antenna=m.Attach(receiver,alloy,"Tracking dish",0,.445f);
    }
    // Keep one set of movable parcels. Only the lunar display case and extra
    // packages come off the floor when the director switches sets.
    FloorItem[] regularStock,moonStock;
    Transform PlanetDisplay(){
        var enamel=Mat("NoelFoil",Color.white);
        var midnight=new Color(.025f,.116f,.232f,.61f);
        var brass=Mould.gold;
        var foot=new Mould();
        foot.Lathe(midnight,0,.084f,0,.326f,.283f,.158f);
        foot.Disk(brass,0,.025f,0,.328f,.039f);
        foot.Disk(brass,0,.16f,0,.285f,.026f);
        foot.Disk(brass,0,.247f,0,.041f,.17f);
        var root=foot.Attach(null,enamel,"Planetarium keepsake");
        var planet=new Mould();
        planet.work.Patch(48,32,new Color(.199f,.545f,.843f,.41f),(u,v)=>{
            float a=2*PI*u,b=PI*v;
            return .307f*P(Sin(b)*Cos(a),Cos(b),Sin(b)*Sin(a));
        });
        for(int i=-2;i<=2;i++){
            float y=i*.081f,r=Sqrt(.307f*.307f-y*y);
            planet.work.Pipe(48,i==0?.018f:.008f,i==0?brass:ceramic,u=>RadFx(2*PI*u)*r+Vector3.up*y);
        }
        for(int i=0;i<3;i++){
            float r=.422f+.061f*i;
            planet.work.Pipe(64,i==1?.037f:.013f,i==0?ceramic:brass,u=>RadFx(2*PI*u)*r);
        }
        planet.Bead(ceramic,.527f,0,0,.074f);
        planet.Attach(root,enamel,"Gilded orbit",0,.54f).localRotation=Quaternion.Euler(11,-14,-29);
        return root;
    }
    void DisplayLunarParcels(bool lunar){
        if(lunar&&moonStock==null){
            regularStock=stock;
            moonStock=new FloorItem[stock.Length+4];
            stock.CopyTo(moonStock,0);
            var box=NoelCraft.Case();var bow=NoelCraft.Cover();
            var shade=stock[0].contact.GetComponent<MeshRenderer>().sharedMaterial;
            void Add(int slot,float x,float z,float size,float yaw,Color color){
                var root=slot==0?PlanetDisplay():new NoelParcel(box,bow,Mat("NoelFoil",color),null).root;
                var item=moonStock[stock.Length+slot]=new FloorItem{
                    kind=4,model=root,size=size,radius=size*(slot==0?.55f:.665f),mobility=.54f,
                    contact=Quad("Moon parcel contact",shade),offset=P(x,0,z),yaw=yaw,rotation=Quaternion.Euler(0,yaw,0)
                };
                root.localScale=Vector3.one*size;
                item.airPosition=item.Position;
                root.SetPositionAndRotation(item.Position,item.rotation);
                foreach(var r in root.GetComponentsInChildren<Renderer>())casters.Add(r);
            }
            Add(0,.016f,.304f,.345f,4,Color.white);
            Add(1,-1.815f,2.707f,.287f,-17,new Color(.214f,.296f,.706f));
            Add(2,-.804f,2.865f,.244f,7,new Color(.977f,.456f,.292f));
            Add(3,1.367f,2.964f,.319f,21,new Color(.088f,.67f,.745f));
        }
        if(moonStock==null)return;
        stock=lunar?moonStock:regularStock;
        for(int i=regularStock.Length;i<moonStock.Length;i++){
            var item=moonStock[i];
            item.model.gameObject.SetActive(lunar);
            if(lunar)item.Contact(item.Position,item.offset.y);
            else item.contact.gameObject.SetActive(false);
        }
    }
    void SetupShadows(Nicholas actor){
        projected=new CommandBuffer{name="Projected sunlight"};
        cam.AddCommandBuffer(CameraEvent.BeforeForwardAlpha,projected);
        umbra=Mat("LunarSilhouette",new Color(.014f,.022f,.056f,.59f));
        casters.Add(actor.ShadowCaster);
        void Cast(Transform root){
            if(!root)return;
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                if(r.sharedMaterial&&r.sharedMaterial.renderQueue<=2500&&!casters.Contains(r))casters.Add(r);
        }
        Cast(deer);Cast(cub.Caster);Cast(chick.Caster);Cast(penguin.Caster);Cast(snowman);Cast(topHat);
        foreach(var obj in stock){Cast(obj.model);Cast(obj.replacement);}
    }
    void ProjectShadows(){
        if(Theme=="plaza")return;
        projected.Clear();
        if((cam.cullingMask&1)==0||cam.fieldOfView<32)return;
        if(Theme=="moon"&&shadowAlpha>.005f){
            if(!apparition)apparition=Mat("MoonCast",Color.white);
            apparition.SetVector("_Beam",new Vector4(shadowX,shadowAlpha,0,0));
            projected.DrawRenderer(casters[0],apparition,0,0);
        }
        foreach(var r in casters)
            if(r&&r.enabled&&r.gameObject.activeInHierarchy)projected.DrawRenderer(r,umbra,0,0);
    }
    public void ReleaseScene(){
        if(projected==null)return;
        if(cam)cam.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha,projected);
        if(apparition)Object.Destroy(apparition);
        projected.Release();Object.Destroy(umbra);
    }
    struct DustArc {public float start,power;public Vector3 origin;}
    readonly DustArc[] traces=new DustArc[6];
    int nextTrace;
    float lastTouch=-10;
    void KickDust(Vector3 where,float power){
        where.y=.018f;
        traces[nextTrace++%traces.Length]=new DustArc{origin=where,power=power,start=time};
    }
    void MoonFrame(float t,Nicholas actor){
        ResetEclipse();AgeScars(t);
        openBasin=false;lunarLight=Vector4.zero;
        bool w=cam.aspect>1;
        // Mount models in the photograph's coordinate frame. Use uniform world scale
        // so the dish and wheels stay circular even at non-standard window sizes.
        void Place(Transform tr,float x,float y,float size){
            const float ratio=.76f;
            tr.localPosition=cam.transform.InverseTransformPoint(village.TransformPoint(new Vector3(x-.5f,y-.5f,0)))*ratio;
            tr.localScale=Vector3.one*(village.localScale.y*ratio*size);
        }
        Place(receiver,w?.234f:.176f,w?.597f:.686f,w?.046f:.037f);
        receiver.localRotation=village.localRotation;
        antenna.localRotation=Quaternion.Euler(0,47*Sin(.34f*t)+10,0)*Quaternion.Euler(-36-7*Sin(.72f*t),0,-38);
        for(int j=0;j<3;j++){
            // Three distinct depth planes. Dust follows wheel travel and falls back
            // to the photographed track, instead of hovering like exhaust.
            var car=horizonCars[j];
            float phase=t*(j==0?.284f:j==1?.149f:.088f)+j*2.18f;
            float travel=SmoothStep(0,1,.5f-.53f*Cos(phase));
            float radius=j==0?.035f:j==1?.047f:.059f;
            float span=j==0?.228f:j==1?.18f:.152f;
            float x=j==0?.078f+travel*span:j==1?.892f-span*travel:.731f+span*travel;
            float y=(w?.397f:.501f)+(j==0?-.023f:j==1?.025f:-.046f);
            float ripple=Sin(PI*travel);
            Place(car.chassis,x,y-.009f*ripple+.001f*Sin(travel*33),radius);
            bool towards=j==1;
            car.chassis.localRotation=village.localRotation*Quaternion.Euler(-9,towards?16-24*travel:159+24*travel,1.23f*Sin(travel*34));
            car.Drive(travel*span*village.localScale.x/(radius*village.localScale.y),t+j,j==2?.12f*(1+Sin(t*.73f)):0,true);
            float speed=Abs(Sin(phase))*ripple;
            if(speed>.21f){
                for(int i=0;i<27;i++){
                    float f=Repeat(t*(1.1f+.5f*SeedFx(i))+i*.618f,1);
                    var p=car.chassis.TransformPoint(P(.63f+f*speed*(.39f+SeedFx(17+i))*Sign(Sin(phase)),.02f+.74f*f*(1-f)*speed,0));
                    if(i%3==0)Dust(p+Vector3.up*.038f*car.chassis.lossyScale.x,car.chassis.lossyScale.x*(.207f+.49f*f),.317f*speed*(1-f),i,.617f);
                    sparks.Dot(p,(.018f+.05f*SeedFx(2*i))*car.chassis.lossyScale.x,Tint(Color.white,.53f*(1-f)*speed));
                }
            }
        }
        if(landed<lastTouch)lastTouch=-10;
        if(landed>lastTouch&&t-landed<.24f){
            lastTouch=landed;KickDust(actor.BootL,.89f);KickDust(actor.BootR,.89f);
        }
        foreach(var trace in traces){
            float age=t-trace.start;
            if(trace.power<=0||age<0||age>1.25f)continue;
            for(int j=0;j<51;j++){
                float a=2.39996f*j,s=Repeat(j*.613f,.97f);
                float speed=(.28f+1.22f*s)*trace.power;
                float height=age*((.48f+.49f*Repeat(j*.714f,1))*Sqrt(trace.power)-.81f*age);
                if(height<0)continue;
                Vector3 p=trace.origin+new Vector3(Cos(a)*speed*age,height,Sin(a)*speed*age);
                if(j%4==0)Dust(p,(.087f+age*.321f)*trace.power,.32f*Clamp01(height*17),j,.714f);
                sparks.Dot(p,.019f+.027f*s,Tint(new Color(.85f,.83f,.78f),.62f*Clamp01(height*22)));
            }
        }
    }
}
}
