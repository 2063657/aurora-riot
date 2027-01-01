Shader "North/LunarPelt" {
 Properties { _Tint("Pelt",Color)=(1,1,1,1) }
 SubShader {
 Tags {"Queue"="Geometry" "RenderType"="Opaque"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V {
    float4 pos:SV_POSITION;
    float3 p:TEXCOORD0;
    float3 view:TEXCOORD1;
    float3 n:TEXCOORD2;
    float4 col:COLOR;
    float2 uv:TEXCOORD3;
    float altitude:TEXCOORD4;
 };
 V vert(appdata_full i){
    V o;
    o.pos=UnityObjectToClipPos(i.vertex);
    float3 world=mul(unity_ObjectToWorld,i.vertex).xyz;
    o.view=_WorldSpaceCameraPos.xyz-world;
    o.altitude=world.y;
    o.p=i.vertex.xyz;
    o.n=UnityObjectToWorldNormal(i.normal);
    o.col=i.color;
    o.uv=i.texcoord.xy;
    return o;
 }
 // Two scales of agouti ticking. The roots retain their local pattern as
 // the limbs stretch. Separate physical tips catch more lateral sunlight.
 float seed(float2 p){
    float3 t=frac(p.xyx*float3(.1031,.103,.0973));
    t+=dot(t,t.yzx+33.33);
    return frac((t.x+t.y)*t.z);
 }
 float strands(float2 p){
    float2 f=frac(p),i=floor(p);
    f=f*f*(3.-2.*f);
    return lerp(lerp(seed(i),seed(i+float2(1,0)),f.x),
                lerp(seed(i+float2(0,1)),seed(i+1),f.x),f.y);
 }
 half4 frag(V i):SV_Target{
    float3 n=i.n*rsqrt(max(dot(i.n,i.n),.0001));
    float3 v=normalize(i.view),sun=normalize(float3(.89,1.,-.49));
    float nv=saturate(abs(dot(n,v)));
    float nl=dot(n,sun);
    float rim=pow(saturate(1.-nv),3.);
    float3 r=reflect(-v,n);
    float3 coat=i.col.rgb;
    float k=i.col.a;
    if(k>.97)return half4(1,.99,.958,1);
    if(k>.68){
        float glaze=pow(saturate(dot(r,sun)),58.);
        float horizon=exp2(-33.*abs(r.y-.03))*smoothstep(-.45,-.08,r.z);
        float sky=smoothstep(.02,.38,r.y);
        float3 eye=coat*(.44+1.15*saturate(-n.y))+
                    float3(.123,.189,.264)*sky+float3(.298,.284,.293)*horizon;
        if(k>.761&&k<.835){
            float a=atan2(i.p.y+.007,i.p.x);
            eye*=1.+.13*sin(54.*a)+.095*cos(37.*a);
        }
        return half4(eye+glaze*.76+float3(.283,.376,.432)*rim,1);
    }
    float occl=lerp(.39,1.,smoothstep(-.01,.302,i.altitude));
    float3 ambient=float3(.39,.441,.544)+n.y*.072;
    float3 warm=float3(1.,.94,.89);
    float3 outCol;
    if(k<.39){
       float2 spread=i.p.xy+float2(.35,-.21)*i.p.z;
       float mixTone=strands(spread*8.3);
       float2 flow=float2(i.p.x*(1.+.152*i.p.y)+.312*i.p.z+mixTone*.092,
                         i.p.y-.309*i.p.x+.25*i.p.z);
       float hair=strands(flow*float2(144.,36.));
       float band=strands(flow*float2(51.,17.));
       float tip=saturate((k-.2)*6.53);
       float clump=lerp(.833,1.079,band)+.248*(mixTone-.51)+.289*(hair-.5);
       clump*=lerp(1.,lerp(.74,1.32,tip),step(.17,k));
       float wrap=saturate((nl+.21)/1.21);
       float down=saturate(-n.y);
       float occlusion=lerp(.98,.747,down);
       outCol=coat*clump*(ambient+warm*(wrap*.651)+float3(.081,.063,.049)*down)*occlusion;
       float silver=pow(saturate(nl*.618+.412),3.)*rim;
       outCol+=float3(.19,.219,.274)*rim*(.743+hair*.497)+warm*(silver*.41);
    }else{
       outCol=coat*(ambient+.703*warm*saturate(nl));
       if(k<.55){
          float a=i.p.y*17.+.88*cos(i.p.x*31.);
          float vessels=smoothstep(.952,1.,cos(a*1.664));
          outCol+=float3(.089,.021,.017)*(1.-nv);
          outCol.gb*=1.-.074*vessels;
       }else outCol+=.201*pow(saturate(dot(r,sun)),36.);
    }
    return half4(outCol*occl,1);
 }
 ENDCG
 }
 }
}
