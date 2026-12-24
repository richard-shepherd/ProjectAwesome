// Molten cracks in the walls. Each piece is one entry in a list (see Cracks.cs).
Shader "ProjectAwesome/Crack"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-12" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            // The brightest wins, so that no beads show where the pieces overlap.
            Blend One One
            BlendOp Max
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Streak.cginc"

            struct Piece { float3 from; float heat; float3 to; float width; };
            StructuredBuffer<Piece> _Pieces;
            float _Time2;
            static const float Glow = 7;  // the glow is this much wider than the crack

            streak vert(uint id : SV_VertexID)
            {
                Piece p = _Pieces[id / 6];
                float shimmer = 0.85 + 0.15 * sin(_Time2 * 3 + dot(p.from, float3(5, 7, 3)));
                return makeStreak(id % 6, _WorldSpaceCameraPos + p.from, _WorldSpaceCameraPos + p.to, p.width * Glow, (p.heat * shimmer).xxx, 0);
            }

            float4 frag(streak i) : SV_Target
            {
                float2 off = float2(i.at.x - clamp(i.at.x, 0, i.length), i.at.y);
                float d = length(off) * Glow, heat = i.colour.r, edge = saturate(1 - d / Glow);
                float core = exp(-d * d * 1.6), halo = edge * edge * exp(-d * 0.75);
                // White hot when new, then orange, then a dull red.
                float3 hot = lerp(float3(0.85, 0.10, 0.012), float3(1, 0.42, 0.07), smoothstep(0.3, 0.7, heat));
                hot = lerp(hot, float3(1.1, 0.85, 0.5), smoothstep(0.75, 1.3, heat));
                return float4(hot * (core * (0.45 + 1.1 * heat)) + float3(0.9, 0.17, 0.02) * (halo * 0.42 * heat), 1);
            }
            ENDCG
        }
    }
}
