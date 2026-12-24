// Drops of water and bubbles, from Spray.cs.
Shader "ProjectAwesome/Drop"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-8" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
            #include "Streak.cginc"

            struct Drop { float3 place; float size; float3 tail; float kind; float3 colour; float light; };
            StructuredBuffer<Drop> _Drops;

            streak vert(uint id : SV_VertexID)
            {
                Drop d = _Drops[id / 6];
                // A bubble is marked by a white middle below zero.
                if (d.kind > 0.5) return makeStreak(id % 6, d.place, d.place, d.size, d.colour * d.light, -1);
                return makeStreak(id % 6, d.tail, d.place, d.size, d.colour * d.light * 1.3, 0.4);
            }

            float4 frag(streak i) : SV_Target
            {
                if (i.colour.a >= 0) return drawStreak(i);
                float r = length(i.at);
                float ring = smoothstep(1, 0.92, r) * (0.10 + 0.85 * pow(saturate(r), 7));
                float2 shine = i.at - float2(-0.36, 0.42);
                return float4(i.colour.rgb * (ring + 1.3 * exp(-dot(shine, shine) * 26) + 0.35 * exp(-dot(i.at + float2(-0.4, 0.45), i.at + float2(-0.4, 0.45)) * 18)), 1);
            }
            ENDCG
        }
    }
}
