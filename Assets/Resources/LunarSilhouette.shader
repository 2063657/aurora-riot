Shader "North/LunarSilhouette" {
 Properties { _Tint("Shade",Color)=(.012,.023,.056,.58) }
 SubShader { Pass {
   Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
   // A boot and a coat can cover the same texel. Shade it exactly once.
   Stencil { Ref 4 ReadMask 4 WriteMask 4 Comp NotEqual Pass Replace }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V { float4 pos:SV_POSITION;float h:TEXCOORD0; };
   float4 _Tint;float4 _SunSlope;
   V vert(appdata_base i){
      float3 p=mul(unity_ObjectToWorld,i.vertex).xyz;
      V o;o.h=p.y;
      p.xz+=_SunSlope.xy*p.y;p.y=.001;
      o.pos=UnityWorldToClipPos(p);return o;
   }
   half4 frag(V i):SV_Target {clip(i.h+.01);return _Tint;}
   ENDCG
 } }
}
