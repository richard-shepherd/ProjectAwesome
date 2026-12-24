// The avatar's burning wings. Each feather is one entry in a list (see Wings.cs).
Shader "ProjectAwesome/Wing"
{
    SubShader
    {
        // Behind the avatar, and in front of the flames on the walls.
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            // The feathers partly cover each other, so that they stay separate instead of adding up to white.
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Feather { float2 root, along; float length, width, heat, seed; };
            StructuredBuffer<Feather> _Feathers;
            float _Away, _Time2;
            static const uint Parts = 6;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 at : TEXCOORD0;   // across from -1 to 1, and along from 0 to 1
                nointerpolation float2 look : TEXCOORD1;  // heat, seed
            };

            v2f vert(uint id : SV_VertexID)
            {
                uint corner = id % 6, part = id / 6 % Parts;
                Feather f = _Feathers[id / 6 / Parts];
                v2f o = (v2f)0;
                o.pos = float4(0, 0, 0, 1);
                if (f.heat <= 0.01 || f.length <= 0.01) return o;
                float x = (corner == 1 || corner == 3 || corner == 4) ? 1 : -1, t = (part + ((corner == 0 || corner == 1 || corner == 3) ? 0 : 1)) / (float)Parts;
                float2 across = float2(f.along.y, -f.along.x);
                // It bends down a little, and the tip wavers in its own heat.
                float bend = (f.along.x > 0 ? 1 : -1) * 0.10 * t * t * f.length + 0.022 * t * t * sin(_Time2 * 6 + 30 * f.seed + 4 * t);
                float2 p = f.root + f.along * (t * f.length) + across * (bend + x * f.width * 1.25);
                o.pos = mul(UNITY_MATRIX_VP, float4(p, _Away, 1));
                o.at = float2(x * 1.25, t);
                o.look = float2(f.heat, f.seed);
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 x)
            {
                float2 i = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }

            float4 frag(v2f i) : SV_Target
            {
                float x = i.at.x, t = i.at.y;
                // A blade, widest beyond the middle, with a pointed tip that burns away.
                float outline = saturate(t * 9) * (0.55 + 0.45 * smoothstep(0, 0.55, t)) * sqrt(saturate((1 - t) * 3.2));
                float torn = noise(float2(x * 2.5 + 40 * i.look.y, t * 13 - _Time2 * 2.4)) * 0.6 + noise(float2(x * 6 + 9 * i.look.y, t * 30 - _Time2 * 4.5)) * 0.4;
                float inside = outline - abs(x) - (torn - 0.3) * (0.12 + 0.75 * t * t);
                float shape = smoothstep(0, 0.10, inside);
                if (shape <= 0) discard;
                float rim = exp(-inside * 9), quill = exp(-x * x * 90) * (1 - t);
                // Slanting lines, like the barbs of a feather.
                float barbs = 0.72 + 0.28 * sin((t * 46 + abs(x) * 9) * 3.14159 + 9 * i.look.y);
                float flow = 0.6 + 0.8 * noise(float2(5 * i.look.y, t * 4 - _Time2 * 1.7));
                float3 deep = lerp(float3(0.80, 0.22, 0.03), float3(0.26, 0.022, 0.008), smoothstep(0.05, 0.75, t));
                float3 c = deep * (0.95 * barbs * flow) + float3(1.0, 0.40, 0.07) * (rim * (0.7 + 0.45 * flow)) + float3(1, 0.72, 0.32) * (0.75 * quill);
                return float4(c * i.look.x, 0.88 * min(1, i.look.x)) * shape;
            }
            ENDCG
        }
    }
}
