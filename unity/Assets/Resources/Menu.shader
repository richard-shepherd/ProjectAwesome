// Choosing a song: a dark veil over everything, the discs that stand for the songs, the ring that closes between the palms,
// and a light where each hand points (see SongMenuView.cs).
Shader "ProjectAwesome/Menu"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+200" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            struct Disc
            {
                float3 place; float size;
                float3 colour; float show;
                /// 0 the veil, 1 a song, 2 the ring between the palms, 3 a pointing hand
                float kind, filled, chosen, emblem;
            };
            StructuredBuffer<Disc> _Discs;
            float3 _Half, _Eye;
            float _Pulse;

            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; nointerpolation uint disc : TEXCOORD1; };

            v2f vert(uint id : SV_VertexID)
            {
                // Every entry has room for the five surfaces of the veil.
                uint i = id / 30, corner = id % 30;
                Disc d = _Discs[i];
                v2f o = (v2f)0;
                o.pos = float4(0, 0, 0, 1);
                o.disc = i;
                if (d.show <= 0) return o;
                if (d.kind < 0.5) { o.pos = mul(UNITY_MATRIX_VP, float4(roomCorner(corner, _Half), 1)); return o; }
                if (corner >= 6) return o;
                o.at = float2((corner == 1 || corner == 3 || corner == 4) ? 1 : -1, (corner == 0 || corner == 1 || corner == 3) ? -1 : 1) * 1.5;
                float3 view = normalize(d.place - _Eye), right = normalize(cross(float3(0, 1, 0), view)), up = cross(view, right);
                o.pos = mul(UNITY_MATRIX_VP, float4(d.place + (right * o.at.x + up * o.at.y) * d.size, 1));
                return o;
            }

            float3 flower(float2 p)
            {
                float a = atan2(p.y, p.x) + 0.25 * sin(_Time2 * 0.5), r = length(p), petal = 0.62 * (0.55 + 0.45 * abs(cos(a * 2.5)));
                float shape = smoothstep(0, 0.04, petal - r);
                float3 c = lerp(float3(1, 0.35, 0.55), float3(1, 0.75, 0.6), r / 0.62) * shape * (0.55 + 0.6 * r) * (0.75 + 0.35 * abs(cos(a * 2.5)));
                return lerp(c, float3(1, 0.75, 0.2), smoothstep(0.15, 0.11, r));
            }

            float3 flame(float2 p)
            {
                p.y += 0.55;
                p.x += 0.10 * sin(p.y * 6 - _Time2 * 5) * p.y;
                float wide = 0.40 * sqrt(saturate(p.y / 0.35)) * pow(saturate(1 - p.y / 1.2), 0.8), inside = wide - abs(p.x);
                float n = noise2(float2(p.x * 6, p.y * 5 - _Time2 * 3));
                float heat = smoothstep(0, 0.22, inside - 0.08 * n);
                return float3(1, 0.28, 0.03) * smoothstep(0, 0.05, inside) * (0.6 + 0.5 * n) + float3(0.1, 0.5, 0.12) * heat;
            }

            float3 wave(float2 p)
            {
                float t = _Time2;
                float line1 = 0.10 * sin(p.x * 5 - 1.6 * t) + 0.02 * sin(p.x * 13 + 2 * t), deep = line1 - p.y;
                float2 sun = p - float2(0.22, 0.30);
                float3 c = float3(1, 0.62, 0.2) * smoothstep(0.17, 0.15, length(sun)) + float3(0.25, 0.10, 0.05) * exp(-dot(sun, sun) * 5);
                float3 water = lerp(float3(0.08, 0.75, 0.75), float3(0.01, 0.16, 0.32), saturate(deep * 1.3)) + 0.45 * float3(0.3, 0.9, 0.9) * caustic(p * 0.35, t * 0.6) * saturate(deep * 3);
                c = lerp(c, water, smoothstep(0, 0.02, deep));
                return c + 0.8 * exp(-pow(deep / 0.02, 2));
            }

            float4 frag(v2f i) : SV_Target
            {
                Disc d = _Discs[i.disc];
                if (d.kind < 0.5) return float4(0, 0, 0, d.show);
                float2 p = i.at;
                float r = length(p);
                if (d.kind > 2.5)
                    return float4(d.colour * d.show * (0.9 * exp(-r * r * 40) + 0.35 * exp(-r * r * 6) * saturate(1.5 - r)), 0);
                // Clockwise from the top.
                float round = frac(atan2(p.x, p.y) / 6.2831853 + 1), full = step(round, d.filled) * step(0.001, d.filled);
                float ring = exp(-pow((r - 0.92) / 0.035, 2)), halo = exp(-pow((r - 0.92) / 0.14, 2));
                if (d.kind > 1.5)
                    return float4(d.colour * d.show * (full * (1.5 * ring + 0.45 * halo) + 0.15 * ring + 0.35 * d.filled * exp(-r * r * 5)), 0);
                float3 c = d.emblem < 0.5 ? flower(p / 0.95) : d.emblem < 1.5 ? flame(p / 0.95) : wave(p / 0.95);
                float disc = smoothstep(0.80, 0.77, r), lit = 0.55 + 0.45 * d.chosen + 0.08 * _Pulse;
                c = (c * lit + 0.015) * disc;
                c += d.colour * (ring * (0.28 + 0.35 * d.chosen) + full * (1.7 * ring + 0.55 * halo));
                return float4(c, max(disc, 0.5 * ring)) * d.show;
            }
            ENDCG
        }
    }
}
