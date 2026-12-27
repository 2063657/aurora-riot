Shader "North/CoalCrust" {
 Properties { _MainTex("Grain",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) }
 SubShader { Tags{"Queue"="Geometry"}
 Pass { Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Now;
 struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 w:TEXCOORD1;float3 n:TEXCOORD2;};
 V vert(appdata_base v){
    V o;o.pos=UnityObjectToClipPos(v.vertex);o.p=v.vertex.xyz;
    o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);return o;
 }
 half4 frag(V i):SV_Target{
    float3 n=normalize(i.n);
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    float2 uv=i.p.xy+.31*i.p.z;
    float2 grain=tex2D(_MainTex,uv*2).rg-.5;
    float2 grain2=tex2D(_MainTex,uv*8).rg-.5;
    float2 p=uv*5.8+grain*.39+grain2*.13;
    float2 cell=floor(p),local=frac(p);
    float a=3.,b=3.;
    for(int j=-1;j<=1;j++)for(int k=-1;k<=1;k++){
        float2 g=float2(j,k);
        float2 pt=frac(sin(float2(dot(cell+g,float2(72.7,10.4)),dot(cell+g,float2(24.9,131.2))))*1513.);
        float2 d=g+.22+.56*pt-local;
        float z=dot(d,d);
        b=min(b,max(a,z));a=min(a,z);
    }
    float heat=saturate(.47+.7*n.y+grain.x+grain2.y*.3+.16*sin(_Now*18));
    float rim=1.-saturate(dot(n,v));
    float fissure=(1.-smoothstep(0.,.038,b-a))*heat+.23*exp(-12.*(b-a))*heat;
    float highlight=pow(saturate(dot(reflect(-v,n),normalize(float3(-.72,.8,-.6)))),13.);
    float3 basalt=float3(.058,.051,.063)*(.91+grain.r+grain.g*.85+grain2.r+.37*n.y);
    basalt+=float3(.36,.47,.61)*(highlight*(1.+grain.g)+rim*rim*.5);
    float3 burn=float3(1.,.28,.037)*(1.48*fissure+pow(rim,2)*(.48+n.y*.38));
    return half4(basalt+burn,1.);
 }
 ENDCG
 }
 }
}
