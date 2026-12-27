Shader "North/AshPlume" {
 Properties { _MainTex("Turbulence",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) }
 SubShader {Tags{"Queue"="Transparent" "RenderType"="Transparent"}
 Pass { ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Now;float3 _Protect;
 struct V {float4 pos:SV_POSITION;float4 uv:TEXCOORD0;float4 col:COLOR;float3 world:TEXCOORD1;};
 V vert(appdata_full v){V o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;o.col=v.color;o.world=v.vertex.xyz;return o;}
 half4 frag(V i):SV_Target{
    float2 p=i.uv.xy;
    float2 st=p*.19+float2(i.uv.z,-_Now*.061);
    float2 n=tex2D(_MainTex,st).rg-.5;
    float2 f=tex2D(_MainTex,st*2.77+n*.23+_Now*.041).rg-.5;
    float2 g=tex2D(_MainTex,st*7.2+f*.38).rg-.5;
    float cloud=dot(n,float2(.95,.51))+dot(f,float2(.39,.21))+.13*g.r;
    float d=length(p)+cloud*.64;
    float alpha=(1-smoothstep(.36,.87,d))*(1-smoothstep(.8,1.,length(p)));
    float shade=saturate(.28+p.y*.27+cloud*.87+.39*d);
    float3 soot=lerp(float3(.02,.018,.026),float3(.33,.305,.34),shade*shade);
    float heat=i.uv.w;
    float3 incandescent=lerp(float3(.58,.084,.017),float3(1.2,.61,.13),saturate((1-d)*1.3+cloud));
    float3 rgb=lerp(soot,incandescent,saturate(heat*(1.28-d*.56-cloud*.61)))+i.col.rgb*shade;
    float head=smoothstep(.24,1.02,distance(i.world.xy,_Protect.xy));
    alpha*=lerp(.11+.89*head,1.,smoothstep(.06,.62,heat));
    return half4(rgb,alpha*i.col.a*smoothstep(0.,.24,i.world.y));
 }
 ENDCG
 }
 }
}
