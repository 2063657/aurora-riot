Shader "North/MoonBasin" {
 Properties { _MainTex("Strata",2D)="gray"{} _Tint("Rock",Color)=(1,1,1,1) _Heat("Glow",Float)=0 _Fade("Settle",Float)=1 }
 SubShader { Tags { "Queue"="Geometry-10" }
 Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;float _Heat,_Fade;float4 _Tint;
 struct V{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float r:TEXCOORD2;};
 V vert(appdata_full i){
    V o;o.pos=UnityObjectToClipPos(i.vertex);o.p=i.vertex.xyz;o.n=UnityObjectToWorldNormal(i.normal);
    o.r=i.texcoord.y;return o;
 }
 half4 frag(V i):SV_Target{
    float2 pos=i.p.xz;
    float2 cracks=tex2D(_MainTex,pos*.83).rg;
    float grain=tex2D(_MainTex,pos*5.1).g;
    float gravel=tex2D(_MainTex,pos*16.).x;
    float r=i.r;
    clip(_Fade-.36*grain-.33*gravel-.31*cracks.x);
    clip(.907-r+.154*(cracks.x-.51)+.12*(grain-.5));
    float3 n=normalize(i.n);
    float diffuse=saturate(dot(n,normalize(float3(.94,.88,-.45))));
    float lift=smoothstep(.21,.705,r+.14*(cracks.x-.47));
    float bands=.89+.11*sin(r*156.+5.*cracks.y+6.*cracks.x);
    float surface=(.08+.41*diffuse+.12*gravel+.11*grain)*bands*(.48+.73*cracks.y);
    float3 rock=lerp(float3(.012,.013,.021),float3(1.,.978,.957)*surface,lift);
    float embers=pow(saturate(1.-abs(cracks.x-.54)*6.),8.);
    rock+=_Heat*float3(1.,.241,.026)*(1.-lift)*(.32+.43*grain+1.36*embers);
    return half4(rock*_Tint.rgb,1);
 }
 ENDCG
 } }
}
