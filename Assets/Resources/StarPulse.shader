Shader "North/StarPulse" {
 Properties { _MainTex ("Scene",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Origin;
 float4 _MainTex_TexelSize;
 float hash(float2 p){
    float3 p3=frac(p.xyx*float3(.1031,.11369,.13787));
    p3+=dot(p3,p3.yzx+19.19);
    return frac((p3.x+p3.y)*p3.z);
 }
 float cloud(float2 p){
    float2 id=floor(p),f=frac(p); f=f*f*(3.-2.*f);
    return lerp(lerp(hash(id),hash(id+float2(1,0)),f.x),lerp(hash(id+float2(0,1)),hash(id+1),f.x),f.y);
 }
 half4 frag(v2f_img i):SV_Target {
    float t=_Origin.z,echo=step(2.75,t);
    float dt=t-lerp(1.61,3.59,echo);
    float2 uv=i.uv;
    float2 scale=float2(_MainTex_TexelSize.z/_MainTex_TexelSize.w,1);
    float2 p=(uv-_Origin.xy)*scale;
    float r=max(1e-5,length(p));
    float2 dir=p/r;
    float angle=atan2(p.y,p.x);
    // The nova implodes, holds as a pinprick, then sweeps past the
    // camera. A second, tilted bow shock emerges from the afterglow.
    float build=smoothstep(-lerp(1.61,.75,echo),-.30,dt);
    float implode=smoothstep(-.29,-.125,dt);
    float charge=build*(1.-smoothstep(-.015,.10,dt));
    float still=implode*(1.-smoothstep(-.025,.018,dt));
    float age=max(0.,dt)*(1.+.50*echo);
    float flash=smoothstep(-.018,.032,dt)*exp(-age*10.);
    float pulse=smoothstep(-.012,.046,dt)*(1.-smoothstep(.64,.97,dt));
    float3 cold=lerp(float3(.045,.61,1.),float3(1.,.19,.53),echo);
    float3 hot=lerp(float3(.46,.10,1.),float3(1.,.57,.09),echo);

    // Perspective acceleration: the expanding near edge travels more
    // screen space per frame. Offset the return shock in the tilt axis.
    float breadth=max(1.,scale.x*1.39);
    float reach=age*(.805+.91*age)*breadth;
    float2 arc=float2(.952*p.x-.305*p.y,.305*p.x+.952*p.y);
    float rho=lerp(r,length(arc*float2(.89,1.20))+.12*arc.x,echo);
    float2 field=(dir*(.7+reach)+p)*float2(4.,5.)-float2(age*.85,age*1.38);
    float fog=cloud(field);
    float detail=cloud(3.3*field+dir*(1.6-4.*age)+fog);
    float fine=cloud(field*9.+.81*detail);
    float plasma=.58*fog+.28*detail+.14*fine;
    float dent=(.016+.064*reach)*(plasma-.5);
    float d=rho-reach+dent;
    float band=.01+reach*.047;
    float edge=exp2(-abs(d)/band);
    float body=exp2(-abs(d)*10.);
    float wake=smoothstep(.0,.045,-d)*exp2(min(d,0.)*9.);
    float crest=exp2(-abs(d)*315.);
    float ripple=sin(d*74.+detail*1.6);
    float shear=(.052*edge-.034*body*ripple-.025*wake)*pulse;
    float2 deflect=dir*(shear+.024*charge*exp(-6.*r)*(1.-implode));
    deflect+=float2(-dir.y,dir.x)*(.038*(detail-.5)*body*pulse);
    float impact=smoothstep(.208,.268,age)*exp2(-max(0.,age-.268)*14.);
    float zoom=.073*flash+.068*impact;
    float2 src=uv-(deflect+p*zoom)/scale;
    float2 smear=dir/scale*(.046*body*pulse+.035*impact+.017*flash);
    float2 shift=.205*smear;
    float3 col=tex2D(_MainTex,saturate(src)).rgb;
    col.r=tex2D(_MainTex,saturate(src+shift)).r;
    col.b=tex2D(_MainTex,saturate(src-shift)).b;
    float3 trail=tex2D(_MainTex,saturate(src-smear*.43)).rgb;
    trail+=tex2D(_MainTex,saturate(src-smear)).rgb;
    col=lerp(col,trail*.5,saturate(.58*pulse*body+.23*impact));

    // Lower background exposure during the intake and leave the red
    // costume readable. Preserve deep indigo in the wake.
    float exposure=1.-(.37+.30*smoothstep(.1,.58,r))*charge-.17*still;
    col*=exposure*(1.-.35*pulse*body);
    col+=cold*(.038*charge*plasma+.09*wake*pulse);
    float2 cell=p*139.;
    float dust=smoothstep(.93,1.,hash(floor(cell)))*exp(-length(frac(cell)-.5)*9.);
    col+=dust*(charge*1.65+pulse*body*1.9);

    // Multi-scale arcing prominences around a luminous stellar surface.
    float size=.011+build*.096*(1.-implode);
    float x=r/size;
    float n=cloud(dir*3.+p*13.+float2(t*.91,-t));
    float filament=cloud(p*76.+n*2.+dir*(1.8-t*4.));
    float rug=.36*(n-.5)+.14*(filament-.5);
    float corona=abs(x-1.+rug);
    float3 chroma=lerp(cold,hot,saturate(1.36*n-.25*filament));
    float ray=pow(saturate(.56+.44*cos(12.*angle+4.*n+2.*t)),9.);
    float3 core=chroma*(.48+filament)*exp2(-corona*3.9)*1.42;
    core+=exp2(-x*x*2.32)*float3(2.35,2.56,2.86);
    core+=chroma*(.57+ray*1.84)*exp2(-x*1.64);
    float2 slit=float2(p.x,p.y-.07*p.x);
    core+=float3(.84,.92,1)*exp2(-abs(slit.y)*537.-r*7.)*(1.+.76*implode);
    core+=cold*exp2(-abs(slit.y)*128.-r*5.)*.47;
    // Preserve the corona and a dark band of plasma around the
    // hot centre instead of clipping the whole charging orb to white.
    float inner=1.-smoothstep(.69,1.18,x+4.*rug*.24);
    float3 ocean=lerp(float3(.015,.039,.14),.42*chroma,filament*filament);
    float3 storm=chroma*(.42+filament)*exp2(-abs(x-.66+rug)*9.);
    col=lerp(col,ocean+storm*.33,inner*charge*.96);
    float3 radiance=charge*core;
    col+=radiance/(1.+.76*radiance)*saturate(1.-col*.79);

    // Dense leading edge, billowing hot gas and fine radial filaments.
    // Compress highlights locally so scenery remains visible at contact.
    float3 tint=lerp(hot,cold,saturate(.96+fog-1.33*detail));
    float streamer=pow(saturate(cloud(dir*63.+p*4.+detail*.35)*1.24),5.);
    float foam=saturate(1.68*detail-.54+fine*.34);
    float3 front=tint*(edge*(.29+1.42*foam)+.41*body*plasma);
    front+=lerp(tint,hot,fine)*wake*(.44+1.17*streamer)*foam;
    front+=float3(.82,.95,1.)*crest*(.51+.87*fine);
    front+=cold*(.92*streamer+.15)*exp2(-abs(d)*6.6)*smoothstep(.025,.15,r);
    float3 light=pulse*front+flash*(.29*cold+exp2(-13.*r)*1.55+.66*exp2(-abs(slit.y)*188.));
    col+=light/(1.+.88*light)*saturate(1.1-.71*col);
    return half4(col,1.);
 }
 ENDCG
 }
 }
}
