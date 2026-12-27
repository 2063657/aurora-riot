Shader "North/Haze" {
 Properties {_MainTex("Flow",2D)="white"{} _Strength("Wind",Float)=1}
 SubShader {Tags{"Queue"="Transparent"}
 Pass {ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; float _Strength,_Now; float3 _Protect;
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 dir:TEXCOORD2;float3 w:TEXCOORD3;};
 V vert(appdata_base v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.n=UnityObjectToWorldNormal(v.normal);o.dir=WorldSpaceViewDir(v.vertex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
 half4 frag(V i):SV_Target{
 float x=i.uv.x; float y=i.uv.y;
 float2 p=float2(x*2+y*2.2-_Now*.8,y*2.6-_Now*.4);
 float n=tex2D(_MainTex,p).r;
 float w=tex2D(_MainTex,float2(x*2-_Now*.58,y*5.5+x*2-1.28*_Now+n*.43)).g;
 float a=sin(6.283*(x*3+y*9-_Now*2.3+n*1.3+w*.26))*.5+.5;
 float edge=pow(1.-abs(dot(normalize(i.n),normalize(i.dir))),2);
 float spray=tex2D(_MainTex,float2(6*x+4*y-_Now*1.9,11*y-.65*_Now+n)).g;
 float density=saturate((w*.57+n*.46+spray*.33+a*.16-.38)*1.6);
 float protect=.16+.84*smoothstep(.35,1.02,length((i.w.xy-_Protect.xy+float2(0,.27))*float2(1,.74)));
 float f=(.67+.35*edge)*density*protect*saturate(y*14)*saturate((1-y)*6);
 return half4(lerp(float3(.45,.62,.76),float3(.99,1,1),saturate(density*.77+a*.25)),_Strength*f);
 }
 ENDCG
 }
 }
}
