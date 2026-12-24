// Fish and gulls. Each is one entry in a list (see Shoal.cs), drawn on a small card that faces the person.
Shader "ProjectAwesome/Swimmer"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-40" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
            #include "Water.cginc"

            struct Swimmer { float3 place; float size; float3 ahead; float beat; float3 colour; float show; float seed, bird; };
            StructuredBuffer<Swimmer> _Swimmers;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 at : TEXCOORD0;   // ahead and up, with the animal from -1 to 1
                nointerpolation float4 look : TEXCOORD1;   // beat, show, seed, bird
                nointerpolation float3 colour : TEXCOORD2;
            };

            v2f vert(uint id : SV_VertexID)
            {
                Swimmer f = _Swimmers[id / 6];
                uint corner = id % 6;
                float2 at = float2((corner == 1 || corner == 3 || corner == 4) ? 1 : -1, (corner == 0 || corner == 1 || corner == 3) ? -1 : 1) * 1.3;
                float3 view = normalize(f.place - _WorldSpaceCameraPos), ahead = f.ahead - view * dot(f.ahead, view);
                // One swimming straight at the person still has a side.
                ahead = normalize(ahead + 1e-4 * float3(1, 0, 0));
                if (f.bird > 0.5) ahead = normalize(cross(float3(0, 1, 0), view)) * (dot(ahead, cross(float3(0, 1, 0), view)) < 0 ? -1 : 1);
                float3 up = cross(view, ahead);
                if (up.y < 0) up = -up;
                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, float4(f.place + (ahead * at.x + up * at.y) * f.size, 1));
                o.at = at;
                o.look = float4(f.beat, f.show, f.seed, f.bird);
                o.colour = f.colour;
                return o;
            }

            float4 bird(v2f i)
            {
                // Two bent wings, seen from in front.
                float x = abs(i.at.x), flap = sin(i.look.x);
                float wing = x * (0.62 * flap + 0.30) - x * x * (0.55 + 0.30 * flap);
                float thick = 0.055 * (1 - x) * (x < 1 ? 1 : 0) + 0.06 * exp(-x * x * 90);
                float shape = smoothstep(0.03, 0, abs(i.at.y - wing) - thick) * step(x, 1);
                float3 c = (_Horizon * 0.45 + _FoamColour * 0.65 + _SunColour * 0.10) * i.colour * (0.7 + 0.5 * smoothstep(-0.05, 0.08, i.at.y - wing)) * (1 - 0.65 * smoothstep(0.7, 0.95, x));
                return float4(c, 1) * shape * i.look.y;
            }

            float4 fish(v2f i)
            {
                float x = i.at.x, wag = sin(i.look.x - 2.2 * x) * 0.16 * saturate(0.45 - x);
                float y = i.at.y - wag;
                // A leaf from nose to tail, narrowing behind.
                float along = saturate((x + 0.86) / 1.80), body = 0.72 * pow(along, 0.85) * pow(1 - along, 0.55) + 0.03 * step(-0.9, x) * step(x, 0.3) - abs(y);
                // A forked tail, and long low fins above and below.
                float back = saturate((-0.72 - x) / 0.5), tail = min(0.05 + 0.40 * pow(back, 0.8) - abs(y), x + 1.20 - 0.30 * (1 - smoothstep(0, 0.34, abs(y))) * back - 0.02);
                if (x > -0.70) tail = -1;
                float reach = saturate((x + 0.62) / 0.95), fin = step(-0.62, x) * step(x, 0.33) * (0.40 * pow(reach, 0.35) * pow(1 - reach, 0.30) * (y > 0 ? 1 : 0.86) + 0.02) - abs(y);
                float shape = max(body, max(tail, fin));
                float a = smoothstep(0, 0.035, shape);
                if (a <= 0) discard;
                // Bands across it, a pale belly and an eye.
                float band = smoothstep(0.1, 0.35, sin(x * (6 + 6 * i.look.z) + 9 * i.look.z));
                float3 c = lerp(i.colour, lerp(float3(1, 1, 1), i.colour.gbr, step(0.6, i.look.z)), 0.65 * band * step(0, body));
                c *= 0.60 + 0.5 * smoothstep(-0.3, 0.35, y) + 0.35 * smoothstep(0.02, 0.0, abs(y - 0.18 + 0.1 * x * x));
                // Fins and tail are thinner, so more light comes through them, and they are ribbed.
                if (body < 0) c = lerp(c, i.colour * (0.95 + 0.25 * sin(28 * x + 34 * y)), 0.7);
                float eye = length(float2(x - 0.62, y - 0.06));
                c = lerp(c, 0.95, smoothstep(0.075, 0.055, eye));
                c = lerp(c, 0.02, smoothstep(0.048, 0.03, eye));
                float3 light = _Shallow * 1.0 + _SunColour * 0.30 + 0.05;
                c *= light;
                // By night they are dark, with a line of light round them.
                c = lerp(c, c * 0.5 + _FoamColour * lerp(1, i.colour, 0.55) * (1.5 * exp(-shape * 26) + 0.9 * smoothstep(0.03, 0, abs(y)) * step(0, body)), _Night);
                return float4(c, 1) * a * i.look.y;
            }

            float4 frag(v2f i) : SV_Target
            {
                if (i.look.w > 0.5) return bird(i);
                return fish(i);
            }
            ENDCG
        }
    }
}
