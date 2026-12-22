Shader "IceRiver/Water"
{
    Properties
    {
        _DeepColor ("Deep", Color) = (0.043, 0.208, 0.259, 1)
        _OpenColor ("Open", Color) = (0.078, 0.439, 0.494, 1)
        _Flow ("Flow 0..1", Range(0,1)) = 0
        _Time2 ("Scroll time", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            float4 _DeepColor, _OpenColor;
            float _Flow, _Time2;
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x),
                            lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                // Stretched noise along flow (+Z world), speed follows _Flow.
                float speed = lerp(0.05, 1.4, _Flow);
                float2 p = float2(i.world.x * 1.6, i.world.z * 0.35 - _Time2 * speed);
                float n = noise(p) * 0.65 + noise(p * 2.7 + 13.1) * 0.35;
                float3 col = lerp(_DeepColor.rgb, _OpenColor.rgb, _Flow * 0.85);
                col += smoothstep(0.72, 0.95, n) * (0.10 + 0.35 * _Flow); // foam streaks
                col *= 0.85 + 0.3 * n;
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
