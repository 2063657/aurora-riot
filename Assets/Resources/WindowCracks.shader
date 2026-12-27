Shader "North/WindowCracks" {
 Properties { _Tint ("Visibility",Color)=(1,1,1,1) }
 SubShader {Tags{"Queue"="Transparent+40" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Tint;
 float _TimeAfterHit;
 struct V {float4 pos:SV_POSITION;float4 col:COLOR;float dist:TEXCOORD0;};
 V vert(appdata_full v){
    float2 push=v.texcoord1.xy;
    float age=_TimeAfterHit;
    v.vertex.xy+=push*(1.-exp(-age*11.));
    v.vertex.y-=age*age*length(push);
    V o;o.pos=UnityObjectToClipPos(v.vertex);o.col=v.color*_Tint;
    o.dist=length(v.vertex.xy);
    return o;
 }
 half4 frag(V i):SV_Target{
    float front=14.*_TimeAfterHit-i.dist;
    float glint=saturate(1.-abs(i.dist-_TimeAfterHit*.91)*29.);
    return half4(i.col.rgb+.31*glint,i.col.a*smoothstep(-.06,.02,front));
 }
 ENDCG
 }
 }
}
