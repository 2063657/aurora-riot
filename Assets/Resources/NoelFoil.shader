Shader "North/NoelFoil" {
 Properties { _Tint ("Dye",Color)=(1,1,1,1) }
 SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" }
 Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2;float4 color:COLOR;float3 obj:TEXCOORD3;};
 float4 _Tint;float _Lunar;float _Now;
 #include "Ambient.cginc"
 V vert(appdata_full v){
     V o;
     o.pos=UnityObjectToClipPos(v.vertex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.n=UnityObjectToWorldNormal(v.normal);o.color=v.color;o.uv=v.texcoord.xy;o.obj=v.vertex.xyz;
     return o;
 }
 half4 frag(V i):SV_Target {
     float3 v=normalize(_WorldSpaceCameraPos-i.w);
     float3 n=i.n*rsqrt(max(dot(i.n,i.n),.001));
     n=dot(n,v)<0?-n:n;
     float3 r=reflect(-v,n);
     float metal=smoothstep(.35,.94,i.color.a);
     float paper=1-smoothstep(.04,.19,i.color.a);
     float3 c=i.color.rgb*lerp(1.,_Tint.rgb,paper);
     float3 lamp=normalize(_Lunar>.5?float3(.94,.88,-.45):float3(-.56,.81,-.79));
     float diff=saturate(.52+.47*dot(lamp,n));
     float edge=pow(1-saturate(dot(n,v)),3.);
     float spec=pow(saturate(dot(n,normalize(lamp+v))),42.);
     float sky=.50+.29*r.y+.46*smoothstep(-.13,.01,r.y)+.19*sin(r.y*11.+r.x*3.);
     float mirror=.57*pow(saturate(dot(r,normalize(float3(.67,.42,-.57)))),14.)+
                  .41*pow(saturate(1-abs(dot(r,normalize(float3(-.15,1,.01))))),16.);
     // Embossed diamond damask in local space stays aligned as parcels tumble.
     float u=(i.obj.x+i.obj.z)*32.,h=i.obj.y*39.;
     float2 folded=abs(sin(float2(u+h,u-h)));
     float foil=(1-smoothstep(.065,.19,min(folded.x,folded.y)))*saturate(1.5-fwidth(u)-fwidth(h));
     c*=lerp(1.,.68+.23*saturate(i.obj.y*1.8)+.08*cos(u)*cos(h),paper);
     c+=paper*foil*float3(.098,.054,.016);
     float3 glaze=c*(.35+.77*diff)+spec*float3(.34,.29,.16)+edge*float3(.12,.145,.18);
     float3 gold=c*(.22+sky*.6+diff*.21)+float3(1,.88,.61)*(.86*mirror+.78*spec+.31*edge);
     // Fine satin weave across the width of the broad sculpted ribbon.
     float silk=1-.058*metal*sin(i.uv.x*178.)*saturate(1-89.*fwidth(i.uv.x));
     float3 outCol=lerp(glaze,gold,metal)*silk;
     return half4(scenicLight(outCol,i.w,n),1.);
 }
 ENDCG
 }
 }
}
