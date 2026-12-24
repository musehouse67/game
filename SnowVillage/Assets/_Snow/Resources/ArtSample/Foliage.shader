Shader "SnowVillage/Foliage"
{
    // Alpha-tested needle cards with per-vertex tint (self-made).
    // Replaces the layered-cone pines rejected in roundtable id 195:
    // branch sprays are geometry cards, colour varies per branch.
    Properties
    {
        _MainTex ("Needle Spray", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.32
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert alphatest:_Cutoff vertex:vert
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; fixed4 color; };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.color = v.color;
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color * IN.color;
            o.Albedo = c.rgb;
            o.Alpha = c.a;
            // r3 A12 wrap fill: sky bounce so backlit needles keep
            // blue-green detail instead of a black silhouette.
            o.Emission = c.rgb * fixed3(0.30, 0.40, 0.47); // r5 A12 wrap fill up
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}
