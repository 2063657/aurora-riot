Shader "North/Shade" {
 Properties {_MainTex("Mask",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1)}
 SubShader {Tags{"Queue"="Transparent-1"}
 Pass {ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; float4 _Tint;
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
 half4 frag(V i):SV_Target{return tex2D(_MainTex,i.uv)*_Tint;}
 ENDCG
 }
 }
}
