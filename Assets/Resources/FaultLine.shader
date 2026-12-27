Shader "North/FaultLine" {
 Properties {
    _Tint("Tint",Color)=(1,1,1,1)
    _MainTex("Vista",2D)="white"{}
    _Grain("Surface",2D)="gray"{}
    _Aspect("Aspect",Float)=.5625
    _Polish("Ice",Float)=0
    _Open("Aperture",Float)=0
 }
 SubShader {Tags {"Queue"="Transparent-5" "RenderType"="Transparent"}
 Pass {ZWrite On Cull Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Grain;
 float4 _Tint;
 float _Aspect,_Polish,_Open;
 struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float2 paving:TEXCOORD1;float2 uv:TEXCOORD2;};
 V vert(appdata_base i){
    V o;o.pos=UnityObjectToClipPos(i.vertex);o.w=mul(unity_ObjectToWorld,i.vertex).xyz;
    o.paving=(_Polish>.5)?o.w.xz:i.vertex.xz;
    o.uv=i.texcoord.xy;return o;
 }
 // A field of crazed ice, measured in world space. Its cell borders are
 // independent of the advancing frost front and stay locked to the paving.
 float iceSeams(float2 p) {
    float2 n=floor(p),f=frac(p);
    float first=4.,second=4.;
    [unroll] for(int j=-1;j<=1;j++){
        [unroll] for(int k=-1;k<=1;k++){
            float2 g=float2(k,j);
            float2 r=frac((n+g)*float2(.1031,.11369));
            r+=dot(r,r.yx+19.19);
            float2 d=g+.15+.7*frac(r.xy*(r.x+r.y))-f;
            float q=dot(d,d);
            second=min(second,max(first,q));first=min(first,q);
        }
    }
    return sqrt(second)-sqrt(first);
 }
 half4 frag(V i):SV_Target{
    float2 p=i.w.xz;
    float3 rough=tex2D(_Grain,p*.79).rgb-.5;
    float3 fine=tex2D(_Grain,p*3.3).rgb-.5;
    float3 grain=rough*.59+fine*.41;
    // Divide after interpolation. The same mesh spans from the near edge
    // of the screen to the steps, and preprojected UVs smear the reflections.
    float2 street=.5+float2(i.paving.x/_Aspect,-1.55)/(.8755*max(.1,6+i.paving.y));
    float3 stone=tex2D(_MainTex,street).rgb;
    float3 c;
    float alpha;
    if(_Polish<-.5){
        float seam=i.uv.x+grain.g*.12;
        c=lerp(float3(.014,.018,.072),float3(.53,.77,.99),smoothstep(.51,.61,seam));
        float grow=saturate(_Open*6.-abs(p.x)*1.07-abs(p.y)*.22);
        alpha=(1.-smoothstep(.26,.48,abs(seam-.4)))*grow*(.95+.11*grain.x);
    }else if(_Polish>.5){
        // The front advances faster along joints in the street. Low ice
        // catches the shop windows and blue sky, without a circular border.
        float2 d=(i.uv-.5)*2.;
        float r=length(d*float2(1.,.81))+.44*rough.x+.21*fine.z+.23*grain.y;
        float field=_Open*1.54-.01;
        float edge=smoothstep(field-.142,field,r);
        float fracture=iceSeams(p*float2(1.52,1.38)+.075*rough.gb);
        float lighter=1.-smoothstep(.004,.024,fracture);
        float vein=1.-smoothstep(.003,.008,fracture);
        float glaze=.48+.23*cos(p.x*2.3+p.y*.8+grain.r*.86)+grain.b*.21;
        float reflection=pow(saturate(cos(p.x*2.6+p.y*7+rough.g)),14.);
        float3 lamps=tex2D(_MainTex,float2(street.x+.017*grain.x,.692-.73*street.y+.025*grain.z)).rgb;
        c=lerp(float3(.039,.206,.39),float3(.21,.62,.85),glaze);
        c+=lamps*float3(.38,.41,.45);
        c+=float3(.65,.91,1)*(.19*reflection+.48*edge+.25*grain.r+.24*lighter+.3*vein);
        c=lerp(c,stone,.23+.19*glaze);
        alpha=(1.-smoothstep(field-.054,field,r))*(.75+.19*edge+.14*reflection+.21*lighter);
        alpha*=1.-smoothstep(4.1,5.14,p.y);
    }else{
        float rim=1-smoothstep(0.,.05,i.uv.x);
        float chip=1-smoothstep(.014,.025,abs(i.uv.x-.025+grain.x*.019));
        float bed=saturate(1.+i.w.y*.82);
        float3 side=lerp(float3(.005,.007,.022),float3(.235,.265,.35),bed*bed);
        float rocks=smoothstep(.43,.66,rough.g+.31*fine.r+.25);
        side+=float3(.12,.18,.25)*rocks*bed;
        side+=float3(.002,.006,.019)*pow(1.-bed,3.)*(.74+grain.y+.21*sin(p.y*12.));
        side*=.81+.55*grain.x+.42*rough.g+.32*fine.b;
        float3 ledge=stone*(.91+.17*grain.r-.48*rim)+float3(.53,.76,1)*(.68*chip+.19*rim);
        c=lerp(side,ledge,i.uv.y);
        // Measure coverage where the view ray crosses street level. Using
        // the foundation's own Z would reveal it past the edge of the paving.
        float3 eye=_WorldSpaceCameraPos;
        float2 groundHit=lerp(eye.xz,p,eye.y/max(.04,eye.y-i.w.y));
        float depthMask=1.-smoothstep(-.355,-.087,i.w.y);
        float aperture=1.-smoothstep(.05,.26,abs(groundHit.x)-.65*_Open);
        float limit=abs(groundHit.x)+.19*grain.g;
        alpha=(1.-smoothstep(2.68,4.1,limit))*(1.-smoothstep(5.89,8.4,groundHit.y));
        alpha*=smoothstep(-4.92,-4.51,groundHit.y+.065*grain.b)*smoothstep(0.,.08,_Open);
        alpha*=lerp(1.,aperture,depthMask);
    }
    clip(alpha*_Tint.a-.003);return half4(c,alpha*_Tint.a);
 }
 ENDCG
 } }
}
