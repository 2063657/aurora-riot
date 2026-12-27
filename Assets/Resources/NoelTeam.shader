Shader "North/NoelTeam" {
 Properties { _MainTex("Coat",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) }
 SubShader { Tags {"Queue"="Geometry"} Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4x4 _ToDeer, _FromDeer;
 float _Gallop;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 w:TEXCOORD2;};
 V vert(appdata_base i){
    float4 w=mul(unity_ObjectToWorld,i.vertex);
    float4 p=mul(_ToDeer,w);
    // Hooves are paired diagonally. Blend into the hip and shoulder
    // instead of pivoting the whole animal in the air.
    float side=step(0,p.x);
    float fore=step(0,p.z);
    float phase=_Gallop+side*2.46+fore*3.14;
    float h=1-smoothstep(.03,.34,p.y);
    p.z+=h*(.115*cos(phase)+.047*(fore*2-1));
    p.y+=h*(.071+.067*sin(phase))+.014*smoothstep(.52,.88,p.y)*sin(_Gallop);
    w=mul(_FromDeer,p);
    V o;o.pos=mul(UNITY_MATRIX_VP,w);
    o.uv=i.texcoord.xy;o.n=UnityObjectToWorldNormal(i.normal);o.w=w.xyz;
    return o;
 }
 half4 frag(V i):SV_Target {
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    float3 n=normalize(i.n);
    float3 dye=tex2D(_MainTex,i.uv).rgb;
    float sun=saturate(dot(n,normalize(float3(-.6,.92,-.51))));
    float rim=pow(1.-saturate(dot(n,v)),2.4);
    return half4(dye*(.84+sun*.71)+rim*float3(.53,.35,.17)+.09*saturate(n.y),1);
 }
 ENDCG
 } }
}
