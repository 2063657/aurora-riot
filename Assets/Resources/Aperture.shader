Shader "North/Aperture" {
 Properties {
    _Tint("Disc",Color)=(1,.44,.108,1)
    _MainTex("Gas",2D)="white"{}
    _Town("Plaza",2D)="black"{}
    _OrbitAge("Orbit age",Float)=0
 }
 SubShader { Tags{"Queue"="Transparent-5" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Town;
 float4 _Tint;
 float _OrbitAge,_Pull,_Aspect;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base v){
    V o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;
 }
 float2 spin(float2 p,float a){
    float s=sin(a),c=cos(a);
    return float2(c*p.x-s*p.y,s*p.x+c*p.y);
 }
 // Rotate a continuous unit vector to avoid a seam in the polar texture.
 // Two overlapping gas samples limit shear in the fast inner orbits.
 float gasLayer(float2 dir,float radius,float omega,float age,float seed){
    float2 lane=spin(dir,1.76*log(radius)-age*omega+seed);
    float drift=radius+.12*age;
    float2 gasUV=.098*lane+float2(.19,.43)*drift;
    float gas=tex2D(_MainTex,gasUV).r;
    float2 fineUV=.175*lane+float2(.48,1.19)*drift+.093*gas;
    float fine=tex2D(_MainTex,fineUV).g;
    float limit=saturate(1.-length(fwidth(fineUV))*23.);
    return gas+(fine-.58)*limit*.69;
 }
 float3 plasma(float2 q,float age){
    float u=max(.01,length(q));
    float radial=max(u,1.14);
    float2 dir=q/u;
    // Keplerian angular velocity, with the approaching side brighter.
    float omega=6.24*rsqrt(radial*radial*radial);
    float cycle=frac(age*.56);
    float a=gasLayer(dir,radial,omega,(cycle-.5)/.56,.0);
    float b=gasLayer(dir,radial,omega,(frac(cycle+.5)-.5)/.56,2.79);
    float blend=smoothstep(0.,1.,1.-abs(2.*cycle-1.));
    float gas=lerp(b,a,blend);
    float width=max(.026,.59*fwidth(u));
    float strands=smoothstep(.37,.74,gas);
    float lane=sin(37.*radial+7.*gas+age*3.1);
    float detail=lane*saturate(1.-width*14.);
    float body=smoothstep(1.17-width,1.22+width,u)*(1.-smoothstep(1.56,3.72,u));
    float edge=exp2(-abs(u-1.31)*10.);
    float energy=body*(.44+2.19*strands+.21*detail+1.41*edge)*(1.-.34*dir.x);
    float heat=saturate(1.75-.62*u+.27*(strands-.5));
    float3 ember=lerp(float3(.89,.064,.008),_Tint.rgb,smoothstep(.02,.58,heat));
    float3 gold=lerp(float3(1.,.72,.26),float3(1.,.946,.804),smoothstep(.83,1.,heat));
    return energy*lerp(ember,gold,smoothstep(.51,.88,heat));
 }
 half4 frag(V i):SV_Target{
    float2 aspect=float2(_Aspect,1.);
    float2 p=(i.uv-.5)*aspect;
    float radius=.021+.092*_Pull;
    float2 disc=spin(p/radius,-.112);
    float r2=dot(disc,disc),r=sqrt(r2);
    float pixel=max(.004,.69*fwidth(r));
    float outside=smoothstep(1.-pixel,1.+pixel,r);
    float falloff=exp2(-.68*max(0.,r-1.));
    // Refract the same plaza texture used by the stage. Keep the boundary
    // dark where the deflected ray would sample outside the backdrop.
    float pull=_Pull*falloff;
    float2 lens=spin(p,-pull*(1.04+.42*_OrbitAge))*(1.-.83*_Pull/max(1.,r2));
    float2 uv=.5+lens/aspect;
    float2 clipDistance=abs(uv-.5);
    float bound=1.-smoothstep(.44,.52,max(clipDistance.x,clipDistance.y));
    float3 town=tex2D(_Town,saturate(uv)).rgb;
    float dim=_Pull*(.67+.33*smoothstep(.09,.64,falloff));
    float3 sky=town*(1.-dim)*lerp(1.,bound,_Pull)+float3(.004,.006,.01)*_Pull;
    float2 grid=lens*31.;
    float seed=frac(sin(dot(floor(grid),float2(41.37,65.72)))*7203.);
    float2 star=frac(grid)-.5;
    float spark=1.-smoothstep(.0003,.006,dot(star,star));
    sky+=float3(.48,.44,.39)*spark*smoothstep(.93,.99,seed)*_Pull;
    sky*=outside;

    // Inverse projection of the inclined disc. The near sheet crosses the
    // shadow. Bend the far sheet around the limb and form a fainter, inverted
    // secondary image below it. Both rays sample the same moving gas.
    float bend=max(0.,1.-1.025/max(r2,.01));
    float front=1.-smoothstep(-pixel,pixel,disc.y);
    float2 primary=float2(disc.x,disc.y*lerp(bend/.157,1./.177,front));
    float2 secondary=float2(disc.x,-disc.y*bend/.079);
    float3 fire=plasma(primary,_OrbitAge)*lerp(outside,1.,front);
    float mirror=outside*smoothstep(.23,.82,-disc.y);
    fire+=plasma(secondary,_OrbitAge)*(.52*mirror);
    float glow=exp2(-abs(r-1.026)*8.4);
    float ring=exp2(-abs(r-1.017)/max(pixel,.009));
    fire+=outside*float3(1.,.548,.211)*(.17*glow+1.32*ring);
    float band=exp2(-abs(disc.y+.245)*4.8)*(1.-smoothstep(1.2,3.49,abs(disc.x)));
    fire+=float3(.143,.039,.008)*band*lerp(.26,1.,outside);
    // Compress highlights once, after adding all the optical paths.
    float3 color=1.-(1.-sky)*exp2(-fire);
    return half4(color,smoothstep(0.,.14,_Pull));
 }
 ENDCG
 } }
}
