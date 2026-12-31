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
        // ---- Building v2.3 extension (roundtable id3074-3086) ----
        // _MaskTex channels: R=metallic, G=AO, B=height (sampled, unused),
        // A=smoothness. _UseMask is 0 or 1 only, default 0 (legacy path).
        // _UseMask=1 with _MaskTex unassigned is a static-check FAIL.
        _MaskTex ("Mask (R=Metallic G=AO B=Height A=Smoothness)", 2D) = "white" {}
        _UseMask ("Use Mask (0 or 1)", Float) = 0
        // Shared 1K BC4 noise, R channel only, linear (non-sRGB) import.
        // Unassigned is a static-check FAIL when wet/moss is enabled.
        _NoiseTex ("Noise (BC4, linear)", 2D) = "white" {}
        _WetStrength ("Wet Strength", Range(0,1)) = 0
        _MossStrength ("Moss Strength", Range(0,1)) = 0
        _WetBandHeight ("Wet Band Height (m)", Float) = 0.8
        _MossColor ("Moss Color (linear)", Color) = (0.035,0.070,0.020,1)
        _NorthDirXZ ("North Dir XZ", Vector) = (0,-1,0,0)
        // Per-material presets (set per material, not shader defaults):
        //   plaster  _WetStrength 0.85 _MossStrength 0.60 _WetBandHeight 0.80
        //   brick    _WetStrength 0.70 _MossStrength 0.75 _WetBandHeight 0.90
        //   roofTile _WetStrength 0.45 _MossStrength 0.90 _WetBandHeight 0.60
        //   wood     _WetStrength 0.90 _MossStrength 0.35 _WetBandHeight 0.70
        //   concrete _WetStrength 0.80 _MossStrength 0.50 _WetBandHeight 1.00
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _RoughTex, _EmissionTex;
        sampler2D _MaskTex, _NoiseTex;
        fixed4 _Color, _EmissionColor, _MossColor;
        float _BumpScale, _SmoothScale, _Metallic;
        float _MacroStrength, _DetailNormal;
        float _VertexColor, _Sparkle;
        float _UseMask, _WetStrength, _MossStrength, _WetBandHeight;
        float4 _NorthDirXZ;
        struct Input {
            float2 uv_MainTex;
            float3 worldPos;
            float3 viewDir;
            fixed4 color; // COLOR: rgb = tint, a = height01 (h = a * 6m)
            float3 worldNormal;
            // Interpolated geometric world normal (vertex normal, NOT
            // normal-mapped). Classification / northFactor / triplanar
            // weights use this only (id3100); the normal-mapped normal
            // (o.Normal) is for lighting only.
            float3 geomWorldNormal;
            INTERNAL_DATA
        };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.color = v.color;
            o.geomWorldNormal = UnityObjectToWorldNormal(v.normal);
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
            o.Alpha = c.a;
            // Base normal + a second, finer sample of the same map at an
            // offset scale so close surfaces keep grain (no new assets).
            float3 n1 = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            float3 n2 = UnpackScaleNormal(
                tex2D(_BumpMap, IN.uv_MainTex * 3.7 + 0.31),
                _BumpScale * _DetailNormal);
            o.Normal = normalize(float3(n1.xy + n2.xy, n1.z));

            // ---- Building v2.3: mask source selection (no multiplying) ----
            // _UseMask=1: metallic/smoothness/AO come from _MaskTex only,
            // AO goes to o.Occlusion and is never multiplied into albedo.
            // _UseMask=0: legacy path, AO = 1.
            float baseSmoothness;
            if (_UseMask > 0.5)
            {
                float4 mask = tex2D(_MaskTex, IN.uv_MainTex);
                // mask.b (height) is sampled as part of the texel but
                // deliberately does not participate (spec id3074-3086).
                o.Metallic = mask.r;
                o.Occlusion = mask.g;
                baseSmoothness = mask.a;
            }
            else
            {
                // Legacy (id3100): baseSmoothness =
                // saturate((1 - rough_macro) * _SmoothScale), where
                // rough_macro is _RoughTex.r with macro modulation.
                // The simplified 1 - _RoughTex form is void; do not use.
                float rough = tex2D(_RoughTex, IN.uv_MainTex).r;
                rough = saturate(rough * (0.92 + macro * 0.16));
                baseSmoothness = saturate((1.0 - rough) * _SmoothScale);
                o.Metallic = _Metallic;
                o.Occlusion = 1.0;
            }

            // ---- Building v2.3: wet band + moss (id3085/3086 mapping) ----
            // Height comes from vertex color A only; mask.A is smoothness
            // and must never be read as height.
            float h = saturate(IN.color.a) * 6.0;
            // Geometric normal only here (id3100): interpolated vertex
            // normal, normalized, never normal-mapped. o.Normal above is
            // the normal-mapped normal and feeds lighting only.
            float3 geomN = normalize(IN.geomWorldNormal);
            float ny = geomN.y;

            // Triplanar shared noise: 3 samples, uv = worldPos planes / 2m,
            // weights pow(abs(geomN), 4) normalized. R channel only.
            float3 triW = pow(abs(geomN), 4.0);
            triW /= max(triW.x + triW.y + triW.z, 1e-5);
            float n = tex2D(_NoiseTex, IN.worldPos.yz / 2.0).r * triW.x
                    + tex2D(_NoiseTex, IN.worldPos.xz / 2.0).r * triW.y
                    + tex2D(_NoiseTex, IN.worldPos.xy / 2.0).r * triW.z;
            float noiseMod = 0.65 + 0.35 * n;

            float2 xz = geomN.xz;
            float xzLen = length(xz);
            float northFactor = (xzLen < 1e-4)
                ? 0.5
                : smoothstep(0.0, 0.707,
                      dot(xz / xzLen, normalize(_NorthDirXZ.xy)));

            float wet = _WetStrength
                      * (1.0 - smoothstep(0.0, _WetBandHeight, h))
                      * noiseMod;

            float moss = 0.0;
            if (abs(ny) <= 0.342)
            {
                // Wall moss: stronger on north-facing, fades with height.
                float heightFactor = 1.0 - 0.6 * smoothstep(0.0, 2.4, h);
                moss = _MossStrength
                     * (0.25 + 0.75 * northFactor)
                     * heightFactor
                     * noiseMod;
            }
            else if (ny >= 0.5)
            {
                // Roof moss.
                moss = _MossStrength
                     * smoothstep(0.5, 0.85, ny)
                     * (0.7 + 0.3 * northFactor)
                     * noiseMod;
            }
            // Transition faces 0.342 < |ny| < 0.5 (and ny < -0.5): no moss.

            // Output mapping (id3085/3086): moss lerp, then wet darken,
            // then smoothness offset. No sRGB conversion anywhere here;
            // _MossColor is authored in linear space.
            float3 albedo = lerp(c.rgb, _MossColor.rgb, saturate(moss));
            albedo *= 1.0 - 0.45 * saturate(wet);
            o.Albedo = albedo;
            o.Smoothness = saturate(baseSmoothness
                                  + 0.35 * saturate(wet)
                                  - 0.25 * saturate(moss));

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
