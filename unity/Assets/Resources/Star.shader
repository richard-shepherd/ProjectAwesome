// Stars beyond the walls, which stream past the person. All of them are worked out here.
Shader "ProjectAwesome/Star"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-40" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            float _Travel, _Streak, _Level, _Time2;  // metres gone, metres of tail, 0 to 1, seconds
            float4 _Tint;
            static const float Deep = 44;

            streak vert(uint id : SV_VertexID)
            {
                uint i = id / 6;
                float a = hash(i), c = hash(i + 0.37), e = hash(i + 0.71), g = hash(i * 1.31 + 5);
                float turn = 6.2831853 * a, out1 = 2.7 + 13 * c * sqrt(c);
                float z = Deep * (0.5 - frac(e + _Travel / Deep));
                float3 at = float3(cos(turn) * out1, sin(turn) * out1, z), tail = at + float3(0, 0, _Streak);
                float away = length(at);
                float light = _Level * smoothstep(Deep / 2, Deep / 2 - 8, abs(z)) * (0.25 + 1.1 * g * g * g) * (0.75 + 0.25 * sin(_Time2 * (1 + 3 * g) + 40 * a));
                float3 colour = lerp(float3(0.8, 0.88, 1), _Tint.rgb, 0.25 + 0.5 * hash(i + 0.11));
                return makeStreak(id % 6, _WorldSpaceCameraPos + tail, _WorldSpaceCameraPos + at, away * (0.0028 + 0.0045 * g * g), colour * light, 0.6);
            }
            ENDCG
        }
    }
}
