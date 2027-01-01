Shader "North/EVAGlass" {
 Properties { _Tint ("Coating",Color)=(.34,.72,1.,1.) }
 SubShader {
   Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
   Pass {
     Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
     CGPROGRAM
     #pragma vertex vert
     #pragma fragment frag
     #include "UnityCG.cginc"
     struct GlassPoint {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1;};
     GlassPoint vert(appdata_base v) {
       GlassPoint o;
       o.pos=UnityObjectToClipPos(v.vertex);
       o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
       o.normal=UnityObjectToWorldNormal(v.normal);
       return o;
     }
     float4 _Tint;
     half4 frag(GlassPoint i):SV_Target {
       float3 n=normalize(i.normal),v=normalize(_WorldSpaceCameraPos.xyz-i.world);
       float3 r=reflect(-v,n);
       float edge=1.-saturate(dot(n,v));
       float fresnel=pow(edge,3.1);
       // A dark sky and a bright horizon are visible mostly at grazing angles.
       float horizon=exp2(-95.*abs(r.y+.24))*smoothstep(.23,.75,edge);
       float sun=pow(saturate(dot(r,normalize(float3(.94,.88,-.45)))),190.);
       float3 lightSpace=float3(dot(r,float3(.81,.59,0)),dot(r,float3(-.59,.81,0)),r.z);
       float2 d=(lightSpace.xy-float2(-.26,.932))*float2(4.6,33.);
       float glint=exp2(-dot(d,d))*smoothstep(-.09,.21,-r.z);
       float3 coat=lerp(_Tint.rgb,float3(.88,.96,1),fresnel);
       float sparkle=saturate(sun+glint*.82+horizon*.62);
       return half4(lerp(coat,1.,sparkle),saturate(.032+.97*fresnel+.21*edge*edge+sparkle*.88));
     }
     ENDCG
   }
 }
}
