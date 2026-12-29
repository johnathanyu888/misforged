Shader "Misforged/Hero"
{
    Properties { _Color ("Color, A smoothness", 2D) = "gray" {} _Detail ("RG relief, B crevices, A metal", 2D) = "bump" {} _Bump ("Relief", Range(0,3)) = 1 _Power ("Glow", Range(0,8)) = 2 _Stone ("Carved from stone", Range(0,1)) = 0 _Rock ("Rock", 2D) = "gray" {} _Cast ("Metal it is made of", Color) = (1,1,1,0) _Moon ("Glowing moonwood", Range(0,1)) = 0 _Burn ("Burned away", Range(0,1)) = 0 _Frost ("Frozen", Range(0,1)) = 0 _Flash ("Just hit", Range(0,1)) = 0 _Fire ("On fire", Range(0,1)) = 0 _Ail ("Element it suffers from", Color) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" } Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_Color); SAMPLER(sampler_Color); TEXTURE2D(_Detail); TEXTURE2D(_Rock); SAMPLER(sampler_Detail);
            CBUFFER_START(UnityPerMaterial) half4 _Ail, _Cast; half _Bump, _Power, _Stone, _Burn, _Frost, _Fire, _Flash, _Moon; CBUFFER_END
            static const float3 FORGE = float3(10, 1.7, 0); float4 _Hot, _HotLine;
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 t : TANGENT; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; half3 n : TEXCOORD1; half4 t : TEXCOORD2; float3 ws : TEXCOORD3; half4 fog : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.uv = float4(i.uv, 0, 0);
                o.c = i.c; o.n = TransformObjectToWorldNormal(i.n); o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.fog = Fog(o.ws, _MfWake.x); return o;
            }
            float Shine(float3 n, float3 v, float3 l, float a2, float k)
            {
                float3 h = normalize(l + v); float nh = saturate(dot(n, h)), lh = saturate(dot(l, h)), d = nh * nh * (a2 - 1) + 1.00001;
                return min(a2 / (d * d * max(0.1, lh * lh) * k), 20) * saturate(dot(n, l));
            }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 ng = normalize(i.n) * (face ? 1 : -1), bend = ddx(ng), bow = ddy(ng); half grainy = min(dot(bend, bend) + dot(bow, bow), 0.36) * 0.5;
                half keep = 1; half3 ember = 0; if (_Burn > 0) ember = Burn(i.ws, _Burn, keep); half4 tex = SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uv.xy), d = SAMPLE_TEXTURE2D(_Detail, sampler_Color, i.uv.xy);
                float2 b = (d.rg * 2 - 1) * _Bump; float3 n = normalize(ng * sqrt(saturate(1.02 - dot(b, b) * 0.5)) + i.t.xyz * b.x + cross(normalize(i.n), i.t.xyz) * i.t.w * b.y);
                float3 v = normalize(_WorldSpaceCameraPos - i.ws), r = reflect(-v, n); half metal = d.a, w = _MfWake.x, ao = lerp(0.28, 1, d.b); if (i.c.a < 0.02) ao *= i.c.r;
                half3 alb = lerp(dot(tex.rgb, half3(0.3, 0.6, 0.1)), tex.rgb, 0.96); half gl = tex.a; half made = _Cast.a * metal; alb = lerp(alb, dot(alb, half3(0.33, 0.34, 0.33)) * _Cast.rgb * 1.6, made); if (_Moon > 0.5) alb = lerp(alb, half3(0.40, 0.58, 0.95) * (0.65 + 1.2 * dot(alb, half3(0.33, 0.34, 0.33))), saturate(i.c.a * 2));
                half ice = 0; if (_Frost > 0) { half f1 = Lumps(i.ws * 9), f2 = Lumps(i.ws * 34); ice = smoothstep(1.05 - _Frost * 1.1, 1.25 - _Frost * 1.1, f1 * .7 + f2 * .3 + ng.y * .15); alb = lerp(alb, half3(.42, .66, .86) * (.6 + .7 * f2), ice * .85); gl = lerp(gl, .62 + .3 * f1, ice); metal *= 1 - ice; }
                half3 bowl = 0; float3 fireDir = 0; half fires = 0;
                [unroll] for (int k = 0; k < 2; k++) { float3 e = float3(k ? 4.14 : -4.14, 1.75, 6.13) - i.ws; float ed = dot(e, e); e /= sqrt(ed); half a = _MfWake.w * Flicker(3 + k) * 1.5 / (1 + ed * 0.35); bowl += a * saturate(dot(n, e) * 0.85 + 0.15); fires += a; fireDir += e * a; }
                if (_Stone > 0.5)
                {
                    float2 q = abs(ng.x) > abs(ng.z) ? i.ws.zy : i.ws.xy; half3 rock = SAMPLE_TEXTURE2D(_Rock, sampler_Color, q * 0.9).rgb; half grain = dot(rock, 0.333), streak = SAMPLE_TEXTURE2D(_Rock, sampler_Color, q * float2(0.45, 0.11) + 0.3).g, speck = SAMPLE_TEXTURE2D(_Rock, sampler_Color, q * 3.7).g;
                    alb = half3(0.180, 0.245, 0.315) * lerp(0.55, 1.25, saturate(grain * 2.4)) * lerp(0.62, 1.18, saturate(speck * 2.6)) * lerp(0.78, 1.05, saturate(streak * 2.8)); alb = lerp(alb * half3(0.36, 0.33, 0.30), alb, smoothstep(0.10, 0.75, ao * lerp(1, i.c.r, 0.5))); half moss = smoothstep(0.62, 0.95, n.y * 0.8 + grain * 0.7) * 0.75; alb = lerp(alb, half3(0.075, 0.105, 0.035) * (0.5 + 2 * grain), moss); gl = 0.10; metal = 0;
                }
                half live = 1 - _Stone, dull = 1 - metal, fuzz = dull * live * (1 - smoothstep(0.09, 0.20, gl)), flesh = dull * live * smoothstep(0.12, 0.26, gl) * (1 - smoothstep(0.60, 0.80, gl));
                float3 ho = _Hot.xyz - i.ws; ho -= _HotLine.xyz * clamp(dot(ho, _HotLine.xyz) / max(dot(_HotLine.xyz, _HotLine.xyz), .0001), -1, 1); float hd = dot(ho, ho); bowl += _Hot.w * 1.1 / (1 + hd * 45) * saturate(dot(n, ho / sqrt(hd + .0001)) * .8 + .2); float3 f = FORGE - i.ws; float fd = dot(f, f); f /= sqrt(fd); half fire = _MfWake.w * Flicker(1) * (1.6 / (1 + fd * 0.10));
                half high = saturate(i.ws.y * 0.95 + 0.05), feet = lerp(lerp(0.34, 1, high * (2 - high)), 1, _Stone), under = saturate(0.5 - 0.5 * n.y);
                half3 moonC = C_MOON * (1 - w * 0.75), sunC = C_SUN * w, amb = lerp(C_AMB * 1.5, C_DAY, w) * (0.68 + 0.46 * n.y) * lerp(1, feet, 0.4 + 0.6 * under), warm = C_FIRE * (fires * 0.09 * under * (1.2 - 0.6 * high) + 0.04);
                half3 soak = alb * flesh * 0.65; half lm = dot(n, MOON), ls = dot(n, SUN), lf = dot(n, f), nv = saturate(dot(n, v)), away = 1 - nv;
                half3 c = (saturate((lm + soak) / (1 + soak)) * moonC + saturate((ls + soak) / (1 + soak)) * sunC) * 0.85 + amb + (saturate((lf + soak) / (1 + soak)) * fire + bowl) * C_FIRE + warm + CastLight(i.ws, n) + live * nv * lerp(half3(0.30, 0.36, 0.52), half3(0.34, 0.27, 0.22), w) * (0.35 + 0.65 * high);
                c *= alb * ao * (1 - metal * 0.92) * lerp(lerp(half3(0.62, 0.50, 0.52), 1, ao), 1, metal);
                c += alb * fuzz * ao * feet * (away * away * away * (amb * 1.8 + moonC * 0.22 * saturate(lm + 0.4) + sunC * 0.20 * saturate(ls + 0.4) + bowl * C_FIRE * 0.35) + saturate(-lm) * pow(saturate(dot(-v, MOON)), 3) * moonC * 0.5);
                float rough = max(1 - gl, 0.16), a2 = saturate(rough * rough * rough * rough + grainy), sk = sqrt(a2) * 4 + 2; half fr = away * away * away * away * away;
                half3 f0 = lerp(half3(0.045, 0.045, 0.045) * (1 - 0.6 * fuzz) + ice * 0.03, saturate(alb * 1.9 + 0.02), metal), fz = f0 + max(gl - f0, 0) * fr;
                half blurry = lerp(0.75, 0.16, gl), open = smoothstep(0.30 - blurry, 0.30 + blurry, r.y), hide = ao * lerp(1, feet, 0.8);
                c += fz * lerp(0.10, 1, gl) * (SkyBase(float3(r.x, abs(r.y), r.z), w) * lerp(1.6 * saturate(0.55 + r.y), 0.14 + 2.5 * open, metal) + C_FIRE * (_MfWake.w * 0.035 + fires * 0.10) * saturate(0.7 - r.y)) * hide;
                half nf = length(fireDir); float3 glint = Shine(n, v, MOON, a2, sk) * moonC + Shine(n, v, SUN, a2, sk) * sunC + Shine(n, v, f, a2, sk) * fire * C_FIRE;
                if (nf > 0.01) { float s2 = saturate(a2 + 0.03); glint += Shine(n, v, fireDir / nf, s2, sqrt(s2) * 4 + 2) * min(nf, 1.5) * C_FIRE; }
                { float3 cl = _MfCast[0].xyz - i.ws; float cd = dot(cl, cl); glint += Shine(n, v, cl / sqrt(cd + 0.0004), a2, sk) * _MfCastC[0].rgb * (_MfCast[0].w / (1 + cd * _MfCastC[0].a)); }
                c += f0 * glint * hide * lerp(0.30, 0.55, metal);
                c *= lerp(feet, 1, 0.35);
                half edge = smoothstep(0.52, 0.94, away) * live * ao * feet, moonlit = saturate(lm * 0.65 + 0.42);
                c += edge * (half3(0.30, 0.37, 0.56) * (1 - w) + half3(0.52, 0.32, 0.20) * w) * moonlit * (0.55 + 0.45 * flesh + 0.95 * metal) * (1 + 1.6 * Sqr(saturate(dot(-v, MOON_DISC))) * (1 - w)); c += edge * C_FIRE * bowl * (0.16 + 0.30 * metal);
                if (!face) c *= 0.38;
                half g = i.c.a; float flow = i.ws.y * 9 - _Time.y * 1.5 + sin(i.ws.x * 13 + _Time.y * 0.6) * 1.1; half beat = 0.80 + 0.26 * sin(flow) + 0.14 * sin(flow * 2.7 + i.ws.z * 11); half vein = 0.5; if (g > 0.02) vein = smoothstep(0.3, 0.75, Lumps((i.ws - v * 0.14) * 11)); half core = nv * nv * vein; half facet = 0.22 + 0.55 * saturate(dot(ng, half3(-0.3, 0.75, 0.55))) + 0.5 * pow(saturate(dot(ng, v)), 3);
                c = lerp(c, c * 0.22 + (alb * alb * alb * (0.35 + 1.3 * vein) + alb * core * core * 0.35) * _Power * (1 + _MfMood.x * 0.7) * g * g * facet * beat, saturate(g * 3));
                c += ice * half3(.10, .32, .55) * (away * away * 1.6 + .10 + .35 * saturate(-lm) * away);
                if (_Fire > 0) { half lick = Lumps(i.ws * float3(17, 11, 17) - float3(0, _Time.y * 2.6, 0)), hot = Lumps(i.ws * float3(5, 3, 5) - float3(0, _Time.y * 1.4, 7)), vein = 1 - smoothstep(0, .10, abs(lick - .5)), fl = saturate(vein * vein * smoothstep(.35, .70, hot) + away * away * away * .55); c = c * (1 - _Fire * .72) + lerp(half3(.7, .07, .01), half3(2.0, .62, .09), fl) * fl * _Fire; }
                if (_Ail.a > 0) { float3 w2 = i.ws * float3(13, 9, 13); half run = Lumps(w2 + float3(0, _Time.y * 1.6, 0)) * .7 + Lumps(w2 * 2.3 - float3(0, _Time.y * 2.6, 0)) * .3, line1 = 1 - smoothstep(0, .055, abs(run - .5)), pulse = .65 + .35 * sin(_Time.y * 4 - i.ws.y * 5); half part = smoothstep(.42, .72, Lumps(i.ws * float3(4, 3, 4) + float3(0, _Time.y * .9, 3))); c = c * (1 - _Ail.a * .25) + _Ail.rgb * (_Ail.a * (line1 * part * .42 * pulse + away * away * away * 1.05 + away * .12 + .03)); }
                c += _Flash * (half3(1.5, 0.34, 0.14) * away * away * away + alb * 0.35);
                c = c * keep + ember; c = lerp(c, i.fog.rgb, i.fog.a); return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
