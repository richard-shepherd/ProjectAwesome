// Fireworks. Each is one entry in a list, and where its sparks are is worked out here from its age.
Shader "ProjectAwesome/Firework"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment drawStreak
            #include "Streak.cginc"

            // As in Fireworks.cs.
            struct Burst
            {
                float3 place; float age;
                float3 colour; float size;
                float3 from; float flight;
                float seed, kind, bright, life;
            };
            StructuredBuffer<Burst> _Bursts;
            int _Sparks;

            float3 climb(Burst b, float t) { return lerp(b.from, b.place, 1 - (1 - t) * (1 - t)); }

            float3 heading(Burst b, float a, float c, out float reach)
            {
                float turn = 6.2831853 * a;
                reach = 0.82 + 0.18 * hash(a * 91.7 + c);
                if (b.kind > 0.5 && (b.kind < 1.5 || b.kind > 2.5))
                {
                    // A ring, or the outline of a flower, turned a little away from the person.
                    float3 facing = normalize(b.place - _WorldSpaceCameraPos + (float3(hash(b.seed), hash(b.seed + 1), hash(b.seed + 2)) - 0.5) * (b.kind < 1.5 ? 3 : 1));
                    float3 right = normalize(cross(abs(facing.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0), facing)), up = cross(facing, right);
                    if (b.kind > 2.5) reach = (0.45 + 0.55 * abs(cos(2.5 * turn))) * (c < 0.7 ? 1 : 0.5);
                    else reach = c < 0.75 ? 1 : 0.35;
                    return right * cos(turn) + up * sin(turn);
                }
                float z = 2 * c - 1, r = sqrt(1 - z * z);
                return float3(r * cos(turn), z, r * sin(turn));
            }

            float3 spark(Burst b, float3 dir, float reach, float t)
            {
                bool willow = b.kind > 1.5 && b.kind < 2.5;
                float drag = willow ? 1.7 : 3.1, gone = (1 - exp(-drag * t)) / drag;
                return b.place + dir * (b.size * reach * gone * drag) - float3(0, 1, 0) * ((willow ? 0.75 : 0.42) * (t - gone));
            }

            streak vert(uint id : SV_VertexID)
            {
                uint corner = id % 6, i = id / 6 % (uint)_Sparks;
                Burst b = _Bursts[id / 6 / (uint)_Sparks];
                streak none = (streak)0;
                none.pos = float4(0, 0, 0, 1);
                if (b.life <= 0) return none;
                float a = hash(i + 100 * b.seed), c = hash(i * 1.7 + 31 + 100 * b.seed), e = hash(i * 2.3 + 71 + 100 * b.seed);
                float far = distance(b.place, _WorldSpaceCameraPos) / 2;

                if (b.age < 0)
                {
                    // Climbing, with sparks falling away behind it.
                    float t = 1 + b.age / b.flight, left = i == 0 ? 0 : 0.4 * a, then = t - left;
                    if (then < 0 || i > 40) return none;
                    float3 at = climb(b, then) + (float3(a, c, e) - 0.5) * (0.35 * left) - float3(0, 1, 0) * (0.5 * left * left);
                    float3 before = i == 0 ? climb(b, max(0, t - 0.12)) : at;
                    float light = i == 0 ? 1.5 : 0.8 * (1 - left / 0.4) * e;
                    return makeStreak(corner, before, at, (i == 0 ? 0.03 : 0.013) * far, lerp(b.colour, float3(1, 0.75, 0.4), 0.7) * light, 0.6);
                }

                if (i == 0)
                {
                    // The flash.
                    float flash = exp(-b.age * 9) * b.bright * b.bright;
                    return makeStreak(corner, b.place, b.place, b.size * 1.1, b.colour * (0.55 * flash), 0.5);
                }
                bool willow = b.kind > 1.5 && b.kind < 2.5;
                float reach;
                float3 dir = heading(b, a, c, reach);
                float3 head = spark(b, dir, reach, b.age), tail = spark(b, dir, reach, max(0, b.age - (willow ? 0.42 : 0.13)));
                float gone = b.age / (b.life * (0.65 + 0.35 * e));
                float light = saturate(1 - gone);
                light *= light;
                // Towards the end they glitter.
                light *= lerp(1, 0.25 + 1.6 * step(0.5, hash(floor(b.age * 22) + i * 3.1)), smoothstep(0.45, 0.8, gone));
                float3 colour = willow ? lerp(b.colour, float3(1, 0.62, 0.22), 0.6) : b.colour;
                colour = lerp(colour, float3(1, 0.95, 0.85), exp(-b.age * 5) * (b.kind > 2.5 ? 0.25 : 0.7));
                return makeStreak(corner, tail, head, 0.021 * far * (0.8 + 0.4 * c), colour * (1.5 * light * b.bright), b.kind > 2.5 ? 0.2 : 0.5);
            }
            ENDCG
        }
    }
}
