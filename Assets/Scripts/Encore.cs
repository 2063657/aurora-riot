using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Plaza {
    float pitSlip=-100;
    Vector3 looseTile;
    bool slippedTile;
    public void JumpCrater(float t,Vector3 point){
        pitSlip=t;looseTile=point;slippedTile=false;
    }
    // The plume budget is shared with the meteor and firecracker. Follow-up
    // impacts originate at the moving joints, then separate from the actor.
    Vector3 lastFuse;
    void Encore(float t,Nicholas santa){
        float a=t-pitSlip-.755f;
        if(a>=0 && a<1.11f){
            Vector3 c=looseTile+new Vector3(.43f,0,.35f);
            if(!slippedTile){slippedTile=true;Crater(t,c,.86f);GroundHit(c,.85f);}
            for(int j=0;j<19;j++){
                var dir=RadFx(j*2.4f);
                var at=c+dir*(.25f+1.28f*(1-Exp(-a*3.5f)));
                at.y=.085f+a*(.32f+.45f*SeedFx(j+7));
                Puff(at,.39f+.61f*a,EaseFx(1.02f,.16f,a)*.54f,j,0,.92f);
            }
        }
        float rocket=t-startFx[0];
        float secondary=rocket-4.15f;
        if(secondary>=-.83f&&secondary<0){
            var fuse=santa.Belt+new Vector3(.31f,.025f,-.24f);
            lastFuse=fuse;
            float s=1+secondary;
            for(int i=0;i<38;i++){
                float angle=i*2.4f,q=Repeat(t*6+SeedFx(i),1);
                var p=fuse+CircleXY(angle)*q*(.13f+.2f*s)+Vector3.down*(q*q*.22f);
                lines.Line(p,Vector3.Lerp(p,fuse,.35f),.012f,Tint(i%3==0?Rose:Amber,1-q));
            }
            stars.Dot(fuse,.34f,Amber,8*t);
            Puff(fuse+Vector3.up*.12f,.37f,.44f,3,.45f);
        }
        if(secondary>=0&&secondary<1.23f){
            Detonate(lastFuse,secondary,false);
            for(int i=0;i<112;i++){
                float q=SeedFx(i),age=secondary-.17f*q;
                if(age<0)continue;
                float r=1-Exp(-3.77f*age);
                var dir=CircleXY(i*2.4f)*(1+.59f*SeedFx(i+4));
                var p=lastFuse+dir*r+Vector3.up*(age*(2.32f-2.11f*age));
                if(p.y<.01f)continue;
                var col=Tint(i%3==0?Rose:i%3==1?Mint:Amber,EaseFx(1.02f,.28f,age)*(.68f+.3f*Cos(31*t+i)));
                stars.Dot(p,.16f,col,i+age);
                lines.Line(p,p-dir*(.123f-.1f*r),.024f,col);
            }
        }
        float ice=t-startFx[1]-1.37f;
        if(ice>=0&&ice<4.64f){
            float strength=EaseFx(0,.35f,ice)*EaseFx(4.58f,3.54f,ice);
            // Frost spills off the beard when Santa shudders.
            for(int i=0;i<121;i++){
                float q=SeedFx(i+20),v=Repeat(ice*1.57f+.62f*i,1);
                var p=santa.Face+new Vector3((q-.5f)*(.71f+.7f*v),-.12f+v*(.45f-v*2.05f),-.23f+SeedFx(i+62)*.32f);
                if(p.y>.016f)sparks.Dot(p,(.023f+.048f*q)*strength,Tint(Color.white,(1-v)*strength));
            }
            for(int j=0;j<7;j++){
                float q=Repeat(ice*1.19f+.144f*j,1);
                var p=santa.Face+new Vector3(q*.484f,.08f*q,-.191f-.18f*q);
                Puff(p,.08f+.44f*q,Sin(q*PI)*.53f*strength,j,0,1.83f);
            }
        }
        float ash=t-startFx[2]-2.35f;
        if(ash>=0&&ash<2.95f){
            for(int i=0;i<11;i++){
                float q=Repeat(.101f*i+ash*.89f,1);
                var p=santa.Face+new Vector3(q*(.51f+.14f*Sin(8*q)),.28f+q*.63f,.02f);
                Puff(p,.14f+.43f*q,.44f*Sin(q*PI)*EaseFx(2.92f,1.54f,ash),i,.19f*(1-q));
            }
        }
        float gust=t-giftAt;
        if(gift==1&&gust>=.65f&&gust<7.27f){
            for(int j=0;j<45;j++){
                float seed=SeedFx(j);
                float u=Repeat(.618f*j+gust*(.83f+.48f*seed),1);
                float b=u*2*PI+4*gust;
                var p=new Vector3(Cos(b)*(.39f+u*1.24f),.15f+u*(2.7f+seed),Sin(b)*(.69f+u*.69f));
                Puff(p,.61f+u*.67f,.22f*Sin(PI*u)*EaseFx(7.26f,6.4f,gust),j,0,1.68f);
            }
        }
    }
}
}
