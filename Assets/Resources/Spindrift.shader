Shader "North/Spindrift" {
 Properties { _MainTex ("Noise",2D)="white"{} _Tint ("Tint",Color)=(1,1,1,1) }
 SubShader { Tags {"Queue"="Transparent+70" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Phase,_Snow;
 struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 V vert(appdata_base v){
    V o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;
 }
 half4 frag(V i):SV_Target {
    float u=_Phase;
    float2 p=i.uv-float2(.50,.405);
    p.x*=_ScreenParams.x/_ScreenParams.y;
    float2 s=p*float2(1,1+1.7*_Snow)-float2(1.08*_Snow,.56)*u;
    float2 a=tex2D(_MainTex,s*.57).rg;
    float n=tex2D(_MainTex,s*1.26+a*.35-u*.18).g;
    float f=tex2D(_MainTex,s*3.65+n*.32).r;
    float smoke=.45*a.r+.28*a.g+.21*n+.06*f;
    float side=lerp(0.,(u-.47)*.82,_Snow);
    float d=length(float2((p.x-side)*1.36,p.y+max(.0,.3-u)*.84))+.22*(smoke-.45);
    float gate=smoothstep(0.,.328,u)*(1.-smoothstep(.59,1.,u));
    float alpha=(1.-smoothstep(.60*gate,.77*gate+.05,d))*gate;
    float3 tone=lerp(float3(.43,.38,.36),float3(.76,.867,.97),_Snow);
    tone=lerp(tone,lerp(float3(.94,.849,.68),float3(1.,1.,1.),_Snow),smoke);
    float grain=smoothstep(.67,.76,f)*smoothstep(.56,.71,n);
    return half4(tone*(.82+.28*smoke+.28*p.y)+.13*grain,alpha);
 }
 ENDCG
 }
 }
}
