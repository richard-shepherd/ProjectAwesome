// What drifts all round the person: sand on the wind by day, and by night specks in the water or the air that light up where
// the hands have been. All of them are worked out here. The hands swirl them, as they do embers (see Embers.cs).
Shader "ProjectAwesome/Mote"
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

            StructuredBuffer<float4> _Trail;   // for each hand, the ways it has pointed, newest first, and how quickly it moved
            int _TrailLength;
            float3 _SandColour, _FoamColour, _Shallow, _SunColour;
            float _Turned, _Swirl, _Level, _Time2, _Pulse, _Night, _Under, _Bloom;

            float3 place(float a, float c, float e, float turned, float time)
            {
                // Sand keeps low, and specks in the water are everywhere.
                float high = lerp(lerp(-1.55, -0.1, e * e), lerp(-1.6, 1.9, e), max(_Under, 0.75 * _Night));
                float out1 = 1.7 + 3.2 * c * c, wind = lerp(0.32, 0.02, max(_Under, _Night));
                float turn = 6.2831853 * a + turned + wind * time * (0.6 + 0.8 * c) + 0.05 * sin(time * 0.8 + 30 * e);
                return float3(sin(turn) * out1, high + 0.09 * sin(time * (0.5 + c) + 40 * a) + lerp(0.10, 0, _Under) * sin(turn * 7 + time), cos(turn) * out1);
            }

            streak vert(uint id : SV_VertexID)
            {
                uint i = id / 6;
                float a = hash(i), c = hash(i + 0.37), e = hash(i + 0.71), g = hash(i * 1.31 + 5);
                float3 at = place(a, c, e, _Turned, _Time2), tail = place(a, c, e, _Turned - 0.05 * _Swirl, _Time2 - 0.05);
                float3 way = normalize(at);
                float lit = 0;
                for (uint k = 0; k < 2 * (uint)_TrailLength; k++)
                {
                    float4 h = _Trail[k];
                    float age = (k % (uint)_TrailLength) / (float)_TrailLength;
                    // The light spreads as it fades.
                    lit = max(lit, h.w * (1 - age) * exp((dot(way, h.xyz) - 1) * lerp(170, 45, age)));
                }
                float twinkle = 0.55 + 0.45 * sin(_Time2 * (1.5 + 3 * a) + 40 * c);
                float dark = max(_Night, 0.45 * _Under);
                float3 calm = lerp(_SandColour * 0.8 + _SunColour * 0.12, lerp(_Shallow * 0.6 + 0.05, _FoamColour * 0.35, _Night), max(_Under, _Night));
                float3 colour = calm * twinkle * (0.75 + 0.35 * _Pulse) + lerp(_SandColour * 1.1 + _SunColour * 0.3, _FoamColour * 1.5 + float3(0, 0.12, 0.15), dark) * (1.8 * lit + 0.8 * _Bloom * twinkle);
                if (g >= _Level) colour = 0;
                return makeStreak(id % 6, _WorldSpaceCameraPos + tail, _WorldSpaceCameraPos + at, length(at) * (0.0022 + 0.0035 * hash(i + 0.93)) * (1 + 1.1 * lit), colour, 0.25 * lit);
            }
            ENDCG
        }
    }
}
