Shader "Misforged/Void"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Fade ("Shown", Range(0,1)) = 1 _Kind ("Fire, flow, rock, spark", Vector) = (1,0,0,0) _Trait ("Gas, wet, ice, crust", Vector) = (0,0,0,0) _Core ("Heart", Color) = (1,.8,.3,1) _Edge ("Edge", Color) = (1,.2,.02,1) _Flow ("No element", Vector) = (1,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #define MF_LUCID
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Kind, _Trait, _Core, _Edge, _Flow; half _Fade; CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; float4 u : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 u : TEXCOORD0; half4 c : COLOR; float3 ws : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = i.p.xyz; o.p = TransformWorldToHClip(i.p.xyz); o.u = i.u; o.c = i.c; return o; }
            half2 T(float2 u) { return SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, u, 0).rg; }
            half3 Stars(float2 a, float s, half least) { float2 q = a * s, c = floor(q); half h = Hash2(c); float2 f = frac(q) - .5 - (float2(Hash2(c + 7.3), Hash2(c + 3.1)) - .5) * .6; half on = step(least, h) * (.65 + .35 * sin(_Time.y * (3 + 5 * h) + h * 40)); return lerp(half3(.75, .85, 1.3), half3(1.3, .9, 1.1), frac(h * 13)) * on * exp(-dot(f, f) * 130); }
            half3 Space(float3 d, half3 hue)
            {
                float2 a = d.xy / (1 + abs(d.z)) * 1.7 + d.z * .13; half n = T(a * .55 + _Time.y * .006).r, m = T(a * 1.3 + n * .22).g; return half3(.010, .006, .026) + hue * half3(.34, .16, .62) * smoothstep(.50, .86, m) * .26 + half3(.03, .16, .36) * smoothstep(.50, .88, n) * .26 + Stars(a, 17, .80) * 2.4 + Stars(a + 3.7, 34, .84) * 1.3;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float t = _Time.y, soft = clamp(fwidth(i.u.y) * 1.2, .004, .05); half none = _Flow.x; half3 lit = _Core.rgb * 1.25 + .15, hue = _Edge.rgb * 1.3; float3 dir = normalize(i.ws - _WorldSpaceCameraPos); int mode = round(i.c.b * 4); half4 o = 0;
                [branch] if (mode == 0)
                {
                    float x = i.u.x, v = i.u.y, s = i.u.z; half w = i.u.w, hot = i.c.g, big = T(float2(x * .35 + (v > 0 ? .37 : .81), .5)).r - .5, fine = T(float2(x * 1.9 + (v > 0 ? .13 : .57), .2)).g - .5, rim = w * (1 + big * .35 + fine * .22), d = rim - abs(v), in_ = smoothstep(-soft, soft, d) * smoothstep(0, .03, w), far = abs(d), tip = smoothstep(0, .10, 1 - s * s);
                    half thin = exp(-far * 62), glow = exp(-far * 17); half3 one = lerp(lit, lit * .55 + hue * .55, v > 0 ? 1 : 0); half3 c = Space(dir, hue) * in_ + hue * in_ * exp(-max(d, 0) * 34) * .10, g = one * thin * (1.15 + 1.5 * hot) + hue * glow * (.20 + .45 * hot) * smoothstep(.8, .3, abs(v)) * (1 - .72 * in_); half brush = T(float2(x * .16 + (v > 0 ? .3 : .7), v * 2.6)).r * .65 + T(float2(x * .42, v * 6 + .2)).g * .35, dry = smoothstep(-.02, .06, brush - .30 - (abs(v) - w) * .62 - .30 * s * s) * (1 - in_) * step(w, 1), pale = smoothstep(.60, .67, T(float2(x * .30 + .5, v * 3.4 + .4)).g); half k = i.c.a * lerp(.55, 1, tip); o = half4((c + pale * dry * .62 + g * tip) * k, saturate(in_ + dry * .94) * k);
                }
                else if (mode == 1)
                {
                    float x = i.u.x, v = i.u.y, seed = i.u.z; half full = i.c.r, n = T(float2(v * .16 + seed, x * .45 - t * .75)).g, m = T(float2(v * .40 - seed, x * 1.1 - t * 1.5 + n * .15)).r, d = 1 - abs(v) * (1.30 - .22 * full) + (n - .47) * 1.0 + (m - .5) * .5 - .30 - .40 * (1 - full); d *= smoothstep(0, .12, x) * smoothstep(1, .66, x + (m - .5) * .15) * smoothstep(1, .75, abs(v));
                    half body = smoothstep(0, .85, d), edge = smoothstep(.0, .16, d) * smoothstep(.50, .16, d), core = exp(-abs(v) * 7) * smoothstep(0, .06, x) * smoothstep(1, .84, x); half inky = smoothstep(.02, .16, d) * smoothstep(.40, .50, T(float2(v * .7 + seed, x * .42 - t * .8)).r) * (.25 + .75 * full); half3 c = 0, g = hue * (body * .20 + edge * .75 * full) * pow(saturate(1 - abs(v)), 1.1) * (1 - .85 * inky) + lit * core * (.22 + .75 * full * full); half k = i.c.a; o = half4((c + g) * k, inky * .82 * k);
                }
                else if (mode == 2)
                {
                    float2 q = float2(i.u.x, i.u.y * .75), n = normalize(q + 1e-4); float r = length(q), seed = i.u.z; half age = i.c.r, grow = 1 - pow(1 - age, 5), len = T(n * .42 + seed).r * .8 + T(n * 1.3 + seed * 1.7).g * .55 - .28, flat = pow(abs(n.x), 6) * .35; half reach = (len + flat) * (.35 + .75 * grow), d = reach - r; d += (T(float2(r * .5 - age * .2, seed) + n * 2.1).g - .5) * .16; half ink = smoothstep(.0, .035, d) * smoothstep(age * .75 - .05, age * .75 + .06, r + .04), tone = smoothstep(.54, .59, T(n * .9 + seed * 2.3).g), hold = 1 - smoothstep(.55, 1, age);
                    half cross_ = exp(-abs(q.y) * 170) * pow(saturate(1 - abs(q.x)), 1.5) + exp(-abs(q.x) * 170) * pow(saturate(1 - abs(q.y) * 2.2), 2) * .7, hot = (1 - age) * (1 - age); half3 g = lit * (exp(-r * 15) * 2.0 + cross_ * 1.9) * hot + hue * (exp(-r * 9) * .9 + exp(-abs(d) * 40) * ink * .16) * hot; half kk = i.c.a; o = half4((tone * ink * .85 * hold + g) * kk, ink * .95 * hold * kk);
                }
                else if (mode == 4)
                {
                    float x = i.u.x, v = i.u.y; half old = i.c.r, hot = i.c.g; float2 warp = T(float2(x * .30, v * .45 + old * .12)) - .5; half st = T(float2(x * .055 + warp.x * .05, v * 1.9)).r * .6 + T(float2(x * .17, v * 5.3 + .3)).g * .4, body = smoothstep(.10, .50, v) * smoothstep(1.0, .95, v), d = body * (.42 + .30 * hot) + (st - .5) * 1.25 - .20 - old * .95; half ink = smoothstep(0, .07, d) * smoothstep(0, .12, hot); half swirl = T(float2(x * .22 + warp.y * .9, v * .75 + warp.x * .9)).r + (T(float2(x * .6, v * 3.1)).g - .5) * .35, white = smoothstep(.56, .64, swirl) * .72 + smoothstep(.46, .52, swirl) * .05;
                    half fresh = (1 - old) * (1 - old), lead = abs(v - .90), wob = (T(float2(x * .5, .7)).g - .5) * .05; half3 g = lit * exp(-abs(lead + wob) * 46) * 2.3 * fresh + hue * (exp(-lead * 17) * 1.0 * fresh + ink * smoothstep(.55, .1, d) * .035 * (1 - old)); half k = i.c.a * smoothstep(0, .25, hot), fade = smoothstep(1, .72, old); o = half4((white * ink * fade + g * hot) * k, ink * .93 * fade * k);
                }
                else if (mode == 5)
                {
                    float2 q = i.u.xy; half v = i.u.z, n = T(q * .55 + t * .012).r, m = T(q * 1.7 - t * .02).g, d = v * 1.7 - .72 + (n - .5) * .75 + (m - .5) * .30 - (1 - i.c.r) * .8, ink = smoothstep(0, .30, d); o = half4(0, 0, 0, ink * .90 * i.c.a);
                }
                else if (mode == 6)
                {
                    float x = i.u.x, v = i.u.y, seed = i.u.z; half age = i.c.r, n = T(float2(x * 2 + seed, v * .35 - age * .5)).r, m = T(float2(x * 7 + seed, v * .7 - age * .9)).g, lead = abs(v - .88 + (n - .5) * .07), tail = smoothstep(0, .85, v) * step(v, .93), streak = smoothstep(.40 + .35 * age, .62 + .35 * age, n * .55 + m * .45 + v * .18) * tail, ends = smoothstep(1, .95, v);
                    half3 g = lit * exp(-lead * 40) * 1.7 * ends + hue * (exp(-lead * 10) * .60 * ends + streak * .60); half k = i.c.a * pow(1 - age, 1.4); o = half4(g * k, streak * .30 * k);
                }
                else
                {
                    float2 b = i.u.xy; half e = min(min(b.x, b.y), 1 - b.x - b.y), rim = smoothstep(.10, .0, e); half3 r = reflect(dir, normalize(float3(sin(i.u.z * 9 + t * 5), cos(i.u.z * 7 + t * 4), .8))); half3 c = SkyBase(r, _MfWake.x) * .9 + Space(r, hue) * .5; half k = i.c.a; o = half4((c * .55 + lit * rim * .9 + hue * .08) * k, .55 * k);
                }
                return half4(Finish(o.rgb), o.a) * _Fade;
            }
            ENDHLSL
        }
    }
}
