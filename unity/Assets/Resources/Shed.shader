// Sand or drops that fall from the avatar. Each one begins somewhere on the body as it was at that moment, and goes on the
// way that limb was moving. Everything is worked out here from the body's recent history (see AvatarMatter.cs).
Shader "ProjectAwesome/Shed"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+4" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            StructuredBuffer<float4> _History;  // for each sample, every joint: x, y, how much, liveliness
            int _Newest, _Samples, _Joints;
            float _Since, _Step, _Away, _Sandy;
            float _Under;   // under water no drops can fall

            static const int Bones = 14;
            // From and to, as in Joint, then half the width, and the share of what falls up to here.
            static const float4 bone[Bones] =
            {
                float4(0, 0, 0.09, 0.07), float4(1, 2, 0.06, 0.13), float4(1, 9, 0.07, 0.20), float4(2, 10, 0.07, 0.27), float4(9, 10, 0.07, 0.31),
                float4(1, 3, 0.045, 0.40), float4(2, 4, 0.045, 0.49), float4(3, 5, 0.036, 0.60), float4(4, 6, 0.036, 0.71), float4(5, 7, 0.03, 0.80), float4(6, 8, 0.03, 0.89),
                float4(9, 11, 0.06, 0.925), float4(10, 12, 0.06, 0.96), float4(11, 13, 0.04, 1.01)
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float4 look : TEXCOORD1;  // colour, and how much covers what is behind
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
                float h = hash(i), life = 0.7 + 1.0 * hash(i + 0.4), turns = _Time2 / life + h, age = frac(turns) * life;
                float seed = hash(i * 0.731 + floor(turns) * 0.377), r1 = hash(seed * 91 + i), r2 = hash(seed * 57 + i * 1.3), r3 = hash(seed * 23 + i * 2.1), r4 = hash(seed * 71 + i * 0.7);
                int b = 0;
                while (b < Bones - 1 && r1 > bone[b].w) b++;
                float4 from = joint((int)bone[b].x, age), to = joint((int)bone[b].y, age), at = lerp(from, to, r2);
                // Hardly any falls from a still body, and a lot from a lively one.
                if (at.z < 0.02 || r4 > at.z * lerp(0.02 + 0.42 * at.w * at.w, 0.05 + 1.1 * at.w, _Sandy) * (1 - _Under * (1 - _Sandy))) return o;
                float2 before = lerp(joint((int)bone[b].x, age + 0.05), joint((int)bone[b].y, age + 0.05), r2).xy;
                float2 speed = clamp((at.xy - before) / 0.05, -4, 4) * lerp(0.75, 0.45, _Sandy) + (float2(r2, r3) - 0.5) * lerp(0.9, 0.35, _Sandy);
                float gravity = lerp(5.5, 2.6, _Sandy);
                float2 along = to.xy - from.xy, across = length(along) > 1e-3 ? normalize(float2(along.y, -along.x)) : float2(1, 0);
                float2 p = at.xy + across * (bone[b].z * (2 * r3 - 1)) + speed * age - float2(0, 0.5 * gravity * age * age);
                // The wind takes the finest sand.
                p.x += _Sandy * 0.35 * r4 * age * age;
                if (p.y < 0.02) return o;
                float2 going = speed - float2(0, gravity * age);
                float size = lerp(0.0032 + 0.0065 * r3 * r3, 0.0035 + 0.0045 * r3, _Sandy), fast = length(going);
                float2 dir = fast > 1e-3 ? going / fast : float2(0, 1);
                float stretch = 1 + min(fast * lerp(1.1, 0.35, _Sandy), 4);
                p += (dir * uv.y * stretch + float2(dir.y, -dir.x) * uv.x) * size;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, _Away - 0.02, 1));
                o.uv = uv;
                float fade = saturate((life - age) * 4) * saturate(age * 12);
                float3 sand = (_SandColour * 1.7 + _SunColour * 0.12 + 0.02) * (0.6 + 0.7 * h), water = _FoamColour * 0.85 + _Shallow * 0.4 + _SunColour * 0.10;
                o.look = float4(lerp(water, sand, _Sandy) * fade, 0.8 * fade * _Sandy);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float d = dot(i.uv, i.uv), shape = smoothstep(1, 0.35, d);
                return i.look * shape;
            }
            ENDCG
        }
    }
}
