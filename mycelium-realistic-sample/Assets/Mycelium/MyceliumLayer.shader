Shader "Custom/MyceliumLayer"
{
    // freehand-v3: per-point depth field (0..1) in _DepthTex drives the
    // look. Depth bands: deep >0.6 pale matte (roughness ~0.95),
    // mid 0.35..0.6, shallow <0.35 translucent film (roughness ~0.55),
    // clean <=0.05 discarded so the damp residue (roughness ~0.35)
    // shows through. No fixed peel track anywhere in this shader.
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _SmoothMap ("Smoothness (A)", 2D) = "black" {}
        _PeelMask ("Peel Mask", 2D) = "gray" {}
        _DepthTex ("Depth Field (R)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Peel ("Finished 0..1.2", Range(0,1.2)) = 0
        _Wither ("Wither 0..1", Range(0,1)) = 0
        _Seed ("Seed", Float) = 0
        _EdgeColor ("Torn Edge", Color) = (0.84,0.81,0.74,1)
        _Wet ("Wet sheen", Range(0,1)) = 0.55
        _BladeUV ("Blade centre UV", Vector) = (0.5,0.5,0,0)
        _BladeOn ("Blade contact 0..1", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 300
        Cull Off
        ZWrite Off
        Offset -2, -2 // v4: never z-fight / sink into substrate
        Blend SrcAlpha OneMinusSrcAlpha
        CGPROGRAM
        #pragma surface surf Standard vertex:vert fullforwardshadows alpha:blend
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _SmoothMap, _PeelMask, _DepthTex;
        fixed4 _Color, _EdgeColor;
        float _Peel, _Wither, _Seed, _Wet, _BladeOn;
        float4 _BladeUV;
        struct Input { float2 uv_MainTex; float2 uv_PeelMask; float edge; float depth; float3 viewDir; };
        float hash(float2 p){ return frac(sin(dot(p,float2(127.1,311.7))+_Seed*17.0)*43758.5453); }
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            float2 uv = v.texcoord.xy;
            float2 c = uv - 0.5;
            float ang = atan2(c.y,c.x);
            float wob = 0.82 + 0.1*sin(ang*3.0+_Seed) + 0.06*sin(ang*7.0+_Seed*2.7)
                      + 0.04*sin(ang*13.0+_Seed*5.1);
            float r = length(c)*2.0;
            o.edge = r / max(wob,0.001);
            float depth = tex2Dlod(_DepthTex, float4(uv,0,0)).r;
            o.depth = depth;
            // THIN membrane whose relief follows the local depth: deep
            // mat sits proud, shallow film hugs the substrate.
            // v6 conformance: relief is mat THICKNESS above a bottom
            // that hugs the substrate (+2.8mm, CPU conform mesh); the
            // whole relief fades to zero at the silhouette edge so
            // the rim meets the substrate instead of floating on a
            // 12mm constant lip (v5c float).
            float dome = saturate(1.0 - o.edge*o.edge);
            float edgeFade = smoothstep(1.0, 0.80, o.edge);
            v.vertex.z += (depth*(0.003 + dome*dome*0.021)
                        + hash(floor(uv*28.0))*0.005*dome*depth) * edgeFade;
            // film lifts and curls right at the blade edge while it is
            // in contact (peel lip follows the tool, not a track)
            float bd = length((uv - _BladeUV.xy) * float2(0.48,0.58));
            float lip = exp(-bd*bd*260.0) * _BladeOn * step(0.05, depth);
            v.vertex.z += lip*0.022;
            // wither: whole layer wrinkles and pulls off the surface
            v.vertex.z += _Wither*(0.03+0.05*sin(uv.x*40.0+_Seed)*sin(uv.y*34.0));
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float depth = tex2D(_DepthTex, IN.uv_MainTex).r;
            float mask = tex2D(_PeelMask, IN.uv_PeelMask).r;
            if (_Peel > 1.05) discard;
            // clean epsilon: depth <= 0.05 is gone, wet residue shows
            if (depth <= 0.05 && _Wither < 0.02) discard;
            float shape = step(IN.edge, 1.0);
            shape *= step((IN.edge - 0.72) * 2.8, mask + step(IN.edge, 0.72));
            if (shape < 0.5 && _Wither < 0.02) discard;

            fixed4 alb = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            // fibre density octave (Peel the Earth reference)
            fixed4 alb2 = tex2D(_MainTex, IN.uv_MainTex*3.7 + _Seed*0.13);
            alb.rgb = lerp(alb.rgb, alb2.rgb*_Color.rgb*1.12, 0.55);
            fixed4 alb3 = tex2D(_MainTex, IN.uv_MainTex*9.3 + _Seed*0.31);
            alb.rgb = lerp(alb.rgb, alb3.rgb*_Color.rgb*1.05, 0.35); // fine fibre octave
            float albLum = dot(alb.rgb, float3(0.299,0.587,0.114));
            alb.rgb = lerp(alb.rgb, float3(albLum,albLum,albLum)*float3(0.95,0.93,1.0), 0.34);

            // --- depth-band readability (roughness first, colour second)
            // deep >0.6: pale matte, roughness ~0.95 -> smoothness 0.05
            // shallow <0.35: translucent film, roughness ~0.55 -> 0.45
            float deepK = smoothstep(0.35, 0.62, depth);
            float pale = smoothstep(0.55, 0.95, depth);
            // v4 depth readability (was 1/5 unreadable): hard value steps
            // thick=pale matte / torn=mid violet / mottled=dark islands /
            // wet film=near-black glossy. No rainbow bands.
            float isl = smoothstep(0.42, 0.62, tex2D(_PeelMask, IN.uv_MainTex*3.1 + _Seed*0.17).r);
            float3 bandCol = alb.rgb * 0.38;                       // wet film dark
            bandCol = lerp(bandCol, alb.rgb*0.62*(0.75+0.5*isl), smoothstep(0.10,0.30,depth)); // mottled
            bandCol = lerp(bandCol, alb.rgb*0.95, smoothstep(0.32,0.52,depth));               // torn
            bandCol = lerp(bandCol, alb.rgb*1.28 + float3(0.06,0.055,0.07), pale);            // thick pale
            alb.rgb = bandCol;
            // pale torn contour lines at band thresholds: edge you can see
            float contour = smoothstep(0.035,0.0,abs(depth-0.32)) + smoothstep(0.035,0.0,abs(depth-0.55));
            alb.rgb = lerp(alb.rgb, _EdgeColor.rgb, saturate(contour)*0.45*step(0.06,depth));
            float rim = smoothstep(1.0,0.84,IN.edge);
            alb.rgb = lerp(alb.rgb*0.84, alb.rgb, rim);
            // torn pale hyphae right at the blade contact
            float bd = length((IN.uv_MainTex - _BladeUV.xy) * float2(0.48,0.58));
            float lipBand = exp(-bd*bd*170.0) * _BladeOn;
            alb.rgb = lerp(alb.rgb, _EdgeColor.rgb, lipBand*0.55);
            float lum = dot(alb.rgb, float3(0.299,0.587,0.114));
            alb.rgb = lerp(alb.rgb, float3(lum,lum,lum)*float3(1.02,0.98,0.92), _Wither*0.9);
            o.Albedo = alb.rgb;
            // normal strength fades as the film thins
            float3 nrm = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            o.Normal = normalize(lerp(float3(0,0,1), nrm, 0.35 + 0.65*deepK));
            float sm = tex2D(_SmoothMap, IN.uv_MainTex).a;
            // roughness anchors: 1.0->0.95 0.65->0.75 0.35->0.55 0.05->0.35
            float rough = depth > 0.65 ? lerp(0.75,0.95,smoothstep(0.65,1.0,depth))
                        : depth > 0.35 ? lerp(0.55,0.75,smoothstep(0.35,0.65,depth))
                        : lerp(0.35,0.55,smoothstep(0.05,0.35,depth));
            float bandSmooth = 1.0 - rough;
            o.Smoothness = saturate(bandSmooth + sm*0.10*_Wet
                                    + lipBand*0.15 - _Wither*0.35);
            o.Metallic = 0.0;
            o.Occlusion = 0.64 + 0.36*rim;
            float fres = pow(1.0 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3.0);
            o.Emission = float3(0.55,0.58,0.64) * fres * _Wet * 0.14
                         * (1.0-_Wither) * (1.0-deepK*0.7);
            // alpha: deep opaque, shallow film translucent, feathered rim
            float filmAlpha = lerp(0.62, 1.0, smoothstep(0.05, 0.32, depth));
            float alpha = filmAlpha * (0.55 + 0.45*rim);
            alpha *= 1.0 - _Wither*0.85;
            o.Alpha = saturate(alpha);
        }
        ENDCG
    }
    FallBack "Standard"
}
