Shader "North/MoonColumn" {
 Properties { _MainTex("Dust density",2D)="gray"{} _Tint("Dust",Color)=(1,1,1,1) _Progress("Lift",Float)=0 _Flow("Wind",Float)=0 _Aspect("Aspect",Float)=.56 }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass { ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float _Progress,_Flow,_Aspect;
 sampler2D _MainTex;
 // Different parts of the shelf move at different speeds. Sample the
 // density again towards the sun so that crests shade the layers below.
 float density(float2 p, float t) {
    float2 curl=tex2D(_MainTex,p*.71+float2(t*.17,-t*.29)).gb-.5;
    p+=curl*.072;
    float3 baseNoise=tex2D(_MainTex,p).rgb;
    float2 eddy=mul(float2x2(1.87,-1.08,1.08,1.87),p);
    float2 granules=tex2D(_MainTex,eddy+float2(.17*t,-.09*t)).gr;
    return .61*baseNoise.r+.24*granules.x+.15*tex2D(_MainTex,p*4.67+.037*granules-t*.28).b;
 }
 half4 frag(v2f_img i):SV_Target{
    float t=_Progress;
    float2 uv=i.uv;
    float rise=smoothstep(.04,.384,t), retreat=smoothstep(.691,.975,t);
    float drift=.29*t+.52*smoothstep(.258,.424,t)-.635*smoothstep(.492,.703,t);
    float2 xy=float2((uv.x-.5)*_Aspect,uv.y-.56);
    float2 p=xy*(1.46-.76*rise)+float2(drift,-.49*rise-t*.15);
    float gust=density(p,t);
    float rim=density(p+float2(.032,.047),t);
    float2 q=p*.763+float2(.36*drift-.51,-.22*t);
    float back=density(q,t);
    float top=.595+.708*rise-.76*retreat+.082*cos(14.*xy.x-5.*t)+.75*(back-.5);
    float gap=top-uv.y+.283*(gust-.5);
    float mask=smoothstep(-.069,.09,gap)*smoothstep(.495-.5*rise,.624-.373*rise,uv.y+.23*(back-.5));
    float2 detail=tex2D(_MainTex,xy*6.27+float2(1.84*drift,-.32*rise)).rg;
    float glow=exp2(-abs(gap)*10.);
    float sun=saturate(.47+.37*xy.x+.33*xy.y+2.23*(gust-rim)+.38*glow);
    float diffuse=saturate(.11+sun*.58+.73*(back-.45)+.55*(gust-.5)+.19*(detail.r-.5));
    float3 col=lerp(float3(.063,.067,.088),float3(.895,.85,.79),diffuse);
    col+=float3(.13,.097,.056)*glow;
    float nearOpacity=saturate(.67+.45*rise+.61*(back-.5)-.43*retreat);
    return half4(col,_Flow*mask*nearOpacity);
 }
 ENDCG
 } }
}
