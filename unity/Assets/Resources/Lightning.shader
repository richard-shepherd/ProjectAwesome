// Lightning. Each bolt is one entry in a list, and its jagged line and branches are worked out here (see Lightning.cs).
Shader "ProjectAwesome/Lightning"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+8" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            // The brightest wins, so that no beads show where the pieces overlap.
            Blend One One
            BlendOp Max
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Streak.cginc"

            struct Bolt { float3 from; float age; float3 to; float life; float3 colour; float bright; float seed, width, stray, branches; };
            StructuredBuffer<Bolt> _Bolts;
            static const uint Trunk = 56, Branches = 9, Each = 14;
            #define PIECES (Trunk + Branches * Each)
            static const float Glow = 11;  // the glow is this much wider than the core

            float corner(float x, float seed, float moment) { return 2 * hash(floor(x) + 57 * seed + 13.7 * moment) - 1; }
            float jag(float x, float seed, float moment) { return lerp(corner(x, seed, moment), corner(x + 1, seed, moment), frac(x)); }

            // How far the line strays from straight, from -1 to 1. The large bends slide, and the small ones jump.
            // A longer one has more of them, so that a short one does not turn into a scribble.
            float stray(float t, float metres, float seed, float time, float moment)
            {
                t *= clamp(metres / 4, 0.3, 1.2);
                float slide = lerp(jag(t * 4, seed, floor(time * 3)), jag(t * 4, seed, floor(time * 3) + 1), smoothstep(0, 1, frac(time * 3)));
                return 0.55 * slide + 0.27 * jag(t * 11, seed + 1.3, moment) + 0.15 * jag(t * 27, seed + 2.1, moment) + 0.07 * jag(t * 56, seed + 3.7, moment);
            }

            float3 trunk(Bolt b, float t, float3 side, float time, float moment)
            {
                float held = saturate(t * 7) * saturate((1 - t) * 7);
                return lerp(b.from, b.to, t) + side * (stray(t, distance(b.from, b.to), b.seed, time, moment) * b.stray * 2 * held * distance(b.from, b.to));
            }

            streak vert(uint id : SV_VertexID)
            {
                uint corner6 = id % 6, piece = id / 6 % PIECES;
                Bolt b = _Bolts[id / 6 / PIECES];
                streak none = (streak)0;
                none.pos = float4(0, 0, 0, 1);
                bool held = b.life <= 0;
                if (b.bright <= 0.003) return none;
                // One that strikes keeps its shape, and one that is held keeps changing.
                float time = held ? b.age : 0, moment = held ? floor(b.age * 18) % 97 : 0;
                float left = held ? 1 : pow(saturate(1 - b.age / b.life), 2.2);
                float3 d = b.to - b.from, side = normalize(cross(d, b.from + b.to) + 1e-5);
                float3 a, c;
                float width = b.width, light = b.bright * left;
                if (piece < Trunk)
                {
                    float t = piece / (float)Trunk;
                    a = trunk(b, t, side, time, moment);
                    c = trunk(b, t + 1.0 / Trunk, side, time, moment);
                }
                else
                {
                    uint which = (piece - Trunk) / Each, k = (piece - Trunk) % Each;
                    float r = hash(which + 31 * b.seed + 7 * floor(time * 5)), q = hash(which * 3.3 + 17 * b.seed + 5 * floor(time * 5));
                    if (r > b.branches) return none;
                    float t0 = 0.08 + 0.8 * (which + q) / Branches, l = (0.12 + 0.24 * q) * length(d), away = q > 0.5 ? 1 : -1;
                    float3 root = trunk(b, t0, side, time, moment), go = normalize(normalize(d) + side * (away * (0.5 + 0.8 * hash(which * 1.7 + b.seed))));
                    float3 across = normalize(cross(go, root));
                    float u = k / (float)Each, v = (k + 1) / (float)Each, own = b.seed + 5.1 * (which + 1);
                    a = root + go * (l * u) + across * (stray(u, 2 * l, own, time, moment) * l * 0.32 * saturate(u * 5));
                    c = root + go * (l * v) + across * (stray(v, 2 * l, own, time, moment) * l * 0.32 * saturate(v * 5));
                    width *= 0.55 * (1 - 0.7 * u);
                    light *= 0.7 * (1 - u);
                }
                return makeStreak(corner6, _WorldSpaceCameraPos + a, _WorldSpaceCameraPos + c, width * Glow * (0.6 + 0.4 * left), b.colour * light, 1);
            }

            float4 frag(streak i) : SV_Target
            {
                float2 off = float2(i.at.x - clamp(i.at.x, 0, i.length), i.at.y);
                float d = length(off) * Glow, edge = saturate(1 - d / Glow), bright = max(i.colour.r, max(i.colour.g, i.colour.b));
                float core = exp(-d * d * 1.3);
                float3 halo = i.colour.rgb * (0.75 * exp(-d * 0.9) + 0.13 * edge) * edge;
                return float4(halo + lerp(i.colour.rgb, bright.xxx, 0.8) * (1.5 * core), 1);
            }
            ENDCG
        }
    }
}
