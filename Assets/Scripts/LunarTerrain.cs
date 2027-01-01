using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;

namespace Northlight {
sealed partial class Plaza {
    Brush regolith;
    Vector4 lunarLight;
    Transform basin,dustWall;
    Material funnel;
    Material basalt;
    bool openBasin;
    readonly Color chalkDust=new Color(.678f,.64f,.61f);
    // Independent, tileable density fields. Interpolating large random cells
    // gives the front distinct rolling lobes even at full screen.
    static Texture2D MoonCloudMap(){
        var rng=new System.Random(18107);
        const int n=256;
        var values=new Color[n*n];
        for(int i=0;i<values.Length;i++)values[i]=new Color((float)rng.NextDouble(),(float)rng.NextDouble(),(float)rng.NextDouble());
        Color Octave(float x,float y,int side){
            x*=side;y*=side;
            int i=(int)x,j=(int)y;
            float u=SmoothStep(0,1,x-i),v=SmoothStep(0,1,y-j);
            int row=j*n,next=((j+1)%side)*n,k=(i+1)%side;
            return Color.LerpUnclamped(Color.LerpUnclamped(values[row+i],values[row+k],u),
                Color.LerpUnclamped(values[next+i],values[next+k],u),v);
        }
        return Tex(384,384,(x,y)=>{
            var a=Octave(x,y,8)*.40f+Octave(x,y,16)*.255f+Octave(x,y,32)*.16f+
                Octave(x,y,64)*.101f+Octave(x,y,128)*.055f+Octave(x,y,256)*.029f;
            a.a=1;
            return a;
        },true);
    }
    void PrepareSurface(){
        regolith=new Brush((Texture2D)storm.mainTexture,1400,"Lunar ejecta","MoonDust");
        funnel=Mat("MoonColumn",Color.white);
        funnel.mainTexture=MoonCloudMap();
        dustWall=Quad("Rolling lunar front",funnel);
        dustWall.gameObject.SetActive(false);
        basalt=Mat("MoonBasin",Color.white);
        basalt.mainTexture=storm.mainTexture;
        var pit=Surface(132,48,(u,v)=>{
            float a=2*PI*u;
            float x=Cos(a),z=Sin(a);
            float n=PerlinNoise(7+x*v*9,5+z*v*9)-.5f;
            float r=v*(1+.095f*Sin(7*a)+.04f*Sin(13*a+2.9f)+.111f*n);
            float rim=Exp(-89*(v-.65f)*(v-.65f));
            float height=.009f-.225f*(1-StepAt(v,.23f,.667f))+
                rim*(.118f+.087f*n+.009f*Sin(a*17)+.015f*Cos(a*9))+.007f*Sin(v*98+7*n);
            return P(x*r,height,z*r);
        });
        // Normals face the sun on the upper surface.
        var normals=pit.normals;
        if(normals[132*21+21].y<0){
            for(int i=0;i<normals.Length;i++)normals[i]=-normals[i];
            pit.normals=normals;
        }
        basin=Show("Excavated rim",pit,basalt);
        basin.gameObject.SetActive(false);
    }
    void Pit(Vector3 point,float width,float depth,float heat=0){
        if(width<=.015f)return;
        openBasin=true;
        if(!basin.gameObject.activeSelf)basin.gameObject.SetActive(true);
        basin.position=point;basin.localScale=P(width,depth,width*.878f);
        basalt.SetFloat("_Heat",heat);
        for(int i=0;i<53;i++){
            float a=i*2.39996f,r=(.618f+SeedFx(i)*.216f)*width;
            var p=point+P(r*Cos(a),depth*(.049f+.041f*Signed(i+12)),.878f*r*Sin(a));
            Prop(Kit.Stone,p,width*(.014f+.056f*SeedFx(i+42)),Quaternion.Euler(11*i,35*i,17*i));
        }
    }
    void Dust(Vector3 pos,float size,float strength,int k,float squash=1){
        var ink=Color.Lerp(new Color(.22f,.219f,.234f),chalkDust,SeedFx(k+119));
        regolith.Dot(pos,size,Tint(ink,Clamp01(strength)),k*2.41f+.23f*time,squash);
    }
    // Ejecta follows free-flight arcs. Long-lived particles are large fragments,
    // and fine spray leaves the ground in a thinner fan beneath them.
    void Eject(Vector3 origin,float progress,float distance,float height,int count,int seed=0){
        if(progress<=0||progress>1)return;
        for(int j=0;j<count;j++){
            int n=j+seed;
            float v=SeedFx(n+8),life=.39f+.609f*SeedFx(n+231);
            float u=progress/life;
            if(u>=1)continue;
            float a=n*2.39996f,amp=v*.84f+.16f;
            var ray=P(Cos(a),0,Sin(a));
            var p=origin+distance*amp*u*ray+Vector3.up*(4*height*(1-u)*u*life*life);
            if(j%6==0)Prop(Kit.Stone,p,(.035f+.058f*v)*Min(1.51f,distance)*(1-u*u),SpinPart(u,n));
            else if(j%3==0)Dust(p,(.123f+.68f*u)*amp*distance,(1-u)*.84f,n,.72f);
            else sparks.Dot(p,.015f+.055f*v,Tint(Color.white,.83f*(1-u)));
        }
    }
    void Scuff(Vector3 p,float amount,float towards){
        if(amount<=.001f)return;
        for(int i=0;i<55;i++){
            float q=Repeat(time*(1.59f+.61f*SeedFx(10+i))+i*.628f,1);
            var d=P(q*towards*(.56f+.55f*SeedFx(i)),q*(1-q)*(.66f+SeedFx(5+i)),q*.51f*Signed(i));
            var at=p+d*amount;
            if(i%3==0)Dust(at,amount*(.16f+.26f*q),(1-q)*amount*.66f,i);
            else sparks.Dot(at,.03f*amount,Tint(ivorySpark,.63f*(1-q)));
        }
    }
    // The leading edge overtakes the ridge before a separate cross-current
    // catches Santa. A few fast, near-camera grains sell the depth.
    void Front(LunaBeat b,Nicholas a){
        float u=b.t,f=b.B(.018f,.197f,.717f,.94f),advance=b.E(.046f,.438f);
        if(!dustWall.gameObject.activeSelf)dustWall.gameObject.SetActive(true);
        float depth=10.9f-4.41f*advance;
        float size=NoelHeight(depth);
        dustWall.SetPositionAndRotation(NoelScreen(.5f,.5f,depth),cam.transform.rotation);
        dustWall.localScale=P(size*cam.aspect*1.036f,size*1.033f,1);
        funnel.SetFloat("_Aspect",cam.aspect);funnel.SetFloat("_Progress",u);funnel.SetFloat("_Flow",f);
        float side=b.B(.221f,.407f,.624f,.728f);
        float direction=1-2*b.E(.319f,.392f)+2*b.E(.562f,.62f);
        for(int i=0;i<417;i++){
            float depthSeed=SeedFx(197+i),v=Repeat(u*(1.84f+3.16f*SeedFx(233+i))+i*.618f,1);
            float q=2.4f*i+u*21;
            float z=Lerp(4.45f,-1.23f,depthSeed*advance);
            float x=(v-.5f)*7.28f*direction+.28f*Sin(q);
            float h=SeedFx(119+i);
            float y=.016f+(.128f+4.15f*h*h)*(.56f+.44f*Sin(v*PI))*(.362f+side);
            Vector3 point=P(x,y,z);
            float amp=f*Sin(PI*v)*(.57f+.43f*h);
            if(i%19==0)Prop(Kit.Stone,point,(.037f+.077f*depthSeed)*amp,SpinPart(3*u,i));
            else if(i%3==0){
                float length=.057f+.257f*depthSeed;
                lines.Line(point,point+P(length*direction,.066f*Sin(q),-.053f),.006f+.011f*h,Tint(chalkDust,amp*.56f));
            }
            else Dust(point,.26f+1.28f*h,(z<0?.181f:.482f)*amp,i,.59f);
        }
        for(int j=0;j<67;j++){
            float q=Repeat(u*1.84f+j*.618f,1);
            var p=P(.46f+Signed(j)*.854f,.053f+SeedFx(207+j)*q*.81f,-.49f+Signed(111+j)*.431f);
            Dust(p,.64f+q*.71f,Sin(q*PI)*b.B(.632f,.711f,.781f,.932f)*.67f,j);
        }
        foreach(var item in stock){
            if(item.aloft||item.falling)continue;
            item.velocity+=Time.deltaTime*side*(P(9.7f*direction,4.51f,-1.96f)*item.mobility);
        }
        Eject(P(-.62f,.03f,.01f),(u-.595f)/.213f,1.861f,1.34f,144);
        Eject(P(.47f,.03f,.02f),(u-.701f)/.217f,2.54f,1.07f,237);
        Eject(a.HatTop,(u-.894f)/.096f,.89f,.53f,59);
    }
    void MeteorShower(LunaBeat b){
        // Distant tracks cross the sky from a radiant above the right rim.
        // Local debris has a separate parabolic fall to actual surface points.
        float u=b.t;
        for(int j=0;j<61;j++){
            float arrival=.21f+.682f*SeedFx(321+j);
            float lifetime=.124f+.145f*SeedFx(22+j);
            float e=(u-arrival)/lifetime;
            if(e<=-1||e>.42f)continue;
            float x=Repeat(.618034f*j+.076f,1.168f)-.127f;
            float top=.282f+SeedFx(j+422)*.102f;
            float depth=9.14f+SeedFx(j+18)*10.3f;
            var dest=NoelScreen(x,top,depth);
            if(e>0){
                Flash(dest,j%3==0?Amber:Ice,(1-e/.42f)*.617f,.371f+.041f*depth);
                continue;
            }
            float energy=.378f+.613f*SeedFx(113+j);
            var src=NoelScreen(x+.35f+(.82f-x)*.39f,-.056f,depth);
            var path=src-dest;
            float f=-e,life=Clamp01((e+1)*9)*Clamp01(-e*8);
            var p=dest+path*f;
            var col=j%4==1?new Color(1,.564f,.227f):new Color(.53f,.793f,1);
            float width=.00248f*depth*energy;
            var tail=path*(.139f+.406f*energy);
            for(int k=0;k<6;k++){
                float q=1-k/6f;
                lines.Line(p+tail*(k/6f),p+tail*((k+1)/6f),width*q,Tint(col,life*q*.725f));
                lines.Line(p+tail*(k/6f),p+tail*((k+1)/6f),width*q*.389f,Tint(Color.white,life*q*q));
            }
            Flash(p,col,life*energy,width*17);
            if(energy>.71f)for(int k=1;k<=4;k++){
                float lag=Repeat(.219f*k+u*4.6f,1);
                var cinder=p+tail*(lag*.69f)+CircleXY(j*4.7f+k*2.39f)*lag*.291f;
                lines.Line(cinder,cinder+tail*.089f,width*.344f,Tint(Amber,.579f*life*(1-lag)));
            }
        }
    }

