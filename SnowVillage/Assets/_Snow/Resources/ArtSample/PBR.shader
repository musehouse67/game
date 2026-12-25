Shader "SnowVillage/PBR"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Bump Scale", Float) = 1
        _RoughTex ("Roughness", 2D) = "white" {}
        _SmoothScale ("Smoothness Scale", Float) = 1
        _Metallic ("Metallic", Range(0,1)) = 0
        _EmissionColor ("Emission", Color) = (0,0,0,1)
        _EmissionTex ("Emission Tex", 2D) = "white" {}
        _MacroStrength ("Macro Variation", Range(0,1)) = 0.35
        _DetailNormal ("Detail Normal", Range(0,1)) = 0.35
        _Cull ("Cull", Float) = 2
        _VertexColor ("Vertex Colour", Float) = 0
        _Sparkle ("Snow Sparkle", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _RoughTex, _EmissionTex;
        fixed4 _Color, _EmissionColor;
        float _BumpScale, _SmoothScale, _Metallic;
        float _MacroStrength, _DetailNormal;
        float _VertexColor, _Sparkle;
        struct Input { float2 uv_MainTex; float3 worldPos; float3 viewDir; fixed4 color; };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.color = v.color;
        }

        // Value noise in world space: breaks texture tiling and the flat
        // "one albedo everywhere" read on snow / walls / cobble without
        // extra texture assets (roundtable id 195: snow too white/flat).
        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }
        float Noise2(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = Hash21(i), b = Hash21(i + float2(1, 0));
            float c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }
        float Fbm(float2 p)
        {
            return Noise2(p) * 0.55 + Noise2(p * 2.13) * 0.30
                 + Noise2(p * 4.71) * 0.15;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            // Macro variation at two world scales (drift-scale patches and
            // metre-scale mottling), tinted slightly blue in the lows so
            // shadowed snow reads cold instead of flat white.
            float2 wp = IN.worldPos.xz + IN.worldPos.y * 0.37;
            float macro = Fbm(wp * 0.16) * 0.65 + Fbm(wp * 0.85 + 31.7) * 0.35;
            float m = lerp(1.0, 0.78 + macro * 0.44, _MacroStrength);
            c.rgb *= m;
            c.rgb = lerp(c.rgb, c.rgb * float3(0.92, 0.97, 1.10),
                         (1.0 - macro) * _MacroStrength * 0.7);
            c.rgb *= lerp(float3(1,1,1), IN.color.rgb, _VertexColor);
            o.Albedo = c.rgb;
            o.Alpha = c.a;
            // Base normal + a second, finer sample of the same map at an
            // offset scale so close surfaces keep grain (no new assets).
            float3 n1 = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            float3 n2 = UnpackScaleNormal(
                tex2D(_BumpMap, IN.uv_MainTex * 3.7 + 0.31),
                _BumpScale * _DetailNormal);
            o.Normal = normalize(float3(n1.xy + n2.xy, n1.z));
            float rough = tex2D(_RoughTex, IN.uv_MainTex).r;
            rough = saturate(rough * (0.92 + macro * 0.16));
            o.Smoothness = saturate((1.0 - rough) * _SmoothScale);
            o.Metallic = _Metallic;
            o.Emission = tex2D(_EmissionTex, IN.uv_MainTex).rgb * _EmissionColor.rgb;
            // Snow glints: sparse world-space crystal facets that flare
            // at grazing view angles (no extra texture asset).
            if (_Sparkle > 0.0)
            {
                float2 cell = floor(IN.worldPos.xz * 95.0 + IN.worldPos.y * 53.0);
                float g = Hash21(cell);
                float3 vdir = normalize(IN.viewDir);
                float graze = pow(1.0 - saturate(vdir.y), 2.0);
                float glint = step(0.9986, g) * (0.10 + graze * 0.55);
                o.Emission += glint * _Sparkle * float3(0.85, 0.90, 1.0);
            }
        }
        ENDCG
    }
    FallBack "Standard"
}
