Shader "North/MoonDust" {
 Properties { _MainTex("Regolith",2D)="white"{} _Tint("Albedo",Color)=(1,1,1,1) }
 SubShader {Tags { "Queue"="Transparent+1" "RenderType"="Transparent" }
 Pass {
 ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;float _Now;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
 V vert(appdata_full v){
    V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.color=v.color;return o;
 }
 half4 frag(V i):SV_Target{
    float2 q=(i.uv-.5)*2.;
    float r=dot(q,q);
    float2 p=i.uv*.59;
    float2 n=tex2D(_MainTex,p+float2(.09,-.07)*_Now).rg;
    float w=tex2D(_MainTex,p*2.71+n*.16-_Now*.036).g;
    float grit=tex2D(_MainTex,p*7.1).r;
    float density=saturate(.91-r+.59*(n.x-.5)+.52*(n.y-.55)+.39*(w-.58));
    float alpha=i.color.a*density*saturate(1.3-r);
    return half4(i.color.rgb*(.49+.22*q.x+.32*n.x+.36*w+.21*grit),alpha);
 }
 ENDCG
 } }
}
