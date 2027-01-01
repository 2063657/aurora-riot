Shader "North/PixelEnamel" {
    Properties {
        _MainTex("Original suit", 2D)="white"{}
        _Tint("Tint",Color)=(1,1,1,1)
        _Green("Workshop colors",Float)=0
    }
    SubShader {
        Tags {"RenderType"="Opaque" "Queue"="Geometry+40"}
        Pass {
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Green;
            struct Input {float4 center:POSITION; float4 corner:TEXCOORD0; float4 source:TEXCOORD1; float4 spin:TEXCOORD2;};
            struct Varying {
                float4 clipPos:SV_POSITION;
                float4 local:TEXCOORD0;
                float4 paint:TEXCOORD1;
                float4 spin:TEXCOORD2;
                float3 world:TEXCOORD3;
            };
            float3 rot(float4 q,float3 x){return x+2*cross(q.xyz,cross(q.xyz,x)+q.w*x);}
            Varying vert(Input i){
                Varying o;
                o.paint=i.source;
                o.local=i.corner;
                o.spin=i.spin;
                o.world=i.center.xyz+rot(i.spin,i.corner.xyz)*i.source.w;
                if(i.corner.w>0){
                    o.world=i.center.xyz+i.corner.xyz*(i.source.w*2.25);
                    o.world.y=.011;
                    o.paint.w=1.-smoothstep(.05,.28,i.center.y);
                }
                o.clipPos=UnityWorldToClipPos(o.world);
                return o;
            }
            half4 frag(Varying i):SV_Target{
                if(i.local.w>.5){
                    float falloff=saturate(1.-dot(i.local.xz,i.local.xz));
                    clip(i.paint.w*falloff-.005);
                    return half4(.012,.021,.069,.59*i.paint.w*falloff);
                }
                float3 raw=i.local.xyz-clamp(i.local.xyz,-.81,.81);
                float3 n=normalize(rot(i.spin,raw));
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float3 light=normalize(float3(-.52,.91,-.73));
                float2 uv=i.paint.xy;
                float3 pigment=tex2D(_MainTex,uv).rgb;
                if(uv.x>=1.5){
                    pigment=uv.x>=9.?float3(.86,.51,.12):uv.x>=8.?float3(.22,.074,.038):
                        uv.x<3.?float3(1,.68,.53):uv.x<5.?float3(.235,.053,.048):uv.x<6.?float3(1,.89,.76):float3(.83,.23,.27);
                }else if(_Green>.5){
                    float cloth=smoothstep(.09,.28,pigment.r-max(pigment.b,pigment.g)*1.64);
                    pigment=lerp(pigment,pigment.r*float3(.026,.43,.245),cloth);
                }
                float3 lit=pigment*(.44+.67*saturate(dot(n,light))+.18*saturate(n.y));
                float3 a=abs(i.local.xyz);
                float bevel=smoothstep(.82,.98,max(min(a.x,a.y),max(min(a.y,a.z),min(a.z,a.x))));
                float sheen=pow(saturate(dot(n,normalize(eye+light))),35);
                lit+=.49*sheen+bevel*(.135+.46*max(0,n.y))*float3(.44,.72,1);
                lit+=float3(.19,.78,1)*i.paint.z*(.22+1.18*bevel);
                return half4(lit,1);
            }
            ENDCG
        }
    }
}
