Shader "North/LunarHull" {
 Properties {
    _Tint("Paint",Color)=(1,1,1,1)
    _FleetWear("Rover dust exposure", Range(0,1))=0
 }
 SubShader { Tags{"Queue"="Geometry"} Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float _FurDensity;
 float _FleetWear;
 float wheelHash(float2 p){
    float3 a=frac(float3(p.x,p.y,p.x)*float3(.1031,.11369,.13787));
    a+=dot(a,a.yzx+19.19);
    return frac((a.x+a.y)*a.z);
 }
 float wheelNoise(float2 st){
    float2 ip=floor(st),f=frac(st);
    f=f*f*(3.-2.*f);
    return lerp(lerp(wheelHash(ip),wheelHash(ip+float2(1,0)),f.x),
                lerp(wheelHash(ip+float2(0,1)),wheelHash(ip+1.),f.x),f.y);
 }
 struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float4 color:COLOR;float3 local:TEXCOORD2;};
 V vert(appdata_full i){
    V o;o.local=i.vertex.xyz;o.world=mul(unity_ObjectToWorld,i.vertex).xyz;o.pos=UnityObjectToClipPos(i.vertex);
    o.n=UnityObjectToWorldNormal(i.normal);o.color=i.color;return o;
 }
 half4 frag(V i):SV_Target{
    float3 n=i.n*rsqrt(max(dot(i.n,i.n),.0001));
    float3 v=normalize(_WorldSpaceCameraPos-i.world);n=dot(n,v)<0?-n:n;
    float3 sun=normalize(float3(.94,.88,-.45)),r=reflect(-v,n);
    float metal=smoothstep(.44,.89,i.color.a);
    float3 color=i.color.rgb;
    float3 matte=color*(float3(.21,.24,.32)+.91*saturate(dot(n,sun))+.17*saturate(dot(n,float3(-.7,.43,-.44))));
    float land=1.-smoothstep(-.13,.016,r.y);
    float band=.28+.29*land+.31*exp2(-abs(r.y-.083)*12.)+.2*pow(saturate(1.-abs(r.x+.54)),12.);
    float3 reflection=lerp(float3(.08,.142,.233),float3(.53,.489,.437),land)*.39+color*band;
    float edge=pow(1-saturate(dot(n,v)),4.);
    float glare=pow(saturate(dot(sun,r)),36.)+.7*pow(saturate(dot(r,normalize(float3(-.82,.32,.33)))),46.);
    float3 hull=lerp(matte,reflection+.38*matte,metal)+glare*(metal+.12)+edge*float3(.173,.227,.316);
    if(i.color.a<.14){
        float3 p=i.local;
        float ridges=abs(sin(11.*p.x+cos(8.*p.z))*sin(14.*p.y+p.x));
        float heat=exp2(-ridges*22.);
        float grain=frac(sin(dot(floor(p*91.),float3(32.,73.,69.)))*1515.);
        hull=matte*(.41+.55*grain)+float3(1.7,.397,.026)*heat+edge*float3(.64,.15,.027);
    }
    if(i.color.a>.145 && i.color.a<.161){
        // Split reflections and mineral inclusions run along the cut faces.
        float3 p=i.local;
        float3 rest=normalize(float3(p.x,.0001,p.z));
        float az=atan2(rest.z,rest.x)*.95493;
        float facetEdge=abs(frac(az)-.5)*2.;
        float split=dot(p,float3(13.21,3.741,8.1))+dot(r,float3(.34,.107,.33));
        float inclusion=abs(frac(split+.031*sin(64.*p.y+87.*p.z))-.5)*2.;
        float facets=.5+.5*cos(17.*r.y+6.*r.x-split+14.*p.x);
        float glint=smoothstep(.972,1.,facetEdge)+.146*exp2(-inclusion*39.);
        float3 core=lerp(float3(.029,.132,.234),color,saturate(.37+.51*facets+.37*p.y));
        hull=core+(.21+.42*edge)*float3(.26,.81,.9)*smoothstep(.38,.88,facets);
        hull+=float3(.27,.78,.97)*glint+.76*glare+float3(.34,.54,.668)*smoothstep(.807,1.,p.y);
    }
    // The lunar hare condenses out of cold, reflective rock dust.
    if(i.color.a>.165 && i.color.a<.188){
        float3 p=i.local;
        float grain=frac(sin(dot(floor(p*136.),float3(19.1,59.71,17.7)))*8237.7);
        float strata=.5+.27*sin(p.x*23.+9.*p.z+4.*sin(22.*p.y))+.23*cos(p.z*52.+p.y*86.);
        clip(_FurDensity-(.58*grain+.42*strata));
        hull=matte*(.674+.306*grain+.174*strata)+float3(.39,.64,1.)*(.58+.32*grain)*edge;
        hull+=float3(.13,.29,.57)*pow(saturate(1.-abs(n.y)),12.)*strata*.37;
    }
    // Reflect the horizon in crimped thermal blankets in object space.
    if(i.color.a>.945 && i.color.a<.969){
        float3 q=i.local*136.;
        float crimp=sin(q.x+q.y*1.19+cos(q.z*1.6))*cos(q.z+.38*q.y);
        float fold=saturate(.49+.38*sin(dot(r,float3(5.,11.,4.))+crimp)+.23*r.y);
        hull=lerp(float3(.32,.139,.028),float3(1.,.753,.237),fold);
        hull+=pow(fold,6.)*.44+glare*.62+.08*crimp;
    }
    if(_FleetWear>0.){
        // In the local frame, pulley dust and chips travel with their surface.
        // Keep glints resolved at a distance and grain only on near bodywork.
        float3 p=i.local;
        float2 xy=float2(p.x+p.z*.632,p.y+p.z*.803);
        float detail=1.-smoothstep(.013,.061,length(fwidth(p)));
        float streak=wheelNoise(xy*float2(39.,9.));
        float value=wheelNoise(xy*float2(6.9,8.6)+7.);
        float fine=wheelHash(floor(xy*172.));
        fine=lerp(.5,fine,detail);
        float grit=saturate(streak*.37+value*.48+fine*.21);
        float top=saturate(n.y*.67+.34);
        float soil=saturate(_FleetWear*(.23+grit*.67)+.07);
        float variation=.26*(fine-.5)+.18*(streak-.5)+.21*(value-.5);
        float coating=1.-smoothstep(.51,.93,i.color.a);
        float level=saturate(dot(sun,n));
        float3 regolith=float3(.59,.56,.539)*(.37+.58*level+.137*top+variation);
        hull=lerp(hull,regolith,saturate(.16+top*.451+grit*.317)*soil*(.241+.619*coating));
        float abrasion=detail*smoothstep(.58,.879,grit);
        float scuff=abs(sin(137.*p.y+23.*p.x+31.*p.z+value*.391));
        float scratch=1.-smoothstep(.031,.148,scuff);
        hull*=1.+variation*(.31+.73*_FleetWear);
        hull+=float3(.36,.33,.291)*abrasion*(scratch+.095)*coating;
        hull+=edge*float3(.159,.122,.073)*metal*(1.-soil*.62);
        if(i.color.a>.945 && i.color.a<.969){
            float sheen=.5+.5*sin(8.*r.x+19.*r.y+5.7*grit+2.6*streak);
            hull*=lerp(float3(.54,.46,.36),float3(1.21,1.23,1.22),.61*sheen+.39*level);
            hull+=float3(.321,.242,.195)*pow(sheen,12.)*detail;
        }
    }
    return half4(lerp(hull,color*(.88+.37*saturate(dot(v,n))),step(.974,i.color.a)),1);
 }
 ENDCG
 } }
}
