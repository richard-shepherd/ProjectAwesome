// Small soft lights, such as fireflies.
Shader "ProjectAwesome/Glow"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            // As in Fireflies.cs.
            struct Glow { float3 place; float size; float3 colour; float core; };
            StructuredBuffer<Glow> _Glows;

            streak vert(uint id : SV_VertexID)
            {
                Glow g = _Glows[id / 6];
                return makeStreak(id % 6, g.place, g.place, max(g.size, 1e-4), g.colour, g.core);
            }

            float4 frag(streak i) : SV_Target
            {
                float d2 = dot(i.at, i.at), edge = saturate(1 - d2);
                float core = exp(-d2 * 60) * i.colour.a;
                return float4(i.colour.rgb * (0.5 * edge * edge * exp(-d2 * 3) + 1.3 * core) + core * 0.6 * i.colour.g, 1);
            }
            ENDCG
        }
    }
}
