// Embers rising all round the person. All of them are worked out here, and Embers.cs says how far they have drifted.
Shader "ProjectAwesome/Ember"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-9" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            float _Risen, _Turned, _Rise, _Swirl, _Level, _Time2, _Pulse;
            static const float Tall = 5, Tail = 0.05;  // metres, and seconds

            float3 place(float a, float c, float e, float up, float turned)
            {
                float out1 = 1.7 + 5.5 * c * c, turn = 6.2831853 * a + turned + 0.13 * sin(up * 1.9 + 20 * e);
                return float3(cos(turn) * out1, up - 2, sin(turn) * out1);
            }

            streak vert(uint id : SV_VertexID)
            {
                uint i = id / 6;
                float a = hash(i), c = hash(i + 0.37), e = hash(i + 0.71), g = hash(i * 1.31 + 5);
                float up = Tall * frac(e + _Risen / Tall);
                float3 at = place(a, c, e, up, _Turned), tail = place(a, c, e, up - Tail * _Rise, _Turned - Tail * _Swirl);
                float left = smoothstep(0, 0.4, up) * smoothstep(Tall, 0.35 * Tall, up);
                float light = (g < _Level ? 1 : 0) * left * (0.65 + 0.35 * sin(_Time2 * (5 + 6 * a) + 40 * c)) * (0.75 + 0.5 * _Pulse);
                float3 colour = lerp(float3(1, 0.22, 0.03), float3(1, 0.58, 0.18), e);
                return makeStreak(id % 6, _WorldSpaceCameraPos + tail, _WorldSpaceCameraPos + at, length(at) * (0.0028 + 0.005 * hash(i + 0.93)), colour * light * 1.5, 0.35);
            }
            ENDCG
        }
    }
}
