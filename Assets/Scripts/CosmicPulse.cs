using UnityEngine;
using static UnityEngine.Mathf;
using static Northlight.Art;
namespace Northlight {
sealed partial class Nicholas {
    void PulsePose(int id,float t,ref float w,ref Vector3 p,ref Quaternion q,ref Vector3 spine,
                   ref Vector3 head,ref Vector3 hips,ref Limbs l,ref Limbs r,ref float fluff){
        float E(float a,float b)=>Ease(t,a,b);
        float B(float a,float b,float c,float d)=>Beat(t,a,b,c,d);
        float ArcY(float a,float b){float u=InverseLerp(a,b,t);return 4*u*(1-u);}
        // Look back, scramble for a foothold, then hold the silhouette
        // through the short silence before the first pressure front.
        float look=B(.08f,.79f,1.06f,1.40f);
        float brace=B(1.07f,1.44f,1.86f,1.98f);
        float first=ArcY(1.87f,2.98f),second=ArcY(3.78f,4.61f);
        float hit=B(1.855f,1.952f,2.045f,2.29f);
        float recoil=B(3.75f,3.84f,3.93f,4.13f);
        float flying=first+second,windup=B(.69f,.99f,1.19f,1.43f);
        float turn=E(2.13f,2.88f),flip=E(3.82f,4.54f);
        float fall=B(2.81f,2.98f,3.32f,3.78f)+B(4.49f,4.61f,5.57f,6.22f);
        float bounce=ArcY(2.98f,3.24f)+ArcY(4.61f,4.92f);
        float dizzy=B(4.79f,5.04f,6.12f,6.52f);
        float slump=B(4.72f,4.98f,5.32f,5.87f);
        float flail=Sin(18*t)*flying;
        float wobble=Sin(10*t)*dizzy;
        float kick=B(3.11f,3.42f,3.55f,3.76f);
        float duck=.25f*brace+.48f*fall+.14f*ArcY(5.57f,6.16f);
        float skid=E(1.87f,2.30f)-E(3.78f,4.46f);
        float drift=E(4.35f,4.83f)-E(5.72f,6.49f);
        p+=V(-.19f*look-.29f*skid+.32f*drift+.1f*flail+.081f*wobble,
             first*1.01f+second*1.35f-duck+.21f*bounce,
             .12f*look-1.31f*skid-.64f*first+.71f*second);
        q=Quaternion.Euler(-22*hit+19*recoil,153*look+360*turn,-37*first-360*flip+10*wobble+13*slump);
        spine=V(22*look-27*brace+19*flying+26*fall-36*bounce-22*kick-36*hit-32*slump,9*wobble,10*flail);
        head=V(19*look+21*brace-26*fall+17*bounce+30*kick+27*hit-19*slump,24*Sin(9*t)*dizzy,19*wobble+16*flail);
        hips.z=9*wobble;
        float scramble=Sin(22*t)*windup;
        l.foot+=V(-.08f*fall,duck+.28f*flying+.16f*Max(0,flail)+.092f*Max(0,scramble),-.53f*fall-.36f*flying-.16f*hit);
        r.foot+=V(.086f*fall,duck+.24f*flying+.19f*Max(0,-flail)+.092f*Max(0,-scramble),-.49f*fall+.19f*flying);
        l.toe.x=r.toe.x=42*fall;
        float lift=.29f+.48f*look+.64f*brace+.57f*flying+.50f*kick-.31f*fall;
        l.palm=V(-.68f+.29f*brace-.184f*flying,lift+.25f*flail+.105f*wobble,-.24f-.41f*brace-.18f*fall+.41f*hit);
        r.palm=V(.65f-.27f*brace+.15f*flying,lift-.26f*flail,-.24f-.37f*brace-.17f*fall+.4f*hit);
        r.palm=Vector3.Lerp(r.palm,V(.26f+.045f*Sin(t*17),1.03f-.21f*slump,-.32f),dizzy);
        fluff=27*flail-33*brace+18*wobble+48*hit-39*recoil;
        Feel(look+flying+kick,brace+bounce+hit,0,fall,dizzy);
    }
}

sealed partial class Plaza {
    static readonly Vector3 nucleus=new Vector3(0,2.77f,1.69f);
    public float PulseAge=>spectacle==11?time-began:-1;
    public Vector3 PulseOrigin=>cam.WorldToViewportPoint(nucleus);
    // Propagate through the square in metres. Apply one impulse on crossing
    // each wave front; the regular floor solver owns the bounce and friction.
    // The early portion of each wave is fast enough to knock over
    // a moving present in a single frame. Lock its contact time at launch.
    float[] shockTimes;
    void StarFront(int n,float age,Color hue){
        // A rolling bank of snow on the actual floor, rising into spray.
        // The shell meets the ground only after passing the performer's head.
        float distance=age*9.92f;
        float reach=Sqrt(Max(0,distance*distance-nucleus.y*nucleus.y));
        float front=GateAt(age,.277f,.319f,.619f,.883f);
        if(front>0){
            for(int j=0;j<118;j++){
                float a=(j+.13f*n)*2*PI/118;
                float seed=SeedFx(j+82);
                var normal=RadFx(a);
                var foot=P(0,.044f,nucleus.z)+normal*reach;
                if(foot.z< -4.7f)continue;
                float lift=.21f+.38f*seed+.19f*Sin(19*a+7*age);
                var tip=foot-normal*(.26f+.31f*seed)+Vector3.up*lift;
                lines.Line(foot,tip,.044f+.06f*seed,Tint(hue,front*(.13f+.25f*seed)));
                haze.Dot(foot,.79f+.47f*seed,Tint(hue,.32f*front));
                haze.Dot(tip,.36f+.66f*seed,Tint(Color.white,.144f*front));
                if((j&3)==0)stars.Dot(foot,.34f,Tint(Color.white,front));
            }
        }
        // Rays emerge behind the character and streak past either side of
        // the lens. Their depth and apparent speed change with perspective.
        for(int j=0;j<184;j++){
            float seed=SeedFx(j+187);
            float phase=age-.071f*SeedFx(j+14);
            float u=phase*(.98f+.64f*seed);
            if(u<=0||u>=1)continue;
            float az=j*2.4f+n;
            float speed=7.4f+3.2f*seed;
            var dir=P(.49f*Cos(az),.76f*Sin(az)-.19f,-1f);
            var head=nucleus+dir*(speed*u);
            if(head.z< -5.22f||head.y<.02f)continue;
            float energy=GateAt(u,0,.10f,.55f,.78f);
            if(energy==0)continue;
            var tail=head-dir*(.11f+.84f*seed)*energy;
            lines.Line(tail,head,(.005f+.01f*seed),Tint(hue,.8f*energy));
            sparks.Dot(head,.023f+.037f*seed,Tint(Color.white,.93f*energy));
            if(j%7==0)stars.Dot(head,.195f,Tint(hue,energy),az);
        }
    }
    float PulseFrame(float t,Nicholas santa){
        float charge=GateAt(t,0,1.41f,1.59f,1.83f);
        float recoil=GateAt(t,2.83f,3.45f,3.6f,3.89f);
        float lit=charge+.8f*recoil;
        float blast=GateAt(t,1.56f,1.64f,1.78f,2.64f)+GateAt(t,3.54f,3.62f,3.71f,4.54f);
        for(int n=0;n<2;n++){
            float a=n==0?1.61f:3.59f;
            float speed=n==0?1:1.5f;
            float age=(t-a)*speed;
            Color hue=n==0?Ice:new Color(.97f,.34f,.91f);
            if(age<0||age>1.47f)continue;
            if(previous<a||shockTimes==null||shockTimes.Length!=stock.Length){
                Burst(nucleus,hue,58,3.84f);
                if(shockTimes==null||shockTimes.Length!=stock.Length)shockTimes=new float[stock.Length];
                for(int i=0;i<stock.Length;i++)shockTimes[i]=a+(stock[i].model.position-nucleus).magnitude/(9.92f*speed);
            }
            for(int i=0;i<stock.Length;i++){
                var prop=stock[i];if(prop.missing)continue;
                float hit=shockTimes[i];
                if(previous>=hit||t<hit||prop.falling)continue;
                var away=prop.offset-nucleus;away.y=0;
                prop.velocity+=(away.normalized*(n==0?2.29f:-1.78f)+Vector3.up*(4.15f+1.52f*SeedFx(i+73*n)))*prop.mobility;
                Burst(prop.model.position+Vector3.up*.05f,hue,6,.99f);
            }
            StarFront(n,age,hue);
            for(int j=0;j<225;j++){
                float f=SeedFx(j+193),u=age-.27f-.22f*f;
                if(u<=0||u>.72f)continue;
                Vector3 p=RadFx(j*2.4f)*(1.9f*f+u*(2+2*f))+P(0,.03f+u*(.81f+SeedFx(j+331)*4-6*u),.74f);
                if(p.y<0||p.z<-4.3f)continue;
                sparks.Dot(p,.032f+.052f*f,Tint(Color.white,1-u/.72f));
                if(j%5==0)haze.Dot(p,.46f+u,Tint(hue,.42f*(1-u/.72f)));
            }
        }
        if(lit>0){
            var hue=charge>0?Ice:Lilac;
            float a0=charge>0?1.61f:3.59f;
            float implode=StepAt(t,a0-.29f,a0-.12f);
            float gather=lit*(1-implode);
            if(implode>0)haze.Dot(nucleus,.48f,Tint(hue,lit*implode*.41f));
            for(int k=0;k<176&&gather>0;k++){
                float u=Repeat(t*(.63f+.59f*SeedFx(k))+SeedFx(k+271),1);
                float a=k*2.4f+1.62f*u*u;
                Vector3 dir=P(Sin(a),Cos(a),Signed(k+39)*.48f);
                Vector3 p=nucleus+dir*(.19f+3.3f*(1-u)*(1-u));
                lines.Line(p,p+dir*(.04f+.34f*u),.009f+.015f*u,Tint(hue,gather*Sin(u*PI)));
                if(k%4==0)stars.Dot(p,.108f,Tint(Color.white,gather*Sin(u*PI)),a);
            }
        }
        if(previous<1.82f&&t>=1.82f||previous<3.8f&&t>=3.8f)fright=1;
        if(previous<2.98f&&t>=2.98f||previous<4.61f&&t>=4.61f){
            var p=santa.center;p.y=.08f;
            GroundHit(p,.93f);Landing(time);Burst(p,Ice,62,1.98f);
        }
        float landing=t<4.59f?t-2.98f:t-4.61f;
        if(landing>=0&&landing<.66f){
            var seat=P(t<4.59f?-.29f:.32f,.028f,t<4.59f?-1.31f:0);
            for(int j=0;j<90;j++){
                var f=SeedFx(743+j);
                float height=landing*(.72f+3.21f*f-7.5f*landing);
                var p=seat+RadFx(j*2.4f)*(.17f+(1.24f+f*2.1f)*landing)+Vector3.up*Max(0,height);
                if(height>0)sparks.Dot(p,.034f+.045f*f,Tint(Color.white,1-landing));
                if(j%3==0)haze.Dot(p,.44f+landing,Tint(Color.white,.29f*GateAt(landing,0,.044f,.16f,.62f)));
            }
        }
        float dizzy=GateAt(t,4.83f,5.04f,5.79f,6.33f);
        if(dizzy>0)for(int k=0;k<6;k++){
            float a=5*t+k*PI/3;
            var p=santa.HatTop+P(.43f*Sin(a),.14f+.09f*Cos(a),.35f*Cos(a));
            stars.Dot(p,.213f,Tint(Amber,dizzy),2*a);
        }
        return .54f*lit+blast;
    }
}
}
