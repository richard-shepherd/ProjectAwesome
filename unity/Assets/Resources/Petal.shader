// Soft petals, one short curved strip each, drawn in the order given (furthest first). Unlike the laser lines they
// do not glow: they cover what is behind them, and catch the light as they turn.
Shader "ProjectAwesome/Petal"
{
    SubShader
    {
        // Before the laser lines, which add their light on top.
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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

            // As in AvatarPetals.cs.
            struct Petal
            {
                float3 place; float size;
                float3 normal; float loose;
                float3 along; float show;
                float tint, spin, seed, lit;
                float width, ruffle;
            };
            StructuredBuffer<Petal> _Petals;
            float3 _Centre;
            float4 _Color, _Accent;  // already multiplied by brightness
            float _Flow;             // radians, and only whole multiples of it join up
            float _Show;             // for fading all of them

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;                  // x from -1 to 1 across, y from 0 at the base to 1 at the tip
                float3 normal : TEXCOORD1;
                nointerpolation float3 across : TEXCOORD2;
                nointerpolation float4 colour : TEXCOORD3;
                nointerpolation float4 look : TEXCOORD4; // seed, light on the body here, looseness
            };

            float3 turned(float3 v, float3 axis, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return v * c + cross(axis, v) * s + axis * (dot(axis, v) * (1 - c));
            }

            static const float3 Sun = normalize(float3(-0.5, 0.75, -0.6));

            v2f vert(uint id : SV_VertexID)
            {
                // Three pairs of points along the petal, joined by four triangles.
                static const uint corners[12] = { 0, 2, 1, 1, 2, 3, 2, 4, 3, 3, 4, 5 };
                Petal p = _Petals[id / 12];
                uint corner = corners[id % 12];
                float2 uv = float2((corner & 1) ? 1 : -1, (corner >> 1) * 0.5);

                float other = frac(p.seed * 57.31), third = frac(p.seed * 113.7);
                float3 n = p.normal, a = p.along;
                // Lying at an angle, with the tip lifted off the body, and stirring a little.
                float stir = sin(3 * _Flow + 40 * p.seed) * (0.07 + 0.45 * p.loose);
                stir *= 0.4 + 0.6 * p.ruffle;
                float yaw = (other - 0.5) * 2.2 * p.ruffle + 0.4 * stir;
                a = turned(a, n, yaw);
                float3 b = cross(n, a);
                float lift = 0.12 + (0.08 + 0.45 * third) * p.ruffle + stir + 0.5 * p.loose;
                a = turned(a, b, -lift);
                n = turned(n, b, -lift);
                float3 axis = normalize(b + a * (1.6 * other - 0.8) + n * 0.4);
                a = turned(a, axis, p.spin);
                n = turned(n, axis, p.spin);
                b = cross(n, a);

                // Curled up towards the tip.
                float bend = (0.16 + 0.2 * third) * (0.4 + 0.6 * p.ruffle), along = uv.y - 0.4;
                float3 at = p.place + _Centre + p.size * (a * along + b * (uv.x * p.width) + n * (bend * uv.y * uv.y));

                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, float4(at, 1));
                o.uv = uv;
                o.normal = normalize(n - a * (2 * bend * uv.y));
                o.across = b;
                o.colour = float4(lerp(_Color.rgb, _Accent.rgb, p.tint), p.show * _Show);
                // The body's own roundness, so the petals together read as a solid form.
                float form = lerp(0.42 + 0.68 * saturate(dot(p.normal, Sun) * 0.6 + 0.4), 0.9, p.loose);
                o.look = float4(p.seed, form * p.lit, p.loose, 0);
                if (o.colour.a < 0.004) o.pos = float4(0, 0, 0, 1);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float x = i.uv.x, y = i.uv.y;
                // Pointed at the base, broad near the tip, with a small notch.
                float reach = saturate(y + 0.09 * exp(-x * x * 26) * y);
                float reach2 = reach * reach;
                float edge = pow(y, 0.62) * sqrt(saturate(1 - reach2 * reach2 * reach)) * 1.12 - abs(x);
                float alpha = saturate(edge / max(fwidth(edge), 1e-4) + 0.5) * i.colour.a;
                if (alpha < 0.004) discard;

                // Hollowed like a shallow dish.
                float3 n = normalize(i.normal - i.across * (0.45 * x));
                float3 eye = float3(0, 0, -1);
                float facing = dot(n, eye);
                if (facing < 0) n = -n;
                float light = dot(n, Sun);
                // Petals are thin, so light also comes through from behind.
                float soft = 0.34 + 0.66 * saturate(light * 0.7 + 0.3) + 0.3 * saturate(-light);
                float glint = pow(saturate(dot(n, normalize(Sun + eye))), 18) * (0.16 + 0.3 * i.look.z);

                float3 c = i.colour.rgb;
                float3 deep = c * c / max(max(c.r, max(c.g, c.b)), 1e-3);   // a richer version of the same colour
                float3 pale = lerp(c, max(c.r, max(c.g, c.b)).xxx, 0.6);
                float3 petal = lerp(deep, lerp(c, pale, pow(frac(i.look.x * 31.7), 2.2)), smoothstep(0, 0.7, y));
                float vein = 1 - 0.1 * exp(-x * x * 90) * (1 - y);
                float3 lit = petal * (soft * vein * i.look.y) + pale * glint * i.look.y;
                return float4(lit * alpha, alpha);
            }
            ENDCG
        }
    }
}
