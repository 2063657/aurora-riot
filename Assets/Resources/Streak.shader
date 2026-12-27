Shader "North/Streak" {
 Properties { _MainTex ("Texture",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) }
 SubShader {Tags{"Queue"="Transparent+1" "RenderType"="Transparent"}
 Pass {
 ZWrite Off Cull Off Blend SrcAlpha One
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;float4 _Tint;float3 _Protect;
 struct V{float4 pos:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
 V vert(appdata_full v){ V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.color=v.color*_Tint;o.color.a*=.028+.972*smoothstep(.21,.59,distance(v.vertex.xy,_Protect.xy));return o;}
 half4 frag(V i):SV_Target{return tex2D(_MainTex,i.uv)*i.color;}
 ENDCG
 }
 }
}
