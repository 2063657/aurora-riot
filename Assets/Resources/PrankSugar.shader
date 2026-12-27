Shader "North/PrankSugar" {
 Properties {_Tint("Dye",Color)=(1,1,1,1) _Candy("Surface",Float)=0 _Open("Eye holes",Float)=0}
 SubShader { Tags {"Queue"="Transparent+2" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float4 _Tint;
 float _Open,_Candy;
 struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float3 p:TEXCOORD2;float2 uv:TEXCOORD3;};
 V vert(appdata_base i){
    V o;o.pos=UnityObjectToClipPos(i.vertex);o.w=mul(unity_ObjectToWorld,i.vertex).xyz;
    o.n=UnityObjectToWorldNormal(i.normal);o.p=i.vertex.xyz;o.uv=i.texcoord.xy;return o;
 }
 half4 frag(V i):SV_Target{
    float3 n=i.n*rsqrt(max(.0001,dot(i.n,i.n)));
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    if(dot(n,v)<0.)n=-n;
    float3 refl=reflect(-v,n);
    float rim=pow(1.-saturate(dot(v,n)),2.1);
    float light=saturate(dot(n,normalize(float3(-.48,.71,-.68))));
    float shine=pow(saturate(dot(refl,normalize(float3(-.79,.63,-.42)))),57.);
    float panel=1.-smoothstep(.071,.105,abs(refl.x+.59));
    panel*=smoothstep(.02,.19,refl.y)*(1.-smoothstep(.51,.62,refl.y))*step(refl.z,0.);
    float arc=pow(1.-saturate(abs(refl.y-.45-.24*refl.x)),33.);
    float glint=.65*panel+shine+.56*arc+.37*pow(saturate(dot(refl,normalize(float3(.88,.28,-.54)))),11.);
    float3 dye=_Tint.rgb;
    float alpha=.24+.46*rim;
    if(_Candy<.5){
        dye+=.11*cos(float3(2.,3.7,5.1)+rim*8.+refl.y*3.);
        dye+=.13*(1.-light);
    } else if(_Candy<1.5){
        // Distances are in the head's rest frame so the membrane opens
        // around the pupils even while the actor turns and blinks.
        float2 p=float2(abs(i.p.x)-.048,i.p.y-.097);
        float d=length(p*float2(1.,1.26))-.042*_Open;
        clip(d);
        float edge=(1.-smoothstep(.0,.009,d))*_Open;
        float folds=sin(atan2(p.y,p.x)*14.+d*38.);
        dye=lerp(dye,float3(1.,.75,.86),edge*.89)+.071*folds;
        alpha=.78+.16*edge;
        glint+=.31*edge;
    } else {
        alpha=.82+.14*rim;
        dye=lerp(float3(.46,.068,.006),dye,.15+.74*light+.07*sin(i.w.x*41.+i.w.z*24.));
        dye+=float3(1.,.4,.04)*(.26*rim+.19*saturate(-refl.y));
        glint+=.29*pow(saturate(refl.y),19.)+.24*pow(1.-saturate(abs(refl.x-.37)),19.);
    }
    float3 col=dye*(.83+.21*light)+float3(1.,.94,.85)*glint+.24*rim;
    return half4(col,saturate(alpha+glint)*_Tint.a);
 }
 ENDCG
 } }
}
