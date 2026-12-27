Shader "North/Breakaway" {
 Properties { _Tint ("Glass",Color)=(1,1,1,1) }
 SubShader { Tags {"Queue"="Transparent+48" "RenderType"="Transparent"}
 GrabPass { "_PaneReflection" }
 Pass { Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _PaneReflection;
 float _Strike,_Face;
 float4 _Tint;
 struct V {float4 pos:SV_POSITION;float4 screen:TEXCOORD0;float2 edge:TEXCOORD1;float2 raw:TEXCOORD2;};
 V vert(appdata_full v){
    V o;o.pos=UnityObjectToClipPos(v.vertex);o.screen=ComputeGrabScreenPos(o.pos);
    o.edge=v.texcoord.xy;o.raw=v.vertex.xy;return o;
 }
 half4 frag(V i):SV_Target{
    float2 uv=i.screen.xy/i.screen.w;
    float d=length(i.raw),x=i.edge.x;
    float reveal=smoothstep(.0,.024,_Strike-.23*d);
    float2 grad=float2(ddx(x),ddy(x));
    float2 delta=grad/max(.001,length(grad))*.0051*x;
    float3 rgb=tex2D(_PaneReflection,saturate(uv+delta)).rgb;
    float glint=pow(.5+.5*sin(dot(i.raw,float2(677.,513.))+sin(i.raw.x*214.)*3.),5.);
    float core=1.-smoothstep(.002,.021,d);
    rgb=lerp(rgb,float3(.009,.024,.056),.84*(1.-smoothstep(-.42,.06,x)));
    rgb+=float3(.76,.93,1.)*(smoothstep(-.15,.22,x)*(.32+glint*.85+.16*cos(129.*i.raw.y+43.*i.raw.x))+core*.63);
    float a=(1.-smoothstep(.38,1.,abs(x)))*i.edge.y*reveal*_Tint.a;
    return half4(rgb,a*lerp(1.,.91,_Face));
 }
 ENDCG
 } }
}
