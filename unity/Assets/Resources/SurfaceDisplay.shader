// Shows one surface's picture on the monitor. The faint base and border only make the simulated
// room visible, and would not be projected in a real one.
Shader "ProjectAwesome/SurfaceDisplay"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float2 _Metres;
            float _Guides;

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
                float3 light = tex2D(_MainTex, i.uv).rgb;
                // Overlapping light brightens smoothly towards white instead of clipping.
                float3 c = 1 - exp(-1.4 * light);
                float2 m = min(i.uv, 1 - i.uv) * _Metres;
                float border = exp(-min(m.x, m.y) * 60);
                c += _Guides * (float3(0.006, 0.007, 0.012) + border * float3(0.05, 0.06, 0.09));
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
