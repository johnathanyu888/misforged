Shader "Misforged/Spell"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Kind ("Fire, flow, rock, spark", Vector) = (1,0,0,0) _Trait ("Gas, wet, ice, crust", Vector) = (0,0,0,0) _Drift ("Which way it streams", Vector) = (0,1,0,0) _Core ("Heart", Color) = (1,.8,.3,1) _Edge ("Edge", Color) = (1,.2,.02,1) _Seed ("Seed", Float) = 0 _Gone ("Fading", Range(0,1)) = 0 _Wild ("Lumpiness", Range(0,1)) = .4 _Shell ("1 outer flames, -1 crystals", Range(-1,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" } Cull Off AlphaToMask On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #define MF_LUCID
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Kind, _Trait, _Drift, _Core, _Edge; float _Seed; half _Gone, _Wild, _Shell; CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; half3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half3 n : TEXCOORD0; float3 ws : TEXCOORD1; float3 os : TEXCOORD2; half3 d : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float t = _Time.y; float3 q = i.p.xyz * 2, d = normalize(TransformWorldToObjectDir(_Drift.xyz, false) + float3(0, 1e-4, 0));
                float rise = Lumps(q * 2.2 - d * t * 2.4 + _Seed), swim = Lumps(q * 1.5 + float3(t * .8, _Seed, t * .6)), rock = floor(Lumps(q * 2.3 + _Seed) * 5) / 5, buzz = Lumps(q * 3 + float3(0, t * 3, _Seed));
                half h = dot(_Kind, half4(rise, swim, rock, buzz)), back = saturate(dot(q, d) + .15), spike = Lumps(q * 3.4 + _Seed);
                float3 p = i.p.xyz * (1 + (h - .45) * _Wild * (1 - .55 * _Trait.y) + _Trait.z * (spike * spike - .22) * .9);
                p += d * back * back * (_Kind.x * (.18 + rise * .75) + _Trait.y * .22 + _Trait.x * swim * .35) * .8;
                if (_Shell < -.5) p = i.p.xyz; if (_Shell == 0) p = i.p.xyz * 1.28 + d * back * .62 * _Kind.x; o.ws = TransformObjectToWorld(p); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.os = _Shell == 0 ? p * 2 : q; o.d = d; return o;
            }
            half3 Tex(float2 u) { return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, u).rgb; }
            half4 Look(float3 q, half3 n, half3 v, half3 d, half front, half w)
            {
                float t = _Time.y; half face = saturate(abs(dot(n, v))), rim = Sqr(1 - face), back = saturate(dot(q, d) * .5 + .5), along = dot(q, d); float3 g = q - d * along * .55; float2 u = float2(g.x * .8 + g.z * .6, g.y + g.z * .35 - g.x * .3), run = float2(dot(d, float3(.8, -.3, .35)), dot(d, float3(0, 1, .6))) * t;
                half3 x = Tex(u * .21 - run * .26 + _Seed * .17), y = Tex(u.yx * float2(-.47, .47) - run.yx * float2(-.62, .62) + (x.g - .46) * .22 + _Seed * .31), z = Tex(float2(q.x + q.z * .7, q.y - q.z * .5) * .24 + _Seed * .23);
                half a = saturate((x.g - .46) * 1.2 + .5), b = saturate((y.g - .46) * 1.3 + .5), e = saturate((z.g - .46) * 1.3 + .5); half3 c = half3(0, 0, 0); half cover = 0;

                half flame = a * .60 + b * .40, heat = saturate((flame - .50) * 2.5 + face * .55 - back * .50 + .16 + (1 - front) * .12);
                half3 fire = _Edge.rgb * half3(.10, .05, .04) + _Edge.rgb * half3(1.3, .75, .6) * smoothstep(.12, .48, heat) + _Core.rgb * 1.7 * smoothstep(.55, 1, heat);
                c += fire * _Kind.x; cover += _Kind.x * smoothstep(.30, .46, flame + face * .42 - back * .34);

                half swirl = abs(frac(a * 2.2 + e * 1.1 + along * .4 - t * .35) * 2 - 1), wisp = smoothstep(.38, .95, swirl * .62 + b * .55);
                half3 facet = normalize(lerp(n + (half3(a, b, e) - .5) * 1.1, floor(n * 2.2 + (e - .5) * 1.4 + .5) + half3(.13, .21, .17), _Trait.z)), sky = SkyBase(refract(-v, facet, .75), w); half shine = saturate(dot(normalize(MOON + v), facet)); shine *= shine; shine *= shine; shine *= shine; shine *= shine * shine;
                half3 gas = lerp(_Edge.rgb, _Core.rgb, saturate(wisp * .8 + rim * .3)) * (.40 + .85 * wisp + .25 * saturate(n.y)), water = sky * (_Core.rgb * .95 + .05) + _Edge.rgb * (.20 + .4 * back) + _Core.rgb * (smoothstep(.13, .02, abs(a - .5)) * .28 + Sqr(1 - saturate(abs(dot(facet, v)))) * .60) + shine * half3(2.6, 2.8, 3);
                half3 flow = lerp(lerp(_Edge.rgb * .8 + _Core.rgb * (rim + a * .2), gas, _Trait.x), water, _Trait.y); c += flow * _Kind.y; cover += _Kind.y * lerp(1, saturate(wisp * 1.25 + .05 - rim * .5), _Trait.x);

                half lit = .22 + .95 * saturate(dot(facet, MOON) * .6 + .4), crack = smoothstep(.060, .008, abs(e - .5)), ember = .75 + .25 * sin(t * 2.4 + q.y * 3);
                half3 stone = _Edge.rgb * lit * (.35 + .9 * z.r * b) * (1 - .6 * crack) + _Core.rgb * (crack * lerp(.10, 2.6 * ember, _Trait.w) + _Trait.w * smoothstep(.62, .40, e) * .14 * ember), ice = sky * (_Core.rgb * .75 + .05) + _Edge.rgb * lit * lit * .45 + _Core.rgb * (rim * .8 + crack * .45) + shine * 2.2;
                c += lerp(stone, ice, _Trait.z) * _Kind.z; cover += _Kind.z;

                half arc = smoothstep(.055, .006, abs(x.g - .46)), thread = smoothstep(.040, .004, abs(y.g - .46)), star = _Kind.x * _Kind.w;
                c += (_Edge.rgb * (.30 + rim * 1.6) + (_Core.rgb * 2.6 + _Edge.rgb) * arc + (_Core.rgb + _Edge.rgb) * thread * .9) * _Kind.w; cover += _Kind.w * saturate(.12 + arc * 1.2 + thread * .7 + rim * .4 + (1 - front) * .2);
                half heart = face * face * face; if (_Shell == 0) c += (_Core.rgb + .35) * heart * heart * (_Kind.x * 1.5 + _Kind.w * 1.3) * (.8 + .2 * sin(t * 11 + _Seed));
                if (_Shell > .5) { half m1 = Tex(u * .52 - run * .55 + _Seed * .13).g, m2 = Tex(u.yx * float2(-1.1, 1.1) - run.yx * float2(-1.05, 1.05) + _Seed * .29).g, zap = 1 - saturate(abs(m1 - .46) * 13); half lick = lerp((m1 * .58 + m2 * .42 - .46) * 1.7 + .47 + rim * .14 - .12 * back, .30 + .60 * zap, saturate(_Kind.w * 1.5)) - .07 * _Kind.z; c = lerp(_Edge.rgb * .05, lerp(_Edge.rgb * 1.5, _Core.rgb * 2.1 + .1, smoothstep(.66 + .12 * _Kind.z, .84 + .16 * _Kind.z, lick)), smoothstep(.55, .63, lick)); cover = smoothstep(.50, .55, lick); star = 0; }
                clip(z.r * .8 + .2 - _Gone * 1.05); return half4(c * (1 + star * 3 * (.2 + face)), saturate(cover + star));
            }
            half N(float3 q) { return SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, q.xy * .29 + q.z * float2(.21, .13) + _Seed * .137, 0).g * .55 + SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, q.zy * .33 + q.x * float2(.11, -.19) + .37, 0).g * .45 - .46; }
            void Over(inout half4 sum, half3 c, half a) { a = saturate(a) * (1 - sum.a); sum.rgb += c * a; sum.a += a; }
            half4 Volume(float3 q, float3 ray, float3 d, float grain, half w)
            {
                float t = _Time.y; float3 e1 = normalize(cross(d, float3(.31, .17, .93))), e2 = cross(d, e1); half4 sum = 0; const int many = 15; float pace = 2.9 / many; q += ray * pace * grain * .7; half gas = saturate(_Trait.x), puff = step(1.5, _Trait.x);
                half fire = _Kind.x, wet = step(.6, _Trait.y), spin = _Kind.y * gas * (1 - puff) * (1 - wet), steam = _Kind.y * puff;
                for (int i = 0; i < many; i++, q += ray * pace)
                {
                    float h = dot(q, d), r = length(q - d * h), all = length(q); if (all > 2.4 || sum.a > .97) continue;
                    if (fire > .05)
                    {
                        float u = saturate((h + .82) / 2.30), wide = 1.62 * pow(u + .002, .42) * pow(1 - u, .92) * .80; half n = N(q * 1.25 - d * t * 2.1), m = N(q * 2.9 - d * t * 3.6 + 3.1); half dens = wide - r + n * (.45 + 1.7 * u) + m * (.25 + .7 * u), heat = saturate(dens * 1.75 + (.30 - u) * .55 + m * .7);
                        half3 c = lerp(_Edge.rgb * half3(.95, .16, .10), _Edge.rgb * 1.9, smoothstep(.05, .38, heat)); c = lerp(c, _Core.rgb * half3(3.0, 2.9, 2.2), smoothstep(.40, .92, heat)); c = lerp(c, half3(.75, .22, 1.9), saturate(.20 - u) * 3.2 * (1 - heat)); Over(sum, c, smoothstep(0, .15, dens) * .62 * fire * 1.6);
                    }
                    if (spin > .05)
                    {
                        float u = saturate((h + .95) / 1.9), a = atan2(dot(q, e2), dot(q, e1)) * .159155, wide = .16 + .66 * u * u + .05 * sin(h * 5 + t * 3); half n = N(float3(a * 3 - t * .9, h * 2.2, r * 2)); float turn = frac(a * 2 + h * 1.15 - t * 1.6 + r * .5); half band = smoothstep(.30, .50, turn) * smoothstep(.98, .62, turn), sheet = exp(-Sqr((r - wide * (.85 + n * .9)) * 7.5)), inner = exp(-Sqr((r - wide * .42) * 9)) * .6;
                        half dens = (sheet * band + inner * smoothstep(.5, .7, frac(turn + .37)) * .8) * smoothstep(0, .12, u) * smoothstep(1, .82, u) * (1 + n * 2.2); half3 c = lerp(_Edge.rgb * .85, _Core.rgb * 1.7, saturate(smoothstep(.62, .94, turn) + n + .15)); Over(sum, c, dens * .95 * spin * 1.4);
                    }
                    if (steam > .05) { half n = Lumps(q * 2.1 - d * t * .8 + _Seed) - .5, m = N(q * 1.6 - d * t * .5 + 5); half dens = .82 - all + n * 1.15 + m * .8; half3 c = lerp(_Edge.rgb * .55, _Core.rgb * 1.35, saturate(.42 + h * .50 + n * 1.3)); Over(sum, c, smoothstep(0, .30, dens) * .40 * steam); }
                }
                return sum;
            }
            half4 Plasma(float3 q, float3 ray, half4 back, half much)
            {
                float t = _Time.y, b = dot(q, ray), cc = dot(q, q); half4 sum = 0; float near = sqrt(max(0, cc - b * b)); half beat = .85 + .15 * sin(t * 31 + _Seed) * sin(t * 13);
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float size = k == 0 || k == 3 ? 1.0 : .62, det = b * b - cc + size * size; if (det < 0) continue; float at = k < 2 ? -b - sqrt(det) : -b + sqrt(det); float3 p = q + ray * at; float tick = floor(t * 9 + k * .4); half wander = N(p * 1.4 + tick * .31) * .55, n = Lumps(p * 1.9 + wander + float3(tick * .43, t * .6, k * 3.1) + _Seed) - .5, m = Lumps(p * 3.1 - wander + float3(t * .8, k * 5.3, tick * .57)) - .5;
                    half arc = smoothstep(.030, .010, abs(n)), thin = smoothstep(.020, .005, abs(m)) * .55, halo = smoothstep(.14, 0, abs(n)) * .30, fade = k < 2 ? 1 : .55; Over(sum, _Core.rgb * 3.6 * (arc + thin) + _Edge.rgb * (3.2 * halo + 1.2 * arc), (arc + thin + halo) * fade * much);
                }
                half heart = exp(-near * near * 9) * beat, glow = exp(-near * near * 1.3) * .30; Over(sum, _Core.rgb * 3.4 + _Edge.rgb * .6, heart * 1.3 * much); Over(sum, _Edge.rgb * 1.3, glow * much); sum.rgb += back.rgb * (1 - sum.a); sum.a += back.a * (1 - sum.a); return sum;
            }
            float Skin(float3 q) { float t = _Time.y; return length(q) - .80 - .055 * sin(q.x * 4.2 + t * 2.3 + _Seed) - .050 * sin(q.y * 5.1 - t * 2.9 + q.z * 2.7) - .030 * sin(q.z * 8.3 + t * 3.7 + q.x * 5); }
            half4 Orb(float3 q, float3 ray, float3 toWs, half w)
            {
                float at = 0; [unroll] for (int i = 0; i < 9; i++) { float s = Skin(q + ray * at); at += s * .85; } float3 p = q + ray * at; float off = Skin(p); if (off > .05 || at > 3) return 0; float2 e = float2(.03, 0); float3 n = normalize(float3(Skin(p + e.xyy), Skin(p + e.yxy), Skin(p + e.yyx)) - off); float t = _Time.y;
                half nv = saturate(-dot(n, ray)), rim = Sqr(1 - nv); float3 in_ = refract(ray, n, .75), deep = p + in_ * .7; half a = N(deep * 1.5 + float3(0, -t * .5, t * .3)), b = N(p * 1.3 - float3(t * .35, t * .2, 0) + 7), lace = smoothstep(.050, .006, abs(a)) * .8 + smoothstep(.030, .003, abs(b)) * .9; float3 nw = normalize(TransformObjectToWorldNormal(n)), vw = normalize(toWs);
                half3 sky = SkyBase(refract(-vw, nw, .75), w), mirror = SkyBase(reflect(-vw, nw), w); half shine = pow(saturate(dot(normalize(MOON + vw), nw)), 90), glow = saturate(dot(nw, half3(0, 1, 0)) * .5 + .5);
                half3 c = _Edge.rgb * (.35 + .9 * (1 - nv) + .5 * saturate(a * 3 + .5)) + sky * _Core.rgb * 1.2 + _Core.rgb * lace * (.35 + .9 * nv) + mirror * rim * 2 + _Core.rgb * rim * (.65 + .7 * glow) + shine * half3(4, 4.4, 5) + _Core.rgb * .30 * exp(-Sqr(length(deep) * 1.6)); return half4(c, 1);
            }
            half4 frag(V i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); if (_Shell == 0 && _Kind.z < .5)
                {
                    if (!IS_FRONT_VFACE(side, true, false)) discard; float3 eye = TransformWorldToObject(_WorldSpaceCameraPos) * 2, ray = normalize(i.os - eye); half4 o; if (_Trait.y > .6) o = Orb(i.os, ray, _WorldSpaceCameraPos - i.ws, _MfWake.x); else o = Volume(i.os, ray, normalize(i.d), frac(52.98 * frac(dot(i.p.xy, float2(.0671, .00584)))), _MfWake.x); if (_Kind.w > .05) o = Plasma(i.os, ray, o, saturate(_Kind.w * 1.6));
                    if (_Gone > 0) { half left = N(i.os * 2.1 + _Time.y * .2) + .5 - _Gone; o.a *= smoothstep(0, .12, left); } clip(o.a - .04); return half4(Finish(o.rgb / max(o.a, .001)), o.a);
                }
                 half3 v = normalize(_WorldSpaceCameraPos - i.ws), n = normalize(i.n); n = dot(n, v) < 0 ? -n : n; half4 c = Look(i.os, n, v, normalize(i.d), IS_FRONT_VFACE(side, 1, 0), _MfWake.x); clip(c.a - .08); return half4(Finish(c.rgb), c.a);
            }
            ENDHLSL
        }
    }
}
