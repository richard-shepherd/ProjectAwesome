// The sparks that gather on the avatar before it catches fire. Kindling.cs says where each one is.
Shader "ProjectAwesome/Coal"
{
    SubShader
    {
        // Over the avatar's lines and petals, and under its flames.
        Tags { "Queue" = "Transparent+4" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment drawStreak
            #include "Streak.cginc"

            struct Coal { float3 place; float heat; float3 tail; float size; };
            StructuredBuffer<Coal> _Coals;

            streak vert(uint id : SV_VertexID)
            {
                Coal c = _Coals[id / 6];
                float3 colour = lerp(float3(1, 0.17, 0.02), float3(1, 0.56, 0.16), saturate(c.heat));
                // Those further away stay large enough to see.
                float size = c.size * max(1, length(c.place - _WorldSpaceCameraPos) / 2.6);
                return makeStreak(id % 6, c.tail, c.place, size, colour * c.heat * 1.25, 0.5 * saturate(c.heat - 0.4));
            }
            ENDCG
        }
    }
}
