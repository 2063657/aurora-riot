Shader "North/SolsticeMetal" {
 Properties {
    _Square ("Reflected square",2D)="black" {}
    _Enamel ("Baked enamel",2D)="white" {}
    _Surface ("XY normal, metal, roughness",2D)="white" {}
    _Tint ("Tone",Color)=(1,1,1,1)
    _Charge ("Power",Range(0,1))=0
    _Engine ("Engine",Range(-1,1))=0
 }
 SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" }
 Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_local __ PLATED
 #include "UnityCG.cginc"
 struct V { float4 pos:SV_POSITION; float3 n:TEXCOORD0;float3 w:TEXCOORD1;float4 c:COLOR;float3 local:TEXCOORD2;
 #ifdef PLATED
    float2 uv:TEXCOORD3; float4 t:TEXCOORD4;
 #endif
 };
 sampler2D _Enamel,_Surface;
 sampler2D _Square;
 float _Charge,_Engine;float4 _Tint;
 V vert(appdata_full i){
    V o;o.pos=UnityObjectToClipPos(i.vertex);
    o.n=UnityObjectToWorldNormal(i.normal);o.w=mul(unity_ObjectToWorld,i.vertex).xyz;
    o.local=i.vertex.xyz;o.c=i.color;
    #ifdef PLATED
    o.uv=i.texcoord.xy;
    o.t=float4(UnityObjectToWorldDir(i.tangent.xyz),i.tangent.w*unity_WorldTransformParams.w);
    #endif
    return o;
 }
 float grain(float2 p){
    float3 q=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
 }
 half4 frag(V i):SV_Target{
    float3 eye=normalize(_WorldSpaceCameraPos-i.w);
    float3 n=i.n*rsqrt(max(.0001,dot(i.n,i.n)));
    #ifdef PLATED
    float4 plate=tex2D(_Surface,i.uv);
    float2 slope=(plate.xy*2.-1.)*.64;
    float3 tangent=normalize(i.t.xyz-n*dot(n,i.t.xyz));
    float3 bitangent=cross(n,tangent)*i.t.w;
    n=normalize(n*sqrt(saturate(1.-dot(slope,slope)))+slope.x*tangent+slope.y*bitangent);
    #endif
    if(dot(n,eye)<0)n=-n;
    float3 r=reflect(-eye,n);
    float rim=pow(1-saturate(dot(eye,n)),5);
    float3 key=normalize(float3(-.57,.83,-.68));
    #ifdef PLATED
    float3 base=tex2D(_Enamel,i.uv).rgb;
    float paint=smoothstep(.035,.17,base.r-base.g);
    float metal=saturate(.14+.84*plate.b-.38*paint);
    float roughness=clamp(plate.a*.83+.08,.21,.77);
    float rubber=(1.-smoothstep(.08,.21,max(base.r,base.b)))*.63;
    base*=float3(1.13+.26*paint,1.04,1.06);
    #else
    // Steel, aged brass, enamel and gasket rubber share a single draw.
    float metal=step(.82,i.c.a);
    float steel=step(.94,i.c.a);
    float rubber=1-step(.64,i.c.a);
    float roughness=.29+.13*steel+.07*metal+.46*rubber;
    // Filter out machining marks once they get smaller than a pixel.
    float2 uv=i.local.xy+i.local.z*float2(.51,.68);
    float2 px=fwidth(uv);
    float brush=(grain(floor(uv*float2(9,181)))-.5)*saturate(1-px.y*108);
    float scuff=grain(floor(uv*float2(36,65)));
    float wear=saturate(length(fwidth(n))-.11)*(.25+.75*scuff)*(1-rubber);
    float3 base=lerp(i.c.rgb,float3(.63,.67,.7),wear*.38);
    base*=1+brush*.23*metal+(scuff-.5)*.054*saturate(1-length(px)*36);
    roughness=saturate(roughness+brush*.13*steel-.1*wear);
    #endif

    // Approximate the plaza reflection with cool open sky, a darker tree
    // line, snow underfoot and a warm row of lights on the right.
    float blur=.07+roughness*.24;
    float sky=smoothstep(.13-blur,.38+blur,r.y);
    float snow=1-smoothstep(-.32-blur,-.13+blur,r.y);
    float lamps=exp2(-abs(r.y-.09+.09*r.x)*3.1/blur)*smoothstep(.14,.61,r.x);
    float3 env=float3(.019,.028,.049)+sky*float3(.36,.52,.79)+snow*float3(.34,.4,.47);
    env+=float3(1,.56,.21)*lamps*1.22;
    // Broad reflections of the real village in the formed plates. Roll the
    // warmer horizon across the visor as the head moves through the lights.
    float2 map=float2(.5+.46*r.x,.52+.45*r.y);
    float blurUV=.009+.049*roughness;
    float3 plaza=(tex2D(_Square,map+float2(blurUV,0)).rgb
      +tex2D(_Square,map-float2(blurUV,0)).rgb
      +tex2D(_Square,map+float2(0,blurUV)).rgb
      +tex2D(_Square,map-float2(0,blurUV)).rgb)*.25;
    float strip=exp2(-abs(r.y+r.x*.26-.4)*(19.-7.*roughness));
    env=env*.72+plaza*plaza*1.42+strip*float3(.85,1.,1.28);
    env+=float3(1.3,.67,.22)*pow(saturate(r.x-.025),9);
    float3 lightDir=normalize(float3(.86,.37,-.31));
    float keyLight=pow(saturate(dot(r,key)),8.0/max(.05,roughness*roughness));
    float sideLight=pow(saturate(dot(r,lightDir)),14.0/max(.17,roughness));
    env+=(1-roughness)*float3(.87,.94,1)*keyLight*3.4+float3(1,.58,.3)*sideLight*1.55;

    // Work with squared colours in this gamma-space project. Metallic
    // surfaces tint the reflection, painted panels keep a clear highlight.
    float3 albedo=base*base;
    float3 reflectance=lerp(float3(.039,.042,.047),albedo*1.13,metal);
    reflectance+=(1-reflectance)*rim*(1-roughness)*.56;
    float3 diffuse=albedo*(.27+.77*saturate(dot(n,key))+.12*saturate(-n.y));
    float3 radiance=diffuse*(1-.56*metal)+reflectance*env*(1-.91*rubber);
    float3 sheen=sqrt(max(0,radiance/(1+.31*radiance)));
    float scan=abs(i.w.y+(.14*i.w.x)-_Charge*2.95);
    sheen+=float3(.25,.65,.85)*exp(-scan*24)*_Charge*(1-_Charge)*2;
    #ifdef PLATED
    float cyan=smoothstep(.035,.165,base.b-base.r)*smoothstep(.31,.67,base.g);
    sheen=pow(sheen,1.16)+.055*base+float3(.27,.83,1.)*cyan*_Charge;
    #else
    if(i.c.a<.5){
        float3 lamp=lerp(i.c.rgb,float3(1,.46,.08),saturate(_Engine));
        lamp=lerp(lamp,float3(.77,.046,.011),saturate(-_Engine));
        sheen=lerp(lamp*.18,lamp*1.19+.09,_Charge);
    }
    #endif
    return half4(sheen*_Tint.rgb,1);
 }
 ENDCG
 }
 }
}
