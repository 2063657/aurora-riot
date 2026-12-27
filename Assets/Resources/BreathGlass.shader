Shader "North/BreathGlass" {
 Properties {_Tint("Condensation",Color)=(1,1,1,1)}
 SubShader {Tags{"Queue"="Transparent+45" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float4 _Tint,_FacePrint,_LeftPrint,_RightPrint,_EyeField;
 float _FogAge,_SheetAspect,_SlideDistance,_Powder;
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base i){
    V o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord.xy;return o;
 }
 float grain(float2 p) {
    float3 k=frac(p.xyx*float3(.1031,.1030,.0973));k+=dot(k,k.yzx+33.33);return frac((k.x+k.y)*k.z);
 }
 float patchNoise(float2 p) {
    float2 a=floor(p),k=frac(p);k=k*k*(3.-2.*k);
    return lerp(lerp(grain(a),grain(a+float2(1,0)),k.x),lerp(grain(a+float2(0,1)),grain(a+1),k.x),k.y);
 }
 float ellipse(float2 p,float2 size) {return length(p/size);}
 float palm(float2 p,float side,float drag) {
    p.x*=side;
    p.xy=float2(p.x-p.y*.081,p.y+p.x*.081);
    // Overlapping fingertip, joint and palm impressions. The small clear
    // channels between them keep the residue recognisable after sliding.
    float2 q=p;
    q.y+=clamp(-q.y,0.,drag);
    float d=min(ellipse(q-float2(-.32,-.03),float2(.36,.56)),
                ellipse(q-float2(.28,-.06),float2(.45,.54)));
    d=min(d,ellipse(q-float2(0.,.39),float2(.73,.27)));
    d=min(d,ellipse(float2(q.x+.94+.31*q.y,q.y-.19),float2(.21,.41)));
    [unroll]for(int k=0;k<4;k++){
        float offset=k-1.45;
        float2 f=q-float2(.39*offset,1.54-.19*offset*offset);
        f.x-=.09*offset*f.y;
        d=min(d,ellipse(f,float2(.147,.216)));
        d=min(d,ellipse(f+float2(0.,.412),float2(.125,.154)));
    }
    float ridges=.81+.19*sin(d*46.+.52*sin(q.y*13.));
    return ridges*(1.-smoothstep(.68,1.11,d));
 }
 half4 frag(V i):SV_Target {
    float2 uv=i.uv;
    float2 ar=float2(_SheetAspect,1.);
    float2 p=(uv-_FacePrint.xy)*ar;
    float age=_FogAge;
    float grainy=grain(floor(uv*_ScreenParams.xy));
    float flake=patchNoise(p*99.)+.51*patchNoise(p*220.);
    if(_Powder>.5){
        float dist=length(p);
        float s=dist+.020*flake+.006*grainy;
        float outer=1.-smoothstep(.076,.128,s);
        float frost=outer*(.42+.52*flake)*(1.-smoothstep(.04,.47,age));
        float2 cell=ar*uv*51.;
        float h=grain(floor(cell));float2 q=frac(cell)-.5;
        float drops=(1.-smoothstep(.14,.32,length(q)))*step(.92,h)*(1.-smoothstep(.12,.49,dist));
        return half4(lerp(float3(.59,.83,.96),float3(1.,1.,1.),saturate(.24+.86*flake)),_Tint.a*saturate(frost+.68*drops));
    }
    float unit=max(.001,_FacePrint.z);
    float slide=_SlideDistance/unit;
    p/=unit;
    float mist=patchNoise(p*5.9)+.31*patchNoise(p*17.);
    // The breath is centred under the nose, with two small hot spots
    // at cheek contact and a moving clear area around the actor's eyes.
    float2 q=p;
    q.y+=clamp(-q.y-.09,0.,slide);
    float2 mouth=q+float2(0.,.102);
    float width=.091+.227*(1.-exp(-age*5.));
    float cloud=ellipse(mouth,float2(width,width*.63));
    float fog=(1.-smoothstep(.06,1.14,cloud+.32*(mist-.58)))*(.19+.35*mist);
    float cheek=ellipse(float2(abs(q.x)-.215,q.y-.046),float2(.112,.084));
    float nose=ellipse(q-float2(0.,.082),float2(.104,.072));
    float outline=1.-smoothstep(.0,.26,abs(min(cheek,nose)-1.));
    float contact=(1.-smoothstep(.53,1.23,min(cheek,nose)))*.19+.21*outline;
    float clear=1.-smoothstep(.052,.165,slide);
    float eyeArea=smoothstep(.71,1.27,ellipse((uv-_EyeField.xy)*ar/unit,float2(.341,.139)));
    float2 a=(uv-_LeftPrint.xy)*ar/unit;
    float2 b=(uv-_RightPrint.xy)*ar/unit;
    float hand=palm(a/.228,-1.,0.)+palm(b/.228,1.,0.);
    float smear=palm(a/.228,-1.,slide/.228)+palm(b/.228,1.,slide/.228);
    float streak=.09*smear*(1.-clear)*(.6+.6*patchNoise(float2(p.x*111.,p.y*6.)));
    float prints=(.39-.292*clear)*hand+streak+(fog+contact)*(.93-.42*clear);
    float n=.45+.61*grainy+.42*flake;
    // Isolated droplets catch the two narrow window reflections.
    float2 cell=p*77.;
    float h=grain(floor(cell));float2 bead=frac(cell)-.5;
    float drops=(1.-smoothstep(.14,.31,length(bead)))*step(.91,h);
    float shine=pow(saturate(1.-abs(uv.x+uv.y*.36-.396)),86.)+
                .63*pow(saturate(1.-abs(uv.x+uv.y*.36-1.03)),154.);
    float alpha=(prints*n+.13*shine+.32*step(.046,prints)*drops)*eyeArea;
    return half4(float3(.81,.94,1.)+.19*drops,saturate(alpha)*_Tint.a);
 }
 ENDCG
 } }
}
