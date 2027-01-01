// Shared by Santa's cloth and the painted toys. Sample sunlight in world space
// so a moving subject passes through the same light as the neighbours.
float4 _SceneLight;
float4 _Bounce;
float3 scenicLight(float3 color,float3 world,float3 normal){
    if(_SceneLight.a<.5)return color;
    float3 key=color*_SceneLight.rgb;
    float edge=saturate(dot(normal,normalize(float3(-.7,.52,.53))));
    key+=_Bounce.rgb*(.11+.89*edge*edge);
    if(_Bounce.w>.5){
        float2 q=world.xz+float2(.44,.51)*world.y;
        float swell=sin(10.*q.x+_Now*1.34+sin(q.y*5.))+.64*cos(13.*q.y-_Now*1.59+.55*sin(10.*q.x));
        key+=float3(.05,.15,.18)*pow(saturate(1.-abs(swell)),4.)*saturate(normal.y+.31);
    }
    return key;
}
