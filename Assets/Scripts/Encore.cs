using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Plaza {
    float landingAt=-100;
    Vector3 landingSite;
    public void JumpCrater(float t,Vector3 point){
        // Stage.Strike stamps the crater in this same physics tick.
        landingAt=t;
        point.y=.015f;
        landingSite=point;
        if(Theme=="plaza")Burst(point,Ice,58,3.47f);
    }
    // Alternate between the foreground and the sides of the stage. The
    // last two bombs land in unused lanes, including the final near miss.
    static readonly Vector2[] lavaLanes={
        new Vector2(.73f,-.61f),new Vector2(-.85f,-.46f),
        new Vector2(1.24f,.45f),new Vector2(-1.05f,1.42f),
        new Vector2(.68f,1.72f),new Vector2(-.14f,.32f)
    };
    static Vector3 LavaLanding(int wave,float size,float launch){
        var lane=lavaLanes[wave];
        int seed=FloorToInt(launch*7)%1009+wave*43;
        return P(lane.x+.086f*Signed(seed),.54f*size,lane.y+.119f*Signed(seed+13));
    }
    readonly Vector3[] ashContact=new Vector3[6];
    // Catch the near shoulder on the impact frame. The ash carries past it
    // under its own momentum while Santa dodges the next stone.
    void BlastAsh(int wave,float age,Vector3 end,Nicholas santa){
        if(age>.95f)return;
        bool final=wave==eruptionImpacts.Length-1;
        if(previous<eruptionImpacts[wave]){
            var chest=Vector3.Lerp(santa.Belt,santa.Face,.54f);
            ashContact[wave]=chest+P(.23f*Sign(end.x-chest.x),0,-.15f);
        }
        var target=ashContact[wave];
        float side=Sign(target.x-end.x);
        for(int j=0;j<(final?15:8);j++){
            float u=age-.056f*SeedFx(j+30);
            if(u<0)continue;
            float q=SeedFx(j+14),travel=Clamp01(u/.127f),drift=Max(0,u-.127f);
            var pos=Vector3.Lerp(end,target,travel);
            pos+=P(side*(.12f*Signed(j+71)*travel+(.38f+.91f*q)*drift),
                .18f*Sin(PI*travel)+drift*(.44f+SeedFx(j+49)),.21f*Signed(j+10)*travel+.42f*drift);
            float fade=EaseFx(.86f,.16f,u);
            Puff(pos,(.23f+.76f*drift+.17f*q)*(final?1.28f:1),fade*.59f,j+wave,
                .57f*(1-travel),j%3==0?.36f:.04f);
            if(u<.43f)sparks.Dot(pos+P(0,-3*drift*drift,0),.054f,Tint(Amber,fade));
        }
    }
    public static float VolcanoSoot(float t){
        float soot=0;
        for(int i=0;i<eruptionImpacts.Length;i++){
            float age=t-eruptionImpacts[i];
            soot+=StepAt(age,.074f,.168f)*(i==eruptionImpacts.Length-1?.27f:.136f);
        }
        return soot*EaseFx(Stage.EffectTime(7)-.04f,7.85f,t);
    }
    // The plume budget is shared with the meteor and firecracker. Follow-up
    // impacts originate at the moving joints, then separate from the actor.
    void Encore(float t,Nicholas santa){
        float a=t-landingAt;
        if(a>=0&&a<1.08f){
            // The initial pressure front travels along the floor. Slower jets
            // break through behind it, leaving the centre free for the actor.
            for(int j=0;j<(Theme=="plaza"?38:19);j++){
                float seed=SeedFx(j+7),wave=1-Exp(-a*(4.7f+seed));
                bool tall=j%3==0;
                var at=landingSite+RadFx(j*2.4f)*(.25f+wave*(tall?.57f+.34f*seed:1.19f+.57f*seed));
                at.y+=.082f+wave*(tall?.24f:.048f)+a*(tall?.45f+.31f*seed:.22f);
                if(tall)at.z+=wave*.29f;
                float size=.43f+wave*(.39f+.36f*seed)+.32f*a;
                Puff(at,size,EaseFx(tall?1.08f:.81f,.125f,a)*(tall?.66f:.55f),j,0,1.04f);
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
