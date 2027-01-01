Shader "North/MoonBedrock" {
 Properties {
    _MainTex("Lunar grain",2D)="gray"{}
    _Tint("Basalt",Color)=(1,1,1,1)
    _Geo("Terrain",Vector)=(0,0,0,0)
 }
 SubShader {
   Tags { "Queue"="Geometry-8" }
   Pass {
    Blend SrcAlpha OneMinusSrcAlpha
    Cull Off
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma target 3.0
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float4 _Tint, _Geo;
    struct V {
        float4 pos:SV_POSITION;
        float3 world:TEXCOORD0;
        float3 rock:TEXCOORD1;
        float3 displacement:TEXCOORD2;
    };
    // One fault from the far ridge splits into three travelling cracks.
    // Secondary fractures are narrower and stop short of neighbouring plates.
    float3 fracture(float2 xz) {
        float z=xz.y;
        float2 p=xz*float2(1.,.9);
        float n=.074*sin(z*7.2)+.039*cos(z*19.)+.023*sin(z*41.);
        float fan=max(0.,1.75-z);
        float center=p.x+.19*sin(z*2.16)+n;
        float a=abs(center);
        float b=abs(p.x-.57*fan+.17*sin(4.*z+.2)-n);
        float c=abs(p.x+.51*fan+.163*cos(3.18*z)-n);
        float fault=min(a,min(b,c));
        float fork=abs(frac((z-.67*p.x+.1*sin(7.3*p.x)+.4*n)*.81)-.5);
        float shortCrack=min(fork*2.8,fault);
        float reach=saturate(fan*3.);
        fault=lerp(a,lerp(fault,shortCrack,.903*(1.-smoothstep(.11,.56,fault))),reach);
        float arrival=.139+(3.95-z)*.048;
        float front=smoothstep(arrival,arrival+.04,_Geo.y);
        float pressure=front*_Geo.z;
        float aperture=(.152+.045*sin(z*9.)+.033*cos(z*21.))*pressure;
        float lip=fault-aperture;
        float h=smoothstep(-.045,.035,lip);
        float serrate=.7+.33*sin(z*13.1+p.x*17.);
        float plate=(.055+.067*sin(p.x*4.1-z*2.8))+.118*step(center,0.);
        float rise=(plate+(.035+.042*serrate)*exp2(-18.*abs(lip)))*pressure;
        float height=lerp(-.376*pressure,rise,h);
        return float3(height,h,pressure);
    }
    V vert(appdata_full a){
        V o;
        float3 v=a.vertex.xyz;
        o.rock=v;
        float3 displacement=float3(0,1,_Geo.z);
        if (_Geo.x<.5){
            displacement=fracture(v.xz);
            v.y+=displacement.x;
        }else if (_Geo.x<1.5){
            float scale=smoothstep(-1.44,.01,v.z)*_Geo.z;
            v.y+=scale*(max(.0,.364+.316*v.x+.109*v.z)+.036*sin(11.*v.x+4.*v.z));
        }
        o.world=mul(unity_ObjectToWorld,float4(v,1)).xyz;
        o.pos=UnityWorldToClipPos(o.world);
        o.displacement=displacement;
        return o;
    }
    half4 frag(V i):SV_Target{
        float3 deriv=cross(ddy(i.world),ddx(i.world));
        float3 n=deriv*rsqrt(max(1e-16,dot(deriv,deriv)));
        n*=dot(n,_WorldSpaceCameraPos-i.world)>0.?1.:-1.;
        float2 uv=i.rock.xz+i.rock.y*float2(.771,.369);
        float2 strata=tex2D(_MainTex,frac(.395*uv+.33)).rg;
        float2 micro=tex2D(_MainTex,frac(4.76*uv+.341*strata)).rg;
        float grains=tex2D(_MainTex,frac(21.97*uv)).r;
        float pits=smoothstep(.32,.64,micro.g);
        float albedo=.35+.31*strata.x+.083*micro.x+.28*grains+.25*pits;
        float sunlight=saturate(dot(n,normalize(float3(1.,.89,-.46))));
        float3 rock=float3(.885,.868,.862)*albedo*(.073+.58*sunlight)+float3(.043,.052,.084);
        float bedding=abs(frac(3.23*uv.y+.81*uv.x+.715*strata.x+.113*micro.g)-.5);
        rock*=.87+.125*(1.-smoothstep(.017,.07,bedding))+.16*saturate(strata.g);
        float mask=1.;
        if(_Geo.x<1.5){
            float limit=max(abs(i.rock.x)*.323,abs(i.rock.z-1.53)*.238);
            mask=(1.-smoothstep(.705,1.,limit+.135*(strata.y-.47)))*i.displacement.z;
            if(_Geo.x<.5){
                float wall=smoothstep(.32,.989,i.displacement.y);
                rock*=.056+.944*wall;
                mask*=.86+.14*(1.-wall);
            }else{
                mask*=smoothstep(-1.4,-.44,i.rock.z);
                rock*=.95+.23*micro.g;
            }
            clip(mask-.004);
        }
        return half4(rock*_Tint.rgb,mask);
    }
    ENDCG
   }
 }
}
