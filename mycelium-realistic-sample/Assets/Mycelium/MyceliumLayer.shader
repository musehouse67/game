Shader "Custom/MyceliumLayer"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _SmoothMap ("Smoothness (A)", 2D) = "black" {}
        _PeelMask ("Peel Mask", 2D) = "gray" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Peel ("Peel 0..1", Range(0,1.2)) = 0
        _Wither ("Wither 0..1", Range(0,1)) = 0
        _Seed ("Seed", Float) = 0
        _EdgeColor ("Torn Edge", Color) = (0.84,0.81,0.74,1)
        _Wet ("Wet sheen", Range(0,1)) = 0.55
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _ModeAB ("0=peel-front B, 1=circular-erase A", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        LOD 300
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard vertex:vert fullforwardshadows alphatest:_Cutoff
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _SmoothMap, _PeelMask;
        fixed4 _Color, _EdgeColor;
        float _Peel, _Wither, _Seed, _Wet, _ModeAB;
        struct Input { float2 uv_MainTex; float2 uv_PeelMask; float edge; };
        float hash(float2 p){ return frac(sin(dot(p,float2(127.1,311.7))+_Seed*17.0)*43758.5453); }
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            float2 uv = v.texcoord.xy;
            // irregular organic silhouette: radial falloff wobbled by angle
            float2 c = uv - 0.5;
            float ang = atan2(c.y,c.x);
            float wob = 0.78 + 0.14*sin(ang*3.0+_Seed) + 0.08*sin(ang*7.0+_Seed*2.7)
                      + 0.05*sin(ang*13.0+_Seed*5.1);
            float r = length(c)*2.0;
            o.edge = r / max(wob,0.001);
            // crust relief: domed centre, thin feathered rim (a growth
            // layer hugging the surface, NOT a blob)
            float dome = saturate(1.0 - o.edge*o.edge);
            v.vertex.z += dome*dome*0.055 + hash(floor(uv*28.0))*0.012*dome;
            // peel front sweeps +X; the torn lip lifts and curls back
            float front = _Peel*1.25 - 0.12;
            float d = uv.x - front;
            float lip = exp(-abs(d)*14.0) * step(0.001,_Peel) * (1.0-_ModeAB);
            v.vertex.z += lip*0.24;
            v.vertex.x -= lip*0.05;
            // wither: whole layer wrinkles and pulls off the surface
            v.vertex.z += _Wither*(0.03+0.05*sin(uv.x*40.0+_Seed)*sin(uv.y*34.0));
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float mask = tex2D(_PeelMask, IN.uv_PeelMask).r;
            // filament fringe: outer rim breaks into hyphae threads,
            // not a solid disc edge (alpha-clip, no discard: glcore-safe)
            float alpha = step(IN.edge, 1.0);
            alpha *= step((IN.edge - 0.7) * 2.6, mask + step(IN.edge, 0.7));
            // peel threshold: irregular front eats through the layer
            float front = _Peel*1.25 - 0.12 + (mask-0.5)*0.34;
            float d = IN.uv_MainTex.x - front;
            if (_ModeAB > 0.5)
            {   // A: old circular erase — clean disc grows from centre
                if (_Peel > 0.001 && IN.edge < _Peel*1.02) discard;
            }
            else if (_Peel > 0.001 && d < 0.0) discard;
            fixed4 alb = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            // feathered rim fades into the substrate (growth edge)
            float rim = smoothstep(1.0,0.82,IN.edge);
            alb.rgb = lerp(alb.rgb*0.82, alb.rgb, rim);
            // torn lip: pale fresh hyphae at the peel front
            float lipBand = exp(-abs(d)*22.0) * step(0.001,_Peel) * (1.0-_ModeAB);
            alb.rgb = lerp(alb.rgb, _EdgeColor.rgb, lipBand*0.85);
            // wither: grey, dry, dead
            float lum = dot(alb.rgb, float3(0.299,0.587,0.114));
            alb.rgb = lerp(alb.rgb, float3(lum,lum,lum)*float3(1.02,0.98,0.92), _Wither*0.9);
            o.Albedo = alb.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            float sm = tex2D(_SmoothMap, IN.uv_MainTex).a;
            o.Smoothness = saturate(sm*(0.45+_Wet) + lipBand*0.25 - _Wither*0.4);
            o.Metallic = 0.0;
            o.Occlusion = 0.55 + 0.45*rim;
            o.Alpha = alpha;
        }
        ENDCG
    }
    FallBack "Standard"
}
