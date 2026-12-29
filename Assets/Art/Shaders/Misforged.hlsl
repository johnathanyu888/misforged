#ifndef MISFORGED_INCLUDED
#define MISFORGED_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 _MfWake, _MfMood, _MfMagic, _MfInk;
static const float3 MOON = float3(-0.1045, 0.515, 0.851);
static const float3 MOON_DISC = float3(-0.030, 0.292, 0.956);
static const float3 SUN = float3(0.317, 0.375, 0.871);
#define C_MOON  half3(1.52, 1.68, 2.02)
#define C_AMB   half3(0.178, 0.212, 0.330)
#define C_FIRE  half3(2.7, 1.42, 0.60)
#define C_SUN   half3(2.9, 1.72, 0.86)
#define C_DAY   half3(0.30, 0.32, 0.44)
float4 _MfCast[4]; half4 _MfCastC[4];
half3 CastOne(int k, float3 ws, half3 n) { float3 l = _MfCast[k].xyz - ws; float d = dot(l, l); return _MfCastC[k].rgb * (_MfCast[k].w / (1 + d * _MfCastC[k].a)) * saturate(dot(n, l / sqrt(d + 0.0004)) * 0.75 + 0.25); }
half3 CastLight(float3 ws, half3 n)
{
    half3 c = CastOne(0, ws, n) + CastOne(1, ws, n); [branch] if (_MfCast[2].w > 0) c += CastOne(2, ws, n) + CastOne(3, ws, n); return c;
}
float Sqr(float x) { return x * x; }
#define FAE 5
float4 _FaeP[FAE]; half4 _FaeC[FAE];
half3 Fae(float3 w, half3 n)
{
    half3 c = 0; [branch] if (dot(w.xz, w.xz) < 400)
    {
        [unroll] for (int k = 0; k < FAE; k++) { float3 l = _FaeP[k].xyz - w; float d = dot(l, l); half f = saturate(1 - d * _FaeP[k].w); f *= f; half on = saturate(dot(n, l / sqrt(d + 0.0004)) * 0.75 + 0.25); half live = 0.86 + 0.14 * sin(_Time.y * (0.6 + 0.17 * k) + k * 2.1); if (k == 0) { float2 q = w.xz * 2.1 + w.y * float2(1.3, -0.9); half net = 1 - abs(sin(q.x + 1.2 * sin(q.y + _Time.y * 0.8)) + sin(q.y * 1.3 + 1.1 * sin(q.x * 0.9 - _Time.y * 0.6))) * 0.7; live *= 0.62 + 1.5 * saturate(net) * saturate(net); } c += _FaeC[k].rgb * (f * on * live / (d * 0.55 + 0.45)); }
    }
    return c * lerp(0.85, 0.3, _MfWake.x);
}
half3 Lin2(half3 c) { return c * c; }
static const float2 WIND = float2(0.93, -0.36);
float Gust(float3 w) { float a = dot(w.xz, WIND) * 0.11 - _Time.y * 0.75; float g = sin(a) * 0.5 + sin(a * 2.3 + w.z * 0.07) * 0.3 + sin(_Time.y * 0.23) * 0.35; return saturate(0.38 + g * 0.62); }
float Hash3(float3 p) { p = frac(p * 0.3183099 + float3(0.1, 0.17, 0.13)); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float Lumps(float3 x)
{
    float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y), lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + 1), f.x), f.y), f.z);
}
float Hash2(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float Patches(float2 x)
{
    float2 a = sin(x * float2(2.7, 3.1) + 1.4 * sin(x.yx * float2(1.9, 1.3) + float2(0.7, 2.1)));
    return saturate(0.5 + 0.22 * (a.x + a.y) + 0.18 * sin(dot(x, float2(4.7, -3.9)) + a.x * 1.5));
}
float3 Pull(float3 e, float reach) { float d = dot(e, e), k = saturate(1 - d * reach); return e * (k * k / (d + 0.3)); }
float3 Hearth(float3 w)
{
    float3 row = w.z > 0.9 ? float3(4.14, 1.75, 6.13) : w.z > -10.5 ? float3(5.63, 1.75, -4.16) : float3(2.99, 1.75, -16.94);
    return Pull(row - w, 0.04) + Pull(float3(-row.x, row.yz) - w, 0.04) + Pull(float3(10.7, 1.5, 0) - w, 0.028) * 2;
}
half3 Burn(float3 p, half gone, out half keep)
{
    keep = 1; if (gone <= 0) return half3(0, 0, 0); float3 q = p + 0.035 * sin(p.yzx * 23); half left = Lumps(q * 7) * 0.62 + Lumps(q * 19) * 0.26 + Lumps(p * 57) * 0.12 - (0.10 + 0.80 * gone); clip(left);
    keep = 0.08 + 0.92 * smoothstep(0, 0.13, left); half rim = saturate(1 - left * 28); return half3(3.4, 0.85, 0.10) * rim * rim * rim + half3(0.09, 0.008, 0.001) * saturate(1 - left * 11);
}
half3 Burn(float3 p, half gone) { half keep; return Burn(p, gone, keep); }
half Flicker(float s) { return 0.86 + 0.09 * sin(_Time.y * 9.1 + s) + 0.07 * sin(_Time.y * 15.7 + s * 2.3); }
half3 SkyBase(float3 d, half wake)
{
    half h = saturate(d.y);
    half3 n = lerp(half3(0.090, 0.148, 0.265), half3(0.020, 0.036, 0.098), smoothstep(0, 0.42, h));
    n = lerp(n, half3(0.0035, 0.0055, 0.022), smoothstep(0.25, 0.95, h));
    n += half3(0.105, 0.046, 0.070) * exp(-h * 8.0) * (0.55 + 0.45 * d.x);
    half m = saturate(dot(d, MOON_DISC));
    half m2 = m * m, m8 = m2 * m2 * m2 * m2;
    n += half3(0.10, 0.115, 0.20) * m8 * 0.7 + half3(0.34, 0.42, 0.56) * pow(m, 48) * 0.42;
    if (wake <= 0) return n;
    half3 w = lerp(half3(0.62, 0.37, 0.25), half3(0.17, 0.235, 0.40), smoothstep(-0.02, 0.45, h));
    half s = saturate(dot(d, SUN));
    w = lerp(w, half3(0.060, 0.105, 0.24), smoothstep(0.3, 1, h)) + half3(1.0, 0.52, 0.2) * (pow(s, 7) * 0.34 + pow(s, 60) * 1.1);
    return lerp(n, w, wake);
}
half3 Murk(half moon, half wake) { return lerp(half3(0.050, 0.070, 0.090) + half3(0.10, 0.125, 0.15) * moon * moon, half3(0.27, 0.225, 0.20), wake); }
half4 Fog(float3 ws, half wake)
{
    float3 v = ws - _WorldSpaceCameraPos; float d = length(v); float3 dir = v / max(d, 0.01);
    float low = exp2(-max(0, ws.y + 46) / 34.0);
    half a = 1 - exp(-(d * 0.00050 + max(0, d - 60) * 0.00140 * low)), m = saturate(dot(dir, MOON_DISC)); m *= m; m *= m; m *= m;
    half3 far = SkyBase(normalize(float3(dir.x, abs(dir.y) * 0.4 + 0.02, dir.z)), wake) + half3(0.15, 0.185, 0.25) * m * m * (1 - wake); a = min(a, 0.93);
    float roll = 1 + 0.45 * sin(ws.x * 0.21 + _Time.y * 0.10 + 1.3 * sin(ws.z * 0.17 - _Time.y * 0.06)); half b = 1 - exp(-min(d, 42) * (0.0085 + 0.034 * exp(-max(0, ws.y) * 0.60) * roll)), all = 1 - (1 - a) * (1 - b);
    return half4((far * a + (Murk(m, wake) + min(length(Hearth(ws)), 1) * C_FIRE * 0.030 * _MfWake.w) * b * (1 - a)) / max(all, 0.001), all);
}
half _MfHush;
half3 Finish(half3 c)
{
#ifndef MF_LUCID
    c *= lerp(half3(1, 1, 1), half3(.40, .42, .54), _MfHush);
#endif
    c = min(max(0, c) * 1.04, 60); half m = max(max(c.r, c.g), max(c.b, 0.001));
#if defined(MF_LUCID) || defined(MF_VIVID)
    half sat = 1.10;
#else
    half sat = lerp(0.82, 1.08, saturate((c.r - c.b) / m * 1.6));
#endif
    c = max(0, lerp(dot(c, half3(0.3, 0.6, 0.1)), c, sat)); m = max(max(c.r, c.g), max(c.b, 0.001));
    float4 x = float4(c, m); x = saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14) * 1.06);
    half3 o = lerp(x.rgb, c * (x.a / m), 0.55 * smoothstep(0.35, 1.8, m)); o += (1 - o) * 0.10 * smoothstep(4, 12, m);
    o = lerp(o, o * o * (3 - 2 * o), 0.22); o += (1 - o) * (1 - o) * half3(-0.004, 0.005, 0.017) * smoothstep(0, 0.05, m); o = max(o, 0); o *= lerp(half3(1, 1, 1), half3(1.03, 1.0, 0.955), saturate(o.r * 1.6 - 0.35));
    half3 tense = o * (0.62 + 0.76 * o * (1.5 - 0.5 * o)) * half3(1.06, 0.98, 0.95); o = lerp(o, tense, _MfMood.x * 0.65); half grey = dot(o, half3(0.35, 0.5, 0.15)); 
