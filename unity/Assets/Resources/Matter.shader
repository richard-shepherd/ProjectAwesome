// The avatar as one smooth body, made of sand or of water. Limbs are rounded lines from joint to joint that melt into each
// other. How high up the body each stuff has risen comes from AvatarMatter.cs.
Shader "ProjectAwesome/Matter"
{
    SubShader
    {
        // In front of what fills the room, and behind the lines of light, so that the hair shows over it.
        Tags { "Queue" = "Transparent-6" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            StructuredBuffer<float4> _Joints;   // x, y, strength, liveliness
            float4 _Box;                        // left, bottom, right, top, in metres
            float _Away, _Sand, _Water, _Pulse, _Bloom;
            StructuredBuffer<float4> _Hair;     // x, y, half the width and strength, strand after strand
            int _HairNodes, _HairPoints;
            float4 _HairBox;

            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };

            v2f vert(uint id : SV_VertexID)
            {
                float2 uv = float2((id == 1 || id == 3 || id == 4) ? 1 : 0, (id == 0 || id == 1 || id == 3) ? 0 : 1);
                v2f o;
                o.at = lerp(_Box.xy, _Box.zw, uv);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.at, _Away, 1));
                return o;
            }

            // From and to, as in Joint (Avatar.cs), then how thick it is at each.
            static const int Bones = 20;
            static const float4 bone[Bones] =
            {
                float4(1, 2, 0.066, 0.066), float4(1, 18, 0.082, 0.084), float4(2, 18, 0.082, 0.084), float4(18, 9, 0.084, 0.084), float4(18, 10, 0.084, 0.084),
                float4(1, 3, 0.062, 0.047), float4(2, 4, 0.062, 0.047), float4(3, 5, 0.046, 0.034), float4(4, 6, 0.046, 0.034), float4(5, 7, 0.036, 0.024), float4(6, 8, 0.036, 0.024),
                float4(9, 11, 0.090, 0.058), float4(10, 12, 0.090, 0.058), float4(11, 13, 0.057, 0.038), float4(12, 14, 0.057, 0.038), float4(13, 15, 0.038, 0.030), float4(14, 16, 0.038, 0.030),
                float4(0, 0, 0.108, 0.108), float4(17, 0, 0.048, 0.052), float4(17, 17, 0.07, 0.07)
            };

            // 17 is between the shoulders, and 18 is the waist.
            float4 joint(int j)
            {
                if (j < 17) return _Joints[j];
                float4 top = (_Joints[1] + _Joints[2]) / 2;
                return j == 17 ? top : lerp(top, (_Joints[9] + _Joints[10]) / 2, 0.62);
            }

            struct body { float inside, thick, strength, lively; float2 slope; };

            // A smooth sum of all the limbs: how far inside it is, and which way is out.
            body measure(float2 p)
            {
                float total = 0, thick = 0, strength = 0, lively = 0;
                float2 slope = 0;
                const float k = 34;
                for (int n = 0; n < Bones; n++)
                {
                    float4 b = bone[n], from = joint((int)b.x), to = joint((int)b.y);
                    float2 along = to.xy - from.xy, off = p - from.xy;
                    float t = saturate(dot(off, along) / max(dot(along, along), 1e-5));
                    off -= along * t;
                    // The head is taller than it is wide.
                    float2 squash = n == 17 ? float2(1.14, 0.86) : 1;
                    off *= squash;
                    float far = max(length(off), 1e-5), wide = lerp(b.z, b.w, t);
                    float w = exp(-k * (far - wide)) * lerp(from.z, to.z, t);
                    total += w;
                    thick += w * wide;
                    lively += w * lerp(from.w, to.w, t);
                    strength = max(strength, lerp(from.z, to.z, t) * saturate(1.5 - (far - wide) * 12));
                    slope += w * off / far * squash;
                }
                body o;
                total = max(total, 1e-9);
                o.inside = log(total) / k;
                o.thick = thick / total;
                o.lively = lively / total;
                o.strength = strength;
                o.slope = slope / total;
                return o;
            }

            // Locks of hair, which run together where they touch.
            body measureHair(float2 p)
            {
                body o = (body)0;
                o.inside = -1;
                if (any(p < _HairBox.xy) || any(p > _HairBox.zw)) return o;
                float total = 0;
                for (int m = 0; m < _HairPoints; m++)
                {
                    if ((uint)m % (uint)_HairNodes == (uint)_HairNodes - 1) continue;
                    float4 a = _Hair[m], c = _Hair[m + 1];
                    float2 along = c.xy - a.xy, off = p - a.xy;
                    float t = saturate(dot(off, along) / max(dot(along, along), 1e-6));
                    off -= along * t;
                    float far = max(length(off), 1e-5), wide = lerp(a.z, c.z, t), w = exp(-190 * (far - wide)) * a.w;
                    total += w;
                    o.thick += w * wide;
                    o.slope += w * off / far;
                }
                total = max(total, 1e-9);
                o.inside = log(total) / 190;
                o.thick /= total;
                o.slope /= total;
                o.strength = joint(0).z;
                o.lively = 0.5 * joint(0).w;
                return o;
            }

            float4 look(body b, float2 p)
            {
                float t = _Time2, wet0 = smoothstep(0, 0.12, _Water - p.y);
                float inside = b.inside + 0.006 * _Pulse * wet0;
                if (inside < -0.02) return 0;
                float ragged = noise2(p * 26 + 5) * 0.6 + noise2(p * 70) * 0.4;
                float wet = smoothstep(0, 0.05, _Water - p.y + 0.16 * (noise2(float2(p.x * 7, t * 1.4)) - 0.5));
                float dry = (1 - wet) * smoothstep(0, 0.10, _Sand - p.y + 0.26 * (ragged - 0.5));

                float q = saturate(inside / max(b.thick, 0.02)), out1 = 1 - q;
                float3 n = normalize(float3(b.slope * out1 * 1.05, -(0.25 + sqrt(saturate(1 - out1 * out1)))));
                float3 view = normalize(float3(p, _Away) - _WorldSpaceCameraPos);

                // Sand: grains, wind ripples, and an edge that crumbles where the person moves.
                float grain = hash21(floor(p * 330)), grain2 = hash21(floor(p * 170 + 0.5));
                float3 lamp = normalize(float3(-0.55 + _Sun.x, 0.75, -0.65));
                float shade = 0.30 + 0.85 * saturate(dot(n, lamp)) + 0.12 * saturate(-n.y);
                float ripples = sin((p.y + 0.35 * sin(p.x * 6 + 2 * noise2(p * 4))) * 95 + 5 * noise2(p * 9));
                float3 warm = _SandColour * 1.65 + _SunColour * 0.10 + 0.018 + _Night * float3(0.13, 0.14, 0.19);
                float3 sand = warm * shade * (0.76 + 0.40 * grain + 0.20 * grain2 + 0.09 * ripples);
                sand += (_SunColour * 0.6 + _Night * float3(0.35, 0.4, 0.5)) * step(0.985, grain) * 0.8;
                float crumble = inside - (0.006 + 0.034 * b.lively) * ragged;
                float sandA = dry * smoothstep(0, 0.006, crumble) * (0.35 + 0.65 * step(0.02 + 0.1 * b.lively, ragged * (0.4 + 6 * q)));

                // Water: clear and dark in the middle, bright where it curves away, with the light net inside it.
                float2 slip = float2(fbm2(p * 5 + float2(0, 0.7 * t)), fbm2(p * 5 + float2(4, -0.6 * t))) - 0.5;
                float3 m = normalize(n + float3(slip * 1.1, 0));
                float rim = pow(1 - saturate(dot(m, -view)), 2.2);
                float3 mirrored = reflect(view, m);
                float3 bright = _Shallow + _SunColour * 0.16 + _FoamColour * 0.10;
                float net = caustic(p * 0.8 + slip * 0.35 + 0.02 * t, t * 0.9);
                float3 water = lerp(_Deep * 0.9 + _Shallow * 0.28, bright * 1.15, saturate(rim * 1.05 + 0.30 * (p.y - 0.6)));
                water += bright * (0.75 * net * (0.4 + 0.6 * q)) + plainSky(normalize(float3(mirrored.x, abs(mirrored.y), mirrored.z))) * 0.35 * rim;
                float shine = pow(saturate(dot(mirrored, normalize(float3(-0.4 + _Sun.x, 0.8, -0.55)))), 26) + 0.5 * pow(saturate(dot(mirrored, normalize(float3(0.75, 0.35, -0.5)))), 40);
                water += (_SunColour * 0.55 + _FoamColour * 0.8) * shine * 1.25;
                water += _FoamColour * (exp(-q * 7) * 0.55 + b.lively * smoothstep(0.55, 0.8, fbm2(p * 11 + float2(0, -2 * t))) * 0.7);
                // By night it glows from within, and brighter where it moves.
                water += _Night * _FoamColour * (0.16 + 0.75 * b.lively + 0.10 * _Pulse) * (0.5 + 1.1 * fbm2(p * 7 - float2(0, t)));
                water += bright * _Bloom * 0.5;
                float waterA = wet * smoothstep(0, 0.008, inside);
                // A bright line where the water is rising through the body.
                float front = exp(-pow((_Water - p.y) / 0.03, 2)) * step(_Water, 2.4);

                float3 c = sand * sandA + water * waterA + _FoamColour * front * smoothstep(0, 0.01, inside);
                return float4(c, saturate(sandA + 0.90 * waterA)) * saturate(b.strength);
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.at;
                // Water never stands still: its outline wobbles, and more where it moves.
                float2 wobble = float2(sin(p.y * 17 + 3.1 * _Time2) + 0.6 * sin(p.y * 31 - 4.7 * _Time2), sin(p.x * 19 - 2.7 * _Time2)) * 0.0045;
                p += wobble * smoothstep(0, 0.12, _Water - p.y);
                float4 front = look(measure(p), p);
                if (front.a > 0.995) return front;
                // The hair hangs behind, a little darker, so that the head and shoulders stand out from it.
                float4 hair = look(measureHair(p), p);
                hair.rgb *= 0.72;
                float4 c = front + hair * (1 - front.a);
                if (c.a <= 0) discard;
                return c;
            }
            ENDCG
        }
    }
}
