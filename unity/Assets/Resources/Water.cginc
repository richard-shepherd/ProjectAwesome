// What everything to do with the sea shares: noise, the light rippling through water, and where a place is on the walls.
#ifndef WATER_INCLUDED
#define WATER_INCLUDED
#include "UnityCG.cginc"

// In whole numbers, because neighbouring cells must agree exactly about the corner they share. Otherwise the noise breaks up into blocks.
float hash21(float2 p)
{
    uint2 q = (uint2)(int2)floor(p);
    uint h = q.x * 1597334677u ^ q.y * 3812015801u;
    h = (h ^ (h >> 15)) * 2246822519u;
    h = (h ^ (h >> 13)) * 3266489917u;
    return ((h ^ (h >> 16)) >> 8) / 16777216.0;
}
float noise2(float2 x)
{
    float2 i = floor(x), f = frac(x);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x), lerp(hash21(i + float2(0, 1)), hash21(i + 1), f.x), f.y);
}
float fbm2(float2 x) { return 0.55 * noise2(x) + 0.28 * noise2(x * 2.07 + 7.3) + 0.17 * noise2(x * 4.31 + 3.1); }

// The bright net that sunlight draws under water, from 0 to 1. One tile is 1 across.
float caustic(float2 at, float time)
{
    float2 p = (at - floor(at)) * 6.2831853 - 250, i = p;
    float c = 1;
    for (int n = 0; n < 4; n++)
    {
        float t = time * (1 - 3.5 / (n + 1));
        i = p + float2(cos(t - i.x) + sin(t + i.y), sin(t - i.y) + cos(t + i.x));
        c += 1 / length(float2(p.x / (sin(i.x + t) / 0.005), p.y / (cos(i.y + t) / 0.005)));
    }
    c = 1.17 - pow(c / 4, 1.4);
    return saturate(pow(abs(c), 8));
}

// S and H, as in WallMap.cs, for a place on a wall or the ceiling. Half is half the room's width and depth, and its height.
float2 unfold(float3 p, float3 size)
{
    float2 q = p.xz / size.xy;
    float most = max(max(abs(q.x), abs(q.y)), 1e-4);
    bool ahead = abs(q.y) >= abs(q.x);
    float h = p.y;
    if (p.y >= size.z - 1e-3) h = size.z + (1 - most) * (ahead ? size.y : size.x);
    float2 w = p.xz / most;
    float s = ahead ? (p.z > 0 ? w.x : 2 * size.x + 2 * size.y - w.x) : (p.x > 0 ? size.x + size.y - w.y : -size.x - size.y + w.y);
    float round = 4 * (size.x + size.y);
    return float2(s - round * floor(s / round + 0.5), h);
}

// The corners of the four walls and the ceiling, as 5 x 6 vertices.
float3 roomCorner(uint id, float3 size)
{
    uint face = id / 6, corner = id % 6;
    float x = (corner == 1 || corner == 3 || corner == 4) ? 1 : -1, y = (corner == 0 || corner == 1 || corner == 3) ? 0 : 1;
    if (face == 4) return float3(x * size.x, size.z, (y * 2 - 1) * size.y);
    if (face == 0) return float3(x * size.x, y * size.z, size.y);
    if (face == 1) return float3(size.x, y * size.z, -x * size.y);
    if (face == 2) return float3(-x * size.x, y * size.z, -size.y);
    return float3(-size.x, y * size.z, x * size.y);
}

// The light over the beach (see Daylight.cs).
float3 _Sun, _SunColour, _Zenith, _Horizon, _Deep, _Shallow, _SandColour, _FoamColour;
float _Night, _Time2;

float3 plainSky(float3 d)
{
    float up = saturate(d.y), sun = saturate(dot(d, _Sun));
    float3 c = lerp(_Horizon, _Zenith, 1 - pow(1 - up, 3.2));
    // The glow lies along the horizon when the sun is low.
    float low = exp(-abs(d.y) * 5) * saturate(1 - _Sun.y * 2);
    return c + _SunColour * (0.10 * pow(sun, 6) * (1 + 1.5 * low) + 0.28 * pow(sun, 60));
}

float3 sky(float3 d)
{
    float3 c = plainSky(d);
    float sun = saturate(dot(d, _Sun));
    c += _SunColour * (0.5 * pow(sun, 500) + 1.6 * smoothstep(0.99925, 0.99965, sun)) * (1 - _Night);
    float2 at = d.xz / (max(d.y, 0) + 0.16);
    float cloud = smoothstep(0.50, 0.86, fbm2(at * float2(0.55, 1.15) + float2(_Time2 * 0.012, 3)) + 0.10 * noise2(at * 5)) * smoothstep(0.015, 0.16, d.y);
    c = lerp(c, 0.62 * _Horizon + 0.25 * _Zenith + _SunColour * (0.16 + 0.24 * saturate(_Sun.y * 2) + 0.35 * pow(sun, 5)), cloud * 0.62);
    if (_Night > 0.02)
    {
        float2 round = float2(atan2(d.x, d.z) * 24, asin(clamp(d.y, -1, 1)) * 24), cell = floor(round);
        float a = hash21(cell), b = hash21(cell + 17.7);
        float2 off = round - cell - 0.2 - 0.6 * float2(b, frac(a * 71));
        float star = exp(-dot(off, off) * 420) * smoothstep(0.62, 1, a) * (0.7 + 0.3 * sin(_Time2 * (1 + 3 * b) + 40 * a));
        // A band of faint light across the sky.
        float band = exp(-pow(dot(d, normalize(float3(0.55, -0.5, 0.62))) * 4.2, 2)) * (0.35 + 0.9 * fbm2(round * 0.16));
        c += _Night * (1 - 0.8 * cloud) * smoothstep(0, 0.12, d.y) * (star * 1.5 * lerp(float3(1, 0.85, 0.7), float3(0.7, 0.85, 1), b) + band * float3(0.035, 0.04, 0.075));
        float moon = saturate(dot(d, normalize(float3(-0.38, 0.33, 0.9))));
        c += _Night * _Night * float3(0.75, 0.82, 0.95) * (1.1 * smoothstep(0.9992, 0.9995, moon) + 0.10 * pow(moon, 90));
    }
    return c;
}
#endif
