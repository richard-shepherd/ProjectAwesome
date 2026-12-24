// Flames up the walls and over the ceiling. How high they reach at each place round the room comes from WallFire.cs.
Shader "ProjectAwesome/WallFire"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-28" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            StructuredBuffer<float> _Heights;
            int _Columns;
            float3 _Half;    // half the room's width and depth, and its height
            float2 _Clear;   // where the avatar stands in front, and how much to dim there
            float _Time2, _Light;
            static const uint WallRows = 6, Rows = 11;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 place : TEXCOORD0;
                float3 at : TEXCOORD1;   // S, the height, and how high the flames reach here
            };

            // As in WallMap.cs.
            float3 fold(float2 p)
            {
                float2 h = _Half.xy;
                float round = 4 * (h.x + h.y), s = p.x - round * floor(p.x / round + 0.5), a = abs(s), side = s < 0 ? -1 : 1;
                bool aside = a > h.x && a <= h.x + 2 * h.y;
                float2 wall = a <= h.x ? float2(s, h.y) : aside ? float2(side * h.x, h.x + h.y - a) : float2(side * (2 * h.x + 2 * h.y - a), -h.y);
                wall *= max(0, 1 - max(0, p.y - _Half.z) / (aside ? h.x : h.y));
                return float3(wall.x, min(p.y, _Half.z), wall.y);
            }

            float level(uint row) { return row <= WallRows ? _Half.z * row / WallRows : _Half.z + min(_Half.x, _Half.y) * 0.98 * (row - WallRows) / (float)(Rows - WallRows); }

            v2f vert(uint id : SV_VertexID)
            {
                uint corner = id % 6, cell = id / 6, column = cell % (uint)_Columns, row = cell / (uint)_Columns;
                uint x = (corner == 1 || corner == 3 || corner == 4) ? 1 : 0, y = (corner == 0 || corner == 1 || corner == 3) ? 0 : 1;
                float a = _Heights[column], b = _Heights[(column + 1) % (uint)_Columns];
                v2f o = (v2f)0;
                o.pos = float4(0, 0, 0, 1);
                if (level(row) > 1.35 * max(a, b) + 0.05) return o;
                float s = (column + x) * 4 * (_Half.x + _Half.y) / _Columns, h = level(row + y);
                o.place = fold(float2(s, h));
                o.at = float3(s, h, x ? b : a);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.place, 1));
                return o;
            }

            float hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float noise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1, 0, 0)), f.x), lerp(hash(i + float3(0, 1, 0)), hash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(hash(i + float3(0, 0, 1)), hash(i + float3(1, 0, 1)), f.x), lerp(hash(i + float3(0, 1, 1)), hash(i + 1), f.x), f.y), f.z);
            }

            float4 frag(v2f i) : SV_Target
            {
                float tall = max(i.at.z, 0.02), up = i.at.y / tall;
                if (up > 1.35) discard;
                // Measured in the room and not round it, so that the flames run on past the corners.
                float3 q = float3(i.place.x, 0, i.place.z) * 3.1 + 40;
                float rise = i.at.y * 1.5 - _Time2 * 2.7;
                q.xz += 0.35 * sin(i.at.y * 3.1 - _Time2 * 2.2) * min(1, i.at.y * 2);
                float n = 0.52 * noise(q + float3(0, rise, 0)) + 0.28 * noise(q * 2.1 + float3(0, rise * 2.3, 0)) + 0.14 * noise(q * 4.3 + float3(0, rise * 4.1, 0)) + 0.06 * noise(q * 8.9 + float3(0, rise * 8, 0));
                // Tongues: solid at the foot, torn at the top.
                float body = saturate((n - 0.24 - 0.44 * up) * (3.6 - 1.2 * saturate(up)));
                body *= smoothstep(1.35, 0.9, up);
                // Brighter and darker streaks climb through it, so that the foot is not one flat colour.
                float streaks = noise(float3(q.x * 2.6, rise * 1.35, q.z * 2.6)) * 0.65 + noise(float3(q.x * 5.5, rise * 2.9, q.z * 5.5)) * 0.35;
                float heat = body * (1.12 - 0.5 * saturate(up)) * (0.36 + 1.02 * streaks);
                float3 c = float3(0.62, 0.07, 0.008) * smoothstep(0, 0.35, heat) + float3(0.55, 0.26, 0.03) * smoothstep(0.25, 0.75, heat) + float3(0.2, 0.26, 0.10) * smoothstep(0.68, 1.1, heat);
                float round = 4 * (_Half.x + _Half.y), s = i.at.x - round * floor(i.at.x / round + 0.5);
                float clear = 1 - _Clear.y * exp(-pow((s - _Clear.x) / 0.62, 2)) * smoothstep(2.4, 1.6, i.at.y);
                return float4(c * (_Light * clear * smoothstep(0, 0.12, i.at.z)), 1);
            }
            ENDCG
        }
    }
}
