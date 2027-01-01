Shader "North/Back" {
 Properties{_MainTex("Vista",2D)="black"{}}
 SubShader { Tags {"Queue"="Background"}
 Pass { ZWrite Off Cull Off ZTest Always
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex; float4 _Weather;float _Now;
 struct V{ float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base i){V o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord;return o;}
 float _Lunar,_Away;float _GlassOnly;float _PlazaRime;float _Snowfall;float4 _Noel,_Salvo,_SpillLight;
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

 #include "Luna.cginc"
 #include "Vista.cginc"
 half4 frag(V i):SV_Target {
 float2 p=i.uv;
 float3 col=tex2D(_MainTex,p).rgb;
 float2 d=p-float2(.5,.47);
 float k=saturate(1-dot(d,d)*1.22);
 col*=.77+.22*k;
 float t=_Now;
 float a=saturate((p.y-.52)*4)*smoothstep(.99,.68,p.y);
 float h=.69+.093*sin(4.15*p.x+t*.36)+.029*sin(11*p.x+t*.29);
 if(_Lunar>.5)col=lunarSky(p,col,t);
 else if(_Away>.5)col=scenery(p,col,t);
 if(_Away<.5){
 float s=pow(max(0,1.-abs(h-p.y)*4.1),3.)*(.72+.21*sin(82*p.x+8*p.y+t)+.07*sin(395*p.x+76*p.y-t));
 col+=float3(.014,.22,.15)*a*s;
 if(p.y>.31 && p.y<.75)col+=villageLights(p,col,t);
 col+=float3(.012,.057,.061)*a*sin(t*.46+5*p.x)*s;
 }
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
 // Register the inlay to each painting's paving, in original texels.
 if(_Away<.5 && p.y<.357){
    float wide=step(_MainTex_TexelSize.w,_MainTex_TexelSize.z);
    float2 size=lerp(float2(992,1586),float2(1672,941),wide);
    float2 px=float2(p.x,1.-p.y)*size;
    float floorStart=lerp(1028.,674.,wide);
    float z=px.y-floorStart;
    // The paving fans out slightly off-centre. Track the centre of
    // the real cut between the ice slabs, including the foreground offset.
    float x=abs(px.x-lerp(491.5+.012*max(0.,z-190.),833.+.013*z,wide));
    float joint=.88*abs(x-lerp(34.8+.523*z,29.+.642*z,wide));
    joint=min(joint,abs(x-lerp(101.+1.478*z,81.+1.84*z,wide))*.54);
    joint=min(joint,abs(x-lerp(174.+2.41*z,146.+3.1*z,wide))*.34);
    joint=min(joint,abs(x-lerp(246.+3.45*z,202.+4.32*z,wide))*.25);
    joint=min(joint,abs(x-lerp(319.+4.42*z,255.+5.59*z,wide))*.20);
    joint=min(joint,abs(x-lerp(386.+5.47*z,305.+6.73*z,wide))*.16);
    if(wide>.5)joint=min(joint,abs(x-366.-7.88*z)*.128);
    float r=wide>.5?min(min(abs(z-7.),abs(z-20.)),min(abs(z-37.),abs(z-57.))):
                        min(min(abs(z-7.),abs(z-19.)),min(abs(z-36.),abs(z-45.)));
    r=min(r,wide>.5?min(abs(z-88.),abs(z-lerp(119.,115.,smoothstep(65.,116.,x)))):min(abs(z-63.),abs(z-76.)));
    r=min(r,wide>.5?min(abs(z-152.),abs(z-215.)):min(abs(z-97.),abs(z-119.)));
    float splitRow=lerp(208.,197.,smoothstep(128.,148.,x));
    if(wide<.5)r=min(r,min(min(abs(z-152.),abs(z-splitRow)),min(abs(z-262.),abs(z-383.))));
    // A dark bevel on the ice lips separates a narrow luminous opening
    // from the two scales of light scattered back through the slab.
    float front=smoothstep(0.,lerp(385.,240.,wide),z);
    float texel=size.y/_ScreenParams.y;
    float width=.77+1.68*front;
    float distancePx=min(joint,1.12*r);
    float groove=distancePx/width;
    float core=1.-smoothstep(.37*width,1.13*width+.64*texel,distancePx);
    float rim=exp2(-3.8*(groove-1.65)*(groove-1.65));
    float shine=exp2(-.53*groove);
    float reach=4.5+15.*front;
    float2 under=exp2(-float2(joint,1.3*r)/reach);
    float spill=max(under.x,under.y)+.34*min(under.x,under.y);
    float edgeLight=exp2(-abs(groove-2.37)*1.32);
    float grain=saturate(5.*(col.b-col.r)-.22);
    float ripple=.5+.5*sin(.062*px.x+.024*px.y+sin(.029*px.x-.048*px.y)*1.64-t*.83);
    float breath=.5+.5*cos(16.*length(paving)-t*1.31);
    float mask=smoothstep(0.,14.,z)*lerp(.25,1.,smoothstep(9.,148.,z));
    float power=mask*(.84+.12*ripple+.12*breath)*(1.+_Salvo.z*(.38+.91*breath));
    float3 tint=lerp(float3(.064,.65,1.),float3(.43,.93,1.),.27+.55*ripple);
    float3 scatter=tint*(.44*shine+.44*spill*(.65+.44*grain));
    float3 edge=float3(.45,.82,1.)*edgeLight*(.067+.17*grain);
    col*=1.-mask*rim*.42;
    col+=(scatter+edge)*power*(1.-saturate(col));
    col=lerp(col,float3(.85,.995,1.),saturate(core*power));
    // Short vertical flare over the brightest crossings, fading away
    // from the source. The surface texture stays visible in between.
    float mist=exp2(-joint/(2.+front*3.)-r/(6.+18.*front));
    col+=tint*power*(.12+.28*ripple)*mist;
    // Sample the seam below the fragment to lift a little light above
    // the floor. Keep the effect in sparse pools, away from the steps.
    float source=wide>.5?(z<89.?89.:z<119.?119.:z<152.?152.:215.):
        (z<97.?97.:z<119.?119.:z<152.?152.:z<splitRow?splitRow:z<262.?262.:383.);
    float lift=source-z;
    float column=exp2(-max(lift,0.)/(7.+16.*front))*smoothstep(-1.,2.,lift);
    float grainX=px.x+.17*lift*sin(px.x*.021+t*.46);
    float curtain=.5+.5*cos(.065*grainX+.6*sin(grainX*.031+t*1.3)-t*.65);
    float beams=.4+.27*sin(.347*grainX+.26*t)+.26*cos(.178*grainX-.48*t);
    float haze=column*curtain*curtain*beams*smoothstep(51.,130.,z);
    col+=power*haze*float3(.14,.39,.51)*(1.-saturate(col));
 }
 if(_Away<.5 && _Salvo.z>0){
    float band=sin(18.*p.x+8.*p.y-1.63*t+sin(8.*p.x+t));
    float veil=pow(saturate(1.-abs(p.y-h-.043*band)*5.1),2.);
    float3 aurora=lerp(float3(.06,.72,.46),float3(.51,.09,.84),.5+.5*band);
    col+=aurora*veil*a*_Salvo.z*(.41+.24*sin(83.*p.x+11.*p.y+t));
    float street=abs(abs(d.x)-lerp(.32,.146,step(1.,_ScreenParams.x/_ScreenParams.y)));
    float chase=pow(saturate(.5+.5*cos(38.*p.y-7.*t+sign(d.x)*1.57)),3.);
    col+=float3(1.,.66,.23)*exp(-street*21.)*_Salvo.z*chase*.29*smoothstep(.7,.43,p.y);
    col+=float3(1.,.54,.22)*_Salvo.y*(.081+.22*ring+.13*smoothstep(.12,.61,col.r));
 }
 col+=ring*(_SpillLight.x*float3(.32,.074,.012)+_SpillLight.y*float3(.02,.09,.18));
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
    if(_Lunar>.5){
        // Recessed seal and amber status lamps around the damaged porthole.
        float2 edge=abs(p-.5);
        float rim=max(max(edge.x,edge.y),.7071*(edge.x+edge.y)-.141);
        float trim=1.-smoothstep(.002,.007,abs(rim-.446));
        float seam=1.-smoothstep(.003,.008,abs(rim-.468));
        float lamps=smoothstep(.68,.74,frac(atan2(d.y,d.x)*9.55));
        glass+=float3(.06,.21,.32)*(trim+.53*seam);
        glass+=float3(1.,.28,.048)*lamps*seam*(.58+.28*sin(13*t));
        glass+=float3(.028,.102,.13)*exp(-44.*abs(rim-.45));
    }
    col=lerp(col,glass,_GlassOnly);
 }
 return half4(col,1);
 }
 ENDCG
 } }
}
