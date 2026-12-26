#ifndef MISFORGED_INCLUDED
#define MISFORGED_INCLUDED
// Shared light, sky and fog. No real-time lights or post-processing: everything a headset would pay extra for lives here.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 _MfWake;      // how awake each area is, 0 night to 1 sunrise: x courtyard, y valley, z sky, w forge fire strength
static const float3 MOON = float3(-0.1045, 0.515, 0.851);   // matches bake.py
static const float3 MOON_DISC = float3(-0.030, 0.292, 0.956);
static const float3 SUN = float3(0.317, 0.375, 0.871);
#define C_MOON  half3(1.30, 1.44, 1.72)
#define C_AMB   half3(0.135, 0.168, 0.262)
#define C_FIRE  half3(2.7, 1.42, 0.60)
#define C_SUN   half3(2.9, 1.72, 0.86)
#define C_DAY   half3(0.30, 0.32, 0.44)
float Sqr(float x) { return x * x; }
half3 Lin2(half3 c) { return c * c; }
// Wind blows from the tree toward the forge. Gusts cross the ground as slow waves, so everything they touch leans in turn.
static const float2 WIND = float2(0.93, -0.36);
float Gust(float3 w) { float a = dot(w.xz, WIND) * 0.11 - _Time.y * 0.75; float g = sin(a) * 0.5 + sin(a * 2.3 + w.z * 0.07) * 0.3 + sin(_Time.y * 0.23) * 0.35; return saturate(0.38 + g * 0.62); }
half Flicker(float s) { return 0.86 + 0.09 * sin(_Time.y * 9.1 + s) + 0.07 * sin(_Time.y * 15.7 + s * 2.3); }
half3 SkyBase(float3 d, half wake)
{
    half h = saturate(d.y);
    half3 n = lerp(half3(0.090, 0.148, 0.265), half3(0.020, 0.036, 0.098), smoothstep(0, 0.42, h));
    n = lerp(n, half3(0.0035, 0.0055, 0.022), smoothstep(0.25, 0.95, h));
    n += half3(0.105, 0.046, 0.070) * exp(-h * 8.0) * (0.55 + 0.45 * d.x);      // a breath of rose low on the horizon
    half m = saturate(dot(d, MOON_DISC));
    half m2 = m * m, m8 = m2 * m2 * m2 * m2;
    n += half3(0.10, 0.115, 0.20) * m8 * 0.7 + half3(0.34, 0.42, 0.56) * pow(m, 48) * 0.42;
    half3 w = lerp(half3(0.62, 0.37, 0.25), half3(0.17, 0.235, 0.40), smoothstep(-0.02, 0.45, h));
    half s = saturate(dot(d, SUN));
    w = lerp(w, half3(0.060, 0.105, 0.24), smoothstep(0.3, 1, h)) + half3(1.0, 0.52, 0.2) * (pow(s, 7) * 0.34 + pow(s, 60) * 1.1);
    return lerp(n, w, wake);
}
// rgb fog color, a amount. Runs per vertex.
half4 Fog(float3 ws, half wake)
{
    float3 v = ws - _WorldSpaceCameraPos; float d = length(v); float3 dir = v / max(d, 0.01);
    float low = exp2(-max(0, ws.y + 46) / 34.0);
    half a = 1 - exp(-(d * 0.00058 + max(0, d - 60) * 0.00115 * low));
    return half4(SkyBase(normalize(float3(dir.x, abs(dir.y) * 0.4 + 0.02, dir.z)), wake), min(a, 0.93));
}
half3 Finish(half3 c)   // soft film curve, so fires and the moon roll off instead of clipping
{
    c = max(0, c) * 1.04; c = max(0, lerp(dot(c, half3(0.3, 0.6, 0.1)), c, 1.10)); return saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14) * 1.06);
}
half3 Dusk(half3 a, half wake) { return lerp(a, dot(a, half3(0.3, 0.6, 0.1)) * half3(0.66, 1.06, 0.88), 0.42 * (1 - wake)); }    // color fades from grass in moonlight; ground and blades must share it
#endif
