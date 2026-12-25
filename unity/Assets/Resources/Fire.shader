// The avatar on fire. Each flame begins somewhere on the body as it was at that moment, and rises from there, so a
// limb that moves leaves its fire behind. Everything is worked out here from the body's recent history.
Shader "ProjectAwesome/Fire"
{
    SubShader
    {
        // Over the avatar's petals and lines.
        Tags { "Queue" = "Transparent+5" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            StructuredBuffer<float4> _History;  // for each sample, every joint: x, y, heat, liveliness
            int _Newest, _Samples, _Joints;
            float _Since, _Step, _Time2, _Pulse, _Away;

            // To be tuned by eye: how high the flames climb, how much further they leap from the hottest patches, how
            // much higher they jump on the beat, how big they are, and how long they last.
            static const float Climb = 1.25, Leap = 0.55, BeatJump = 0.9, Size = 1.15, Last = 1.12;

            // From and to, as in Joint (Avatar.cs), then half the width, and the share of the flames up to here.
            static const int Bones = 19;
            static const float4 bone[Bones] =
            {
                float4(0, 0, 0.095, 0.13), float4(1, 2, 0.06, 0.20), float4(1, 9, 0.07, 0.28), float4(2, 10, 0.07, 0.36), float4(1, 10, 0.08, 0.42), float4(2, 9, 0.08, 0.48),
                float4(9, 10, 0.06, 0.52), float4(1, 3, 0.04, 0.57), float4(2, 4, 0.04, 0.62), float4(3, 5, 0.034, 0.665), float4(4, 6, 0.034, 0.71), float4(5, 7, 0.03, 0.735), float4(6, 8, 0.03, 0.76),
                float4(9, 11, 0.06, 0.82), float4(10, 12, 0.06, 0.88), float4(11, 13, 0.042, 0.93), float4(12, 14, 0.042, 0.98), float4(13, 15, 0.03, 0.99), float4(14, 16, 0.03, 1.01)
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float4 look : TEXCOORD1;  // life so far, seed, brightness, 1 for an ember
            };

            float hash(float n) { return frac(sin(n * 127.1 + 11.7) * 43758.5453); }

            float4 joint(int j, float ago)
            {
                float back = max(0, (ago - _Since) / _Step);
                uint a = min((uint)back, (uint)_Samples - 2), all = _Samples;
                uint newer = (_Newest + all - a) % all, older = (_Newest + 2 * all - a - 1) % all;
                return lerp(_History[newer * _Joints + j], _History[older * _Joints + j], saturate(back - a));
            }

            v2f vert(uint id : SV_VertexID)
            {
                uint i = id / 6, corner = id % 6;
                float2 uv = float2((corner == 1 || corner == 3 || corner == 4) ? 1 : -1, (corner == 0 || corner == 1 || corner == 3) ? -1 : 1);
                v2f o = (v2f)0;
                o.pos = float4(0, 0, 0, 1);
                bool ember = i % 16 == 0;
                float h = hash(i), life = ember ? 1.2 + 1.2 * hash(i + 0.4) : (0.38 + 0.5 * h * h) * Last;
                float turns = _Time2 / life + h, t = frac(turns), age = t * life;
                // A different flame each time round.
                float seed = hash(i * 0.731 + floor(turns) * 0.377), r1 = hash(seed * 91 + i), r2 = hash(seed * 57 + i * 1.3), r3 = hash(seed * 23 + i * 2.1);

                int b = 0;
                while (b < Bones - 1 && r1 > bone[b].w) b++;
                float4 from = joint((int)bone[b].x, age), to = joint((int)bone[b].y, age);
                float4 at = lerp(from, to, r2);
                float heat = at.z, lively = at.w;
                // Tongues of flame: hotter and cooler patches wander over the body.
                float tongue = 0.55 + 0.45 * sin(at.x * 23 + at.y * 9 - (_Time2 - age) * 5.5) * sin(at.x * 11 - at.y * 17 + (_Time2 - age) * 3.7);
                if (heat < 0.02 || r3 * 0.9 > heat) return o;
                float2 along = to.xy - from.xy, across = length(along) > 1e-3 ? normalize(float2(along.y, -along.x)) : float2(0, 1);
                float around = 6.2831853 * r2;
                float2 p = b == 0 ? at.xy + float2(cos(around), 1.25 * sin(around)) * bone[b].z * sqrt(r3) : at.xy + across * (bone[b].z * (2 * r3 - 1));

                // Hot air speeds up as it rises, and curls.
                float size, rise;
                if (ember) { rise = 0.7 * age + 0.25 * age * age; size = 0.011 * (1 - t); }
                else { age *= 0.75 + 0.5 * tongue; rise = ((0.34 + 0.35 * lively) * age + (1.35 + 0.7 * lively + BeatJump * _Pulse) * age * age) * Climb * (1 + Leap * tongue * tongue * tongue); size = Size * (0.034 + 0.05 * hash(seed * 7 + i) + 0.02 * lively) * (0.35 + 1.5 * t) * (1 - t) * 1.7; }
                float curl = sin(p.y * 7 - _Time2 * 4.2 + 3 * seed) + 0.6 * sin(p.y * 13 - _Time2 * 7.1 + p.x * 9);
                p.y += rise;
                p.x += curl * (ember ? 0.10 : 0.075) * age * (ember ? 1 : 1.4) + (ember ? (r3 - 0.5) * 0.7 * age : 0);
                float lean = ember ? 0 : curl * 0.18 * t;
                p += float2(uv.x * size + lean * size * uv.y, uv.y * size * (ember ? 1 : 1.75));
                o.pos = mul(UNITY_MATRIX_VP, float4(p, _Away, 1));
                o.uv = uv;
                o.look = float4(t, seed, heat * (0.8 + 0.5 * lively) * (ember ? 1 : 0.35 + 1.05 * tongue), ember ? 1 : 0);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float t = i.look.x;
                float2 q = i.uv;
                if (i.look.w > 0.5)
                {
                    float d = dot(q, q);
                    return float4(float3(1, 0.5, 0.14) * (exp(-d * 4) * saturate(1 - d) * 2.6 * i.look.z * (1 - t) * (0.6 + 0.4 * sin(40 * t + 9 * i.look.y))), 1);
                }
                // A flame is broad below and pointed above, with ragged edges.
                q.x *= 1 + 0.9 * saturate(q.y * 0.5 + 0.5);
                q.x += 0.18 * sin(q.y * 5 + 20 * i.look.y);
                float d = dot(q, q), body = saturate(1 - d);
                body *= body;
                float3 young = float3(1.0, 0.52, 0.13), middle = float3(1.0, 0.22, 0.025), old = float3(0.45, 0.035, 0.01);
                float3 c = t < 0.35 ? lerp(young, middle, t / 0.35) : lerp(middle, old, (t - 0.35) / 0.65);
                return float4(c * (body * i.look.z * (1 - t) * smoothstep(0, 0.1, t) * 0.15), 1);
            }
            ENDCG
        }
    }
}
