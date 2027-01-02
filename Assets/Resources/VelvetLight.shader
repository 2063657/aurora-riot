Shader "North/VelvetLight" {
 Properties {
 _MainTex ("Cloth", 2D)="white"{}
 _Weave ("Normal", 2D)="gray"{}
 _Tint ("Tint",Color)=(1,1,1,1)
 _Metal ("Metal",Float)=0
 _Fabric ("Embroidery",Float)=0
 [HideInInspector] _LooseCollar ("Detached jacket",Float)=0
 [HideInInspector] _Stain ("Soot, snow, flash",Vector)=(0,0,0,0)
 [HideInInspector] _BrowXYZ ("Head position",Vector)=(0,0,0,0)
 [HideInInspector] _Costume ("Glass, static, hat, socks",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags {"Queue"="Geometry" "RenderType"="Opaque"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Weave;
 float _Lunar;float _Workshop;float _Now;float _Giant;float4 _SpillLight;float4 _Spectacle;float4 _BellPlane;float _Fabric,_LooseCollar,_Metal,_DeepPit,_CreamAge;
 float _PlazaRime;float4 _Tint, _Weather, _Stain, _BrowXYZ;
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 w:TEXCOORD1; float3 n:TEXCOORD2; float4 t:TEXCOORD3; float2 sock:TEXCOORD4;float3 rest:TEXCOORD5;};
 float4 _Costume,_SockGain,_ArmorFit;
 float4x4 _SockL,_SockR;
 float4x4 _HeadFrame;float4 _Animal;float _Stride,_HoofLift;
 V vert(appdata_full v) {
 if(_Animal.w>0){
    float3 foot=v.vertex.xyz;
    float4 w=mul(unity_ObjectToWorld,v.vertex);
    float wgt=1-smoothstep(.04,.32,w.y-_HoofLift);
    float phase=_Stride+3.14159*step(0,foot.x*foot.z);
    w.y+=wgt*.054*max(0,sin(phase));
    w.xyz+=wgt*.073*cos(phase)*normalize(unity_ObjectToWorld._m02_m12_m22);
    v.vertex=mul(unity_WorldToObject,w);
 }
 V o;o.rest=v.texcoord3.xyz;o.uv=v.texcoord.xy;o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.n=UnityObjectToWorldNormal(v.normal);o.sock=float2(0,0);
 if(_Fabric>.5 && dot(_Costume.xyw,float3(1,1,1))>.0001){
    float3 h=mul((float3x3)_HeadFrame,o.w-_BrowXYZ.xyz);
    if(_Costume.y>0 && o.uv.x<1.5){
        // Only white fibre below the mouth. The field is evaluated in head
        // coordinates so the charged locks stay attached as the head shakes.
        float wool=smoothstep(.16,.53,tex2Dlod(_MainTex,float4(o.uv,0,0)).g);
        float mask=wool*(1-smoothstep(.115,.189,h.y))*smoothstep(-.141,-.025,h.y)
                 *(1-smoothstep(-.188,-.112,h.z))*(1-smoothstep(.157,.227,abs(h.x)));
        float lockWave=.9+.095*sin(h.x*122+h.y*22)+.055*sin(h.y*148-h.x*31);
        float3 displacement=float3(1.26*h.x,(h.y-.12)*.50,-.079)*mask*lockWave*_Costume.y;
        o.w+=mul(displacement,(float3x3)_HeadFrame);
    }
    if(_Costume.x>0){
        // Preserve a fraction of the depth between eyelids, irises and skin
        // while compressing the nose and the palms against one world plane.
        float plane=-4.850;
        float pressure=smoothstep(.0,.057,plane+.019-o.w.z)*_Costume.x;
        float hand=step(8.,o.uv.x);
        float cheek=1-smoothstep(.126,.229,abs(h.x));
        o.w.x+=pressure*lerp(.18*h.x*cheek,.007*sign(h.x),hand);
        o.w.y+=pressure*lerp(-.092*(h.y-.24),.009,hand);
        o.w.z+=max(0,plane-o.w.z)*_Costume.x*.79;
        // The gloves contact the pane first. Preserve their depth order over
        // the beard, particularly in the web between the thumbs and palms.
        if(hand>.5){
            o.w.z=lerp(o.w.z,plane-.089+.15*(h.z+.265),_Costume.x);
            o.w.x=lerp(o.w.x,.164*sign(h.x)+.77*(h.x-.164*sign(h.x)),_Costume.x);
        }
        o.n=normalize(lerp(o.n,float3(0,0,-1),pressure*.46));
    }
    if(_Costume.w>.0001 && o.rest.y<.334){
        float3 a=mul(_SockL,float4(o.w,1)).xyz,b=mul(_SockR,float4(o.w,1)).xyz;
        float useR=step(0.,o.rest.x);
        float3 local=lerp(a,b,useR);
        float m=(1-smoothstep(.061,.123,local.y))*(1-smoothstep(.258,.33,length(local)))*lerp(_SockGain.x,_SockGain.y,useR);
        float3 shift=-m*local*float3(.25,.13,.16);
        o.w+=lerp(mul(shift,(float3x3)_SockL),mul(shift,(float3x3)_SockR),useR);
        o.sock=float2(m,local.y+.73*local.z);
    }
    v.vertex=mul(unity_WorldToObject,float4(o.w,1));
 }
 if(_Spectacle.z>.0001 && _Spectacle.w<=0.){
    float x=o.w.x-_Spectacle.y;
    // Collapse narrow, irregular rivulets, never a horizontal guillotine.
    // During re-freezing reveal the posed mesh in the fragment stage;
    // stretching isolated vertices back up would create long spikes.
    float stripe=.7*sin(x*12.+o.w.z*3.)+.3*sin(x*19.-o.w.z*5.);
    float h=max(0.,o.w.y-.047);
    float drain=_Spectacle.z;
    float run=drain+drain*(1.-drain)*(.27*stripe+.41*(h-.91)+.07*sin(_Now*5.));
    float amount=smoothstep(.0001,.009,x)*saturate(run);
    float3 pool=float3(.044+.98*x+.049*h+.023*stripe,.047+.011*stripe,
                       o.w.z*1.14-.073*h-.04);
    o.w=lerp(o.w,pool,amount);
    o.n=normalize(lerp(o.n,float3(0,1,0),.86*amount));
    v.vertex=mul(unity_WorldToObject,float4(o.w,1));
 }
 o.pos=UnityObjectToClipPos(v.vertex);
 o.t=float4(UnityObjectToWorldDir(v.tangent.xyz),v.tangent.w*unity_WorldTransformParams.w);return o;
 }
 // Local to the avatar material. Sample in UV space so the dirt sticks to the cloth when it moves.
 #include "Ambient.cginc"
 // Let the advancing ice reach the shoulder before it forms the glove.
 float iceFront(float3 p){
    float arm=smoothstep(.32,.76,p.x)*smoothstep(.57,.86,p.y);
    return 2.38*_Spectacle.w+.035*sin(14.*p.x+6.*p.z)-.68*arm;
 }
 half4 finishSuit(float3 lit,V i,float3 n,float3 v) {
    if(_Fabric>.5 && _Costume.z>.003){
        float3 h=mul((float3x3)_HeadFrame,i.w-_BrowXYZ.xyz);
        if(length(h.xz)<.39)clip(.347-h.y);
    }
    if(_Fabric>.5 && dot(_Stain.xyz,float3(1,1,1))>.001){
        float3 head=mul((float3x3)_HeadFrame,i.w-_BrowXYZ.xyz);
        float frost=saturate(_Stain.y);
        float charred=max(_Stain.x,_Stain.z*(1-smoothstep(.27,.49,length(head-float3(0,.13,-.14)))));
        float grain=frac(sin(dot(floor(i.uv*1100),float2(32.31,71.4)))*1579.8);
        float detail=.5+.5*sin(i.uv.x*143+sin(i.uv.y*269)*2)*cos(i.uv.y*225);
        float edge=pow(1-saturate(dot(n,v)),3);
        float value=dot(lit,float3(.3,.56,.14));
        float3 coal=float3(.97,.96,1.02)*(.021+.19*value+.021*grain+.028*detail+.024*saturate(n.y));
        float face=(1-smoothstep(.12,.245,length(head.xy-float2(0,.254))))*(1-smoothstep(-.13,-.035,head.z));
        float eyes=(1-smoothstep(.68,1.2,length(float2((abs(head.x)-.05)/.05,(head.y-.276)/.031))))*face;
        // Preserve eye contrast and a little warmth under the soot.
        coal+=lit*(.065+.22*face+.52*eyes)+float3(.17,.083,.044)*edge;
        coal+=float3(.18,.24,.31)*edge;
        // Impact carbon coats the white fur and metal too. Use the relief of
        // the weave for contrast instead of carrying the red albedo through.
        float diffuse=saturate(dot(n,normalize(float3(-.65,.88,-.57))));
        float3 carbon=float3(.78,.85,1.)*(.009+.019*value+.037*diffuse+.012*grain+.009*detail);
        // Lift highlights on ash without losing the black silhouette.
        float beard=(1.-smoothstep(.32,.49,length(head.xy-float2(0,.01))))*(1.-smoothstep(-.19,-.024,head.z));
        carbon+=float3(.129,.161,.202)*edge+.051*face;
        carbon+=float3(.91,.94,1.)*(.058*diffuse+.038*grain+.057*beard*value);
        carbon+=lit*(.028+.18*face);
        carbon=lerp(carbon,lit,saturate(eyes*.92));
        coal=lerp(coal,carbon,_Stain.w);
        lit=lerp(lit,coal,saturate(charred*(.86+.18*grain+.14*detail)));
        float top=smoothstep(-.25,.12,n.y+.32*detail+.17*grain-.38);
        float shoulders=smoothstep(-.43,-.12,head.y);
        float crown=smoothstep(.24,.39,head.y);
        float snowMask=shoulders*max(top,saturate(crown*.81+.1*grain));
        float packed=saturate(_Stain.y-1.);
        snowMask=max(snowMask,packed*saturate(.56+.41*top+.32*detail+.18*grain)*(1.-.91*face));
        float3 white=float3(.72,.86,1)*(.76+.20*grain+.15*detail+.18*n.y);
        lit=lerp(lit,white,snowMask*frost);
    }
    if(_PlazaRime>0 && _Fabric<.5){
        float glaze=saturate(.39+.56*n.y+.34*pow(1.-saturate(dot(n,v)),2));
        lit=lerp(lit,lit*.48+float3(.44,.73,.96),glaze*_PlazaRime);
    }
    float bounceLight=pow(1.-saturate(abs(dot(n,v))),2.);
    lit+=_SpillLight.x*float3(.55,.137,.026)*(.51*saturate(-n.y)+bounceLight);
    lit+=_SpillLight.y*float3(.08,.28,.46)*bounceLight;
    if(_Fabric>.5 && _Spectacle.x>0){
        float seam=smoothstep(-.014,.014,i.w.x-_Spectacle.y);
        float refrozen=smoothstep(0.,.11,_Spectacle.w);
        float liquid=_Spectacle.z*(1.-_Spectacle.w);
        float crystal=frac(sin(dot(floor(i.uv*700.),float2(24.5,79.2)))*8453.);
        float frost=pow(1.-abs(dot(n,v)),2.);
        float3 ice=lit*.31+float3(.19,.54,.82)*(.69+frost+.21*crystal+.19*n.y);
        float2 st=i.w.xy+float2(.21,-.32)*i.w.z;
        float2 veins=abs(frac(float2(st.x*4.9+st.y*3.2,st.y*6.-st.x*1.9)+sin(st.yx*13.)*.24+sin(st.xy*39.)*.071)-.5);
        ice+=float3(.55,.81,.93)*pow(1.-min(veins.x,veins.y),67.)*.46;
        float3 ash=lit*float3(.7,.39,.29)+float3(.117,.049,.027)*crystal+float3(.94,.22,.04)*frost;
        ash+=float3(.81,.21,.017)*saturate(.51+.27*sin(i.w.y*18.-_Now*9.)+.38*n.x);
        float drip=sin(st.x*55.+.7*sin(st.y*8.+_Now*6.));
        ash+=float3(.72,.36,.047)*liquid*smoothstep(.73,.99,drip);
        ice+=float3(.28,.34,.49)*liquid*frost;
        float frostEdge=1.-smoothstep(.0,.115,abs(i.w.y-iceFront(i.w)));
        ice+=float3(.51,.89,1.)*frostEdge*seam*refrozen;
        lit=lerp(lit,lerp(ice,ash,seam*(1.-refrozen)),_Spectacle.x);
    }

    if(_Fabric>.5 && _DeepPit>.5){
        clip(i.w.y+.71);
        lit*=.09+.91*smoothstep(-.58,.19,i.w.y);
    }
    // Advect the lower edge in the undeformed garment frame. Adjacent
    // streams merge on the bib and separate into droplets below the belt.
    if(_Fabric>.5 && _CreamAge>0 && i.rest.z<-.10 && i.rest.y<1.96 && abs(i.rest.x)<.43){
        float y=1.84-i.rest.y, x=i.rest.x, time=_CreamAge;
        float deform=.010*cos(43*x+7*y)+.012*sin(36*x-19*y);
        float rim=length(float2(x,.63*(y-.21)))-.24-deform;
        rim=max(rim,y-2.54*time);
        [unroll] for(int k=0;k<5;k++){
            float seed=frac(k*.79+.36);
            float start=.06+.104*seed;
            float reach=(.53+.77*seed)*smoothstep(start,.76-seed*.10,time);
            float u=x-.103*(k-2)-.017*sin(8*y+k*1.8)-.007*sin(21*y+3*k);
            float r=.013+seed*.026+.048*(1-smoothstep(.28,.69,y))+.006*cos(31*y+k);
            float neck=max(abs(u)-r,y-reach);
            float bead=length(float2(u,(y-reach)*.8))-r*1.52;
            rim=min(rim,min(neck,bead));
            // Small flecks adhere to either side of the initial impact.
            float2 dotPos=float2((k%2==0?1.:-1.)*(.27+.069*seed),.38+.46*frac(.65*k+.14)+.114*time*time);
            rim=min(rim,length((float2(x,y)-dotPos)*float2(1,.74))-(.013+.021*seed));
        }
        float wet=smoothstep(.002,.09,time)*(1-smoothstep(.692,.899,time))*smoothstep(.11,.23,-i.rest.z)*smoothstep(-.06,.13,y);
        lit*=1-.39*wet*(1-smoothstep(.0,.023,rim));
        float3 cream=float3(1.,.974,.849)*(.76+.16*saturate(n.y+.41)+.09*saturate(-n.z));
        cream-=float3(.21,.25,.28)*smoothstep(-.013,.001,rim);
        cream+=.20*exp(-abs(rim+.012)*285.)+.099*pow(saturate(dot(n,normalize(float3(-.38,.62,-.85)))),15.);
        lit=lerp(lit,cream,wet*(1-smoothstep(-.004,.001,rim)));
    }
    if(_Giant>.5)lit=lerp(lit,float3(.34,.53,.77),.045*smoothstep(4.,16.,i.w.z));
    return half4(scenicLight(lit,i.w,n),1);
 }
 half4 frag(V i):SV_Target {
 if(_Fabric>.5){
    if(_ArmorFit.x>.0 && abs(i.rest.x)<.37)clip(2.35-.86*_ArmorFit.x-i.rest.y);
    if(_ArmorFit.y>.0 && abs(i.rest.x)<.49 && i.rest.y>.82 && i.rest.y<1.59)
        clip(.61-.56*_ArmorFit.y-abs(i.rest.z));
    if(i.uv.x>=8. || (i.rest.y>1.27 && abs(i.rest.x)>.51))
        clip(.5-(i.rest.x<0?_ArmorFit.z:_ArmorFit.w));
 }
 // Discard stretched triangles bridging the vertical seam only above
 // the highest flowing strand, and later above the moving ice front.
 if(_Spectacle.z>0 && _Spectacle.w<1. && i.w.x>_Spectacle.y+.003){
    float top=_Spectacle.w>0 ? iceFront(i.w)+.05
                              : 2.38*(1.-_Spectacle.z)+.08;
    clip(top-i.w.y);
 }
 if(_Fabric>.5&&_BellPlane.y>.1)clip(-dot(_BellPlane,float4(i.w,1)));
 if(_Fabric>.5&&_Costume.z>.001){
    float3 h=mul((float3x3)_HeadFrame,i.w-_BrowXYZ.xyz);
    float cut=.323-.078*smoothstep(.084,.166,abs(h.x))-.080*smoothstep(.176,.21,h.x);
    if(abs(h.x)<.35)clip(cut-h.y);
 }
 float3 n=normalize(i.n);
 if(_Fabric>.5 && i.uv.x<1.5){
 float2 b=tex2D(_Weave,i.uv).rg*2-1;
 n=normalize(n+.33*(i.t.xyz*b.r+cross(n,i.t.xyz)*i.t.w*b.g));
 }
 float3 v=normalize(_WorldSpaceCameraPos-i.w);
 float3 key=normalize(float3(-.64,.96,-.86)),fill=normalize(float3(.83,.38,-.35));
 if(_Lunar>.5){key=normalize(float3(.94,.88,-.45));fill=normalize(float3(-.72,.5,-.51));}
 float3 base=tex2D(_MainTex,i.uv).rgb*_Tint.rgb;
 if(_Workshop>.5 && i.uv.x<1.5){
    float cloth=smoothstep(.09,.28,base.r-max(base.b,base.g)*1.64);
    float weave=.5+.5*cos(179.*i.uv.x)*cos(242.*i.uv.y);
    float3 wool=base.r*float3(.026,.43,.245)*(.91+.14*weave);
    float2 p=float2(abs(i.rest.x),i.rest.y);
    if(i.rest.z<-.16 && p.y>.55 && p.y<1.37 && p.x<.27){
        float hem=1.-smoothstep(.008,.013,abs(p.x-.063));
        float clasp=1.-smoothstep(.018,.024,length(float2(p.x-.116,frac((p.y-.03)*8.)*.125-.0625)));
        wool=lerp(wool,float3(.98,.62,.14)*(.64+.36*weave),max(clasp,hem));
    }
    base=lerp(base,wool,cloth);
 }
 if(_Giant>.5 && i.uv.x<1.5){
    float velvet=smoothstep(.09,.28,base.r-max(base.b,base.g)*1.64);
    float brocade=pow(.5+.5*cos(147.*i.uv.x)*cos(174.*i.uv.y),6.);
    float3 blue=base.r*float3(.038,.33,.56)+brocade*float3(.19,.20,.085);
    if(_Giant>1.5)blue=base.r*float3(.028,.44,.23)+brocade*float3(.28,.17,.05);
    base=lerp(base,blue,velvet);
 }
 // Thin collar triangles share space with the animated beard. Cut only
 // the red velvet remaining along that boundary when the coat is off.
 if(_LooseCollar>.5 && abs(i.rest.x)<.39 && i.rest.y>1.32 && i.rest.y<1.81
    && base.r>.11 && base.r>1.94*base.g && base.r>1.8*base.b) discard;
 if(i.sock.x>.001){
    float band=smoothstep(.39,.57,frac(i.sock.y*16.));
    float thread=.918+.082*sin(i.sock.y*760.);
    float3 yarn=lerp(float3(.78,.029,.043),float3(.98,.861,.74),band)*thread;
    base=lerp(base,yarn,saturate(i.sock.x*1.34));
 }
 if(_Fabric>.5 && i.uv.x>=8.0){
    if(i.uv.x>9.)return finishSuit(float3(.69,.35,.083)*(.63+.52*n.y)+.63*pow(saturate(dot(n,normalize(key+v))),16),i,n,v);
    float2 uv=frac(i.uv);
    float grain=frac(sin(dot(floor(uv*550),float2(41.72,83.54)))*1738.9);
    base=float3(.245,.112,.068)*(.91+.14*grain+.06*sin(uv.y*18));
    float top=saturate(dot(n,normalize(key+v)));
    float edge=pow(1-saturate(dot(n,v)),2.3);
    return finishSuit(base*(.60+.67*saturate(dot(n,key))+.28*saturate(dot(n,fill)))+
      float3(1,.79,.58)*(.125*pow(top,21)+.07*pow(top,57))+edge*float3(.14,.095,.086),i,n,v);
 }
 if(_Fabric>.5 && i.uv.x>1.5){
   float id=floor(i.uv.x);
   float3 color=id<3 ? float3(.924,.637,.534)*(.78+.67*i.uv.y) :
                id<4 ? float3(.31,.11,.085) :
                id<5 ? float3(.215,.036,.075) :
                id<6 ? float3(1,.922,.83) :
                id<7 ? float3(.8,.29,.35) : float3(.68,.26,.23);
   return finishSuit(color*(.87+.19*abs(dot(n,key))),i,n,v);
 }
 // The stretch liner fills the gaps between the articulated knee and hip.
 if(_Fabric>.5&&_ArmorFit.y>0&&i.rest.y<.89)
    base=lerp(base,float3(.072,.086,.105)*(.61+base.r),_ArmorFit.y);
 float nv=saturate(dot(n,v)); float rim=pow(1.-nv,3);
 float3 sky=float3(.14,.64,1.2)*_Weather.x+float3(.7,.28,1.1)*_Weather.y+float3(1,.36,.09)*_Weather.z+float3(.26,1,.59)*_Weather.w;
 float3 col=base*(float3(.44,.46,.56)+float3(.67,.61,.54)*saturate(dot(n,key)*.85+.15)+float3(.21,.17,.14)*saturate(dot(n,fill)));
 if(_Lunar>.5)col=base*(float3(.34,.39,.5)+float3(.8,.785,.75)*saturate(dot(n,key)*1.2)+float3(.18,.22,.25)*saturate(dot(n,fill)));
 float sp=pow(saturate(dot(n,normalize(key+v))),35);
 col+=.07*sp+rim*(.25+.31*saturate(n.y))*(lerp(float3(.55,.84,1),float3(1,.65,.24),saturate(n.x*4))+.33*sky);
 col+=sky*(.036+.087*saturate(-n.y))*base;
 if(_Metal>.01) {
 float3 r=reflect(-v,n);
 float f=.62+.29*sin(r.y*6)+.09*sin(r.y*17)+.37*smoothstep(-.04,.02,r.y)+.32*pow(abs(r.x),4);
 float glare=pow(saturate(dot(r,key)),48)+.9*pow(saturate(dot(r,fill)),62);
 col=lerp(col,base*f+base*.24*sky+glare*1.2+rim*float3(.6,.55,.46),_Metal);
 }
 col=min(col,.805+.192*(1-exp(-max(0,col-.805)*5.2)));return finishSuit(col,i,n,v);
 }
 ENDCG
 }
 }
}
