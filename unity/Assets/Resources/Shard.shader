// The pieces of wall after it has shattered: dark stone with glowing edges, tumbling away (see Cracks.cs).
Shader "ProjectAwesome/Shard"
{
    SubShader
    {
        // Over the flames, which they hide, and behind the avatar.
        Tags { "Queue" = "Transparent-15" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            struct Corner { float3 place; float shard; };
            struct Shard { float3 middle; float age; float3 speed; float spin; float3 axis; float life; };
            StructuredBuffer<Corner> _Corners;
            StructuredBuffer<Shard> _Shards;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float rim : TEXCOORD0;       // 0 in the middle and 1 along the edge
                float3 rest : TEXCOORD1;     // where it was on the wall
                nointerpolation float4 look : TEXCOORD2;  // age, how much is left, how it catches the light
            };

            float3 turn(float3 v, float3 axis, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return v * c + cross(axis, v) * s + axis * (dot(axis, v) * (1 - c));
            }

            v2f vert(uint id : SV_VertexID)
            {
                Corner k = _Corners[id];
                Shard s = _Shards[(uint)(k.shard + 0.5)];
                v2f o = (v2f)0;
                o.pos = float4(0, 0, 0, 1);
                if (s.life <= 0) return o;
                float t = max(0, s.age), gone = (1 - exp(-0.9 * t)) / 0.9;
                float3 middle = s.middle + s.speed * gone - float3(0, 1.5, 0) * t * t;
                float3 at = middle + turn(k.place - s.middle, s.axis, s.spin * gone);
                float3 facing = turn(normalize(s.middle), s.axis, s.spin * gone);
                // Those that pass the person fade before they get too close.
                float left = saturate((s.life - t) / 0.8) * smoothstep(0.35, 0.9, length(middle));
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + at, 1));
                o.rim = id % 3 == 0 ? 0 : 1;
                o.rest = k.place;
                o.look = float4(t, left, abs(facing.y) * 0.7 + 0.3 * abs(facing.x), s.age < 0 ? 0 : 1);
                return o;
            }

            float hash(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }

            float4 frag(v2f i) : SV_Target
            {
                float grain = 0.75 + 0.5 * hash(floor(i.rest * 38)) * 0.5 + 0.25 * sin(i.rest.x * 21 + i.rest.y * 17) * sin(i.rest.z * 19 - i.rest.y * 13);
                float cooling = exp(-i.look.x * 0.75);
                float3 stone = lerp(float3(0.020, 0.018, 0.022), float3(0.17, 0.065, 0.026), i.look.z * i.look.w) * grain;
                float edge = pow(saturate(i.rim), 26), glow = pow(saturate(i.rim), 5);
                float3 c = stone + (float3(1.15, 0.55, 0.16) * edge * (0.35 + 0.9 * cooling) + float3(0.75, 0.13, 0.015) * glow * 0.4 * cooling);
                return float4(c, 0.95) * i.look.y;
            }
            ENDCG
        }
    }
}
