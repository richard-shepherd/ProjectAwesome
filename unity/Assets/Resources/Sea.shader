// The beach, the sea and the sky all round the person, and the water that stands against the walls as if the room were a
// glass box. How high it stands at each place comes from Tide.cs, and the colours from Daylight.cs.
Shader "ProjectAwesome/Sea"
{
    SubShader
    {
        // Behind everything else.
        Tags { "Queue" = "Transparent-60" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            StructuredBuffer<float2> _Tide;   // height and foam
            int _Columns;
            float3 _Half, _Eye;
            float _Level, _Intensity, _Pulse, _Bloom;
            float4 _LeftHand, _RightHand;     // the way each hand points, and how much it stirs the water

            struct v2f { float4 pos : SV_POSITION; float3 place : TEXCOORD0; };

            v2f vert(uint id : SV_VertexID)
            {
                v2f o;
                o.place = roomCorner(id, _Half);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.place, 1));
                return o;
            }

            // Smooth between the columns.
            float2 tide(float s)
            {
                float x = s / (4 * (_Half.x + _Half.y)) * _Columns;
                int i = (int)floor(x);
                float f = x - i;
                #define COLUMN(k) _Tide[(uint)(i + (k) + 2 * _Columns) % (uint)_Columns]
                float2 a = COLUMN(-1), b = COLUMN(0), c = COLUMN(1), d = COLUMN(2);
                return (a * (1 - f) * (1 - f) * (1 - f) + b * (3 * f * f * f - 6 * f * f + 4) + c * (-3 * f * f * f + 3 * f * f + 3 * f + 1) + d * f * f * f) / 6;
            }

            // The line where the sea meets the sand, in metres in front of the person. It comes and goes.
            float shore(float x) { return 2.75 + 0.35 * sin(x * 0.55 + 1) + 0.5 * noise2(float2(x * 0.5, 4)) - 0.55 * sin(_Time2 * 0.55 + 0.25 * x) - 0.12 * _Pulse; }

            float3 sand(float2 q, float far, float3 d)
            {
                float detail = 1 / (1 + 0.12 * far * far);
                float ripples = sin(q.y * 9 + 3 * noise2(q * 1.3) + 1.5 * sin(q.x * 1.7));
                float grains = noise2(q * 60) * 0.5 + noise2(q * 140) * 0.5 - 0.5;
                return _SandColour * (0.82 + 0.16 * ripples * detail + 0.5 * grains * detail + 0.25 * (noise2(q * 0.7) - 0.5));
            }

            float3 above(float3 d)
            {
                float3 c = 0;
                // Dunes behind the person hide the horizon there.
                float round = atan2(d.x, d.z), back = smoothstep(1.75, 2.5, abs(round));
                float2 way = d.xz / max(length(d.xz), 1e-4);   // which, unlike the angle, has no join behind the person
                float dune = back * (0.035 + 0.075 * noise2(way * 2.1 + 9) + 0.02 * noise2(way * 7 + 2));
                if (d.y >= dune) return sky(d);
                if (d.y >= -0.002) return _SandColour * (0.55 + 0.3 * noise2(way * 24 + float2(0, d.y * 160))) * (0.6 + 0.4 * d.y / max(dune, 0.01)) + 0.12 * _Horizon;
                float far = _Eye.y / max(-d.y, 0.012);
                float2 q = d.xz * far;
                float edge = q.y - shore(q.x), haze = 1 - exp(-far * 0.012);
                if (edge > 0)
                {
                    // Swell that runs in towards the shore, and ripples over it.
                    float near = 1 / (1 + 0.05 * far), t = _Time2;
                    float2 slope = float2(0.10 * cos(q.x * 1.3 + 0.7 * q.y + 1.1 * t) + 0.07 * cos(q.x * 2.9 - 1.1 * q.y + 1.7 * t), 0.16 * cos(q.y * 1.1 + 0.4 * sin(q.x * 0.5) + 1.2 * t) + 0.08 * cos(q.y * 3.1 + q.x * 0.8 + 2.3 * t));
                    slope += (float2(noise2(q * 3.1 + t), noise2(q * 3.1 - t + 9)) - 0.5) * 0.42 * near;
                    float3 n = normalize(float3(slope.x * near, 1, slope.y * near));
                    float fresnel = 0.03 + 0.97 * pow(1 - saturate(dot(-d, n)), 4.5);
                    float3 r = reflect(d, n);
                    r.y = abs(r.y);
                    c = lerp(lerp(_Deep, _Shallow, exp(-edge * 0.16)), plainSky(r), min(0.85, fresnel));
                    float glitter = pow(saturate(dot(r, _Sun)), 240) * (0.5 + 2.2 * smoothstep(0.62, 0.9, noise2(q * float2(5, 2.2) + float2(t, -2 * t))));
                    c += _SunColour * glitter * (1 - _Night) + _Night * float3(0.3, 0.36, 0.45) * pow(saturate(dot(r, normalize(float3(-0.38, 0.33, 0.9)))), 200) * 0.8;
                    // Breakers, which grow as they come in and trail foam behind them.
                    float run = q.y * 0.30 + 0.5 * noise2(float2(q.x * 0.22, floor(q.y * 0.30 + t * 0.22) * 3.1)) + t * 0.22, phase = frac(run), big = smoothstep(16, 5, edge) * smoothstep(0, 1.2, edge);
                    float lace = fbm2(q * float2(2.2, 3.2) + float2(0, 0.6 * t));
                    c = lerp(c, _Shallow * 1.25, 0.5 * big * smoothstep(0.75, 0.95, phase) * smoothstep(1, 0.97, phase));
                    float foam = big * smoothstep(0.55, 1, phase + 0.9 * (lace - 0.62)) * (phase > 0.55 ? 1 : 0);
                    // The last of it runs up the sand.
                    foam = max(foam, smoothstep(0.42, 0.62, fbm2(q * 4.2 + float2(0.3 * t, 0)) + 0.42 * exp(-edge * 2.4)) * exp(-edge * 1.1));
                    c = lerp(c, _FoamColour * (0.75 + 0.5 * lace), saturate(foam) * (1 - haze));
                }
                else
                {
                    c = sand(q, far, d);
                    // Wet where the last wave reached, so that it shines.
                    float wet = smoothstep(-1.5, -0.1, edge);
                    c = lerp(c, c * 0.5 + plainSky(float3(d.x, -d.y, d.z)) * 0.30, wet);
                    c = lerp(c, _FoamColour, 0.8 * smoothstep(-0.10, 0, edge) * smoothstep(0.3, 0.6, noise2(q * 7)));
                }
                return lerp(c, _Horizon * 0.9, 0.55 * haze);
            }

            // How strongly a hand lights the water it stirs, which shows only by night.
            float stirred(float3 d, float4 hand)
            {
                float away = 1 - dot(d, hand.xyz);
                return hand.w * (exp(-away * 90) + 0.35 * exp(-away * 14));
            }

            float3 below(float3 d, float2 at)
            {
                float t = _Time2;
                float3 c = lerp(_Deep, _Shallow * 0.62, smoothstep(-0.75, 0.95, d.y));
                float round = 4 * (_Half.x + _Half.y), join = 0.5 * smoothstep(round / 2 - 1, round / 2, abs(at.x));
                // Shafts of light from above, swaying.
                float3 top = normalize(float3(_Sun.x * 0.6, 1.1, 0.75 + _Sun.z * 0.3));
                float3 aside = normalize(cross(top, float3(0, 0, 1))), over = cross(aside, top);
                float turn = atan2(dot(d, aside), dot(d, over)), towards = dot(d, top);
                float shafts = noise2(float2(turn * 5.5 + 0.10 * t, 0.22 * t)) * 0.6 + noise2(float2(turn * 13 - 0.16 * t, 0.3 * t + 5)) * 0.4;
                shafts = smoothstep(0.42, 0.95, shafts) * smoothstep(-0.75, 0.75, towards);
                float day = 1 - 0.85 * _Night;
                c += (_Shallow * 0.75 + _SunColour * 0.10) * shafts * day * (0.8 + 0.25 * _Pulse);
                if (d.y < -0.03)
                {
                    float far = 2.6 / -d.y;
                    float2 q = d.xz * far;
                    float net = caustic(q * 0.21, t * 0.55);
                    float3 floorColour = sand(q * 0.8, far, d) * lerp(float3(0.30, 0.62, 0.66), 1, 0.2) + (_Shallow + 0.25 * _SunColour) * net * 0.75 * day;
                    c = lerp(c, floorColour, exp(-far * 0.17) * 0.9);
                }
                else if (d.y > 0.10)
                {
                    // The surface from below, dancing.
                    float far = 2.2 / d.y;
                    float2 q = d.xz * far;
                    float net = caustic(q * 0.15 + 0.03 * sin(q.yx * 1.7 + t), t * 0.7);
                    c += (_Shallow * 0.8 + _SunColour * 0.22) * (0.12 + net) * exp(-far * 0.13) * smoothstep(0.10, 0.35, d.y) * lerp(1, 0.28, _Night);
                }
                // Where the water glows by night, it is in swirling specks.
                float glow = stirred(d, _LeftHand) + stirred(d, _RightHand);
                #define SWIRL(q) fbm2((q) * 5 + float2(sin((q).y * 4 + t), cos((q).x * 3 - t)) * 0.4)
                float swirl = lerp(SWIRL(at), SWIRL(at - float2(at.x > 0 ? round : -round, 0)), join);
                c += _Night * _FoamColour * glow * (0.35 + 1.6 * swirl * swirl) * 2.2;
                c += lerp(_Shallow, _FoamColour * float3(0.5, 1, 1), _Night) * _Bloom * (0.20 + 0.9 * smoothstep(0.45, 0.8, swirl));
                return c;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.place - _Eye);
                float2 at = unfold(i.place, _Half), water = tide(at.x);
                float t = _Time2, foam = water.y;
                // Everything that goes round the room must join up behind the person: the waves by fitting a whole number of
                // times, and the noise by blending into its other end.
                float round = 4 * (_Half.x + _Half.y), once = 6.2831853 / round, join = 0.5 * smoothstep(round / 2 - 1, round / 2, abs(at.x));
                float2 other = at - float2(at.x > 0 ? round : -round, 0);
                float calm = saturate((_Half.z + min(_Half.x, _Half.y) - at.y) / 1.2);   // the columns run together in the middle of the ceiling
                float ripple = calm * (0.013 * sin(at.x * 28 * once + 2.6 * t) + 0.008 * sin(at.x * 58 * once - 3.9 * t));
                #define JOINED(f) lerp(f(at), f(other), join)
                #define WIDE(q) noise2(float2((q).x * 5, t * 1.7))
                #define FINE(q) noise2(float2((q).x * 17, t * 3.1))
                #define BUBBLES(q) fbm2((q) * float2(9, 11) + float2(0.4 * t, 0.9 * t))
                float churn = calm * foam * (0.16 * (JOINED(WIDE) - 0.35) + 0.07 * (JOINED(FINE) - 0.5));
                float deep = water.x + ripple + churn - at.y;   // metres under the surface
                float under = smoothstep(-0.004, 0.004, deep);
                float3 c = 0;
                if (under < 1) c = above(d);
                if (under > 0)
                {
                    float3 b = below(d, at);
                    // Light gathers just under the surface, and the net plays over the glass.
                    b += (_Shallow * 0.65 + _SunColour * 0.06) * exp(-deep * 5) * lerp(1, 0.45, _Night);
                    b += _Shallow * 0.35 * caustic(float2(at.x * 7 / round, at.y * 0.45) + 0.05 * sin(float2(at.y * 3, at.x * 8 * once) + t), t * 0.6) * exp(-deep * 1.3) * (1 - 0.6 * _Night);
                    c = lerp(c, b, under);
                }
                // The edge itself, bright, with foam hanging below it where it is broken.
                float edge = exp(-pow(deep / 0.012, 2)) * 0.55 + exp(-pow((deep - 0.02) / 0.03, 2)) * 0.25;
                float thick = 0.03 + 0.42 * foam, bubbles = JOINED(BUBBLES);
                float white = deep > 0 ? smoothstep(0.30, 0.62, bubbles + 0.42 * (1 - deep / thick)) * saturate(1.15 - deep / thick) * saturate(foam * 2.6 + 0.12) : 0;
                float shows = smoothstep(-0.12, 0.05, water.x);
                c = lerp(c, _FoamColour * (0.7 + 0.6 * bubbles), saturate(edge + white) * shows);
                // Drops running down the glass where the water has just been.
                return float4(max(c, 0) * _Level * (0.9 + 0.12 * _Intensity), _Level);
            }
            ENDCG
        }
    }
}
