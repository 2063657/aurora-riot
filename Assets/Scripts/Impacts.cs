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
        public float born=-100, power;
    }
    readonly Imprint[] pits=new Imprint[4];
    int nextPit;
    static float SeedFx(int n)=>Repeat(Sin(n*33.95f+15.21f)*9751.5f,1);
    static Vector3 RadFx(float a)=>new Vector3(Cos(a),0,Sin(a));
    Mesh BrokenPavement(){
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
            // Only the flying chips break the ground plane. Keep the cracked
            // lip shallow even under the toes of a crouching character.
            rim[i]=edge[i]*1.2f+Vector3.up*(.003f+.009f*SeedFx(78+i));
        }
        for(int i=0;i<n;i++){
            int j=(i+1)%n;var a=edge[i];var b=edge[j];var c=rim[i];var d=rim[j];
            var light=.29f+SeedFx(220+i)*.54f;
            Tri(Vector3.zero,a,b,dark,.11f*light);
            Tri(a,b,d,Color.Lerp(dark,rock,.22f*light),.43f*light);
            Tri(d,c,a,Color.Lerp(dark,rock,.61f*light),.59f*light);
            var h=Vector3.up*.003f;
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
    public void Crater(float t,Vector3 where,float strength){
        var pit=pits[nextPit++%pits.Length];
        pit.born=t;pit.power=strength;where.y=.003f;
        pit.root.position=where;pit.root.rotation=Quaternion.Euler(0,nextPit*137.5f,0);
    }
    void PitsFrame(float t){
        foreach(var pit in pits){
            float a=t-pit.born;
            bool active=a>=0&&a<3.5f;
            pit.root.gameObject.SetActive(active);if(!active)continue;
            float s=pit.power,d=.16f+.77f*s;
            float fade=SmoothStep(1,0,(a-1.32f)/2.18f);
            float r=d*(.58f+.42f*SmoothStep(0,1,a/.12f));
            pit.root.localScale=new Vector3(r,(.73f+.31f*Exp(-a*7))*Min(s,1)*fade,r);
            pit.mat.SetFloat("_Heavy",SmoothStep(0,1,InverseLerp(.86f,1.25f,s)));
            pit.mat.SetFloat("_Heat",Min(1,s)*Exp(-1.36f*a));
            pit.mat.SetFloat("_Elapsed",a);
            pit.mat.SetColor("_Tint",Tint(Color.white,fade));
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
    }

    // One indexed sheet of soft puffs with independent heat and turbulence phases.
    const int pMax=64;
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
        Show("Hot smoke",pMesh,m);
    }
    Transform coal,cracker;
    float crackerAt=-100,seenStrike=-100;
    Vector3 hitPoint,crackerPoint,freezePoint;
    public void Firecracker(float t){crackerAt=t;}
    void SetupImpacts(){
        var footprint=BrokenPavement();
        for(int i=0;i<pits.Length;i++){
            var mat=Mat("ImpactSlab",Color.white);mat.mainTexture=storm.mainTexture;
            pits[i]=new Imprint{mat=mat,root=Show("Split cobblestones",footprint,mat)};
        }
        AshSetup();IceSetup();
        var iron=Metal(new Color(.046f,.042f,.064f),.95f);
        var brass=Metal(new Color(1,.46f,.095f),.85f);
        var ballMesh=Surface(42,30,(u,v)=>new Vector3(Cos(2*PI*u)*Sin(PI*v),-Cos(PI*v),Sin(2*PI*u)*Sin(PI*v))*.5f);
        var crust=Mat("CoalCrust",Color.white);crust.mainTexture=storm.mainTexture;
        coal=Show("Coal comet",ballMesh,crust);
        Mesh Drum(float radius,float lo,float hi)=>Surface(30,5,(u,v)=>RadFx(2*PI*u)*radius*Min(1,Max(0,Min(v,1-v)*7))+Vector3.up*Lerp(lo,hi,v));
        Show("Fuse collar",Drum(.145f,.449f,.62f),brass,coal);
        Show("Socket",Drum(.119f,.5f,.68f),iron,coal);
        Show("Braided fuse",Surface(10,15,(u,v)=>FusePt(v)+RadFx(2*PI*u)*.022f),brass,coal);
        for(int k=0;k<2;k++){
            float y=(k==0?-1:1)*.071f;
            Show("Copper seam",Surface(32,5,(u,v)=>RadFx(u*PI*2)*.499f+Vector3.up*(y+.022f*v)),brass,coal);
        }
        for(int j=0;j<10;j++){
            var rivet=Show("Stud",ballMesh,brass,coal);
            rivet.localPosition=RadFx(j*PI/5)*.496f;rivet.localScale=Vector3.one*.041f;
        }
        cracker=Show("Carmine cracker",Drum(.11f,-.24f,.24f),Metal(new Color(.92f,.034f,.04f),.3f));
        for(int k=-1;k<2;k++){
            float h=k*.17f;
            Show("Foil",Drum(.116f,h-.027f,h+.027f),brass,cracker);
        }
        ClearImpacts();
    }
    static Vector3 FusePt(float v)=>new Vector3(.14f*v*v,.61f+.23f*v,.015f*Sin(v*PI));
    void Detonate(Vector3 p,float s,bool giant){
        float d=giant?1f:.48f;
        float age=giant?s:s*2.4f;
        if(age>2.78f)return;
        float flash=Exp(-age*9);
        haze.Dot(p-Vector3.forward*.46f,d*4.25f,Tint(Amber,flash*.78f));
        stars.Dot(p-Vector3.forward*.55f,d*3.4f,Tint(Color.white,flash*.56f),.67f);
        for(int i=0;i<(giant?32:16);i++){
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
            float alpha=SmoothStep(1,0,(u-.24f-q*.44f)/1.49f);
            float burn=Exp(-u*(3.8f+4*q));
            Puff(loc,d*(.38f+(.61f+.71f*q)*flow+.36f*u),alpha*(giant?.66f:.89f),q*7,burn,giant?0:.54f);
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
    void BombFrame(float t,Vector3 chest){
        const float travel=.48f;
        var s=t-startFx[2]-travel;
        coal.gameObject.SetActive(s<0);
        if(s<0){
            hitPoint=new Vector3(chest.x,1.06f,-.42f);
            float u=Clamp01(1+s/travel);
            Vector3 bearing=new Vector3(3.45f,6.24f,10.4f);
            var p=hitPoint+bearing*(1-u);
            coal.position=p;
            coal.rotation=Quaternion.Euler(10,0,-23-16*Sin(u*7));
            coal.localScale=Vector3.one*(.78f*(1.15f+.51f*u));
            var tip=coal.TransformPoint(FusePt(1));
            stars.Dot(tip,.96f,Color.white,5*t);haze.Dot(tip,.84f,Amber);
            for(int j=0;j<130;j++){
                float a=j*2.4f,q=Repeat(.618f*j+t*3,1);
                var v=new Vector3(Cos(a),Sin(a),Sin(j*4));
                if(j<32)sparks.Dot(tip+v*.53f*q,.066f,Tint(Amber,1-q));
                var at=p+bearing*(q*.68f)+v*(.69f-.49f*q);
                lines.Line(at,at+bearing*.132f,.047f,Tint(j%3==0?Rose:Amber,(1-q)*.86f));
                haze.Dot(at,.67f,Tint(Rose,.27f*(1-q)));
                if(j<24)Puff(at,.96f+.41f*q,1-q,j,.96f-q);
            }
        }else if(s<2.8f){
            if(seenStrike!=startFx[2]){Crater(t,hitPoint,1.55f);seenStrike=startFx[2];}
            Detonate(hitPoint,s,true);
        }
        s=t-crackerAt-.22f;
        cracker.gameObject.SetActive(s<0);
        if(s<0){
            crackerPoint=new Vector3(chest.x,1.22f,-.61f);
            cracker.position=crackerPoint+new Vector3(-1.46f,.65f,-.53f)*(-s/.22f);
            cracker.rotation=Quaternion.Euler(8,0,-73+667*s);
            stars.Dot(cracker.position-cracker.up*.28f,.48f,Amber,t*5);
        }else if(s<1.2f)Detonate(crackerPoint,s,false);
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
            float scale=fade*Lerp(1,.12f+.47f*q,Clamp01(s*6.7f));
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
    void ImpactFrame(float t,Nicholas santa){
        pCount=0;Encore(t,santa);BombFrame(t,santa.center);IceFrame(t,santa.center);PitsFrame(t);
        if(pCount>0){
            pMesh.vertices=pPos;pMesh.SetUVs(0,pUV);pMesh.colors=pCol;
        }
        pMesh.SetIndices(pIndex,0,pCount*6,MeshTopology.Triangles,0,false);
        pMesh.bounds=new Bounds(Vector3.zero,Vector3.one*60);
    }
    public void ClearImpacts(){
        foreach(var pit in pits){pit.born=-100;pit.root.gameObject.SetActive(false);}
        pitSlip=-100;crackerAt=seenStrike=-100;
        coal.gameObject.SetActive(false);cracker.gameObject.SetActive(false);iceRoot.gameObject.SetActive(false);
        pMesh.SetIndices(pIndex,0,0,MeshTopology.Triangles,0,false);
    }
}
}