    // Retain damage in world space after the rocks and dust have landed.
    struct Scar {
        public Vector3 at;
        public float start,scale,depth,life,yaw;
    }
    readonly Scar[] scars=new Scar[16];
    int craterIndex;
    float lastSalvo=-1;
    MaterialPropertyBlock craterParams;
    static readonly int heatID=Shader.PropertyToID("_Heat");
    void ClearScars(){System.Array.Clear(scars,0,scars.Length);craterIndex=0;}
    void AgeScars(float now){
        for(int j=0;j<scars.Length;j++){
            var scar=scars[j];
            float age=now-scar.start;
            if(scar.scale==0||age<0||age>=scar.life)continue;
            float radius=scar.scale*(.28f+.72f*StepAt(age,0,.158f));
            float fade=1-StepAt(age,scar.life-1.67f,scar.life);
            var rotation=Quaternion.Euler(0,scar.yaw,0);
            var matrix=Matrix4x4.TRS(scar.at,rotation,P(radius,scar.depth*(.29f+.71f*fade),radius*.874f));
            if(craterParams==null)craterParams=new MaterialPropertyBlock();
            craterParams.SetFloat(heatID,1-StepAt(age,.053f,1.28f));
            craterParams.SetFloat("_Fade",fade);
            Graphics.DrawMesh(basin.GetComponent<MeshFilter>().sharedMesh,matrix,basalt,0,cam,0,craterParams,
                UnityEngine.Rendering.ShadowCastingMode.Off,false);
        }
    }
    static readonly Vector3[] paths={
        P(1.03f,0,2.06f),P(-1.08f,0,.981f),P(.81f,0,.047f),P(-.456f,0,-.296f)
    };
    static readonly Vector3[] clusters={
        P(-1.36f,0,3.52f),P(.29f,0,3.06f),P(1.38f,0,2.5f),P(-1.16f,0,1.55f),P(-.61f,0,.968f),
        P(.42f,0,.274f),P(1.31f,0,1.15f),P(.83f,0,2.79f),P(-1.18f,0,-.49f),P(.378f,0,-.845f),
        P(-.36f,0,.011f),P(1.14f,0,-.317f),P(-.88f,0,2.8f)
    };
    void RainImpact(int i,float at,float u,bool hit,bool heavy){
        float secs=heavy?8.73f:4.87f;
        float delta=(u-at)*secs;
        if(delta<-.87f||delta>2.42f)return;
        Vector3 ground=heavy?clusters[i]:paths[i];
        bool big=heavy&&(i==5||i==10);
        int seed=73*i+94;
        float energy=big?1.78f:heavy?.788f+.27f*SeedFx(seed):.54f+.088f*i;
        float size=(heavy?.196f:.144f)*energy;
        if(delta<0){
            float f=-delta;
            float dx=heavy?(i<6?-5.88f:6.54f):4.71f;
            Vector3 tangent=P(dx+1.8f*Signed(seed),9.51f+SeedFx(seed)*2.15f,2.38f+Signed(seed));
            Vector3 tip=ground+tangent*f+Vector3.up*(size*.65f-.63f*f*f);
            Prop(Kit.Bolide,tip,size,SpinPart(5*u,seed));
            Flash(tip,Amber,.83f,3.8f*size);
            for(int k=0;k<(big?86:23);k++){
                float w=Repeat(.618034f*k+time*3.77f,1);
                var p=tip+tangent*(.235f*w)+CircleXY(k*2.4f+u*7)*size*(.8f+SeedFx(k))*(1-w);
                Color color=Color.Lerp(new Color(1,.887f,.481f),new Color(1,.128f,.027f),w);
                lines.Line(p,p+.064f*tangent,.011f+size*.142f,Tint(color,.71f*(1-w)));
                if(k%3==0)haze.Dot(p,size*(2.16f+1.41f*w),Tint(color,.53f*(1-w)));
            }
            return;
        }
        if(hit){
            GroundHit(ground,Min(1,energy));
            scars[craterIndex++%scars.Length]=new Scar{
                at=ground+Vector3.up*.008f,scale=energy*.913f,depth=energy*.91f,start=time-delta,
                yaw=i*69f,life=heavy?9.3f:6.85f};
        }
        float flash=1-StepAt(delta,.025f,big?.356f:.181f);
        if(flash>0){
            var center=ground+Vector3.up*.217f;
            Flash(center,new Color(1,.664f,.248f),1.49f*flash,3.31f*energy);
            haze.Dot(center,4.95f*energy,Tint(Amber,.67f*flash));
        }
        Eject(ground,delta/(.88f+.433f*energy),2.08f*energy,1.73f*energy,big?322:heavy?118:82,seed);
        // A pressure skirt sweeps out across the floor below the spray.
        for(int k=0;k<(big?92:42);k++){
            float phi=2.39996f*k;
            float r=SeedFx(seed+k),p=delta/(.737f+1.647f*r);
            if(p>=1)continue;
            var dir=P(Cos(phi),0,Sin(phi));
            float height=k%3==0?.188f:.56f+1.64f*r;
            var loc=ground+dir*(.067f+(.55f+.91f*r)*Sqrt(p)*energy)
                +Vector3.up*(.063f+height*energy*4*p*(1-p));
            Dust(loc,energy*(.164f+(1.174f+.61f*r)*Sqrt(p)),(.51f+.36f*r)*(1-p),seed+k,.88f);
        }
        if(delta>.79f)return;
        for(int k=0;k<(big?126:51);k++){
            float speed=SeedFx(seed+k+37),p=delta/(.267f+.521f*speed);
            if(p>=1)continue;
            var way=CircleXY(PI*SeedFx(seed+k+175));
            way.z=Signed(seed+31+k);
            var dir=way*(speed*energy*(big?2.78f:2.36f));
            Vector3 tip=ground+Vector3.up*.056f+dir*p+Vector3.up*(.91f*energy*p*(1-p));
            lines.Line(tip,tip-dir*Min(.17f,p),.012f+.013f*energy,Tint(k%4==0?Color.white:Amber,1-p));
            sparks.Dot(tip,.063f,Tint(Amber,1-p));
        }
    }
    void Bolide(LunaBeat b,Nicholas santa){
        float u=b.t;
        for(int j=0;j<Stage.Salvo.Length;j++){
            float at=Stage.Salvo[j];
            RainImpact(j,at,u,lastSalvo<at&&u>=at,true);
        }
        lastSalvo=u;
        float singe=b.B(.318f,.417f,.853f,.971f);
        for(int j=0;j<42&&singe>0;j++){
            float f=Repeat(u*4.14f+.618f*j,1);
            var p=santa.Belt+P(Signed(j)*.386f+.21f*f,.38f+f*1.44f,.281f*Signed(j+42));
            Dust(p,.16f+.47f*f,singe*(1-f)*.74f,j);
        }
        if(u>.744f&&u<.895f){
            float d=1-b.R(.744f,.895f);
            Prop(Kit.Stone,santa.HatTop+P(.53f*d,3.38f*d+.042f,0),.109f,SpinPart(u,41));
        }
        Eject(santa.HatTop,(u-.895f)/.105f,.64f,.42f,42);
    }
}
}
