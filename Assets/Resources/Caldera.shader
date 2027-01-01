Shader "North/Caldera" {
 Properties { _Tint("Heat",Color)=(1,1,1,1) _MainTex("Basalt",2D)="white"{} }
 SubShader { Tags{"Queue"="Transparent-8"}
 Pass { Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; float _Now;float4 _Eruption;
 struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0;float3 n:TEXCOORD1;};
 V vert(appdata_base i){ V o;o.pos=UnityObjectToClipPos(i.vertex);o.p=i.vertex.xyz;o.n=UnityObjectToWorldNormal(i.normal);return o;}
 half4 frag(V i):SV_Target{
    float2 d=i.p.xz;
    float2 uv=d*1.28+float2(.11,.27)*i.p.y;
    float rough=tex2D(_MainTex,uv*3.).r+.4*tex2D(_MainTex,uv*9.1).g;
    float2 q=normalize(d+.0001)*.72;
    float2 n=tex2D(_MainTex,q+.093*rough+.16*length(d)).rg;
    float split=abs(n.x-.45)+.053*rough;
    float flow=tex2D(_MainTex,q+float2(.2,length(d)-_Now*.68)).g;
    float heat=1.-smoothstep(.054,.091+.098*flow,split);
    heat=max(heat,smoothstep(.72,.92,i.p.y));
    float3 rock=float3(.124,.103,.117)*(.15+1.42*rough)*(.57+.5*abs(dot(normalize(i.n),normalize(float3(.45,.8,-.6)))));
    float3 magma=float3(1.25,.07+.63*flow,.022+.16*flow*flow);
    float y=saturate(i.p.y);
    float3 snow=lerp(float3(.065,.133,.269),float3(.54,.67,.84),saturate(.37+.69*i.n.y+.31*rough+.22*i.n.x));
    float3 cold=lerp(rock,snow,smoothstep(.19,.77,y+rough*.26));
    float3 active=lerp(cold*.58,magma,heat)+float3(.52,.051,.008)*exp(-7.*split);
    float3 c=lerp(cold,active,_Eruption.y);
    return half4(c,_Eruption.x*smoothstep(.27,.74,y+.11*rough));
 }
 ENDCG
 } }
}
