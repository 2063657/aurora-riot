Shader "North/MoonCast" {
 Properties { _Tint("Tint",Color)=(1,1,1,1) }
 SubShader { Pass {
 Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
 Stencil { Ref 8 ReadMask 8 WriteMask 8 Comp NotEqual Pass Replace }
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Beam;
 struct V {float4 pos:SV_POSITION;float height:TEXCOORD0;};
 V vert(appdata_base v){
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float h=max(0.,p.y);
    p.z=2.1+h*.58;
    p.x=p.x*1.61+_Beam.x*(.43+.92*h);
    p.y=h*1.78-.1;
    V o;o.pos=UnityWorldToClipPos(p);o.height=h;return o;
 }
 half4 frag(V i):SV_Target{return half4(.001,.004,.013,.93*_Beam.y*smoothstep(0.,.31,i.height));}
 ENDCG
 } }
}
