Shader "Northlight/TreeFocus" {
    Properties { _MainTex ("Camera", 2D) = "white" {} }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Mix;
            half4 frag(v2f_img i) : SV_Target {
                float2 d=float2(_MainTex_TexelSize.x*_MainTex_TexelSize.w,1.0)*(_Mix*2.8/1920.0);
                half4 col=tex2D(_MainTex,i.uv)*4;
                col+=2*(tex2D(_MainTex,i.uv+d.xy*float2(1,0))+tex2D(_MainTex,i.uv-d.xy*float2(1,0)));
                col+=2*(tex2D(_MainTex,i.uv+d.xy*float2(0,1))+tex2D(_MainTex,i.uv-d.xy*float2(0,1)));
                col+=tex2D(_MainTex,i.uv+d)+tex2D(_MainTex,i.uv-d);
                col+=tex2D(_MainTex,i.uv+float2(d.x,-d.y))+tex2D(_MainTex,i.uv+float2(-d.x,d.y));
                return col/16;
            }
            ENDCG
        }
    }
}
