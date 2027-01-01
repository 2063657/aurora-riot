using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Plaza {
    Transform balloonRig;
    readonly Transform[] balloons=new Transform[12];
    void BuildBalloons(){
        balloonRig=Sprig("Helium parade",festivities);
        var foil=Mat("NoelFoil",Color.white);
        BuildPaper();
        for(int i=0;i<balloons.Length;i++){
            var m=new Mould();
            var tint=Tint(joyPalette[(i+1)%6],.82f);
            if(i>=6){
                switch(i){
                case 6: // Peppermint crook, with alternating sugar bands.
                    for(int j=0;j<24;j++){
                        int k=j;
                        m.work.Pipe(4,.069f,k%2==0?Mould.red:Mould.ivory,v=>{
                            float u=(k+v)/24;
                            if(u<.625f)return P(-.157f,u-.38f,0);
                            float a=(u-.625f)*PI/.375f;
                            return P(-.157f*Cos(a),.245f+.157f*Sin(a),0);
                        });
                    }break;
                case 7:
                    m.Lathe(Mould.gold,0,.023f,0,.34f,.147f,.41f);
                    m.Disk(Mould.yellow,0,-.174f,0,.365f,.057f);
                    m.Bead(Mould.black,0,-.221f,0,.076f);
                    m.Bead(Mould.red,0,.29f,0,.122f);break;
                case 8:
                    m.Star(0,0,0,.396f);m.Bead(Mould.red,0,0,-.063f,.116f);break;
                case 9:
                    for(int j=0;j<17;j++){
                        var p=CircleXY(j*PI*2/17)*.247f;
                        m.Bead(j%3==0?Mould.red:Mould.holly,p.x,p.y,0,.11f);
                    }
                    m.Star(0,.247f,-.114f,.116f);break;
                case 10:
                    m.Bead(Mould.ivory,0,0,0,.255f);
                    for(int j=0;j<6;j++){
                        var p=CircleXY(PI*j/3)*.231f;
                        m.Bead(Mould.red,p.x,p.y,-.063f,.088f);
                    }
                    m.Star(0,0,-.26f,.142f);break;
                default:
                    for(int j=0;j<6;j++){
                        var p=CircleXY(PI*j/3);
                        m.work.Pipe(3,.042f,Ice,u=>p*u*.354f);
                        m.Bead(Mould.ivory,p.x*.311f,p.y*.311f,0,.067f);
                    }
                    m.Bead(Mould.gold,0,0,0,.095f);break;
                }
            }else if(i%3==0){
                for(int k=0;k<3;k++){
                    float r=.32f-k*.061f;
                    m.Lathe(Mould.holly,0,.174f*k-.13f,0,r,.049f,.32f);
                    for(int j=0;j<6;j++){
                        var pos=RadFx(j*PI/3)*r*.83f;
                        m.Bead(j%2==0?Mould.red:Mould.gold,pos.x,.174f*k-.23f,pos.z,.047f);
                    }
                }
                m.Star(0,.405f,0,.118f);
            }else if(i%3==1){
                m.Oval(tint,0,0,0,.269f,.336f,.25f);
                m.Star(0,.017f,-.24f,.146f);
                m.Disk(Mould.gold,0,-.317f,0,.048f,.068f);
            }else{
                m.Bead(Mould.ivory,0,-.129f,0,.234f);m.Bead(Mould.ivory,0,.184f,0,.18f);
                m.Disk(Mould.red,0,.052f,0,.184f,.076f);
                m.Disk(Mould.black,0,.331f,0,.213f,.044f);m.Disk(Mould.black,0,.392f,0,.132f,.145f);
                for(int s=-1;s<=1;s+=2)m.Bead(Mould.black,s*.063f,.219f,-.157f,.022f);
                m.Lathe(Mould.yellow,0,.156f,-.208f,.011f,.044f,.15f,2);
            }
            if(i<6)m.work.Pipe(21,.007f,Mould.gold,u=>P(.048f*Sin(u*8),-.31f-.64f*u,0));
            balloons[i]=m.Attach(balloonRig,foil,"Balloon ornament");
        }
    }
    // Each small sheet has a physical front, back and slight permanent fold.
    // Evaluate drag analytically so a missed frame never resets a burst.
    const int sheets=720;
    int paperSeed;
    Mesh paper;
    readonly Vector3[] sheetVerts=new Vector3[sheets*6],sheetNormals=new Vector3[sheets*6];
    readonly int[] sheetFaces=new int[sheets*12];
    void BuildPaper(){
        paper=new Mesh{name="Cut paper and foil"};paper.MarkDynamic();
        var colors=new Color32[sheets*6];
        Color[] palette={new Color(1,.14f,.19f),new Color(1,.67f,.07f),new Color(.23f,.92f,1),
            new Color(1,.29f,.72f),new Color(.29f,1,.56f),new Color(.68f,.41f,1),Color.white};
        int[] pattern={0,1,2,2,1,3,2,3,4,4,3,5};
        for(int i=0;i<sheets;i++){
            var c=Tint(palette[i%7],i%4==0?.95f:.25f);
            for(int k=0;k<6;k++)colors[i*6+k]=c;
            for(int k=0;k<12;k++)sheetFaces[i*12+k]=6*i+pattern[k];
        }
        paper.vertices=sheetVerts;paper.colors32=colors;
        paper.bounds=new Bounds(Vector3.zero,Vector3.one*52);
        Show("Confetti cannons",paper,Mat("NoelFoil",Color.white),balloonRig);
    }
    void ScatterPaper(float t){
        int count=0;
        for(int i=0;i<sheets;i++){
            int k=i/180,seed=paperSeed+13*i;
            float a=t-(k==0?.86f:k==1?2.04f:k==2?4.42f:6.31f)-.24f*SeedFx(seed);
            if(a<=0||a>4.1f)continue;
            float s=i%2==0?1:-1,q=SeedFx(seed+1),phase=SeedFx(seed+2)*PI*2;
            float depth=4.21f+5.42f*SeedFx(seed+3),h=NoelHeight(depth);
            float spread=1-Exp(-a*(1.8f+q));
            float x=.5f+s*(.518f-spread*(.054f+.83f*SeedFx(seed+4)))+.041f*Sin(a*4.13f+phase)*spread;
            float y=.81f-(.57f+.88f*SeedFx(seed+5))*spread+a*(.24f+.29f*q)+.021f*Sin(a*5+phase);
            if(y>1.02f||y<-.02f)continue;
            float size=(.0027f+.0036f*SeedFx(seed+6))*h*EaseFx(8.98f,8.39f,t)*EaseFx(4.08f,3.34f,a);
            if(depth<6&&Abs(x-.5f)<.16f&&y>.31f&&y<.66f)size*=.38f;
            var p=NoelScreen(x,y,depth);
            var rot=Quaternion.Euler(80*Sin(a*(4+q*5)+phase),a*(140+443*SeedFx(seed+8)),phase*57+s*a*(70+141*q));
            var right=rot*Vector3.right*size;var up=rot*Vector3.up*(size*(.54f+.85f*SeedFx(seed+9)));
            var face=rot*Vector3.back;
            for(int j=0;j<6;j++){
                int offset=j/2-1;
                int v=count*6+j;
                sheetVerts[v]=p+right*offset+up*(j%2==0?-1:1)+face*(size*.24f*Abs(offset));
                sheetNormals[v]=(face-rot*Vector3.right*(.33f*offset)).normalized;
            }
            count++;
        }
        paper.vertices=sheetVerts;paper.normals=sheetNormals;
        paper.SetIndices(sheetFaces,0,count*12,MeshTopology.Triangles,0,false);
    }
    void Finale(float t){
        for(int i=0;i<balloons.Length;i++){
            int n=(i*5+paperSeed)%balloons.Length;
            int side=n%2==0?-1:1;
            float phase=SeedFx(i+paperSeed)*6.28f;
            float age=t-1.29f-.394f*n-.26f*SeedFx(i+paperSeed+98);
            float u=Clamp01(age/(2.27f+.89f*SeedFx(i+paperSeed+71)));
            var tr=balloons[i];tr.gameObject.SetActive(u>0&&u<1);
            if(u<=0||u>=1)continue;
            float depth=8.4f+1.53f*Cos(phase+u*3);
            float y=i<6?.736f-.72f*u:.025f+.86f*Pow(u,1.31f);
            var pos=NoelScreen(.5f+side*(.324f+.084f*Sin(phase+age*2.7f)),y,depth);
            tr.SetPositionAndRotation(pos,Quaternion.Euler(13*Sin(age*4),32*Sin(3*t+i),(i>=6?144*Sin(phase)*u:0)+12*Sin(age*4+i)));
            tr.localScale=Vector3.one*((.67f+.22f*Sin(i))*GateAt(u,0,.13f,.83f,1)*EaseFx(8.97f,8.48f,t));
        }
        ScatterPaper(t);
        float flash=0;
        for(int i=0;i<3;i++){
            float age=t-(i==0?6.57f:i==1?7.16f:7.65f);
            if(age<-.71f||age>2.31f)continue;
            float strength=EaseFx(8.99f,8.27f,t);
            var core=NoelScreen(i==0?.239f:i==1?.762f:.53f,i==2?.294f:.338f,12);
            var ink=i==0?Rose:i==1?Ice:Amber;
            if(age<0){
                var basePt=NoelScreen(i==0?.063f:.941f,.739f,12);
                var p=Vector3.Lerp(basePt,core,1-age*age/.5041f);
                for(int j=1;j<25;j++){
                    float q=age-.009f*j;
                    var next=Vector3.Lerp(basePt,core,1-q*q/.5041f);
                    lines.Line(p,next,.042f,Tint(Amber,1-j/25f));
                    sparks.Dot(p,.093f,Tint(ivorySpark,1-j/25f));p=next;
                }
                continue;
            }
            flash+=Exp(-age*5.7f);
            haze.Dot(core,5,Tint(ink,(.61f*Exp(-age*6)+.16f)*strength));
            for(int j=0;j<144;j++){
                var dir=CircleXY(j*2.39996f)*(1.03f+SeedFx(j+91)*1.04f);
                float burn=EaseFx(1.32f+SeedFx(j)*.76f,.57f,age)*strength;
                if(burn<=.001f)continue;
                Vector3 Tip(float u)=>core+dir*(1-Exp(-3.9f*u))-Vector3.up*(.78f*u*u)+P(.14f*u,0,.41f*Sin(j));
                var p=Tip(age);
                var c=Tint(Color.Lerp(ink,ivorySpark,.52f+.37f*Sin(14*age+j)),burn);
                lines.Line(p,Tip(Max(0,age-.092f)),.024f,c);
                sparks.Dot(p,.081f,c);
                if(j%3==0)stars.Dot(p,.141f,c,j);
            }
        }
        Shader.SetGlobalVector("_Salvo",new Vector4(t,flash,GateAt(t,.23f,1.43f,8.12f,8.97f),0));
    }
    void RocketSmoke(){
        if(celebrationTier<2)return;
        float t=time-celebrationStart-(celebrationTier==3?.75f:0);
        for(int i=0;i<3;i++){
            float a=t-(i==0?6.57f:i==1?7.16f:7.65f);
            if(a<=0)continue;
            var at=NoelScreen(i==0?.239f:i==1?.762f:.53f,i==2?.294f:.338f,12);
            for(int j=0;j<9;j++){
                var p=at+CircleXY(j*2.4f)*(1-Exp(-3*a))+P(.29f*a,.35f*a,.24f);
                Puff(p,.65f+.84f*a,.24f*GateAt(a,0,.19f,.52f,1.66f)*EaseFx(8.99f,8.4f,t),j,0,.98f);
            }
        }
    }
}
}
