// Painted flowers. Each plant is one entry in a list, and its stem, leaves and flowers are worked out here. Everything
// is laid out on the walls as one sheet (see WallMap.cs), and only then folded into the room.
Shader "ProjectAwesome/Flower"
{
    SubShader
    {
        // Behind the avatar's petals.
        Tags { "Queue" = "Transparent-20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
            #include "UnityCG.cginc"

            // As in Garden.cs.
            struct Plant
            {
                float s, foot, length, size;
                float seed, open, show, lean;
                float3 colour; float vigour;
            };
            StructuredBuffer<Plant> _Plants;
            float3 _Half;            // half the room's width and depth, and its height
            float2 _Clear;           // where the avatar stands in front, and how much to dim there
            float _Time2, _Pulse, _Light;

            static const uint StemParts = 36, Leaves = 12, Blooms = 9;
            #define PER_PLANT ((StemParts + Leaves + Blooms) * 6)

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float4 colour : TEXCOORD1;
                nointerpolation float4 look : TEXCOORD2;   // what it is (0 stem, 1 leaf, 2 flower), seed, how open, glow
                float along : TEXCOORD3;
            };

            float hash(float n) { return frac(sin(n * 127.1 + 11.7) * 43758.5453); }

            float3 fold(float2 p)
            {
                float2 h = _Half.xy;
                float round = 4 * (h.x + h.y), s = p.x - round * floor(p.x / round + 0.5), a = abs(s), side = s < 0 ? -1 : 1;
                bool aside = a > h.x && a <= h.x + 2 * h.y;
                float2 wall = a <= h.x ? float2(s, h.y) : aside ? float2(side * h.x, h.x + h.y - a) : float2(side * (2 * h.x + 2 * h.y - a), -h.y);
                wall *= max(0, 1 - max(0, p.y - _Half.z) / (aside ? h.x : h.y));
                return float3(wall.x, min(p.y, _Half.z), wall.y);
            }

            // A place on the stem, this far from its foot.
            float2 stem(Plant p, float l)
            {
                float q = l / max(p.length, 0.05), loose = smoothstep(0, 0.6, l);
                float x = 0.085 * loose * sin(l * (2.6 + 1.2 * hash(p.seed)) + 40 * p.seed) + 0.03 * loose * sin(l * 7 + 90 * p.seed);
                x += p.lean * q * q + (0.012 + 0.02 * loose) * q * sin(_Time2 * 1.4 + 30 * p.seed + 1.6 * l);
                return float2(p.s + x, p.foot + l);
            }

            v2f vert(uint id : SV_VertexID)
            {
                Plant p = _Plants[id / PER_PLANT];
                uint part = id % PER_PLANT / 6, corner = id % 6;
                float2 uv = float2((corner == 1 || corner == 3 || corner == 4) ? 1 : -1, (corner == 0 || corner == 1 || corner == 3) ? -1 : 1);
                v2f o = (v2f)0;
                o.pos = float4(0, 0, 0, 1);
                if (p.show <= 0.004 || p.length <= 0.004) return o;
                float2 at;
                float bright = _Light;

                if (part < StemParts)
                {
                    // In pieces of equal length, so that they do not crawl as it grows.
                    float l = min(p.length, (part + (uv.y > 0 ? 1 : 0)) * (4.0 / StemParts));
                    if (part * (4.0 / StemParts) >= p.length) return o;
                    float2 a = stem(p, l), d = normalize(stem(p, l + 0.02) - stem(p, l - 0.02));
                    at = a + float2(d.y, -d.x) * uv.x * lerp(0.0085, 0.004, l / p.length) * (0.7 + 0.3 * p.size);
                    o.look = float4(0, p.seed, 1, p.vigour);
                    o.along = 1 - (p.length - l) / 0.5;
                    o.colour = float4(float3(0.06, 0.26, 0.11) * bright, p.show);
                }
                else if (part < StemParts + Leaves)
                {
                    uint i = part - StemParts;
                    float r = hash(i + 50 * p.seed), l = 0.05 + (i + 0.6 * hash(9 * p.seed)) * 0.32 + 0.16 * r, grown = smoothstep(0, 0.3, p.length - l);
                    if (grown <= 0) return o;
                    float side = (i & 1) ? 1 : -1, angle = side * (0.75 + 0.5 * r) + 0.1 * sin(_Time2 * 1.7 + 9 * r);
                    float2 along = float2(sin(angle), cos(angle)), across = float2(along.y, -along.x);
                    float size = (0.04 + 0.04 * hash(i * 1.7 + 20 * p.seed)) * grown * (0.8 + 0.2 * p.size);
                    at = stem(p, l) + along * (size * (uv.y + 1)) + across * (uv.x * size * 0.5);
                    o.look = float4(1, r, 1, p.vigour);
                    o.colour = float4(lerp(float3(0.04, 0.22, 0.10), float3(0.13, 0.36, 0.12), r) * bright, p.show);
                }
                else
                {
                    // The one at the tip comes last, in front of the others.
                    uint i = StemParts + Leaves + Blooms - 1 - part;
                    float r = hash(i * 3.1 + 70 * p.seed), t = hash(i * 1.9 + 33 * p.seed);
                    float l = i == 0 ? p.length : 0.06 + (i - 1 + hash(5 * p.seed + 0.3)) * 0.44 + 0.2 * r;
                    float grown = i == 0 ? smoothstep(0.02, 0.22, p.length) : smoothstep(0.08, 0.6, p.length - l);
                    if (grown <= 0) return o;
                    float side = (i & 1) ? 1 : -1;
                    float size = 0.088 * p.size * (i == 0 ? 1 : 0.5 + 0.35 * t) * grown * (1 + 0.07 * _Pulse) * (1 + 0.12 * p.vigour);
                    float2 middle = stem(p, l) + (i == 0 ? 0 : float2(side * (0.05 + 0.05 * r), 0.02 * t));
                    // Turned a little away from the person, each its own way.
                    float turn = 6.2831853 * r + 0.12 * sin(_Time2 * 0.8 + 20 * t), tilt = 0.7 + 0.3 * t, way = 6.2831853 * t;
                    float2 q = uv * 1.5;
                    float2 axis = float2(cos(way), sin(way)), flat2 = float2(dot(q, axis) * tilt, dot(q, float2(-axis.y, axis.x)));
                    at = middle + (axis * flat2.x + float2(-axis.y, axis.x) * flat2.y) * size;
                    o.look = float4(2, hash(p.seed * 7.7), saturate(p.open * 1.25 - 0.25 * t) * grown, p.vigour);
                    float s, c;
                    sincos(turn, s, c);
                    uv = float2(q.x * c - q.y * s, q.x * s + q.y * c);
                    o.colour = float4(p.colour * bright, p.show);
                }
                float aside = (at.x - _Clear.x) / 0.42, above = max(0, at.y - 1.5) / 0.3;
                o.colour.rgb *= 1 - _Clear.y * exp(-aside * aside - above * above);
                o.uv = uv;
                o.pos = mul(UNITY_MATRIX_VP, float4(fold(at), 1));
                return o;
            }

            // One ring of petals. Gives the colour, and how much of the pixel it covers.
            float4 petals(float2 p, float n, float turn, float size, float shape, float3 colour)
            {
                float r = length(p) / size, a = 2 * abs(frac(atan2(p.y, p.x) * n / 6.2831853 + turn) - 0.5), b = 2 * frac(atan2(p.y, p.x) * n / 6.2831853 + turn) - 1;
                // Round and overlapping, with a notch like cherry, or long and pointed.
                float round = 0.60 + 0.40 * sqrt(saturate(1 - a * a * a * a)) - 0.13 * exp(-a * a * 45);
                float pointed = 0.30 + 0.70 * pow(saturate(1 - a), 0.65);
                float edge = lerp(round, pointed, shape) - r;
                float cover = saturate(edge / max(fwidth(edge), 1e-4) + 0.5);
                // At the seam behind each petal the angle jumps, which would leave a line.
                float3 deep = colour * colour / max(max(colour.r, max(colour.g, colour.b)), 1e-3);
                float3 pale = lerp(colour, max(colour.r, max(colour.g, colour.b)).xxx, 0.45);
                float3 c = lerp(deep, lerp(colour, pale, smoothstep(0.55, 1, r)), smoothstep(0.08, 0.7, r));
                c *= (1 - 0.42 * a * a * a) * (1 + 0.16 * b) * (1 - 0.10 * exp(-a * a * 120) * (1 - r));
                return float4(c, cover);
            }

            float4 frag(v2f i) : SV_Target
            {
                float show = i.colour.a, x = i.uv.x, y = i.uv.y;
                if (i.look.x < 0.5)
                {
                    float alpha = saturate((1 - abs(x)) / max(fwidth(x), 1e-3)) * show;
                    float3 c = i.colour.rgb * (0.75 + 0.45 * (1 - x * x));
                    // The growing end shines.
                    c += float3(0.55, 1, 0.45) * (i.look.w * saturate(i.along) * 1.1);
                    return float4(c * alpha, alpha);
                }
                if (i.look.x < 1.5)
                {
                    float t = y * 0.5 + 0.5, edge = 1.5 * sqrt(t) * pow(saturate(1 - t), 0.8) * 1.25 - abs(x);
                    float alpha = saturate(edge / max(fwidth(edge), 1e-4) + 0.5) * show;
                    float3 c = i.colour.rgb * (0.7 + 0.5 * t) * (1 + 0.2 * sign(x)) * (1 - 0.25 * exp(-x * x * 200));
                    return float4(c * alpha, alpha);
                }
                float open = i.look.z, seed = i.look.y, r = length(i.uv);
                float n = seed < 0.4 ? 5 : seed < 0.6 ? 6 : seed < 0.85 ? 8 : 5, shape = seed < 0.4 ? 0 : seed < 0.6 ? 0.8 : seed < 0.85 ? 0.35 : 0;
                float size = lerp(0.3, 1, open);
                float4 back = petals(i.uv, n, 0.5, size, shape, i.colour.rgb * 0.72), front = petals(i.uv, n, 0, size * lerp(0.6, 0.86, open), shape, i.colour.rgb);
                float4 c = float4(lerp(back.rgb, front.rgb, front.a), max(back.a, front.a));
                // A golden middle, with a darker ring round it.
                float heart = 0.2 * smoothstep(0.35, 0.9, open);
                c.rgb *= 1 - 0.45 * exp(-pow(max(0, r - heart) * 11, 2)) * smoothstep(0.35, 0.9, open);
                float dots = 0.75 + 0.35 * sin(i.uv.x * 95) * sin(i.uv.y * 95);
                c.rgb = lerp(c.rgb, float3(1, 0.72, 0.2) * _Light * dots, saturate((heart - r) / max(fwidth(r), 1e-4) + 0.5));
                float alpha = c.a * show;
                // A little light spills out round it, more as it grows and on the beat.
                float fade = saturate(1 - r / 1.45);
                float3 spill = i.colour.rgb * (fade * fade * (0.13 + 0.09 * _Pulse + 0.4 * i.look.w)) * (1 - c.a) * show;
                return float4(c.rgb * alpha + spill, alpha);
            }
            ENDCG
        }
    }
}
