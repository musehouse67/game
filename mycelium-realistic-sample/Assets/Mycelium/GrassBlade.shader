Shader "Custom/GrassBlade"
{
    Properties { _Glossiness ("Smoothness", Range(0,1)) = 0.08 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        float _Glossiness;
        struct Input { float4 color : COLOR; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            o.Albedo = IN.color.rgb;
            o.Smoothness = _Glossiness;
            o.Metallic = 0.0;
            o.Occlusion = 0.82;
        }
        ENDCG
    }
    FallBack "Standard"
}
