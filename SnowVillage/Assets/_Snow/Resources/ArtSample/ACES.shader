Shader "Hidden/SnowVillage/ACES"
{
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
            sampler2D _BloomTex;
            float _Exposure;
            float _BloomStrength;
            float3 ACES(float3 x)
            {
                return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
            }
            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
                c += tex2D(_BloomTex, i.uv).rgb * _BloomStrength;
                c *= _Exposure;
                c = ACES(c);
                float d = distance(i.uv, float2(0.5, 0.5));
                c *= 1.0 - 0.32 * smoothstep(0.45, 0.95, d);
                float l = dot(c, float3(0.2126, 0.7152, 0.0722));
                c = lerp(float3(l,l,l), c, 1.08);
                // split tone: cold shadows, warm highlights (dusk)
                c = lerp(c * float3(0.94, 0.99, 1.10),
                         c * float3(1.06, 1.00, 0.92), smoothstep(0.15, 0.85, l));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
