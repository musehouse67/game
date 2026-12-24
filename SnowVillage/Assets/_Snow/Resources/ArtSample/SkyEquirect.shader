Shader "SnowVillage/SkyEquirect"
{
    Properties
    {
        _Tex ("HDRI Equirect", 2D) = "grey" {}
        _Exposure ("Exposure", Float) = 0.55
        _Rotation ("Rotation", Float) = 40
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off Fog { Mode Off }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Tex;
            float _Exposure, _Rotation;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float rot = _Rotation * 0.0174532925;
                float c = cos(rot), s = sin(rot);
                d.xz = float2(d.x * c - d.z * s, d.x * s + d.z * c);
                float2 uv = float2(atan2(d.z, d.x) / 6.2831853 + 0.5,
                                   asin(clamp(d.y, -1.0, 1.0)) / 3.14159265 + 0.5);
                float3 col = tex2D(_Tex, uv).rgb;
                return fixed4(col * _Exposure * 2.2, 1);
            }
            ENDCG
        }
    }
}