#ifndef MF_LUCID
    { half g = dot(o, half3(0.3, 0.6, 0.1)); o = lerp(o, (g * 0.86 + 0.10 * smoothstep(0, 0.4, g)) * half3(1, 0.985, 0.95), _MfInk.x); o = lerp(o, (1 - smoothstep(0.10, 0.22, g)) * half3(0.94, 0.93, 0.90), _MfInk.y); }
#endif
    return lerp(o, half3(grey * 1.15, grey * 0.72, grey * 0.70), _MfMood.y * 0.45);
}
half Lamp(float3 w)
{
    float need = dot(w.xz, w.xz) < 900 ? (w.y > 2.7 && w.y < 6.2 && w.z < 11.5 ? 2 : 0) : w.z < 60 && w.x > -20 ? 0 : w.z > 500 ? 6 : w.x < -90 ? 5 : 3; return need < 1 ? 1 : lerp(0.20, 1.15, smoothstep(need - 1, need, _MfMagic.w));
}
half3 Arcane(float3 w, half up)
{
    float lv = _MfMagic.x, r = length(w.xz); half3 c = 0; float d = r - _MfMagic.y; half front = _MfMagic.z * (0.55 * exp(-abs(d) * (d > 0 ? 3.2 : 1.1)) + exp(-Sqr(d * 4))); c += half3(0.95, 0.42, 2.3) * front;
    [branch] if (lv > 0.01 && r < 34)
    {
        float2 q = w.xz * 0.62 + float2(w.y, -w.y) * 0.45; q += 0.55 * sin(q.yx * 1.7 + float2(0.6, 2.1)) + 0.22 * sin(q.yx * 4.1 + 1.3); float a = abs(sin(q.x * 1.15) + sin(q.y * 1.35 + 0.8)), b = abs(sin(q.x * 1.9 + 1.7) - sin(q.y * 1.7));
        half reach = saturate(lv * 1.5 - r * 0.045), wave = 0.30 + 0.95 * pow(0.5 + 0.5 * sin(r * 0.85 - _Time.y * 1.5 + q.x * 0.5), 5), line1 = smoothstep(0.085, 0.012, a) + smoothstep(0.42, 0, a) * 0.13, line2 = (smoothstep(0.055, 0.008, b) + smoothstep(0.30, 0, b) * 0.09) * saturate(lv * 1.6 - 0.55);
        c += (lerp(half3(0.62, 0.26, 1.75), half3(0.20, 0.95, 1.35), saturate(0.5 + 0.5 * sin(q.y * 0.7 + 1))) * line1 + half3(0.75, 0.40, 1.6) * line2) * reach * wave * (0.35 + 0.65 * up);
    }
    return c;
}
half3 Unband(half3 c, float2 p) { return c + (frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))) - 0.5) * (2 * sqrt(max(c, 0.0001)) + 0.02) / 255; }
half3 Dusk(half3 a, half wake) { return lerp(a, dot(a, half3(0.3, 0.6, 0.1)) * half3(0.36, 0.86, 0.80), 0.42 * (1 - wake)); }
#endif
