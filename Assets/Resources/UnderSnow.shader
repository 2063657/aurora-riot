Shader "North/UnderSnow" {
 SubShader { Tags {"Queue"="Geometry-20"} Pass {
    Cull Off ColorMask 0 ZWrite On
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    float4 vert(appdata_base i) : SV_POSITION { return UnityObjectToClipPos(i.vertex); }
    half4 frag() : SV_Target { return half4(0,0,0,0); }
    ENDCG
 } }
}
