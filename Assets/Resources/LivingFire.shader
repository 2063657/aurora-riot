Shader "North/LivingFire" {
 Properties { _MainTex("Turbulence",2D)="gray"{} _Tint("Radiance",Color)=(1,1,1,1) _Wall("Fronts",Float)=0 }
 SubShader { Tags{"Queue"="Transparent-2" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Now,_Wall;
 float4 _Tint;
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 data:TEXCOORD1;};
 V vert(appdata_full a){
    V o;o.pos=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;o.data=a.texcoord1;return o;
 }
 // Advect lobes with two independent, vertically travelling noise fields.
 float3 eddies(float2 p,float t){
    float2 q=p*float2(.47,.39)-float2(.037*t,.65*t);
    float2 n=tex2D(_MainTex,q*.62).rg-.53;
    float2 b=tex2D(_MainTex,q*1.18+n*.49+float2(0,t*.29)).rg-.53;
    float2 c=tex2D(_MainTex,q*2.31+.36*b+.24*n).rg-.53;
    return float3(n.x+.54*b.y+.23*c.x,n.y+.52*b.x+.2*c.y,c.y);
 }
 float3 heat(float f){
    float3 c=lerp(float3(.4,.016,.004),float3(1.23,.18,.009),smoothstep(.03,.38,f));
    c=lerp(c,float3(1.52,.65,.038),smoothstep(.27,.66,f));
    return lerp(c,float3(1.65,1.19,.65),smoothstep(.61,.94,f));
 }
 half4 frag(V i):SV_Target{
    float2 uv=i.uv;
    if(_Wall>.5){
        float2 pos=(uv-.5)*float2(_ScreenParams.x/_ScreenParams.y,1.);
        float3 a=eddies(pos*3.2,_Now*.68);
        float x=pos.x+.054*a.x;
        float3 b=eddies(pos*float2(5.2,2.4)+.2*a.xy,_Now*.94);
        float f=saturate(.26+.11*cos(pos.y*14.+_Now*2.)+a.y*.92+b.x*.61+abs(x)*.49);
        float3 hot=heat(f)*(.43+.39*f)+float3(.33,.038,.005);
        float2 ice=float2(pos.x*13.+.13*a.x,pos.y*6.-.97*pos.x);
        float2 g=abs(frac(ice+.27*sin(ice.yx*1.8)+.32*b.xy)-.5);
        float vein=pow(saturate(1.-min(g.x,g.y)*8.),4.);
        float3 cold=lerp(float3(.013,.047,.17),float3(.09,.55,.85),saturate(.52+a.x+b.y));
        cold+=float3(.43,.82,1.)*(.35*vein+.16*b.z+.29*abs(b.x));
        float3 c=lerp(cold,hot,smoothstep(-.036,.036,x));
        c+=exp(-abs(x)*34.)*float3(.57,.68,.76);
        float power=lerp(_Tint.b,_Tint.r,smoothstep(-.04,.04,x));
        float shade=1.-.53*exp(-abs(pos.x)*9.)*smoothstep(.08,.27,uv.y)*smoothstep(.89,.6,uv.y);
        return half4(c*shade,power*smoothstep(.0,.19,abs(x)+power*.23-.04));
    }
    float t=_Now*i.data.z+3.8*i.data.x;
    float y=uv.y;
    float2 p=float2(uv.x-.5,y);
    float3 e=eddies(p*float2(1.5,1.07)+i.data.xx,t);
    float x=p.x+.29*e.x*(.23+y)+.047*sin(y*8.-t*4.)*y;
    float edge=abs(x)*1.57+.63*y+.52*y*y-.68-.77*e.y-.39*e.z;
    edge+=.14*sin(p.x*19.+e.y*6.+t*3.)*y;
    float f=saturate(-edge*1.32+.14+e.x*.23);
    float glow=exp2(-5.*max(edge,0.));
    float2 taper=float2(p.x*2.05,(y-.41)*1.96);
    float m=(1.-smoothstep(.63,1.,length(taper)+.12*e.x))*smoothstep(.01,.16+.09*e.y,y);
    float alpha=(.81*(1.-smoothstep(-.12,.08,edge))+.19*glow)*m;
    return half4(heat(f)*_Tint.rgb,alpha*i.data.y);
 }
 ENDCG
 } }
}
