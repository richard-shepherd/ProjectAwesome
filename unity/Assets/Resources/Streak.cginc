// Short glowing streaks with round ends, as the eye sees them. Shared by everything made of sparks.
#include "UnityCG.cginc"

struct streak
{
    float4 pos : SV_POSITION;
    float2 at : TEXCOORD0;                    // along the streak and across it, in half widths
    nointerpolation float length : TEXCOORD1; // in half widths
    nointerpolation float4 colour : TEXCOORD2; // and how white the middle is
};

float hash(float n) { return frac(sin(n * 127.1 + 11.7) * 43758.5453); }

/// Half the width is in metres.
streak makeStreak(uint corner, float3 tail, float3 head, float halfWidth, float3 colour, float white)
{
    streak o;
    float3 eye = _WorldSpaceCameraPos, d = head - tail, toEye = head - eye;
    // Only what the eye can see of its length counts.
    float3 view = normalize(toEye);
    d -= view * dot(d, view);
    float len = length(d);
    float3 along = len > 1e-5 ? d / len : normalize(cross(view, abs(view.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0)));
    float3 side = cross(along, view);
    bool front = corner == 1 || corner == 3 || corner == 4;
    float up = (corner == 0 || corner == 1 || corner == 3) ? -1 : 1;
    float3 at = (front ? head + along * halfWidth : head - d - along * halfWidth) + side * (up * halfWidth);
    o.pos = mul(UNITY_MATRIX_VP, float4(at, 1));
    o.length = len / max(halfWidth, 1e-5);
    o.at = float2(front ? o.length + 1 : -1, up);
    o.colour = float4(colour, white);
    if (max(colour.r, max(colour.g, colour.b)) < 0.002) o.pos = float4(0, 0, 0, 1);
    return o;
}

float4 drawStreak(streak i) : SV_Target
{
    float x = clamp(i.at.x, 0, i.length);
    float2 off = float2(i.at.x - x, i.at.y);
    float d2 = dot(off, off), edge = saturate(1 - d2);
    // The tail fades away behind the head.
    float along = i.length > 1e-3 ? 0.12 + 0.88 * pow(x / i.length, 1.5) : 1;
    float core = exp(-d2 * 26), halo = 0.16 * edge * edge;
    float3 white = dot(i.colour.rgb, float3(0.3, 0.5, 0.2)).xxx;
    return float4((i.colour.rgb * (core * 1.4 + halo) + white * core * i.colour.a) * along, 1);
}
