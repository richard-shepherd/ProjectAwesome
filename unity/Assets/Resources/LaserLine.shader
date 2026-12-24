// A glowing laser line through a closed loop of points, or with OPEN_LINES, several lines that have ends. Each segment gets a rectangle wide enough for the glow, and
// each pixel works out its exact distance from the line. The rectangles overlap at the joins, so every pixel is
// claimed by one of the two segments that meet there, and tips come out round however sharp they are.
Shader "ProjectAwesome/LaserLine"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
            // Several lines one after another, each with two ends, and a strength and colour at every point.
            #pragma multi_compile_local _ OPEN_LINES
            #include "UnityCG.cginc"

            StructuredBuffer<float3> _Line;  // x and y in the figure's plane, z is depth
            #ifdef OPEN_LINES
            StructuredBuffer<float2> _Light;  // strength, or at the last point of a line, -1 minus it; and how much of _Accent
            float4 _Accent;    // the second colour, like _Color
            #else
            StructuredBuffer<float> _Light;  // strength
            #endif
            int _Count;
            float3 _Centre, _Right, _Up, _Forward;
            float4 _Shape;     // radius, depth, distance from the eye, half the width of the glow
            float4 _Color;     // rgb, already multiplied by brightness
            float _Beat;       // position within a group of four beats, 0 to 4
            float _Runners;    // strength of the lights that run along the line
            float _Loops;      // how many runners, a whole number

            struct v2f
            {
                float4 pos : SV_POSITION;
                nointerpolation float4 ends : TEXCOORD0;      // the segment's two ends
                nointerpolation float4 borders : TEXCOORD1;   // directions square to the borders with its neighbours
                nointerpolation float index : TEXCOORD2;
                nointerpolation float3 fade : TEXCOORD3;      // strength at the two ends, and 1 if the line stops here
                #ifdef OPEN_LINES
                nointerpolation float2 tint : TEXCOORD4;      // how much of the second colour at the two ends
                #endif
            };

            #ifdef OPEN_LINES
            bool isLast(uint i) { return _Light[i % (uint)_Count].x < 0; }
            float strength(uint i)
            {
                float s = _Light[i % (uint)_Count].x;
                return s < 0 ? -1 - s : s;
            }
            #endif

            // A point of the line as the eye sees it on the figure's plane, in metres from the centre.
            float2 onPlane(uint i)
            {
                float3 p = _Line[i % (uint)_Count];
                return p.xy * (_Shape.x * _Shape.z / (_Shape.z + _Shape.y * p.z));
            }

            float2 heading(float2 from, float2 to)
            {
                float2 d = to - from;
                float l = length(d);
                return l > 1e-7 ? d / l : float2(1, 0);
            }

            float2 border(float2 before, float2 after)
            {
                float2 sum = before + after;
                float l = length(sum);
                // When the line doubles straight back, the border runs along it.
                return l > 1e-3 ? sum / l : float2(-after.y, after.x);
            }

            // How far the glow of a rounded corner reaches past the end of a segment.
            float overhang(float2 before, float2 after)
            {
                float c = dot(before, after);
                return _Shape.w * min(1, sqrt(max(0, 1 - c) / max(1 + c, 1e-4)));
            }

            v2f vert(uint id : SV_VertexID)
            {
                uint segment = id / 6, corner = id % 6;
                bool atEnd = corner == 1 || corner == 3 || corner == 4;
                float side = (corner == 0 || corner == 1 || corner == 3) ? -1 : 1;
                float2 before = onPlane(segment + _Count - 1), a = onPlane(segment), b = onPlane(segment + 1), after = onPlane(segment + 2);
                float2 dBefore = heading(before, a), d = heading(a, b), dAfter = heading(b, after);

                float reachBefore = overhang(dBefore, d), reachAfter = overhang(d, dAfter);
                float4 borders = float4(border(dBefore, d), border(d, dAfter));
                float3 fade = float3(1, 1, 0);
                #ifdef OPEN_LINES
                fade = float3(strength(segment), strength(segment + 1), 0);
                // At an end there is no neighbour to share with, so the glow is drawn all the way round it.
                if (isLast(segment + _Count - 1)) { reachBefore = _Shape.w; borders.xy = 0; }
                if (isLast(segment + 1)) { reachAfter = _Shape.w; fade.z = 1; }
                #else
                fade.xy = float2(_Light[segment % (uint)_Count], _Light[(segment + 1) % (uint)_Count]);
                #endif

                float2 q = atEnd ? b + d * reachAfter : a - d * reachBefore;
                q += float2(-d.y, d.x) * (side * _Shape.w);
                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, float4(_Centre + _Right * q.x + _Up * q.y, 1));
                o.ends = float4(a, b);
                o.borders = borders;
                o.index = segment;
                o.fade = fade;
                #ifdef OPEN_LINES
                o.tint = float2(_Light[segment % (uint)_Count].y, _Light[(segment + 1) % (uint)_Count].y);
                // Nothing joins one line to the next, and nothing is drawn where it could not be seen.
                if (isLast(segment)) o.pos = float4(0, 0, 0, 1);
                #endif
                if (max(fade.x, fade.y) <= 0) o.pos = float4(0, 0, 0, 1);
                return o;
            }

            // Where this pixel looks on the figure's plane. Worked out from the pixel and not interpolated, so that
            // neighbouring segments get exactly the same answer.
            float2 lookingAt(float2 pixel)
            {
                float2 ndc = float2(pixel.x, _ScreenParams.y - pixel.y) / _ScreenParams.xy * 2 - 1;
                float3 ray = float3((ndc.x + UNITY_MATRIX_P[0][2]) / UNITY_MATRIX_P[0][0], (ndc.y + UNITY_MATRIX_P[1][2]) / UNITY_MATRIX_P[1][1], -1);
                ray = mul((float3x3)UNITY_MATRIX_I_V, ray);
                float3 toCentre = _Centre - _WorldSpaceCameraPos;
                float3 p = ray * (dot(toCentre, _Forward) / dot(ray, _Forward)) - toCentre;
                return float2(dot(p, _Right), dot(p, _Up));
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = lookingAt(i.pos.xy), a = i.ends.xy, b = i.ends.zw;
                if (dot(q - a, i.borders.xy) < 0 || (i.fade.z < 0.5 && dot(q - b, i.borders.zw) >= 0)) discard;

                float2 ab = b - a;
                float t = saturate(dot(q - a, ab) / max(dot(ab, ab), 1e-14));
                float d = length(q - a - ab * t) / _Shape.w;
                float edge = saturate(1 - d);
                float core = exp(-d * d * 260);
                float halo = 0.10 * exp(-d * d * 22) + 0.035 * edge * edge;
                // Runners advance one place per beat, so they stay locked to the music.
                float r = frac((i.index + t) / _Count * _Loops - _Beat);
                float runner = pow(r, 6) * smoothstep(1, 0.98, r) * _Runners;
                float light = 1 + 2.5 * runner;
                float3 color = _Color.rgb;
                #ifdef OPEN_LINES
                color = lerp(color, _Accent.rgb, lerp(i.tint.x, i.tint.y, t));
                #endif
                float3 white = dot(color, float3(0.3, 0.5, 0.2)).xxx;
                float3 c = color * (core * 1.6 + halo) * light + white * core * (0.35 + runner);
                return float4(c * lerp(i.fade.x, i.fade.y, t), 1);
            }
            ENDCG
        }
    }
}
