Shader "Misforged/Streak"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ _SHEET _MARK _SIGN
            #define MF_LUCID
            #include "Misforged.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; float4 c : COLOR; float4 q : TEXCOORD0; float4 k : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float4 q : TEXCOORD0; half4 k : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformWorldToHClip(TransformObjectToWorld(i.p.xyz)); o.c = i.c; o.q = i.q; o.k = i.k; return o; }
            half Most(half3 c) { return max(c.r, max(c.g, c.b)); }
            half Fine(half d, half w) { return smoothstep(w * 1.3, w * .35, abs(d)); }
            half2 Grain(float2 u) { return SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, u, 1).rg; }
            half Bump(half d, half w) { return saturate(1 - abs(d) / max(w, .001)); }
            float Turn(float2 q) { float2 p = abs(q); float t = min(p.x, p.y) / max(max(p.x, p.y), 1e-4); t *= .125 + .04345 * (1 - t); t = p.x > p.y ? .25 - t : t; t = q.y < 0 ? .5 - t : t; return q.x < 0 ? -t : t; }
            #if defined(_SHEET)
            half4 Plain(float4 u, half4 v, half4 k)
            {
                float2 q = u.xy; half kind = floor(u.z), age = saturate((frac(u.z) - .01) * 1.0205), left = 1 - age, r = length(q), cover = 0; float seed = u.w, a = Turn(q); half3 c = half3(0, 0, 0);
                half2 n = Grain(kind < .5 ? float2(a * 3 + seed, r * .22 - age * .15) : q * .27 + seed);
                if (kind < .5)
                {
                    half torn = Grain(float2(a * 2 + seed * 3, r * .5 + age * .3)).g, wide = lerp(.17, .05, age) + .11 * k.w, d = r - .84 + .06 * k.w + (n.r - .55) * (.20 + .16 * k.w), rim = Bump(d, wide) * smoothstep(.30 + .30 * age, .62 + .25 * age, torn + .12) * lerp(.45 + .9 * n.g, .22 + .3 * n.g, k.w), wake = d < 0 ? Sqr(Sqr(saturate(1 + d * 1.5))) * smoothstep(.40, .90, n.r) : 0;
                    c = (v.rgb * (rim * rim * 1.3 + rim * .4) + lerp(k.rgb, v.rgb, wake) * wake * .55) * left * left; cover = (rim * .55 + wake * .5) * k.w * left * v.a;
                }
                else
                {
                    half wide = max(k.w, .02) * .5, side = abs(a), within = smoothstep(0, .004 / max(r, .05), wide - side), fill = step(r, age), edge = Bump(r - .965, .022) + Bump(r - age, .035) * .8, ray = wide < .49 ? Bump((side - wide) * r * 6.283, .022) * step(r, .97) : 0, on = smoothstep(0, .18, age) * smoothstep(0, .05, 1 - r);
                    c = v.rgb * ((edge + fill * (.03 + .22 * r * r * n.r)) * within + ray * (1 - .6 * r)) * on * (.30 + .70 * smoothstep(.24, .60, n.g + age * .16)); cover = saturate((edge * within + ray + fill * within * .3) * .25 * on * v.a);
                }
                return half4(Finish(c * v.a), saturate(cover));
            }
            half4 Sheet(float4 q, half4 v, half4 k)
            {
                bool both = q.w < 0; half old = saturate(q.x), left = 1 - old, x = both ? 1 - abs(q.y * 2 - 1) : q.y, rough = saturate(k.w);
                half n = Grain(float2(q.y * 1.9 + q.z * .03, q.z * .13)).r, m = Grain(float2(q.y * .55 + old * .10, q.z * .42 - old * .25)).g, worn = rough * (.10 + .55 * old);
                half inner = lerp(.10, both ? .55 : .84, sqrt(old)) + (m - .46) * .24, body = smoothstep(inner - .10, inner + .42, x), lines = smoothstep(.48, .92, n), tear = smoothstep(worn, worn + .22, m + (1 - rough) * .35);
                half heat = saturate(left * left * (.30 + .70 * x) * (.55 + .65 * lines)), rim = both ? smoothstep(.70, 1, x) * left : smoothstep(.90, .975, x) * smoothstep(1, .985, x) * left * (1 + left), front = exp(-old * 11) * smoothstep(.10, .8, x) * (.35 + .65 * lines);
                half3 white = lerp(v.rgb, Most(v.rgb) * half3(1.05, 1, .92), .5), tint = lerp(k.rgb, v.rgb, smoothstep(.08, .50, heat)); tint = lerp(tint, white, smoothstep(.72, 1.25, heat) * .8);
                half sheet = body * (.22 + .78 * lines) * tear * left * smoothstep(1, .82, old);
                return half4(Finish((tint * sheet * .62 + white * (rim * (.35 + .65 * tear) * 1.25 + front * .55)) * v.a), saturate(abs(q.w) * sheet * v.a));
            }
            half4 Look(float4 q, half4 v, half4 k) { half4 o; if (q.w > 5) o = Plain(float4(q.xyz, q.w - 10), v, k); else o = Sheet(q, v, k); return o; }
            #elif defined(_MARK)
            half4 Look(float4 u, half4 v, half4 k)
            {
                float2 q = u.xy; half kind = floor(u.z), age = saturate((frac(u.z) - .01) * 1.0205), left = 1 - age, r = length(q), cover = 0, most = Most(v.rgb), hot = left * left * left; float seed = u.w, a = Turn(q); half3 c = half3(0, 0, 0), dark = c, white = most * half3(1, .93, .75);
                half2 n = Grain(q * .27 + seed);
                if (kind < 1.5)
                {
                    half many = max(k.w, 3); float t = (a + .5) * many; half cell = floor(t), h = frac(sin(cell * 12.99 + floor(seed * 91) * 4.1) * 437.5), jag = Grain(float2(r * .55 + h * 3, h)).r - .65, len = .42 + .56 * h, grown = smoothstep(0, .018, age) * len, wide = .050 * saturate(1 - r / max(grown, .01)) + .006;
                    half d = abs(frac(t) - .5 + jag * .85 * smoothstep(0, .25, r)) * r * 6.283 / many, web = abs(n.g - .46) * .22, on = step(r, grown), core = max(smoothstep(wide, wide * .35, d) * on, smoothstep(.013, .002, web) * smoothstep(.72, .30, r) * smoothstep(0, .018, age) * .7), cold = smoothstep(0, .25, left);
                    c = lerp(v.rgb, white, smoothstep(.75, 1, hot)) * core * hot * 1.4 + v.rgb * exp(-min(d, web * 2.5) * 26) * smoothstep(grown + .05, grown * .4, r) * hot * .22; cover = saturate(core * .85 * cold); dark = k.rgb * cover;
                }
                else if (kind < 2.5)
                {
                    half m = Grain(q * .75 + seed * 1.7).g, d = 1.0 - r + (n.g - .46) * 1.0 - .7 * smoothstep(.55, 1, r), rim = Bump(d - .34, .30), coal = smoothstep(.60, .88, m) * smoothstep(.15, .5, d);
                    c = (v.rgb * (rim * rim * m * m * 1.1 + coal * .8 * saturate(hot * 1.6)) + white * coal * coal * saturate(hot * 4 - 3) * .5) * hot; cover = smoothstep(.12, .62, d) * smoothstep(0, .05, age) * smoothstep(0, .35, left) * (.45 + .4 * m) * k.w; dark = k.rgb * (.55 + .9 * m * m) * cover;
                }
                else
                {
                    half beat = saturate(1.15 - r) * smoothstep(1, .8, r) * left, back = r - age * 1.25, away = abs(back), wave = (abs(frac(back * 4.8) * 2 - 1)) * exp(-away * 5) * step(back, .06), cut = Bump(frac(a * 24) - .5, .10) * smoothstep(.16, .28, r) * exp(-away * 6);
                    c = lerp(k.rgb, v.rgb, wave) * (wave * wave * .9 + cut * .8 + Bump(back, .04) * (.35 + n.r)) * beat; cover = wave * .2 * beat;
                }
                return half4(Finish(c * v.a) + dark, saturate(cover));
            }
            #elif defined(_SIGN)
            half4 Look(float4 u, half4 v, half4 k)
            {
                float2 q = u.xy; half kind = floor(u.z), age = saturate((frac(u.z) - .01) * 1.0205), left = 1 - age, r = length(q), cover = 0, most = Most(v.rgb); float seed = u.w, a = Turn(q); half3 c = half3(0, 0, 0), white = most * half3(1, .93, .75);
                half2 n = Grain(kind > .5 && kind < 1.5 ? float2(q.x * .6 + seed, .3) : q * .27 + seed);
                if (kind < .5)
                {
                    half bend = q.x - q.y * .22, id = floor(bend / .27 + .5), bite = abs(id) < 1.5 ? .075 * saturate(1 - Sqr((q.y + id * .05) / .56)) : 0, cuts = smoothstep(.012, -.012, abs(bend - id * .27) - bite) * step(.004, bite), burn = 1.1 - 1.1 * left * left;
                    half t = a * 20 + 20, f = frac(t) - .5, tick = step(.775, r) * step(r, .865) * max(Bump(f, .10), Bump(f - (frac(floor(t) * .618) - .5) * (r - .77) * 5, .10)), all = cuts * 1.25 + Bump(r - .90, .026) + Bump(r - .74, .014) + tick * .8;
                    c = (lerp(v.rgb, white, smoothstep(.55, 1, left)) * all * smoothstep(burn - .12, burn + .06, n.g + .22) + v.rgb * (exp(-abs(r - .82) * 9) * .16 + exp(-r * 4) * .30) * left * left) * saturate(left * 2.5) * smoothstep(1, .92, r);
                }
                else if (kind < 1.5)
                {
                    half open = smoothstep(0, .30, age), x = q.x / max(smoothstep(0, .12, age), .02), lens = saturate(1 - x * x), wide = lens * (.10 + .42 * open) * smoothstep(0, .25, left), y = abs(q.y + (n.r - .65) * .22 * lens), gap = smoothstep(wide * .8, wide * .35, y) * open, heat = left * left, ends = saturate(lens * 6);
                    c = (lerp(v.rgb, white, smoothstep(.55, .95, left)) * Bump(y - wide * .75, .10 + .10 * left) * saturate(lens * 3) * (.35 + heat) + lerp(half3(.9, .12, .01), white, heat * heat) * gap * heat * .9 + v.rgb * exp(-y * 5) * lens * heat * .22) * ends; cover = gap * .55 * left * ends * v.a;
                }
                else
                {
                    half sides = max(k.w, 3), flat = .68 * cos(3.1416 / sides), t = a * 24 + age * 3 + 48, f = frac(t) - .5, s = step(r, .665); float cell = floor((float)t) * .618, h = cell - floor(cell); half tick = (r > .735 && r < .845 && h > .22) ? max(Fine(f, .055), Fine(f - (h - .5) * (r - .74) * 6, .055)) : 0;
                    half2 star = cos((frac(float2(a - age * .35, a + age * .35) * sides + float2(4, 4.5)) - .5) * 6.283 / sides) * r - flat;
                    half3 crisp = lerp(v.rgb, most * half3(1, 1, 1), .62); c = (crisp * (Fine(r - .945, .011) * 1.25 + Fine(r - .895, .005) * .7 + Fine(r - .685, .007) + tick * .85) + v.rgb * (exp(-abs(r - .945) * 26) * .30 + exp(-abs(r - .685) * 30) * .12) + lerp(crisp, k.rgb, .35) * s * (Fine(star.x, .009) + Fine(star.y, .006) * .55) + k.rgb * exp(-r * 5) * .14) * smoothstep(0, .10, age) * smoothstep(0, .30, left);
                }
                return half4(Finish(c * v.a), saturate(cover));
            }
            #else
            half4 Look(float4 u, half4 v, half4 k)
            {
                float2 q = u.xy; float seed = u.w; half kind = u.z, fade = 1, a = 0, r = saturate(1 - dot(q, q)), age = saturate((frac(kind) - .01) * 1.0205), y = q.y * .5 + .5, x = q.x; half3 c = v.rgb * v.a, add = half3(0, 0, 0);
                half2 n = Grain(kind < 3 ? q * (.24 - .09 * age) + float2(seed, seed * 3.1 - age * .10) : q * .16 + float2(seed, seed * 2.7 - age * .22));
                if (kind < 2) { half s = r * r * r; c *= s * .35 + s * s * s * r * 2; }
                else if (kind < 3) { a = saturate(r * r * 1.4) * smoothstep(.40 + .16 * age, .95, n.r * .95 + r * .34) * v.a; c = v.rgb * (.65 + .35 * q.y + .4 * n.r); fade = a; }
                else if (kind < 4) { x /= .12 + .88 * y; half across = saturate(1 - x * x); c *= across * across * y * y * smoothstep(1, .86, q.y) * 1.7; }
                else if (kind < 5)
                {
                    half m = Grain(float2(q.x * .46, q.y * .24) + float2(seed * 1.9 + (n.r - .5) * .25, -age * .55)).g, e = Grain(float2(q.x * 1.15 + (m - .5) * .3, q.y * .45 - age * .9) + seed * 5.3).g, temper = saturate(v.g / max(v.r, .01)), d = r * 1.25 + (n.r - .65) * 1.5 + (m - .46) * 1.3 + (e - .46) * .7 - .34 - age * .60;
                    half body = smoothstep(.02, .24, d) * smoothstep(0, .25, r), heat = saturate(d * .90 - age * .62 + (temper - .45) * 1.0), soot = smoothstep(-.42, .10, d) * (1 - body) * r * (.25 + age) * .55 * v.a;
                    c = (half3(.055, .012, .006) + half3(.62, .115, .012) * smoothstep(.04, .34, heat) + half3(.85, .43, .05) * smoothstep(.30, .66, heat) + half3(.80, .90, .42) * smoothstep(.62, .98, heat)) * Most(v.rgb); fade = body * lerp(.50, .88, heat) * v.a; add = half3(.026, .015, .011) * soot; a = fade + soot * (1 - fade);
                }
                else if (kind < 6) { x /= .25 + .75 * y; half d = saturate(1 - x * x) * smoothstep(1, .8, q.y) * smoothstep(0, .3, y), rim = d * (1 - d) * 4; fade = smoothstep(0, .25, d) * v.a; c = v.rgb * (.45 + rim * .8) + smoothstep(.35, .05, length(float2(x + .3, (q.y - .55) * 1.4))) * 1.6; a = fade * .55; }
                else if (kind < 7) { half edge = .92 - abs(q.x) * (1.05 + .35 * q.y) - abs(q.y) * (.45 + .4 * frac(seed * 7)); a = fade = smoothstep(0, .06, edge); c = v.rgb * ((q.x + q.y * (frac(seed * 13) - .5) * .8 > 0 ? 1.15 : .62) + smoothstep(.12, .02, edge) * .7); }
                else if (kind < 8) { half glow = saturate(1 - abs(q.x)); c = half3(1.7, 1.9, 2.2) * smoothstep(.16, .04, abs(q.x)) * v.a + c * glow * glow * glow * .8; }
                else if (kind < 9) { half star = saturate(1 - abs(q.x * q.y) * 34 - dot(q, q) * .9); c = c * (Sqr(star * star) * star * r * (.35 + n.r)) + Most(c) * half3(1, .97, .9) * smoothstep(.86, 1, r); }
                else { half hot = saturate(1.15 - age * 1.7 + (r - .5) * .35); a = fade = smoothstep(0, .18, r) * v.a * saturate((1 - age) * 5); c = half3(.030, .022, .020) + v.rgb * (hot * hot * .55) + half3(1.4, 1.2, .8) * smoothstep(.80, 1.1, hot); }
                return half4(Finish(c) * fade + add, a);
            }
            #endif
            half4 frag(V i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return Look(i.q, i.c, i.k); }
            ENDHLSL
        }
    }
}
