Shader "North/SnowDome" {
 Properties { _Tint("Glass",Color)=(1,1,1,1) }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass {
 Cull Off ZWrite Off Blend One OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;};
 V vert(appdata_base v){
    V o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(normalize(v.vertex.xyz));
    return o;
 }
 half4 frag(V i):SV_Target{
    float3 n=normalize(i.n),eye=normalize(_WorldSpaceCameraPos-i.world);
    float facing=dot(n,eye);
    clip(facing);
    float3 r=reflect(-eye,n);
    float fresnel=pow(saturate(1-facing),2.55);
    float lamp=pow(saturate(dot(r,normalize(float3(-.77,.65,-.06)))),53.);
    float sky=pow(saturate(dot(r,normalize(float3(.54,.74,.54)))),13.);
    float ice=pow(saturate(dot(r,normalize(float3(.48,-.43,.75)))),21.);
    float3 col=float3(.02,.081,.14)+fresnel*float3(.64,.92,1.)+
               float3(1.,.96,.87)*lamp+float3(.55,.79,1.)*sky+float3(.37,.88,1.)*ice;
    return half4(col,saturate(.143+fresnel*.84+.73*lamp+.6*sky+.27*ice));
 }
 ENDCG
 }
 }
}
