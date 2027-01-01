Shader "North/MoonTracks" {
 Properties { _MainTex("Surface noise",2D)="gray"{} _Tint("Shade",Color)=(1,1,1,1) }
 SubShader { Tags {"Queue"="Transparent-20" "RenderType"="Transparent"} Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 ink:COLOR;float2 dust:TEXCOORD1;};
 V vert(appdata_full v){
    V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy*2.-1.;o.ink=v.color;
    o.dust=mul(unity_ObjectToWorld,v.vertex).xz;return o;
 }
 half4 frag(V i):SV_Target{
    float2 p=i.uv;
    float d=tex2D(_MainTex,i.dust*4.11).x;
    float sharp,stain;
    if(i.ink.x>.5){
        float y=p.y+.492*abs(p.x)-.15;
        sharp=abs(y);
        stain=1.-smoothstep(.728,1.,abs(p.x));
    }else{
        float width=1.+.096*p.y;
        float toe=length(float2(p.x/width,2.*max(0.,abs(p.y)-.44)));
        stain=1.-smoothstep(.746,1.,toe);
        sharp=abs(frac(p.y*3.67+.16*abs(p.x))-.5)*2.;
    }
    float a=saturate(1.13-sharp+.62*(d-.51));
    float light=smoothstep(.55,.78,sharp);
    return half4(lerp(float3(.034,.041,.066),float3(.87,.89,.91),light),stain*i.ink.a*(.19+.78*a));
 }
 ENDCG
 } }
}
