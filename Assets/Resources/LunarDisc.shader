Shader "North/LunarDisc" {
 Properties { _EarthAtlas("Atlas",2D)="black"{} _Tint("Surface",Color)=(1,1,1,1) }
 SubShader { Tags { "Queue"="Transparent+51" "RenderType"="Transparent" }
 Pass { Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "MoonGlobe.cginc"
 float _EarthRelay,_Now;
 half4 frag(v2f_img i):SV_Target{
    float2 q=(i.uv-.5)*2.79;
    float r=length(q);
    float3 blue=float3(.038,.113,.256);
    float3 globe=earthView(q,_Now,1.,blue*exp2(-abs(1.-r)*9.));
    float band=abs(length(float2(.8*q.x-.6*q.y,1.21*(.6*q.x+.8*q.y)))-1.217);
    float tracer=exp2(-band*241.)*smoothstep(.92,1.12,r);
    float phi=atan2(q.y,q.x);
    float ping=pow(saturate(.5+.5*sin(3.*phi-3.*_Now)),21.);
    globe+=tracer*float3(.194,.712,1.)*(.38+ping);
    float edge=1.-smoothstep(1.,1.357,r);
    return half4(globe,_EarthRelay*edge);
 }
 ENDCG
 } }
}
