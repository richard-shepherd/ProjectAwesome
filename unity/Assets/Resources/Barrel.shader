// Inside a breaking wave. It climbs on the left, curls right over the person and comes down on the right, with the way out
// ahead. Its shape is a tube that everything streams back through. How it moves comes from Surfing.cs.
Shader "ProjectAwesome/Barrel"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            float3 _Half, _Eye;
            float _Formed, _Lean, _Travelled, _Pulse, _Level, _Bloom;
            float4 _LeftHand, _RightHand;   // the way each hand points, and how far it is held out

            struct v2f { float4 pos : SV_POSITION; float3 place : TEXCOORD0; };

            v2f vert(uint id : SV_VertexID)
            {
                v2f o;
                o.place = roomCorner(id, _Half);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.place, 1));
                return o;
            }

            static const float R = 2.1;

            // Round the tube from its foot at 0, up the left and over, to 1 back at the foot; and metres ahead.
            // Then how high it is, from the eye.
            float3 onTube(float3 d)
            {
                float3 ahead = normalize(float3(0.16 + 0.30 * _Lean, -0.02, 1)), side = normalize(cross(float3(0, 1, 0), ahead)), up = cross(ahead, side);
                float2 e = float2(0.25 + 0.55 * _Lean, -0.45), v = float2(dot(d, side), dot(d, up));
                float a = max(dot(v, v), 1e-5), b = dot(e, v), t = (-b + sqrt(b * b - a * (dot(e, e) - R * R))) / a;
                float2 p = e + t * v;
                return float3(frac((-atan2(p.y, p.x) - 1.5707963) / 6.2831853), t * dot(d, ahead), t * d.y);
            }

            float wake(float2 at, float4 hand)
            {
                if (hand.w <= 0) return 0;
                float2 h = onTube(hand.xyz).xy;
                float behind = h.y - at.y, across = abs(at.x - h.x + 0.012 * behind) * 6.28 * R;
                return hand.w * smoothstep(0.10 + 0.26 * max(behind, 0), 0, across) * smoothstep(-0.12, 0.10, behind) * exp(-max(behind, 0) * 0.9);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.place - _Eye);
                float3 at = onTube(d);
                float u = at.x, z = at.y, arc = u * 6.2831853 * R, t = _Time2;
                // The further ahead, the less it has curled over yet.
                float rough = 0.05 * (fbm2(float2(z * 1.1 + _Travelled * 0.5, t * 0.6)) - 0.5) + 0.025 * (noise2(float2(z * 5 + _Travelled * 2, t)) - 0.5);
                float reach = _Formed * (0.80 + 0.02 * _Pulse) - 0.055 * max(z - 1.2 * _Formed, 0) + rough;
                float covered = smoothstep(0, 0.012, reach - u);
                // Under the board the trough rushes by, all the way to the horizon.
                float3 trough = 0;
                float low = 0;
                if (d.y < 0)
                {
                    float far = 1.7 / -d.y;
                    float2 q = d.xz * far;
                    low = _Formed * smoothstep(0.0, -0.05, d.y);
                    float streak = fbm2(float2(q.x * 2.4 + 0.3 * q.y, (q.y + _Travelled) * 0.42)), fleck = noise2(float2(q.x * 7, (q.y + _Travelled) * 1.4));
                    trough = lerp(_Deep, _Shallow, 0.25 + 0.5 * streak) + plainSky(float3(d.x, -d.y, d.z)) * 0.22;
                    trough = lerp(trough, _FoamColour, smoothstep(0.60, 0.86, 0.6 * streak + 0.5 * fleck) * 0.75 * exp(-far * 0.07));
                }

                // Water streams up the face and over, and back past the person.
                float2 flow = float2(z + _Travelled + 0.55 * arc, arc * 0.20 - 0.10 * _Travelled);
                float ribs = fbm2(float2(flow.x * 1.9, flow.y * 1.1)), fine = noise2(float2(flow.x * 8.5, flow.y * 2.6));
                float thin = smoothstep(0.12, 0.74, u);
                float3 lit = _Shallow * 1.15 + _SunColour * 0.16;
                float3 c = lerp(_Deep * 1.15, lit, saturate(thin * (0.45 + 0.75 * ribs) + 0.10));
                // The sun shines through where the wave is thinnest, and more towards the way out.
                float through = exp(-max(9 - z, 0) * 0.16);
                c += lit * (0.55 * through * thin) + _SunColour * (0.30 * pow(saturate(dot(d, _Sun)), 5)) * (1 - _Night);
                c *= 0.62 + 0.5 * ribs + 0.22 * fine;
                // Veins of foam, and the white water that chases behind.
                float veins = smoothstep(0.075, 0.0, abs(ribs - 0.52)) * smoothstep(0.35, 0.75, fine) * 0.55;
                float chase = smoothstep(0.5, -3.5, z) * smoothstep(0.32, 0.72, fbm2(float2(arc * 1.6, z * 1.5 + _Travelled * 1.2)) + 0.25 * smoothstep(-1, -5, z));
                float lip = smoothstep(0.10, 0.0, reach - u) * smoothstep(0.28, 0.6, fbm2(float2(z * 3 + _Travelled * 1.5, u * 30 + 3 * t)) + 0.30 * smoothstep(0.05, 0, reach - u));
                float touch = max(wake(at.xy, _LeftHand), wake(at.xy, _RightHand));
                touch *= smoothstep(0.15, 0.75, fbm2(float2(arc * 5, z * 3.2 + _Travelled * 3)) + 0.45 * touch);
                c = lerp(c, _FoamColour * (0.8 + 0.4 * fine), saturate(max(max(veins, chase), max(lip, touch))));
                c += _FoamColour * _Bloom * 0.35 * ribs;
                // By night only what is stirred gives light, so the flowing lines glow.
                c += _Night * _FoamColour * (0.55 * smoothstep(0.62, 0.9, ribs * 0.6 + fine * 0.5) + 1.1 * touch);

                // At its foot it runs out into the trough, without a line where the two meet.
                float cover = d.y < 0 ? covered * smoothstep(0, 0.07, u) : covered;
                float3 all = lerp(trough * low, c, cover);
                float alpha = max(low, cover);
                // Below the foot of the tube, the trough lies in front of the wall of water.
                float front = low * smoothstep(-0.85, -1.30, at.z);
                all = lerp(all, trough, front);
                return float4(all * _Level, alpha * _Level);
            }
            ENDCG
        }
    }
}
