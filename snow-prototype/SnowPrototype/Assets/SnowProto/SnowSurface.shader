Shader "SnowProto/SnowSurface"
{
    Properties { _SunDir ("Sun Dir", Vector) = (0.4,0.8,0.3,0) _Detail ("Detail", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _SunDir; float _Detail;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float3 wpos:TEXCOORD0; float3 nrm:TEXCOORD1; float4 col:TEXCOORD2; };
            v2f vert(appdata v){
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.nrm = UnityObjectToWorldNormal(v.normal);
                o.col = v.color;
                return o;
            }
            float hash21(float2 p){ p = frac(p*float2(234.34,435.345)); p += dot(p,p+34.23); return frac(p.x*p.y); }
            float vnoise(float2 p){
                float2 i = floor(p), f = frac(p);
                float2 u = f*f*(3.0-2.0*f);
                return lerp(lerp(hash21(i), hash21(i+float2(1,0)), u.x),
                            lerp(hash21(i+float2(0,1)), hash21(i+float2(1,1)), u.x), u.y);
            }
            fixed4 frag(v2f i):SV_Target{
                float3 N = normalize(i.nrm);
                float snowiness = i.col.a;
                // fine granular normal detail: two octaves (~2cm and ~8cm grains),
                // fades with distance to avoid shimmer
                float dist = length(_WorldSpaceCameraPos - i.wpos);
                float detailFade = saturate(1.0 - (dist - 6.0) / 18.0) * _Detail;
                if (detailFade > 0.01 && snowiness > 0.05) {
                    float e = 0.012;
                    float2 p1 = i.wpos.xz * 46.0;
                    float g1x = vnoise(p1 + float2(e*46.0,0)) - vnoise(p1 - float2(e*46.0,0));
                    float g1z = vnoise(p1 + float2(0,e*46.0)) - vnoise(p1 - float2(0,e*46.0));
                    float2 p2 = i.wpos.xz * 12.0;
                    float g2x = vnoise(p2 + float2(0.15,0)) - vnoise(p2 - float2(0.15,0));
                    float g2z = vnoise(p2 + float2(0,0.15)) - vnoise(p2 - float2(0,0.15));
                    float3 perturb = float3(g1x*0.55 + g2x*0.8, 0.0, g1z*0.55 + g2z*0.8);
                    N = normalize(N - perturb * detailFade * snowiness * 0.55);
                }
                float3 L = normalize(_SunDir.xyz);
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float ndl = saturate(dot(N,L));
                float wrap = saturate((dot(N,L)+0.55)/1.55);
                float3 base = i.col.rgb;
                // albedo grain
                base *= 0.97 + 0.06 * vnoise(i.wpos.xz * 70.0) * snowiness;
                float3 skyAmb = float3(0.62,0.70,0.85);
                float3 gndAmb = float3(0.85,0.88,0.95);
                float3 amb = lerp(gndAmb, skyAmb, N.y*0.5+0.5);
                float3 col = base * (amb*0.42 + float3(1.0,0.93,0.82)*wrap*0.78);
                float fres = pow(1.0-saturate(dot(N,V)), 3.0);
                col += fres * float3(0.35,0.42,0.55) * snowiness;
                float2 cell = floor(i.wpos.xz*110.0);
                float h = hash21(cell);
                float glint = step(0.996, h) * ndl * snowiness * detailFade;
                col += glint * 1.5;
                float fog = saturate((dist-26.0)/55.0);
                col = lerp(col, float3(0.78,0.84,0.93), fog*0.85);
                return fixed4(col,1.0);
            }
            ENDCG
        }
    }
}
