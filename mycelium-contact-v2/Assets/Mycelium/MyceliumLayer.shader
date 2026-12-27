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
        _FrontU ("Front U", Range(0,1.2)) = 0
        _FrontV ("Front band centre V", Range(0,1)) = 0.5
        _FrontHalf ("Front band half (UV)", Range(0,0.7)) = 0.45
        _Tension ("Tension 0..1", Range(0,1)) = 0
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
        float _Peel, _FrontU, _FrontV, _FrontHalf, _Tension, _Wither, _Seed, _Wet, _ModeAB;
        struct Input { float2 uv_MainTex; float2 uv_PeelMask; float edge; float band; float3 viewDir; };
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
            // active band around the blade (front width 25-40cm)
            o.band = 1.0 - smoothstep(_FrontHalf*0.82, _FrontHalf, abs(uv.y - _FrontV));
            // THIN membrane: barely-there relief, feathered rim, no dome
            float dome = saturate(1.0 - o.edge*o.edge);
            v.vertex.z += dome*dome*0.012 + hash(floor(uv*28.0))*0.004*dome;
            // torn lip at the front, inside the band only: lifts and
            // curls back, stretch grows with tension (2-5cm class)
            float front = _FrontU;
            float d = uv.x - front;
            float lip = exp(-abs(d)*14.0) * step(0.001,_FrontU) * (1.0-_ModeAB) * o.band;
            v.vertex.z += lip*(0.05 + _Tension*0.09);
            v.vertex.x -= lip*(0.02 + _Tension*0.035);
            // wither: whole layer wrinkles and pulls off the surface
            v.vertex.z += _Wither*(0.03+0.05*sin(uv.x*40.0+_Seed)*sin(uv.y*34.0));
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float mask = tex2D(_PeelMask, IN.uv_PeelMask).r;
            float alpha = step(IN.edge, 1.0);
            alpha *= step((IN.edge - 0.72) * 2.8, mask + step(IN.edge, 0.72));
            float front = _FrontU + (mask-0.5)*0.16;
            float d = IN.uv_MainTex.x - front;
            if (_ModeAB > 0.5)
            {   // A: old circular erase — clean disc grows from centre
                if (_Peel > 0.001 && IN.edge < _Peel*1.02) discard;
            }
            else if (_FrontU > 0.001 && d < 0.0 && IN.band > 0.35)
            {
                // cleared band behind the front; 5-10% residue islands stay
                if (mask < 0.93) discard;
            }
            fixed4 alb = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float albLum = dot(alb.rgb, float3(0.299,0.587,0.114));
            alb.rgb = lerp(alb.rgb, float3(albLum,albLum,albLum)*float3(0.95,0.93,1.0), 0.34);
            float rim = smoothstep(1.0,0.84,IN.edge);
            alb.rgb = lerp(alb.rgb*0.84, alb.rgb, rim);
            // torn lip: pale fresh hyphae, whitening under tension
            float lipBand = exp(-abs(d)*18.0) * step(0.001,_FrontU) * (1.0-_ModeAB) * IN.band;
            alb.rgb = lerp(alb.rgb, _EdgeColor.rgb, lipBand*(0.55 + _Tension*0.4));
            float lum = dot(alb.rgb, float3(0.299,0.587,0.114));
            alb.rgb = lerp(alb.rgb, float3(lum,lum,lum)*float3(1.02,0.98,0.92), _Wither*0.9);
            o.Albedo = alb.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            float sm = tex2D(_SmoothMap, IN.uv_MainTex).a;
            o.Smoothness = saturate(sm*(0.45+_Wet) + lipBand*0.25 - _Wither*0.4);
            o.Metallic = 0.0;
            o.Occlusion = 0.64 + 0.36*rim;
            float fres = pow(1.0 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3.0);
            o.Emission = float3(0.55,0.58,0.64) * fres * _Wet * 0.14 * (1.0-_Wither);
            o.Alpha = alpha;
        }
        ENDCG
    }
    FallBack "Standard"
}
