Shader "North/WinterMatter" {
 Properties {
    _Tint("Base",Color)=(1,1,1,1)
    _Phase("Snow / vitreous ice / slate / kernel",Float)=0
    _MainTex("Powder",2D)="gray"{}
 }
 SubShader { Tags {"Queue"="Geometry"} Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Tint;
 float _Phase,_Packed;
 struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float3 p:TEXCOORD2;float4 col:COLOR;};
 V vert(appdata_full i){
    V o;o.pos=UnityObjectToClipPos(i.vertex);o.n=UnityObjectToWorldNormal(i.normal);
    o.w=mul(unity_ObjectToWorld,i.vertex).xyz;o.p=i.vertex.xyz;
    o.col=i.color;return o;
 }
 half4 frag(V i):SV_Target {
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    float3 n=i.n*rsqrt(max(.0001,dot(i.n,i.n)));n=dot(n,v)<0?-n:n;
    float3 moon=normalize(float3(-.52,.81,-.66));
    float3 lamp=normalize(float3(.94,.34,-.1));
    float3 h=normalize(v+moon);
    float3 albedo=i.col.rgb*_Tint.rgb;
    float2 uv=i.p.xy+i.p.z*float2(.71,.44);
    float3 noise=tex2D(_MainTex,uv*1.2).rgb-.5;
    float3 detail=tex2D(_MainTex,uv*5.2).rgb-.5;
    n=normalize(n+.13*noise+.067*detail);
    float3 refl=reflect(-v,n);
    float diff=saturate(.51+.49*dot(n,moon)),fill=saturate(dot(lamp,n));
    float fresnel=pow(1-saturate(dot(v,n)),2.7);
    float gloss=saturate(dot(n,h));
    float3 warm=float3(1,.73,.39);
    float3 c;
    if(_Phase<.5){
        float flake=smoothstep(.38,.49,detail.b)*smoothstep(.04,.32,noise.g);
        c=albedo*lerp(float3(.218,.417,.664),float3(.939,.974,1.01),diff*diff*.39+.61*diff);
        c+=float3(.59,.84,1)*(.26*fresnel+.062*pow(gloss,8.)+.41*flake);
        c+=warm*(fill*.094+.043*pow(fill,5.));
        c*=.975+.143*noise.r+.083*detail.g+.074*detail.r;
        if(_Packed>.5){
            float3 grain=tex2D(_MainTex,uv*19.).rgb-.51;
            float glints=smoothstep(.24,.36,grain.g)*smoothstep(.17,.27,detail.r);
            float powder=saturate(.54+.35*diff+.21*noise.x+.11*detail.g+.13*grain.g);
            c=lerp(float3(.28,.44,.62),float3(1.,.99,.96),powder);
            c+=float3(.62,.83,1.)*(.18*fresnel+.46*glints+.08*grain.r);
        }
    }else if(_Phase<1.5){
        // Compacted hail has milky layers and small clear wet facets.
        // Keep the tint close to real snowy white with a cold refracted rim.
        float core=saturate(.22+.69*diff+.23*fill+.28*noise.g+.14*detail.r);
        float bubbles=smoothstep(.26,.44,detail.z)*smoothstep(-.08,.25,noise.g);
        float3 table=normalize(n+.031*detail);
        float glint=pow(saturate(dot(reflect(-v,table),lamp)),42.);
        c=lerp(float3(.158,.36,.58),float3(.891,.962,1.),core);
        c+=float3(.75,.9,1)*(.47*fresnel+.18*bubbles+.11*noise.y);
        c+=1.4*pow(gloss,54.)+warm*(.16*pow(fill,6.)+.93*glint);
        c*=albedo;
    }else if(_Phase<2.5){
        c=albedo*(.26+.76*diff+.31*fill+.37*noise.g+.29*detail.r)+.26*fresnel;
    }else{
        c=albedo*lerp(float3(.61,.438,.204),float3(1.13,1.085,1.017),diff);
        c+=warm*(.12*fresnel+.18*fill+.065*pow(gloss,9.));
        float shade=saturate(.53+.37*n.y+.22*diff);
        c*=lerp(float3(.65,.48,.32),float3(1.07,1.03,1.),shade);
        float3 crumb=tex2D(_MainTex,uv*14.+.2*detail.xy).rgb;
        float pits=smoothstep(.59,.82,crumb.g+.27*detail.r);
        c*=1.+noise.g*.20+detail.b*.136;
        c*=1.-pits*float3(.11,.17,.29);
        c+=float3(.11,.09,.056)*smoothstep(.22,.42,detail.r)*shade;
    }
    c*=lerp(.59,1.,smoothstep(-.04,.14,i.w.y));
    return half4(c,1);
 }
 ENDCG
 } }
}
