Shader "North/PolarFur" {
 Properties { _Tint("Warm white",Color)=(1,1,1,1) _MainTex("Pigment",2D)="white"{} _Shell("Guard hairs",Range(0,1))=0 _Down("Feather down",Float)=0 }
 SubShader { Tags { "Queue"="Geometry+2" }
 Pass { Cull Off
 Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Shell,_Down;
 float4 _SpillLight;
 struct V{float4 pos:SV_POSITION;float3 normal:TEXCOORD0;float2 uv:TEXCOORD1;float3 world:TEXCOORD2;float4 color:COLOR;};
 V vert(appdata_full i){
    V o;
    float3 w=mul(unity_ObjectToWorld,i.vertex).xyz;
    float3 n=normalize(UnityObjectToWorldNormal(i.normal));
    if(_Down>.5)w+=_Shell*(.022*n-float3(0,.007*_Shell,0));
    else {
        float guard=smoothstep(.24,.68,tex2Dlod(_MainTex,float4(i.texcoord.xy,0,1)).g);
        w+=guard*_Shell*(.017*n-float3(0,.004*_Shell,0));
    }
    o.pos=mul(UNITY_MATRIX_VP,float4(w,1));
    o.normal=n;o.uv=i.texcoord.xy;o.world=w;o.color=i.color;return o;
 }
 float noise(float2 pt){
    float3 k=frac(pt.xyx*float3(.1031,.1030,.0973));
    k+=dot(k,k.yzx+33.33);
    return frac((k.x+k.y)*k.z);
 }
 half4 frag(V i):SV_Target{
    float3 n=normalize(i.normal),v=normalize(_WorldSpaceCameraPos-i.world);
    float3 albedo=tex2D(_MainTex,i.uv).rgb;
    if(_Down>.5)n=dot(v,n)<0?-n:n;
    float pigment=dot(albedo,float3(.31,.56,.13));
    float coat=smoothstep(.34,.73,pigment);
    float2 comb=i.uv*float2(1480,610);
    float seed=noise(floor(comb+sin(comb.y*.13)));
    float loft=noise(floor(i.uv*228.));
    // Average the strand colour where several clumps fit in one pixel.
    float density=saturate((length(fwidth(comb))-.8)*.19);
    if(_Shell>0){
        // Dark paw pads, eyes, nose, claws and ear interiors stay hairless.
        clip(coat-.54);
        clip(.83*seed+.17*loft-.23-.61*_Shell);
    }
    float3 light=normalize(float3(-.51,.78,-.46));
    float3 h=normalize(light+v);
    float diff=saturate(dot(light,n)*.47+.47);
    float rim=pow(1.-saturate(dot(v,n)),2.7);
    float3 grey=float3(.698,.776,.89),cream=float3(1.,.953,.835);
    float3 pile=lerp(grey,cream,saturate(.24+.55*diff+.13*n.y+.15*loft));
    pile*=.902+.07*lerp(seed,.5,density)+.023*_Shell+.034*loft;
    // Snow bounce lifts the shaded side while preserving the muzzle and paw markings.
    float3 hair=lerp(lerp(albedo,pigment.xxx,.49),1.,.46)*(.69+.33*diff)*pile;
    float occlusion=tex2D(_MainTex,i.uv+float2(.002,0)).g+tex2D(_MainTex,i.uv-float2(.002,0)).g;
    hair*=.86+.14*smoothstep(.81,1.78,occlusion);
    hair+=rim*float3(.147,.155,.175)+.048*pow(saturate(dot(h,n)),5.);
    float3 wet=albedo*float3(.78,.69,.67)*(.5+.52*diff)+.46*pow(saturate(dot(h,n)),47.)+.047*rim;
    // A low broad reflection and a small sky highlight read on dark eyes.
    float3 catchLight=normalize(v+float3(-.31,.51,-.11));
    wet+=float3(.56,.63,.71)*pow(saturate(dot(n,catchLight)),91.);
    float3 col=lerp(wet,hair,coat);
    if(_Down>.5){
        // Preserve the emperor's eye, beak and cheek markings. Warm the bib
        // and add a soft silvery tip to the darker flight feathers.
        float feather=smoothstep(.044,.18,pigment)*(1.-smoothstep(.25,.6,pigment));
        float3 down=albedo+feather*float3(.079,.093,.117);
        col=down*lerp(float3(.55,.62,.72),float3(1.,.95,.88),diff)*(.93+.12*loft);
        col+=rim*float3(.081,.122,.157)+.046*pow(saturate(dot(h,n)),17.);
    }
    col+=rim*(_SpillLight.x*float3(.47,.19,.042)+_SpillLight.y*float3(.17,.26,.47));
    float coverage=(_Down>.5||_Shell==0)?1.:lerp(.73,.26,_Shell);
    return half4(col,coverage);
 }
 ENDCG
 } }
}
