Shader "North/ImpactSlab" {
 Properties { _Tint("Tint",Color)=(1,1,1,1) _MainTex("Grain",2D)="white"{} }
 SubShader {Tags{"Queue"="Transparent-3" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Tint;
 float _Heat,_Elapsed,_Heavy,_Molten;
 struct V {float4 pos:SV_POSITION;float4 col:COLOR;float2 uv:TEXCOORD0;float2 xz:TEXCOORD1;float depth:TEXCOORD2;};
 V vert(appdata_full v){
    if(v.texcoord.y>0){
       float k=v.texcoord.y;
       float t=_Elapsed;
       float impulse=1.72+2.8*frac(k*15.23);
       float bounce=max(0.,t-impulse/7.3);
       float angle=6.283185*k;
       float2 dir=float2(cos(angle),sin(angle));
       float2 xz=v.vertex.xz-dir*.66;
       float yaw=(min(t,impulse/7.3)+min(bounce,.15))*(4.+7.*k);
       float2 rot=float2(cos(yaw),sin(yaw));
       float2 translated=dir*(.66+(1.-exp(-t*3.85))*(.2+frac(9.31*k)));
       v.vertex.xz=translated+float2(dot(xz,float2(rot.x,-rot.y)),dot(xz,rot.yx));
       v.vertex.y+=max(0.,t*(impulse-7.3*t))+max(0.,bounce*(.23*impulse-7.3*bounce));
    }
    V o; o.pos=UnityObjectToClipPos(v.vertex);o.xz=v.vertex.xz;o.depth=mul(unity_ObjectToWorld,v.vertex).z;o.uv=v.texcoord.xy;o.col=v.color;return o;}
 half4 frag(V i):SV_Target{
    float2 grit=tex2D(_MainTex,i.xz*2.1).rg-.5;
    grit+=.52*(tex2D(_MainTex,i.xz*6.1).rg-.5);
    float3 base=i.col.rgb*(1.+grit.r*.82+grit.g*.65);
    float3 heat=lerp(float3(.98,.16,.018),float3(1.,.88,.47),saturate(_Heat+grit.r-.08));
    float fade=smoothstep(-1.5,-.83,i.depth);
    float chip=step(.001,i.uv.y);
    float radial=length(i.xz);
    float coverage=lerp((.62+.18*smoothstep(.32,.59,radial))*(1.-smoothstep(1.28,2.13,radial)),.97,chip);
    // A deep, dark central bed, chipped ramp and spreading lit fault lines.
    // All shading stays on the ground plane, so the toes cannot disappear behind a wall.
    float ramp=smoothstep(.49,.77,radial+.09*grit.r);
    float ledge=1.-smoothstep(.015,.074,abs(radial+.076*grit.r-.701));
    float fissure=smoothstep(.32,.93,i.uv.x);
    float clear=1.-chip;
    base*=1.+clear*_Heavy*(ramp*1.16-.57);
    float press=saturate(1.-abs(radial-(_Elapsed*3.1+.48))*2.4);
    float frost=(_Heat+.27*press)*_Heavy;
    float3 bright=float3(.51,.87,1.);
    float3 edge=bright*clear*(ledge*(.26+.48*frost)+fissure*(.32+1.48*frost));
    float3 rise=bright*(.12+.34*press)*chip*_Heat;
    float3 col=base+i.uv.x*heat*_Heat*.79+rise+edge*_Heavy;
    if(_Molten>.5){
        float vein=1.-smoothstep(.008,.038,abs(grit.x+.34*grit.y+.03*sin(5.*_Elapsed+16.*radial)));
        float bed=(1.-smoothstep(.39,.62,radial))*vein;
        float melt=_Heat*(1.6*fissure+.71*ledge+bed+.12+.25*grit.g);
        col=base*.73+float3(1.41,.213,.012)*melt+float3(.69,.42,.039)*melt*melt;
    }
    coverage=lerp(coverage,saturate(.91+fissure)*(1.-smoothstep(1.48,2.3,radial)),_Heavy*clear);
    return half4(col,i.col.a*_Tint.a*fade*coverage);
 }
 ENDCG
 }
 }
}
