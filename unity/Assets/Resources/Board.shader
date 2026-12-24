// The surfboard under the avatar, and the spray its turns throw up (see Surfing.cs).
Shader "ProjectAwesome/Board"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-7" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Water.cginc"

            float4 _Middle;   // x, y, how far it tips in radians, and how far away it is
            float3 _BoardColour, _StripeColour;
            float _Shown, _Carve, _Travelled;

            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };

            v2f vert(uint id : SV_VertexID)
            {
                float2 at = float2((id == 1 || id == 3 || id == 4) ? 1.9 : -2.6, (id == 0 || id == 1 || id == 3) ? -0.55 : 0.95);
                float s = sin(_Middle.z), c = cos(_Middle.z);
                v2f o;
                o.at = at;
                o.pos = mul(UNITY_MATRIX_VP, float4(_Middle.x + at.x * c - at.y * s, _Middle.y + at.x * s + at.y * c, _Middle.w, 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.at;
                // White water under it, that streams off behind and flies up in a turn.
                float back = 0.6 - p.x, high = 0.05 + 0.10 * saturate(back) + _Carve * 0.75 * smoothstep(0.1, 2.2, back);
                float churn = fbm2(float2(p.x * 3.2 + _Travelled * 2.2, p.y * 6 - 1.5 * _Time2)) * 0.65 + 0.35 * noise2(float2(p.x * 15 + _Travelled * 7, p.y * 22));
                float body = saturate(1 - (p.y + 0.04) / high) * smoothstep(-0.38, -0.08, p.y) * smoothstep(1.0, 0.3, p.x) * smoothstep(-2.6, -1.0, p.x);
                float foam = smoothstep(0.40, 0.72, churn * 0.75 + body * 0.42) * body;
                float4 c = float4(_FoamColour * (0.75 + 0.5 * churn), 0.8) * foam;

                // Seen a little from above: a long leaf, turned up at the nose.
                float x = p.x / 0.98, rise = 0.10 * pow(saturate(x), 3) + 0.03 * x * x;
                float half1 = 0.078 * pow(saturate(1 - x * x), 0.42) * (1 - 0.15 * x), y = (p.y - rise);
                float inside = half1 - abs(y);
                float shape = smoothstep(0, 0.008, inside) * step(abs(x), 1);
                float3 paint = lerp(_BoardColour, _StripeColour, smoothstep(0.012, 0.006, abs(y)) + smoothstep(0.02, 0.0, abs(abs(x - 0.45) - 0.07)) );
                float3 light = 0.35 * _Horizon + 0.5 * _SunColour + 0.10 + _Night * _FoamColour * 0.45;
                paint *= light * (0.62 + 0.55 * smoothstep(-0.07, 0.07, y));
                paint += _FoamColour * exp(-inside * 90) * 0.35;
                c = lerp(c, float4(paint, 1), shape);
                return c * _Shown;
            }
            ENDCG
        }
    }
}
