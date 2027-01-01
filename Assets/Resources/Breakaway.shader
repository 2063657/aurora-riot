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
 float _Strike,_Face,_Extent;
 float4 _Tint;
 struct V {float4 pos:SV_POSITION;float4 screen:TEXCOORD0;float3 edge:TEXCOORD1;float2 raw:TEXCOORD2;};
 V vert(appdata_full v){
    V o;o.pos=UnityObjectToClipPos(v.vertex);o.screen=ComputeGrabScreenPos(o.pos);
    o.edge=v.texcoord.xyz;o.raw=v.vertex.xy;return o;
 }
 half4 frag(V i):SV_Target{
    float2 uv=i.screen.xy/i.screen.w;
    float d=length(i.raw),x=i.edge.x;
    float reveal=smoothstep(.0,.024,_Strike-.28*d)*(1.-smoothstep(_Extent,_Extent+.044,d));
    float2 grad=float2(ddx(x),ddy(x));
    float2 normal=grad/max(.001,length(grad));
    float gap=smoothstep(.0007,.0042,i.edge.z);
    float2 delta=normal*lerp(.0011,.0062,gap)*float2(_ScreenParams.y/_ScreenParams.x,1.);
    // Opposite bevels see a displaced reflection. A dark cut separates
    // the two faces and a short specular flash follows the fracture front.
    float slope=2.*smoothstep(-.21,.18,x)-1.;
    float3 rgb=tex2D(_PaneReflection,saturate(uv+delta*slope)).rgb;
    float light=dot(normal,float2(.43,.903));
    float glint=pow(saturate(.5+.5*sin(dot(i.raw,float2(256.,337.))+sin(i.raw.x*129.)*1.7)),4.);
    float core=1.-smoothstep(.002,.015,d);
    float flash=1.-smoothstep(.014,.137,_Strike-.28*d);
    float seam=1.-smoothstep(.055,.27,abs(x+.084));
    float rim=smoothstep(.01,.31,x)*(1.-smoothstep(.54,.97,x));
    float reverse=1.-smoothstep(-.81,-.335,x);
    rgb=lerp(rgb,float3(.007,.018,.046),saturate(.81*seam+.58*(1.-smoothstep(-.58,.06,x))));
    rgb+=float3(.8,.94,1.)*(rim*(.41+.28*light+.63*glint)+reverse*(.22-.19*light)
                             +core*.78+.46*flash+.21*(1.-gap));
    float a=(1.-smoothstep(.62,1.,abs(x)))*i.edge.y*reveal*_Tint.a;
    return half4(rgb,a*lerp(1.,.91,_Face));
 }
 ENDCG
 } }
}
