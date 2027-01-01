// Coordinates below are relative to the uncropped, camera-mounted plate.
float _StationAlert;
float4 _MoonState; // grid failure, city lights, camera crest, solar curtain
#include "MoonGlobe.cginc"
float _UmbraPhase;
float3 beacons(float2 p,float t){
    float2 tex=p*27.,tile=floor(tex);
    float phase=lunaRand(tile);
    float2 offsetFromStar=frac(tex)-.16-.68*float2(lunaRand(tile+13.),lunaRand(tile-59.));
    float flare=pow(saturate(.5+.5*sin(t*(1.+phase*1.7)+phase*85.)),6.);
    float d=length(offsetFromStar);
    float axes=min(abs(offsetFromStar.x),abs(offsetFromStar.y));
    float shape=1.2*exp2(-d*d*2400.)+.24*exp2(-d*18.)+flare*exp2(-axes*88.-d*12.);
    return lerp(float3(.42,.74,1.),float3(1.,.86,.66),phase)*shape*(.18+flare)*step(.33,phase);
}
float beacon(float2 uv,float2 anchor,float radius){
    float2 d=(uv-anchor)/radius;
    return exp2(-dot(d,d));
}
float3 lunarSky(float2 p,float3 col,float t){
    bool wideView=_MainTex_TexelSize.z>_MainTex_TexelSize.w;
    float ratio=_MainTex_TexelSize.z/_MainTex_TexelSize.w;
    float2 xy=p*float2(ratio,1);
    if(p.y>.647){
        col+=beacons(xy,t)*smoothstep(.652,.706,p.y);
        float curtain=.81+.054*sin(14.*xy.x+.62*t)+.013*cos(49.*xy.x-1.3*t);
        float zeta=abs(p.y-curtain);
        col+=_MoonState.w*lerp(float3(.01,.82,.64),float3(.55,.21,.98),saturate(9.*zeta))
          *exp2(-zeta*18.)*(.33+.38*lunaRand(floor(xy.xx*245.+sin(t+xy.x*18.)))+.3*sin(77.*xy.x+t));

        float seed=dot(floor(p*_MainTex_TexelSize.zw/4),float2(11.3,3.8));
        float pulse=sin(seed+t*(1.42+.61*sin(seed)));
        col*=1.+.41*pulse*smoothstep(.045,.33,col.b);
        float cycle=(t+9.5)/14.7, u=frac(cycle)*16.;
        if(u<1.){
            float2 origin=float2((.065+.34*frac(floor(cycle)*.739))*ratio,.986);
            float2 ray=normalize(float2(.92,-.47));
            float2 delta=xy-origin-.47*u*ray;
            float along=-dot(delta,ray),crossing=abs(dot(delta,float2(-ray.y,ray.x)));
            float tail=saturate(1.-along*6.)*step(0.,along);
            col+=float3(.63,.83,1.)*sin(3.14159*u)*(tail*tail*exp2(-crossing*1190.)+2.*exp2(-length(delta)*280.));
        }
        // Ray intersection with a tilted sphere. Longitudes rotate under a fixed sun.
        float2 center=wideView?float2(.738*ratio,.805):float2(.811*ratio,.827);
        float radius=wideView?.174:.156;
        float2 q=(xy-center)/radius;
        // The solar limb passes behind the Earth. One edge flares before totality.
        float sweep=_UmbraPhase;
        float2 solar=q-float2(-1.97+3.94*sweep,.25);
        float sd=length(solar);
        float glow=smoothstep(.015,.116,sweep)*(1.-smoothstep(.86,.981,sweep));
        float diffraction=exp2(-min(abs(solar.x),abs(solar.y))*80.-sd*5.);
        col+=glow*float3(1.4,.92,.42)*(2.4*exp2(-sd*16.)+.43*exp2(-sd*3.)+1.1*diffraction+2.2*(1.-smoothstep(.084,.095,sd)));
        float3 globe=earthView(q,t,max(_MoonState.y,_MoonState.z),col);
        float corona=exp2(-abs(length(q)-1.)*53.);
        globe+=_MoonState.z*float3(.89,.38,.17)*corona;
        col=lerp(col,globe,smoothstep(.649,.679,p.y));
    }
    float2 port=wideView?float2(.204,.535):float2(.107,.61);
    float2 delta=(p-port)*(wideView?float2(36,53):float2(14,58));
    float warm=exp2(-dot(delta,delta));
    col+=float3(1.,.56,.19)*warm*(.05+.14*sin(1.9*t)+.065*cos(t*.75+delta.x*3.));
    col+=float3(1.,.52,.16)*beacon(xy,wideView?float2(.3*ratio,.491):float2(.358*ratio,.574),.013)*(.04+.18*sin(t*1.3));
    float2 lamp=wideView?float2(.211*ratio,.734):float2(.121*ratio,.798);
    col+=float3(1.,.19,.07)*pow(saturate(cos(t*3.)),14.)*(beacon(xy,lamp,.007)*.55+beacon(xy,lamp,.002)*1.5);
    col+=_StationAlert*(.55+.43*sin(t*16.))*float3(1.,.12,.034)*(warm+beacon(xy,lamp,.01)*1.44);
    float eclipse=_MoonState.z;
    if(eclipse>.001){
        float horizon=1.-smoothstep(.65,.702,p.y);
        float front=smoothstep(.03,.38,(_UmbraPhase-.08)*2.9+p.y*.81-p.x*.14-.56);
        col=lerp(col,col*float3(.093,.147,.32),eclipse*front*horizon);
        col+=float3(1,.628,.28)*eclipse*warm;
    }
    float powerOut=_MoonState.x*(1.-smoothstep(.58,.71,p.y));
    return lerp(col,col*float3(.085,.134,.273),powerOut);
}
