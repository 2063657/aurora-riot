Shader "North/FestivalGlaze" {
 Properties {
 _Tint ("Dye",Color)=(1,1,1,1)
 _MainTex ("Wrapping",2D)="white"{}
 _Finish ("Surface",Float)=0
 }
 SubShader { Tags {"Queue"="Geometry"}
 Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Finish;
 float4 _Tint;
 struct V {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1;float3 w:TEXCOORD2;float2 uv:TEXCOORD3;float4 col:COLOR;};
 V vert(appdata_full i){
    V o;o.pos=UnityObjectToClipPos(i.vertex);o.p=i.vertex.xyz;o.n=UnityObjectToWorldNormal(i.normal);
    o.w=mul(unity_ObjectToWorld,i.vertex).xyz;o.uv=i.texcoord.xy;o.col=i.color;return o;
 }
 float grain(float2 p){
    float3 k=frac(p.xyx*float3(.1031,.1030,.0973));k+=dot(k,k.yzx+33.33);return frac((k.x+k.y)*k.z);
 }
 float noise(float2 p){
    float2 a=floor(p),k=frac(p);k=k*k*(3.-2.*k);
    return lerp(lerp(grain(a),grain(a+float2(1,0)),k.x),lerp(grain(a+float2(0,1)),grain(a+1),k.x),k.y);
 }
 half4 frag(V i):SV_Target {
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    float3 n=i.n*rsqrt(max(dot(i.n,i.n),.001));if(dot(v,n)<0.)n=-n;
    float3 sun=normalize(float3(-.54,.65,-.81)),lantern=normalize(float3(.92,.51,-.45));
    float3 r=reflect(-v,n);
    float f=pow(1.-saturate(dot(n,v)),3.);
    float sp=saturate(dot(n,normalize(sun+v)));
    float diff=.5+.5*dot(sun,n);
    if(_Finish>3.5){
        // The cream shares the fluted shell's draw style. Keep the warm
        // diffuse scatter independent of the damask on festive wrapping.
        float3 coat=i.col.rgb;
        float cherry=saturate((coat.r-coat.g-.38)*4.);
        float satin=.075*pow(sp,16.)+(.08+.27*cherry)*pow(sp,67.);
        float3 glaze=coat*(.493+.62*diff)+satin*float3(1.,.94,.86)+f*float3(.121,.145,.18);
        return half4(glaze,1.);
    }
    float2 uv=i.p.xy+i.p.z*float2(.67,-.74);
    float pepper=grain(floor(uv*590.));
    float fleck=noise(uv*70.)+.55*noise(uv*212.);
    float3 sky=lerp(float3(.15,.22,.39),float3(1.1,.88,.65),smoothstep(-.06,.12,r.y));
    sky+=.21*sin(r.y*17.+r.x*3.)+.17*sin(r.x*11.-r.z*3.);
    float gleam=pow(saturate(dot(lantern,r)),16.)+.73*pow(sp,51.);
    gleam+=.41*pow(1.-saturate(abs(r.y-.27+r.x*.26)),23.)+.32*pow(1.-saturate(abs(r.x+.79)),28.);
    if(_Finish<.5){
        float3 dye=tex2D(_MainTex,i.uv).rgb;
        float gold=smoothstep(.17,.55,dye.g/max(.035,dye.r));
        float3 wrap=_Tint.rgb*(.43+dye.r*1.10)*(.38+.76*diff)+pow(sp,39.)*.17+f*.13;
        float3 foil=dye*(.33+.43*diff+.53*sky)+(.55*gleam+.31*f)*float3(1,.91,.53);
        return half4(lerp(wrap,foil,gold),1.);
    }
    if(_Finish<1.5){
        float wear=smoothstep(.58,.84,noise(uv*19.)+.34*fleck-.19);
        float3 bronze=i.col.rgb*(.28+.49*diff+.48*sky+.15*fleck+.04*pepper);
        bronze+=float3(1,.81,.52)*(.75*gleam+.2*f+.24*pow(sp,8.));
        bronze=lerp(bronze,float3(.105,.24,.215),.42*wear*(1.-i.col.a));
        return half4(bronze,1.);
    }
    if(_Finish<2.5){
        float3 ice=lerp(float3(.38,.60,.81),float3(1.,.998,.975),saturate(diff+.09*fleck));
        ice*=.84+.14*fleck+.068*pepper;
        ice+=.16*f+.092*pow(sp,15.)+.38*step(.956,pepper)*smoothstep(.56,.94,diff);
        return half4(ice,1.);
    }
    float vein=noise(uv*6.+.23*fleck);
    float split=abs(vein-.45);
    float3 slate=lerp(float3(.073,.126,.245),float3(.19,.31,.44),vein);
    slate*=.57+.64*diff+.27*fleck+.19*pepper;
    slate+=float3(.11,.18,.23)*(1.-smoothstep(.003,.033,split));
    slate+=float3(.16,.23,.36)*(f+.46*gleam+.35*pow(sp,14.));
    return half4(slate*i.col.rgb,1.);
 }
 ENDCG
 } }
}
