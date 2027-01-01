using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    // The fissures and the lip share the same irregular perimeter.  One mesh, multiple
    // active imprints so two consecutive landings can overlap without teleporting.
    sealed class Imprint {
        public Transform root;
        public Material mat;
        public float born=-100, power, lifetime;
        public bool molten,boot;
    }
    // The main impact stays visible underneath two staggered showers.
    readonly Imprint[] pits=new Imprint[12];
    Mesh pavement,basaltPit;
    Scatter ejecta;
    int nextPit;
    static float SeedFx(int n)=>Repeat(Sin(n*33.95f+15.21f)*9751.5f,1);
    static Vector3 RadFx(float a)=>new Vector3(Cos(a),0,Sin(a));
    Mesh BrokenPavement(bool molten=false){
        var verts=new List<Vector3>();var ids=new List<int>();
        var ink=new List<Color>();var uv=new List<Vector2>();
        float chip=0;
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint,float hot=0){
            int i=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);
            for(int j=0;j<3;j++){ids.Add(i+j);ink.Add(tint);uv.Add(new Vector2(hot,chip));}
        }
        void Strip(Vector3 a,Vector3 b,Vector3 offset,Color tint,float heat){
            Tri(a,b,a+offset,tint,heat);Tri(a+offset,b,b+offset,tint,heat);
        }
        const int n=41;
        Color dark=new Color(.084f,.103f,.152f),rock=new Color(.27f,.31f,.4f);
        var edge=new Vector3[n];var rim=new Vector3[n];
        for(int i=0;i<n;i++){
            var d=RadFx(i*2*PI/n);
            edge[i]=d*(.51f+.16f*SeedFx(i));
            // A low, irregular upturned rim frames the blackened bed. Ordinary
            // landings stay flush with the soles of the character.
            float rise=molten?.046f+.106f*SeedFx(78+i):.003f+.009f*SeedFx(78+i);
            rim[i]=edge[i]*1.2f+Vector3.up*rise;
        }
        for(int i=0;i<n;i++){
            int j=(i+1)%n;var a=edge[i];var b=edge[j];var c=rim[i];var d=rim[j];
            var light=.29f+SeedFx(220+i)*.54f;
            Tri(Vector3.zero,a,b,dark,.11f*light);
            Tri(a,b,d,Color.Lerp(dark,rock,.22f*light),.43f*light);
            Tri(d,c,a,Color.Lerp(dark,rock,.61f*light),.59f*light);
            var h=Vector3.up*(molten?.027f:.003f);
            Tri(c,d,c-h,new Color(.43f,.38f,.32f),.85f);
            Tri(d,c-h,d-h,new Color(.34f,.29f,.27f),.6f);
            Tri(c,d,b*1.55f,Color.Lerp(rock,Color.white,.14f*light),.18f);
            Tri(c,a*1.55f,b*1.55f,Color.Lerp(dark,rock,light));
        }
        for(int i=0;i<n;i+=3){
            float angle=i*2*PI/n;
            var p=edge[i]*1.12f;int count=4+(int)(SeedFx(810+i)*7);
            for(int j=0;j<count;j++){
                float bend=angle+SeedFx(i*130+j)*1.21f-.58f;
                var dir=RadFx(bend);var v=RadFx(bend+PI*.5f)*(.036f*(1f-j/(float)count));
                var q=p+dir*(.088f+.085f*SeedFx(500+i*70+j));
                Strip(p-v,q-v,v*2,dark,0);
                Strip(p+v,q+v,v*.41f,rock,.63f);
                Strip(p,q,v*.72f,dark,1.06f);
                if(j==2||j==5){
                    var end=p+RadFx(bend+1.17f)*.34f;
                    Tri(p,p+dir*.034f,end,dark);Tri(p,p+dir*.014f,end,rock,.38f);
                }
                p=q;
            }
        }
        // The same footprint mesh carries ballistic fragments. All vertices of a
        // given wedge share one trajectory identifier in UV.y.
        var footRing=new Vector3[7];var topRing=new Vector3[7];
        for(int i=0;i<16;i++){
            chip=.04f+SeedFx(i+192)*.96f;
            var d=RadFx(6.283185f*chip);var cross=new Vector3(-d.z,0,d.x);
            var o=d*.66f;
            float size=.046f+.055f*SeedFx(i+211);
            for(int j=0;j<7;j++){
                float angle=(j+.28f*SeedFx(i*47+j))*PI*2/7;
                var step=size*(.71f+.33f*SeedFx(i*7+j))*(d*Cos(angle)+cross*(.76f*Sin(angle)));
                footRing[j]=o+step;
                topRing[j]=o+step*(.54f+.29f*SeedFx(i*5+j))+Vector3.up*(size*(.25f+.28f*SeedFx(i*31+j)));
            }
            for(int j=0;j<7;j++){
                int k=(j+1)%7;
                var slate=Color.Lerp(dark,rock,.39f+.46f*SeedFx(71*i+j));
                Tri(footRing[j],footRing[k],topRing[j],slate,.055f);
                Tri(topRing[k],footRing[k],topRing[j],Color.Lerp(slate,rock,.15f));
            }
            for(int j=0;j<7;j++){
                var top=Color.Lerp(rock,Color.white,.045f+.18f*SeedFx(i+19*j));
                Tri(topRing[j],topRing[(j+1)%7],o+Vector3.up*size*.56f,top,.06f);
            }
        }
        var m=new Mesh();m.SetVertices(verts);m.SetColors(ink);m.SetUVs(0,uv);m.SetTriangles(ids,0);m.bounds=new Bounds(Vector3.zero,Vector3.one*8);return m;
    }
    public void Crater(float t,Vector3 where,float strength,bool molten=false,float cooling=5.21f){
        if(molten&&Theme=="plaza")StrikeParcels(where,strength);
        var pit=pits[nextPit++%pits.Length];
        pit.born=t;pit.power=strength;pit.molten=molten;pit.boot=false;where.y=.003f;
        // Let the last volcanic craters cool before the next gift takes over.
        pit.lifetime=molten?(spectacle==7?Min(3.13f,began+Stage.EffectTime(7)-t):cooling):3.5f;
        pit.root.GetComponent<MeshFilter>().sharedMesh=molten?basaltPit:pavement;
        pit.root.position=where;pit.root.rotation=Quaternion.Euler(0,nextPit*137.5f,0);
    }
    void PitsFrame(float t){
        bool flying=false;
        foreach(var pit in pits){
            float a=t-pit.born;
            bool active=a>=0&&a<pit.lifetime;
            pit.root.gameObject.SetActive(active);if(!active)continue;
            float s=pit.power,d=.16f+.77f*s;
            float fade=pit.molten?EaseFx(pit.lifetime,pit.lifetime-1.4f,a):SmoothStep(1,0,(a-1.32f)/2.18f);
            float r=d*(.58f+.42f*SmoothStep(0,1,a/.12f));
            pit.root.localScale=new Vector3(pit.boot?.81f*r:r,(.73f+.31f*Exp(-a*7))*Min(s,1)*fade,pit.boot?1.54f*r:r);
            pit.mat.SetFloat("_Heavy",pit.molten?1:SmoothStep(0,1,InverseLerp(.86f,1.25f,s)));
            pit.mat.SetFloat("_Molten",pit.molten?1:0);
            pit.mat.SetFloat("_Heat",pit.molten?(1+.1f*Sin(a*11))*Exp(-.177f*a):Min(1,s)*Exp(-1.36f*a));
            pit.mat.SetFloat("_Elapsed",a);
            pit.mat.SetColor("_Tint",Tint(Color.white,fade));
            if(pit.molten){
                if(a<1.53f){
                    flying=true;
                    HotImpact(pit.root.position,a,s,pit.root.eulerAngles.y*Deg2Rad);
                }
                continue;
            }
            if(a>.84f)continue;
            var at=pit.root.position;
            for(int i=0;i<54;i++){
                float q=SeedFx(i),b=i*2.4f;var dir=RadFx(b);
                var p=at+d*(.57f+a*(.8f+2.8f*q))*dir;
                p.y+=Max(0,a*(1.85f+3.25f*SeedFx(i+91)-6.4f*a));
                var c=Tint(i%4==0?Amber:Color.white,.52f*(1-a/.84f));
                if(p.y>.04f){sparks.Dot(p,.052f+.036f*q,c);lines.Line(p,p-.12f*dir,.016f,c);}
                if(a<.43f){
                    p=at+dir*(.49f+3.48f*a+.18f*q)*d;
                    p.y+=.1f*q;if(p.z<-.74f)continue;
                    haze.Dot(p,.55f+a*.9f,Tint(i%3==0?Amber:Color.white,.054f*(1-a/.43f)),b);
                }
            }
        }
        if(flying)ejecta.Submit();
        if(ejecta.root.gameObject.activeSelf!=flying)ejecta.root.gameObject.SetActive(flying);
    }

    void HotImpact(Vector3 bed,float age,float power,float angle){
        bool heavy=power>=1;
        float scale=.26f+.66f*power;
        float flash=Exp(-age*10);
        if(age<.49f){
            haze.Dot(bed+Vector3.up*.18f,scale*2.9f,Tint(Amber,.95f*flash));
            stars.Dot(bed+P(0,.23f,-.06f),scale*1.84f,Tint(Color.white,flash),angle);
        }
        // Angular fragments spin, bounce off the pavement and settle around the rim.
        for(int j=0;j<(heavy?25:12);j++){
            float q=SeedFx(j+32),a=angle+2.4f*j;
            float delay=.045f*SeedFx(j+117),u=age-delay;
            if(u<0)continue;
            float size=(.033f+.096f*q*q)*scale*EaseFx(1.42f,.78f,u);
            float spread=(.37f+(1-Exp(-3*u))*(.62f+1.36f*SeedFx(j+98)))*scale;
            var at=bed+RadFx(a)*spread;
            at.y+=size*.59f+Bounce(u,(1.83f+4.04f*SeedFx(j+201))*Sqrt(scale),15);
            ejecta.Add(at,size,(287+812*q)*Min(u,.89f),j);
        }
        // Two rings separate as the incandescent core cools. Low dust rolls
        // sideways, darker columns rise behind it and leave the face clear.
        for(int j=0;j<(heavy?22:9);j++){
            float q=SeedFx(j+91),a=angle+j*2.4f,u=age-.12f*SeedFx(j+19);
            if(u<0)continue;
            bool high=j%3==0;
            float flow=1-Exp(-u*4.3f);
            float radius=(.19f+flow*(high?.46f+.26f*q:.73f+.92f*q))*scale;
            var pos=bed+RadFx(a)*radius;
            pos.y+=scale*(.12f+flow*(high?.39f:.11f)+u*(high?.81f+.44f*q:.16f+.29f*q));
            pos.x+=u*(.16f+.19f*q);
            if(high)pos.z+=.62f*flow;
            float opacity=(high?.68f:.58f)*EaseFx(high?1.4f:.98f,.16f,u);
            Puff(pos,scale*(.37f+flow*(.45f+.54f*q)+.32f*u),opacity,j+angle,
                .96f*Exp(-u*(high?4.3f:8.4f)),high?.04f:.38f);
        }
        if(age>.95f)return;
        for(int j=0;j<(heavy?83:36);j++){
            float q=SeedFx(j+139);
            var dir=RadFx(angle+2.4f*j);
            float speed=scale*(1.8f+5.09f*q);
            float up=(1.67f+4.98f*SeedFx(j+247))*Sqrt(scale);
            var p=bed+dir*(scale*.32f+speed*(1-Exp(-2.3f*age))/2.3f);
            p.y+=.08f+age*(up-8.4f*age);
            if(p.y<.035f)continue;
            var vel=dir*(speed*Exp(-2.3f*age))+Vector3.up*(up-16.8f*age);
            Color fire=Tint(j%5==0?Color.white:j%3==0?Rose:Amber,EaseFx(.89f,.24f,age));
            lines.Line(p,p-vel*(.021f+.037f*q),.018f*scale,fire);
            sparks.Dot(p,scale*(.044f+.048f*q),fire);
            if(j%6==0)haze.Dot(p,.27f*scale,Tint(Amber,.41f*fire.a));
        }
    }

    // One indexed sheet of soft puffs with independent heat and turbulence phases.
    const int pMax=304;
    readonly Vector3[] pPos=new Vector3[4*pMax];
    readonly Color[] pCol=new Color[4*pMax];
    readonly List<Vector4> pUV=new List<Vector4>(4*pMax);
    readonly int[] pIndex=new int[6*pMax];
    int pCount;Mesh pMesh;
    void Puff(Vector3 at,float d,float opacity,float seed,float temp,float dust=0){
        if(pCount>=pMax||opacity<=0)return;
        for(int i=0;i<4;i++){
            float x=i==0||i==3?-1:1,y=i<2?-1:1;
            int k=4*pCount+i;
            pPos[k]=at+new Vector3(x,y,0)*(.5f*d);
            pCol[k]=new Color(dust,dust,dust,opacity);
            pUV[k]=new Vector4(x,y,seed,temp);
        }
        pCount++;
    }
    void AshSetup(){
        pMesh=new Mesh();pMesh.MarkDynamic();pMesh.vertices=pPos;
        for(int i=0;i<pMax;i++){
            int k=i*6,y=i*4;
            pIndex[k]=y;pIndex[k+1]=y+1;pIndex[k+2]=y+2;pIndex[k+3]=y+2;pIndex[k+4]=y+3;pIndex[k+5]=y;
            for(int j=0;j<4;j++)pUV.Add(Vector4.zero);
        }
        var m=Mat("AshPlume",Color.white);m.mainTexture=storm.mainTexture;
        Show("Hot smoke",pMesh,m).gameObject.layer=9;
    }
    bool hotRocks;
    readonly Transform[] slag=new Transform[18];
    Vector3 lastChip;
    readonly struct MeteorFall {
        public readonly float hit,size;
        public readonly Vector3 target;
        public MeteorFall(float hit,float x,float z,float size){
            this.hit=hit;this.size=size;target=P(x,.49f*size,z);
        }
    }
    // Alternate depth and weight so several heads and their tails can be
    // read at once, even through the narrow portrait camera.
    static readonly MeteorFall[] shower={
        new MeteorFall(1.29f,-1.27f,1.33f,.31f),
        new MeteorFall(1.42f, .84f, .66f,.26f),
        new MeteorFall(1.57f,-.89f,-.57f,.59f),
        new MeteorFall(1.72f,1.29f,1.66f,.38f),
        new MeteorFall(1.87f,-.45f,2.42f,.28f),
        new MeteorFall(2.58f,-1.53f,2.08f,.29f),
        new MeteorFall(2.72f, .38f,1.48f,.42f),
        new MeteorFall(2.86f,-.72f, .62f,.35f),
        new MeteorFall(3.01f, .84f,2.49f,.31f),
        new MeteorFall(3.15f, .77f,-.66f,.66f),
        new MeteorFall(3.30f, -.23f,1.39f,.33f)
    };
    readonly Transform[] meteors=new Transform[shower.Length];
    int landedMeteors;
    Transform coal,cracker;
    float crackerAt=-100,seenStrike=-100;
    Vector3 hitPoint,crackerPoint,freezePoint;
    public void Firecracker(float t){crackerAt=t;}
    void SetupImpacts(){
        pavement=BrokenPavement();basaltPit=BrokenPavement(true);
        for(int i=0;i<pits.Length;i++){
            var mat=Mat("ImpactSlab",Color.white);mat.mainTexture=storm.mainTexture;
            pits[i]=new Imprint{mat=mat,root=Show("Split cobblestones",pavement,mat)};
        }
        AshSetup();IceSetup();
        var iron=Metal(new Color(.046f,.042f,.064f),.95f);
        var brass=Metal(new Color(1,.46f,.095f),.85f);
        var crust=Mat("CoalCrust",Color.white);crust.mainTexture=storm.mainTexture;
        coal=Show("Iron meteor",LavaRock(213),crust);
        for(int i=0;i<meteors.Length;i++)meteors[i]=Show("Meteor shower",LavaRock(31+i*13),crust);
        ejecta=new Scatter("Basalt ejecta",null,Nugget(4,6,true),iron,shadow,128);
        for(int j=0;j<slag.Length;j++)slag[j]=Show("Falling cinder",Shale(127+j),j==0?iron:crust);
        Mesh Drum(float radius,float lo,float hi)=>Surface(30,5,(u,v)=>RadFx(2*PI*u)*radius*Min(1,Max(0,Min(v,1-v)*7))+Vector3.up*Lerp(lo,hi,v));
        cracker=Show("Carmine cracker",Drum(.11f,-.24f,.24f),Metal(new Color(.92f,.034f,.04f),.3f));
        for(int k=-1;k<2;k++){
            float h=k*.17f;
            Show("Foil",Drum(.116f,h-.027f,h+.027f),brass,cracker);
        }
        ClearImpacts();
    }
    void Detonate(Vector3 p,float s,bool giant,bool firecracker=false){
        float d=giant?1f:firecracker?.57f:.48f;
        float age=giant?s:s*(firecracker?1.61f:2.4f);
        if(age>2.78f)return;
        float flash=Exp(-age*9);
        haze.Dot(p-Vector3.forward*.46f,d*4.25f,Tint(Amber,flash*.78f));
        stars.Dot(p-Vector3.forward*.55f,d*3.4f,Tint(Color.white,flash*.56f),.67f);
        for(int i=0;i<(giant?32:firecracker?36:16);i++){
            float q=SeedFx(i+32),a=i*2.4f;
            float u=age-.095f*SeedFx(403+i);if(u<0)continue;
            float flow=1-Exp(-u*4.1f);
            var loc=p+new Vector3(Cos(a)*(.48f+.68f*q)*flow,
                (.17f+.79f*Sin(a))*flow+u*(.42f+.48f*q),.6f*Cos(11*i))*d;
            if(giant){
                // Hot cap mushrooms upwards. Cooler soot rolls out along the paving.
                float tier=i%4==0?-1f:i%4==1?0:1;
                loc.x+=flow*Cos(a)*(.12f+.31f*tier*tier)+.22f*u*u;
                loc.y+=flow*tier*.57f+.22f*Max(0,tier)*u;
            }
            if(firecracker){
                // Two rolling banks of soot peel away from the initial hot core.
                float side=i%2==0?1:-1;
                loc.x+=side*flow*(.26f+.20f*q+.14f*Sin(u*5+a));
                loc.y+=.24f*u*u+.105f*flow*Sin(u*4+i);
                loc.z+=i%3==0?.82f*flow:-.13f;
            }
            float alpha=SmoothStep(1,0,(u-.24f-q*.44f)/1.49f);
            float burn=Exp(-u*(3.8f+4*q));
            Puff(loc,d*(.38f+(.61f+.71f*q)*flow+.36f*u),alpha*(giant?.66f:.89f),q*7,firecracker?burn*burn:burn,giant||firecracker?0:.54f);
            if(u<.54f)haze.Dot(loc,d*(.58f+.64f*flow),Tint(Rose,burn*(giant?.22f:.56f)));
        }
        if(age>1.32f)return;
        for(int i=0;i<(giant?123:68);i++){
            float q=SeedFx(i+174),a=i*2.4f;
            var v=new Vector3(Cos(a),Sin(a),.52f*Sin(i*2))*(1.9f+6*q)*d;
            var x=p+v*(1-Exp(-age*2.1f))*.57f-Vector3.up*(age*age*2.21f*d);
            if(x.y<0)continue;
            Color hot=Tint(i%4==0?Rose:i%5==0?Color.white:Amber,.77f*(1-age/1.32f));
            lines.Line(x,x-(v*Exp(-age*2.1f)-Vector3.up*age*4.4f*d)*.048f,.021f*d,hot);
            sparks.Dot(x,.082f*d,hot);
            if(i%4==0)haze.Dot(x,.29f*d,Tint(Amber,hot.a*.47f));
        }
    }
    // Compensate for perspective at each target. Every projected path has
    // the same upper-right bearing as the leading stone, at any depth.
    static Vector3 MeteorPath(Vector3 end,float depth){
        return P(.52f,1,0)+P(end.x,end.y-1.55f,end.z+6)*(depth/(end.z+6));
    }
    void MeteorTail(Vector3 p,Vector3 axis,float size,int seed){
        var dir=axis.normalized;
        var across=Vector3.Cross(dir,Vector3.forward).normalized;
        bool main=seed==0;
        haze.Dot(p,3.34f*size,Tint(Rose,.67f));
        for(int j=0;j<(main?9:4);j++){
            float side=Signed(j+seed*13);
            var basePoint=p+size*(across*(.53f*side)+dir*.24f);
            Flame(basePoint,(dir*(2.34f+2.28f*SeedFx(j+seed))+across*(side*.36f))*size,
                size*(.99f-.37f*Abs(side)),.95f,j+seed*13);
        }
        for(int j=0;j<(main?84:26);j++){
            float q=Repeat(.618f*j+time*2.37f,1);
            float angle=j*2.4f+seed;
            var offset=across*Cos(angle)+Vector3.Cross(dir,across)*Sin(angle);
            var at=p+size*(dir*(q*5.26f)+offset*(.71f-.43f*q));
            var glow=Tint(j%3==0?Rose:Amber,(1-q)*.91f);
            lines.Line(at,at+dir*(size*(.53f+.71f*SeedFx(j))),size*.059f,glow);
            if(j%3==0)sparks.Dot(at,.13f*size,glow);
            if(j<(main?31:9))Puff(at,size*(1.3f+.91f*q),.94f*(1-q),j+seed,1.61f-1.67f*q);
        }
    }
    void MeteorFrame(float t,Vector3 chest){
        const float travel=.48f;
        float clock=t-startFx[2],s=clock-travel;
        if(clock<0||clock>=Stage.EffectTime(6))return;
        if(seenStrike!=startFx[2]){
            seenStrike=startFx[2];landedMeteors=0;
            hitPoint=P(chest.x,1.06f,-.42f);
        }
        coal.gameObject.SetActive(s<0);
        if(s<0){
            hitPoint.x=chest.x;
            float u=Clamp01(1+s/travel);
            var bearing=MeteorPath(hitPoint,.78f);
            var p=hitPoint+bearing*(6.54f*(1-u));
            float size=.71f+.16f*u;
            coal.SetPositionAndRotation(p,Quaternion.Euler(32+167*u,163*u,235*u));
            coal.localScale=Vector3.one*size;
            MeteorTail(p,bearing,size,0);
        }else{
            if(landedMeteors==0){
                Crater(startFx[2]+travel,hitPoint,1.55f,true);
                landedMeteors++;
            }
            Detonate(hitPoint,s,true);
        }
        for(int i=0;i<shower.Length;i++){
            var fall=shower[i];var rock=meteors[i];
            float age=clock-fall.hit;
            bool major=fall.size>.5f;
            if(age>=0&&landedMeteors==i+1){
                landedMeteors++;
                Crater(startFx[2]+fall.hit,fall.target,fall.size*1.93f,true,
                    Min(major?3.24f:2.03f,Stage.EffectTime(6)-fall.hit-.03f));
                if(Theme!="plaza")GroundHit(fall.target,major?.88f:.23f);
            }
            bool live=age>-.56f&&age<.73f;
            if(rock.gameObject.activeSelf!=live)rock.gameObject.SetActive(live);
            if(!live)continue;
            var bearing=MeteorPath(fall.target,.52f);
            var p=fall.target;
            if(age<0){
                p-=bearing*(age*(14.8f+1.62f*SeedFx(i)));
                MeteorTail(p,bearing,fall.size,i+1);
            }else{
                float roll=1-Exp(-4.81f*age);
                p+=P(-.32f*roll,Bounce(age,1.68f,14),-.17f*roll);
                p.y*=EaseFx(.73f,.34f,age);
            }
            rock.SetPositionAndRotation(p,Quaternion.Euler(781*age+i*53,121*i+214*age,486*age));
            rock.localScale=Vector3.one*(fall.size*EaseFx(.73f,.34f,age));
        }
    }
    void CrackerFrame(float t,Vector3 chest){
        float s=t-crackerAt-.22f;
        cracker.gameObject.SetActive(s<0);
        if(s<0){
            crackerPoint=new Vector3(chest.x,1.22f,-.61f);
            cracker.position=crackerPoint+new Vector3(-1.46f,.65f,-.53f)*(-s/.22f);
            cracker.rotation=Quaternion.Euler(8,0,-73+667*s);
            stars.Dot(cracker.position-cracker.up*.28f,.48f,Amber,t*5);
        }else if(s<1.72f)Detonate(crackerPoint,s,false,true);
    }
    // Every ice wedge is part of the intact carapace until the release tick.
    const int cols=11,rows=6,wedges=cols*rows*2;
    readonly Vector3[] rest=new Vector3[wedges*12],frozen=new Vector3[wedges*12];
    Mesh iceMesh;Transform iceRoot;Material iceMat;
    void IceSetup(){
        var grid=new Vector3[cols*(rows+1)];
        for(int y=0;y<=rows;y++)for(int x=0;x<cols;x++){
            int j=y*cols+x;
            float a=(x+.29f*SeedFx(j)+.39f*(y%2))*PI*2/cols;
            float r=(.79f+.14f*SeedFx(138+j))*(y==rows?.22f:y==0?.78f:1);
            grid[j]=RadFx(a)*r+Vector3.up*(.018f+y*.386f+(y>0?.24f*SeedFx(67+j):0));
        }
        var ids=new int[rest.Length];var color=new Color[rest.Length];int n=0;
        void Face(Vector3 a,Vector3 b,Vector3 c){
            float key=(n%12==0?0:.5f)+.45f*SeedFx(n/12);
            rest[n]=a;rest[n+1]=b;rest[n+2]=c;
            color[n++]=Tint(Color.red,key);color[n++]=Tint(Color.green,key);color[n++]=Tint(Color.blue,key);
        }
        void Wedge(Vector3 a,Vector3 b,Vector3 c){
            var mid=(a+b+c)/3;var d=Vector3.Lerp(mid,Vector3.up*1.1f,.17f);
            Face(a,b,c);Face(a,d,b);Face(b,d,c);Face(c,d,a);
        }
        for(int y=0;y<rows;y++)for(int x=0;x<cols;x++){
            int j=y*cols+x,k=y*cols+(x+1)%cols;
            Wedge(grid[j],grid[k],grid[k+cols]);Wedge(grid[j],grid[k+cols],grid[j+cols]);
        }
        for(int i=0;i<ids.Length;i++)ids[i]=i;
        iceMesh=new Mesh();iceMesh.MarkDynamic();iceMesh.vertices=rest;iceMesh.colors=color;iceMesh.triangles=ids;
        iceMat=Mat("ShatterGlass",Color.white);iceMat.mainTexture=storm.mainTexture;
        iceRoot=Show("Fissured glacier",iceMesh,iceMat);
    }
    // Only two viewer-facing plates hit the lens. All other fragments
    // follow their ballistic trajectories and settle around the character.
    static readonly int[] icePlates={83,58};
    public static int IceHits=>icePlates.Length;
    public static float IceContact(int i)=>.51f+.452f*i;
    void IceFrame(float t,Vector3 chest){
        float age=t-startFx[1],s=Max(0,age-1.37f);
        iceRoot.gameObject.SetActive(age>=0&&age<4.62f);if(age<0||age>=4.62f)return;
        if(age<1.37f)freezePoint=new Vector3(chest.x,0,0);
        float fade=SmoothStep(1,0,(s-2.56f)/.69f);
        iceMat.SetFloat("_Fracture",SmoothStep(0,1,(age-.61f)/.71f));
        iceMat.SetFloat("_Break",Clamp01(14*s));
        iceMat.SetColor("_Tint",Tint(Color.white,fade));
        for(int i=0;i<wedges;i++){
            int first=i*12;float q=SeedFx(i),edge=.05f+q*.11f;
            var pivot=(rest[first]+rest[first+1]+rest[first+2])/3;
            var outward=new Vector3(pivot.x,0,pivot.z).normalized;
            float vy=1.5f+4*SeedFx(i+195);
            float contact=(vy+Sqrt(vy*vy+28.4f*Max(0,pivot.y-edge)))/14.2f;
            float rebound=Max(0,s-contact);
            float turn=Min(s,contact)+.056f*(1-Exp(-rebound*9));
            var drift=outward*((.7f+2.84f*q)*turn+.24f*(1-Exp(-3.4f*rebound)));
            var rot=Quaternion.AngleAxis(turn*(145+480*q),Vector3.Cross(outward,Vector3.up)+Vector3.up*.42f);
            var pos=pivot+drift+freezePoint;
            pos.y=Max(edge*fade,pos.y+s*(vy-7.1f*s))+Max(0,rebound*(1.4f-7.1f*rebound));
            float grow=SmoothStep(0,1,(age-.14f*pivot.y)/.31f);
            float scale=fade*Lerp(1,.19f+.57f*q,Clamp01(s*6.7f));
            int index=System.Array.IndexOf(icePlates,i);
            if(index>=0){
                float impact=IceContact(index),u=Clamp01(s/impact);
                Vector2 screen=contactUV[index];
                var end=cam.ViewportToWorldPoint(P(screen.x,screen.y,.94f));
                pos=Vector3.Lerp(pivot+freezePoint,end,u)+Vector3.up*(.29f*Sin(PI*u));
                rot=Quaternion.Slerp(rot,Quaternion.LookRotation(outward,Vector3.up),EaseFx(.76f,1,u));
                scale=Lerp(1,.63f,u)*EaseFx(impact+.057f,impact,s);
                if(u>.1f&&u<1){
                    haze.Dot(pos,.52f,Tint(Ice,.64f*u));
                    stars.Dot(pos,.21f,Tint(Color.white,.75f*u),23*s);
                }
            }
            for(int k=0;k<12;k++){
                var v=pos+rot*(rest[first+k]-pivot)*scale;
                v.y=Max(.008f,v.y*grow);
                frozen[first+k]=v;
            }
            if(s>0){
                if(i%6==0)stars.Dot(pos,.21f*fade,Ice,t*5+q);
                lines.Line(pos,pos-.45f*outward,.015f,Tint(Ice,Exp(-6*s)));
            }
        }
        iceMesh.vertices=frozen;iceMesh.RecalculateNormals();iceMesh.RecalculateBounds();
        if(s>0)haze.Dot(freezePoint+Vector3.up-Vector3.forward,4,Tint(Ice,1.2f*Exp(-s*9)));
    }
    void Afterburn(float s,Nicholas santa){
        if(s<0||s>=5.21f){
            if(hotRocks)foreach(var tr in slag)tr.gameObject.SetActive(false);
            hotRocks=false;
            return;
        }
        hotRocks=true;
        float heat=EaseFx(5.18f,3.39f,s);
        // Let the foreground fire subside as he falls back into the crater.
        float apron=heat*(1-.69f*StepAt(s,2.35f,2.83f));
        var bed=hitPoint;bed.y=.044f;
        if(s<.63f)for(int i=0;i<92;i++){
            float a=i*2*PI/92,r=.41f+4.95f*s;
            var p=bed+RadFx(a)*r;
            lines.Line(p,bed+RadFx(a+.071f)*r,.086f,Tint(Amber,1-s/.63f));
            if(i%3==0)haze.Dot(p,.57f,Tint(Rose,.33f*(1-s/.63f)));
        }
        for(int i=0;i<103;i++){
            float a=i*2.4f,q=SeedFx(i),u=Repeat(q+s*(.65f+.8f*SeedFx(i+33)),1);
            Vector3 p=bed+RadFx(a)*(.29f+.73f*q+.24f*u);
            p.y+=u*(.71f+.67f*SeedFx(i+51));
            p.x+=.14f*u*Sin(i+3*u);
            var fire=Tint(i%3==0?Rose:Amber,apron*(1-u));
            sparks.Dot(p,.051f,fire);
            if(i<15){
                var steam=bed+RadFx(a)*(1.09f+.51f*u);
                steam.y+=.07f+1.04f*u;
                Puff(steam,.33f+.68f*u,.36f*heat*Sin(PI*u),i,0,1.56f);
                var flame=bed+RadFx(a)*(.49f+.31f*q)+Vector3.up*(.143f+.37f*u);
                Flame(bed+RadFx(a)*(.49f+.31f*q),P(.13f*Sin(i+5*s),.31f+.5f*q,.04f),.42f,.91f*apron,i);
                haze.Dot(flame,.86f,Tint(Amber,.32f*apron*(1-u)));
            }
        }
        for(int i=0;i<46;i++){
            float u=Repeat(.67f*s+SeedFx(i*39),1),a=i*2.4f;
            // Keep the smoke apron behind the actor so the blackened suit
            // stays readable once the initial impact cloud has rolled out.
            Vector3 source=i<25?bed+RadFx(a)*(.78f+.43f*SeedFx(i)):santa.Belt+P(.48f*Cos(a),.25f+.33f*Sin(a),.34f);
            source.z+=StepAt(s,.61f,1.64f)*Max(0,santa.Belt.z+.28f-source.z);
            var drift=P(.45f*u+.17f*Sin(a+4*u),u*(1.51f+.68f*SeedFx(i+12)),.26f*Sin(a));
            Puff(source+drift,.35f+.96f*u,.54f*apron*Sin(PI*u),i*.137f,0);
        }
        float spark=GateAt(s,3.24f,3.49f,3.83f,4.12f);
        if(spark>0){
            var spot=santa.Belt+P(-.26f,.28f,-.31f);
            Puff(spot,.35f,spark,2,1.3f);haze.Dot(spot,.54f,Tint(Amber,spark));
            stars.Dot(spot,.23f,Tint(Color.white,spark),13*s);
        }
        for(int i=0;i<slag.Length;i++){
            float age=s-(i==0?4.58f:1.64f+2.55f*SeedFx(i+63));
            var tr=slag[i];
            bool live=age>-.76f&&age<1.15f;
            tr.gameObject.SetActive(live);if(!live)continue;
            float bounce=Max(0,age),scale=i==0?.106f:.053f+.12f*SeedFx(i+81);
            if(i==0&&age<=0)lastChip=santa.HatTop+P(-.04f,.032f,-.126f);
            Vector3 anchor=i==0?lastChip:bed+RadFx(i*2.4f)*(1.08f+.36f*SeedFx(i));
            var axis=i==0?P(-1.67f,9.63f+5*age,0):MeteorPath(anchor,.44f)*(10.1f+2.4f*age);
            var pos=age<0?anchor-axis*age:anchor+P(bounce*(i==0?1.67f:-.76f),bounce*((i==0?1.59f:2.17f)-7.8f*bounce),-.3f*bounce);
            pos.y=Max(scale*.42f,pos.y);
            tr.SetPositionAndRotation(pos,Quaternion.Euler(age*441,i,328*age));
            tr.localScale=Vector3.one*scale*EaseFx(5.2f,4.93f,s)*EaseFx(1.15f,.79f,age);
            if(age<0&&i!=0)lines.Line(pos,pos+axis.normalized*.43f,.044f,Tint(Amber,.57f));
            if(i==0&&age>=0&&age<.28f){
                float tap=EaseFx(.28f,.02f,age);
                stars.Dot(lastChip,.34f,Tint(Amber,tap),age*7);
                for(int j=0;j<5;j++){
                    var wisp=P(Signed(21+j),.45f+.89f*SeedFx(14+j),-.14f);
                    Puff(lastChip+wisp*age,.13f+.58f*age,tap*.69f,j,0,.4f);
                }
            }
        }
    }
    void ImpactFrame(float t,Nicholas santa){
        flames=0;pCount=0;RocketSmoke();SpectacleFrame(t,santa);Encore(t,santa);
        MeteorFrame(t,santa.center);CrackerFrame(t,santa.center);
        Afterburn(t-startFx[2]-.48f,santa);IceFrame(t,santa.center);PitsFrame(t);
        if(Theme=="plaza"){
            FireworkCinder(t-startFx[0],santa);
            ParcelDebris(t);
        }
        if(winterId==31)FaultDust(WinterAct.Get(31).Local(t-winterStart));
        SubmitFire();
        if(pCount>0){
            pMesh.vertices=pPos;pMesh.SetUVs(0,pUV);pMesh.colors=pCol;
        }
        pMesh.SetIndices(pIndex,0,pCount*6,MeshTopology.Triangles,0,false);
        pMesh.bounds=new Bounds(Vector3.zero,Vector3.one*60);
    }
    public void ClearImpacts(){
        foreach(var pit in pits){pit.born=-100;pit.root.gameObject.SetActive(false);}
        landingAt=-100;crackerAt=seenStrike=-100;
        foreach(var rock in slag)rock.gameObject.SetActive(false);
        foreach(var rock in meteors)rock.gameObject.SetActive(false);
        ejecta.root.gameObject.SetActive(false);
        coal.gameObject.SetActive(false);cracker.gameObject.SetActive(false);iceRoot.gameObject.SetActive(false);
        pMesh.SetIndices(pIndex,0,0,MeshTopology.Triangles,0,false);
    }
}
}
