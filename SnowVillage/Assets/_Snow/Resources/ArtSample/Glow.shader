Shader "Hidden/SnowVillage/Glow"
{
    // Threshold bright pass + separable blur for AcesFx bloom (self-made).
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Threshold;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
                float l = dot(c, float3(0.2126, 0.7152, 0.0722));
                float k = smoothstep(_Threshold, _Threshold + 0.55, l);
                return fixed4(c * k, 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Dir;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb * 0.227;
                c += tex2D(_MainTex, i.uv + _Dir.xy * 1.3846).rgb * 0.316;
                c += tex2D(_MainTex, i.uv - _Dir.xy * 1.3846).rgb * 0.316;
                c += tex2D(_MainTex, i.uv + _Dir.xy * 3.2308).rgb * 0.070;
                c += tex2D(_MainTex, i.uv - _Dir.xy * 3.2308).rgb * 0.070;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
