// One atlas, axial tilt, solar direction and time base in both views.
sampler2D _EarthAtlas;
float lunaRand(float2 p){
    float3 q=frac(float3(p.xyx)*float3(.1031,.11369,.13787));
    q+=dot(q,q.yzx+19.19);
    return frac((q.x+q.y)*q.z);
}
float3 earthView(float2 q,float t,float illumination,float3 col){
        float radius=length(q);
        float light=saturate(.55+.48*q.x+.22*q.y);
        float3 air=float3(.18,.56,1.)*light;
        col+=air*(.47*exp2(-abs(radius-1.)*51.)+.115*exp2(-abs(radius-1.)*9.));
        if(radius<1.){
            float3 n=float3(q,sqrt(saturate(1.-dot(q,q))));
            float3 g=float3(.945*n.x-.327*n.y,.327*n.x+.945*n.y,n.z);
            float2 uv=float2(.255+atan2(g.x,g.z)*.15915494-t*.021,.5+asin(clamp(g.y,-1.,1.))*.31831);
            float3 map=tex2Dlod(_EarthAtlas,float4(uv,0,.35)).rgb;
            float3 cloud=tex2Dlod(_EarthAtlas,float4(uv+float2(.0027*t,.004),0,.6)).rgb;
            float vapor=smoothstep(.53,.93,min(cloud.g,cloud.r));
            map=lerp(map,cloud,.38*vapor);

            float day=dot(n,normalize(float3(.79,.32,.57-1.35*illumination)));

            float ocean=smoothstep(.043,.29,map.b-map.r);
            float glitter=pow(saturate(dot(n,normalize(float3(.422,.21,1.)))),39.)*ocean;
            float3 earth=map*float3(.84,.946,1.)*(.048+.91*smoothstep(-.182,.663,day)+.055*illumination);
            earth+=float3(.31,.39,.46)*glitter*(1.-illumination);
            earth+=float3(.053,.184,.386)*pow(saturate(1.-n.z),1.72)*smoothstep(-.2,.12,day);

            float2 atlas=frac(uv)*float2(294.,147.);
            float anchorLight=lunaRand(floor(atlas));
            float towns=smoothstep(.38,.75,lunaRand(floor(atlas*.16667)));
            float cities=towns*smoothstep(.34,.93,anchorLight)*(.62+.38*sin(anchorLight*39.+3.*t));
            float landFootprint=smoothstep(-.09,.02,map.g-map.b)*smoothstep(.09,.23,map.g);
            earth+=float3(2.45,1.46,.459)*(.14+.86*illumination)*cities*landFootprint*(1.-smoothstep(-.29,.3,day));
            earth+=air*(.16+.53*pow(1.-n.z,2.5)+.41*pow(radius,65.));
            col=lerp(col,earth,smoothstep(0.,fwidth(radius)*1.18,1.-radius));
        }
        return col;
}
