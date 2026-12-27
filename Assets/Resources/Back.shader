Shader "North/Back" {
 Properties{_MainTex("Vista",2D)="black"{}}
 SubShader { Tags {"Queue"="Background"}
 Pass { ZWrite Off Cull Off ZTest Always
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; float4 _Weather;float _Now;
 struct V{ float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base i){V o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord;return o;}
 float _GlassOnly;float _PlazaRime;float _Snowfall;float4 _Noel;
 float4 _MainTex_TexelSize;
 // Coordinates in the photographed vista, independent of display zoom and shake.
 float3 villageLights(float2 uv,float3 scene,float t) {
    float wide=step(_MainTex_TexelSize.w,_MainTex_TexelSize.z);
    float2 size=lerp(float2(992,1586),float2(1672,941),wide);
    float2 pixel=float2(uv.x,1-uv.y)*size;
    float side=step(.5,uv.x);
    float2 xy=float2(min(pixel.x,size.x-pixel.x),pixel.y);
    float2 tip=lerp(float2(36,558),float2(494,370),wide);
    float2 d=xy-tip;
    float treeHeight=lerp(378,248,wide);
    float along=d.y/treeHeight;
    float inTree=smoothstep(0.,.09,along)*(1-smoothstep(.91,1.,along))*
        (1-smoothstep(.18+.24*along,.21+.27*along,abs(d.x)/treeHeight));
    float2 r=d/(treeHeight*.084);
    float glow=exp2(-dot(r,r)*.73);
    float crossGlow=exp2(-min(abs(r.x),abs(r.y))*26.-dot(r,r)*1.34);
    float crown=.5+.5*sin(t*1.49+side*1.84);
    float3 gold=float3(1.,.64,.16);
    float3 lit=gold*((.075+.21*crown)*glow+.24*crown*crossGlow);
    float warm=smoothstep(.05,.34,scene.r-scene.b)*smoothstep(.17,.62,scene.r);
    float filament=warm*smoothstep(.34,.91,scene.g);
    float phase=1.75*t+along*26.+sin(d.x*.069+side*4.)*2.6+side*1.71;
    float wave=.5+.5*sin(phase);
    // Emissive bulbs brighten in groups. Do not blink red ornaments or white snow.
    lit+=inTree*(filament*(.74*wave-.34)*float3(1.,.84,.49)
       +gold*(.017+.051*wave)*smoothstep(.025,.31,scene.r-scene.b));
    float base=lerp(.596,.656,wide);
    float inTown=smoothstep(base-.205,base-.16,1-uv.y)*(1-smoothstep(base-.015,base,1-uv.y));
    float room=sin(1.04*t+uv.x*54.+2.5*side+.57*sin(t*.73+uv.y*18.));
    lit+=inTown*(1-inTree)*warm*gold*(.042+.214*room);
    // Travel from the lowest boughs to both finials, remembering that
    // 'along' increases down the original painting.
    float charge=smoothstep(.87,1.07,along+1.28*_Noel.y-.12*side);
    float pulse=1.-smoothstep(.01,.23,abs(along+1.28*_Noel.y-.99-.12*side));
    float3 strand=lerp(float3(1.,.32,.07),float3(.25,1.,.66),.5+.5*sin(39.*along+2.*side+4.*t));
    lit+=_Noel.x*(inTree*charge*(.68*filament+.13*warm+.041)*strand+
                  inTree*pulse*(.06+.29*warm)*gold+inTown*warm*.21*gold);
    lit+=_Noel.z*(glow*gold*1.28+crossGlow*.95+inTown*.072*gold);
    return lit;
 }

 half4 frag(V i):SV_Target {
 float2 p=i.uv;
 float3 col=tex2D(_MainTex,p).rgb;
 float2 d=p-float2(.5,.47);
 float k=saturate(1-dot(d,d)*1.22);
 col*=.77+.22*k;
 float t=_Now;
 float a=saturate((p.y-.52)*4)*smoothstep(.99,.68,p.y);
 float h=.69+.093*sin(4.15*p.x+t*.36)+.029*sin(11*p.x+t*.29);
 float s=pow(max(0,1.-abs(h-p.y)*4.1),3.)*(.72+.21*sin(82*p.x+8*p.y+t)+.07*sin(395*p.x+76*p.y-t));
 col+=float3(.014,.22,.15)*a*s;
 if(p.y>.31 && p.y<.75)col+=villageLights(p,col,t);
 col+=float3(.012,.057,.061)*a*sin(t*.46+5*p.x)*s;
 float frost=saturate(_Weather.y*.76+_Snowfall*.32);
 col=lerp(col,float3(.43,.60,.76)+col*.29,frost*(.68+.21*sin(17*p.y+t*3+sin(p.x*5+t*2))));
 col+=frost*float3(.36,.43,.51)*smoothstep(.25,.57,length(d));
 float3 bloom=_Weather.x*float3(.05,.31,.55)+_Weather.y*float3(.32,.45,.53)+_Weather.z*float3(.68,.11,.02)+_Weather.w*float3(.06,.55,.27);
 float k2=saturate(1-length(float2(d.x*.86,p.y-.22))*2.3);
 col+=bloom*(k2*k2+.32*a);
 float2 paving=float2(d.x*1.48,(p.y-.21)*4.);
 float ring=exp2(-2.*dot(paving,paving));
 col+=ring*float3(1.,.58,.23)*(_Noel.z*.27+_Noel.x*.066+_Noel.w*.093);
 col+=_Noel.w*a*float3(.072,.021,.054);
 if(_PlazaRime>0){
    float edge=saturate(length(fwidth(col))*5.);
    float flakes=frac(sin(dot(floor(p*1340.),float2(17.73,52.41)))*4138.);
    float glaze=smoothstep(.16,.67,1.-p.y+.064*sin(p.x*39.+sin(18.*p.y)));
    col=lerp(col,dot(col,float3(.25,.54,.21))*float3(.59,.95,1.18)+float3(.12,.28,.41)+edge*.41+flakes*.068,glaze*_PlazaRime*.83);
 }
 if(_GlassOnly>0){
    float band=d.x+.76*d.y;
    float light=.87*exp(-37.*(band+.23)*(band+.23))+.34*exp(-230.*(band-.38)*(band-.38));
    float3 glass=float3(.017,.029,.062)+float3(.071,.112,.163)*k*light+float3(.028,.04,.054)*p.y;
    col=lerp(col,glass,_GlassOnly);
 }
 return half4(col,1);
 }
 ENDCG
 } }
}
