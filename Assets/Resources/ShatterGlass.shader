Shader "North/ShatterGlass" {
 Properties { _MainTex("Noise",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) }
 SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} 
 Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Tint;
 float _Fracture,_Break;
 struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD1;float3 normal:TEXCOORD2;float key:TEXCOORD3;};
 V vert(appdata_full v){
    V o; o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);o.key=v.color.a;return o;
 }
 // Warped fracture cells run across neighbouring triangles, independent of mesh seams.
 float fissures(float2 uv){
    float2 cell=floor(uv),local=frac(uv);
    float a=4.,b=4.;
    for(int j=-1;j<=1;j++)for(int k=-1;k<=1;k++){
        float2 g=float2(j,k);
        float2 pt=frac(sin(float2(dot(cell+g,float2(72.7,10.4)),dot(cell+g,float2(24.9,131.2))))*1513.);
        float2 d=g+.13+.74*pt-local;
        float z=dot(d,d);
        b=min(b,max(a,z));a=min(a,z);
    }
    return b-a;
 }
 half4 frag(V i):SV_Target{
    float inside=step(.485,i.key);
    clip(.5-inside+_Break*10.);
    float3 n=normalize(i.normal);
    float3 v=normalize(_WorldSpaceCameraPos-i.world);
    float3 r=reflect(-v,n);
    float edge=pow(1-saturate(abs(dot(n,v))),2);
    float2 uv=i.world.xy+i.world.z*float2(.49,.12);
    float2 noise=tex2D(_MainTex,uv*.58).rg-.5;
    float2 grain=tex2D(_MainTex,uv*3.9).rg-.5;
    float seam=fissures(uv*float2(2.66,1.83)+noise*.39+grain*.061);
    float fractureLine=fissures(uv*4.87+noise*.54+grain*.082);
    float frost=saturate((.32+abs(i.world.x)*.63)+noise.y*1.3+grain.x*.48-.52);
    float cracks=1.-smoothstep(.003,.03,seam);
    float fine=1.-smoothstep(.0,.025,fractureLine);
    float bright=(cracks+.52*fine*frost)*(.11+.77*_Fracture)*saturate(.71+noise.x)*(.98-.66*_Break);
    float flash=pow(saturate(dot(r,normalize(float3(.4,.67,-.56)))),20);
    float sheen=1-smoothstep(.0,.18,abs(r.y+r.x*.49+.12+noise.r*.32));
    bright+=.71*flash+.41*sheen+.23*frost+.19*edge;
    float3 base=lerp(float3(.045,.28,.48),float3(.45,.79,.91),saturate(.38+.45*n.y+.27*edge+noise.r*.92));
    float alpha=.19+.49*edge+.19*frost+.75*bright+_Break*.24;
    alpha*=lerp(1.,_Break*.59,inside);
    alpha*=lerp(smoothstep(-1.35,-.67,i.world.z+i.world.y),.84,_Break);
    return half4((base+bright*float3(.87,.97,1.))*_Tint.rgb,_Tint.a*saturate(alpha));
 }
 ENDCG
 }
 }
}
