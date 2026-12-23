// A glowing laser line. The ribbon's width is the whole glow, and the bright core is a thin part of it.
Shader "ProjectAwesome/LaserLine"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Color;     // rgb, already multiplied by brightness
            float _Beat;       // position within a group of four beats, 0 to 4
            float _Runners;    // strength of the lights that run along the line
            float _Loops;      // how many runners, a whole number

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float d = abs(i.uv.x);
                float edge = saturate(1 - d);
                float core = exp(-d * d * 260);
                float halo = 0.10 * exp(-d * d * 22) + 0.035 * edge * edge;
                // Runners advance one place per beat, so they stay locked to the music.
                float r = frac(i.uv.y * _Loops - _Beat);
                float runner = pow(r, 6) * _Runners;
                float light = 1 + 2.5 * runner;
                float3 white = dot(_Color.rgb, float3(0.3, 0.5, 0.2)).xxx;
                float3 c = _Color.rgb * (core * 1.6 + halo) * light + white * core * (0.35 + runner);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
