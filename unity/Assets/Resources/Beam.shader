// Long laser beams in haze. Each runs in a straight line past the person, so it crosses the walls as a real one would.
Shader "ProjectAwesome/Beam"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
            #include "UnityCG.cginc"

            struct Beam { float3 end; float light; float3 colour; float seed; };  // the end is measured from the eye
            StructuredBuffer<Beam> _Beams;
            float3 _Source;  // from the eye
            float _Time2;
            static const uint Segments = 24;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 at : TEXCOORD0;      // across, and along from 0 to 1
                float3 place : TEXCOORD1;
                nointerpolation float3 colour : TEXCOORD2;
            };

            v2f vert(uint id : SV_VertexID)
            {
                uint corner = id % 6, segment = id / 6 % Segments;
                Beam b = _Beams[id / 6 / Segments];
                bool front = corner == 1 || corner == 3 || corner == 4;
                float side = (corner == 0 || corner == 1 || corner == 3) ? -1 : 1, along = (segment + (front ? 1 : 0)) / (float)Segments;
                float3 p = lerp(_Source, b.end, along);
                // The same for the whole beam, because the eye does not move.
                float3 across = normalize(cross(b.end - _Source, _Source));
                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + p + across * (side * 0.021 * length(p)), 1));
                o.at = float2(side, along);
                o.place = p;
                o.colour = b.colour * b.light;
                if (b.light < 0.003) o.pos = float4(0, 0, 0, 1);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float d2 = i.at.x * i.at.x, edge = saturate(1 - d2);
                float3 p = i.place;
                // Haze drifting through the light.
                float haze = 0.72 + 0.28 * sin(p.x * 1.3 + p.y * 1.1 + _Time2 * 0.5) * sin(p.z * 0.9 - _Time2 * 0.7 + p.y * 0.6);
                float ends = smoothstep(0.03, 0.3, i.at.y) * smoothstep(1, 0.8, i.at.y);
                float core = exp(-d2 * 130);
                float3 c = i.colour * (core * 1.2 + 0.13 * edge * edge * exp(-d2 * 5)) + dot(i.colour, float3(0.3, 0.5, 0.2)) * core * 0.35;
                return float4(c * haze * ends, 1);
            }
            ENDCG
        }
    }
}
