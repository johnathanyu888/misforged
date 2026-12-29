Shader "Misforged/Blade"
{
    Properties { _Heat ("Heat", Range(0,1)) = 0 _Flat ("Lies on the slab", Range(0,1)) = 0 _Magic ("Element light", Color) = (0,0,0,0) _Older ("Element fading out", Color) = (0,0,0,0) _Glow ("Rune light", Color) = (0,0,0,0) _Burn ("Burned away", Range(0,1)) = 0 _Worn ("Cracked", Range(0,1)) = 0 _Folds ("Times dipped", Float) = 1 _Stone ("Knapped stone", Range(0,1)) = 0 _CoatA ("Painted 1", Vector) = (1,1,1,1) _CoatB ("Painted 2", Vector) = (1,1,1,1) _CoatC ("Painted 3", Vector) = (1,1,1,1) _CoatD ("Painted 4", Vector) = (1,1,1,1) _CoatY ("Where the blade starts, one over its length", Vector) = (0,1,0,0) _Quench ("Water line, way, soaked", Vector) = (9,1,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" } Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #define MF_VIVID
            #include "Misforged.hlsl"
            static const float3 FORGE = float3(10, 1.7, 0); static const half3 FIRELIT = half3(1.70, 1.42, 1.22);
            CBUFFER_START(UnityPerMaterial) float4 _Quench, _CoatY; half4 _CoatA, _CoatB, _CoatC, _CoatD, _Magic, _Older, _Glow; half _Heat, _Flat, _Burn, _Worn, _Folds, _Stone; CBUFFER_END
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; half3 n : TEXCOORD0; float3 ws : TEXCOORD1; float3 os : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.os = i.p.xyz; o.c = i.c; return o; }
            half3 Hot(half t)
            {
                half3 c = half3(0.20, 0.010, 0.002) * smoothstep(0.04, 0.25, t); c = lerp(c, half3(0.78, 0.055, 0.008), smoothstep(0.22, 0.50, t)); c = lerp(c, half3(1.45, 0.36, 0.030), smoothstep(0.46, 0.75, t)); return lerp(c, half3(2.1, 1.35, 0.52), smoothstep(0.74, 1.0, t));
            }
            half Streak(float3 along, float3 n, float3 v, float3 l) { float3 h = normalize(v + l); float a = dot(along, h), u = saturate(dot(n, h)); u *= u; return pow(saturate(1 - a * a), 160) * u * u * saturate(dot(n, l) * 4 + 0.2); }
            half Coat(float y)
            {
                float u = clamp((y - _CoatY.x) * _CoatY.y * 16 - 0.5, 0, 15); float4 k = float4(0, 1, 2, 3); return dot(_CoatA, saturate(1 - abs(u - k))) + dot(_CoatB, saturate(1 - abs(u - k - 4))) + dot(_CoatC, saturate(1 - abs(u - k - 8))) + dot(_CoatD, saturate(1 - abs(u - k - 12)));
            }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); if (_Flat > 0.5) clip(i.c.a - 0.045 - 0.025 * Lumps(i.os * 180)); half3 ember = _Burn > 0 ? Burn(i.ws, _Burn) : 0;
                float3 n = normalize(i.n) * (face ? 1 : -1), v = normalize(_WorldSpaceCameraPos - i.ws); float3 q = i.os; half w = _MfWake.x, thin = 1 - saturate(i.c.a * 5); float wet = q.y * _Quench.y - _Quench.x - (1 - _Quench.z) * 0.7; half heat = _Heat * (1 - smoothstep(-0.015, 0.045, wet)), solid = 1 - smoothstep(0.06, 0.32, heat);
                float a = Lumps(q * 62), b = Lumps(q * 62 + float3(0.35, 0, 0)), c0 = Lumps(q * 62 + float3(0, 0.35, 0)); n = normalize(n + solid * 0.16 * (1 - thin) * (float3(a - b, a - c0, 0)));
                float ridge = clamp(q.x / 0.026, -1.4, 1.4); n = normalize(n + TransformObjectToWorldDir(float3(1, 0, 0)) * (solid * (1 - _Flat) * (ridge * 0.42 + (abs(ridge) < 0.22 ? -ridge * 1.8 : 0))));
                half fold = 0.5 + 0.5 * sin((q.x * 260 + Lumps(q * float3(38, 9, 38)) * (6 + 3.5 * min(_Folds, 8)) + q.y * 14)); half3 tint = Lin2(i.c.rgb); tint.rg = min(tint.rg, tint.b * half2(1.04, 1.02)); half3 alb = tint * lerp(0.92, 1.18, fold * 0.6 + a * 0.4) * lerp(1, 1.35, thin);
                float3 r = reflect(-v, n), f = FORGE - i.ws; float fd = dot(f, f); f /= sqrt(fd); half fire = _MfWake.w * Flicker(1) * (1.6 / (1 + fd * 0.10)), fr = pow(1 - saturate(dot(n, v)), 5); half3 moonC = C_MOON * (1 - w * 0.75), sunC = C_SUN * w, f0 = saturate(alb * 0.95 + 0.03 + fr * 0.5);
                float3 near = normalize(i.ws * 1.6 + r * 2.2 - float3(0, 2.4, 0)) ; float sweep = near.y * 5.2 + near.x * 3.1 - near.z * 2.3 + (Lumps(q * float3(26, 5, 26)) - 0.5) * 1.6; half band = smoothstep(0.15, 0.95, 0.5 + 0.5 * sin(sweep)) * 0.75 + smoothstep(0.86, 1, 0.5 + 0.5 * sin(sweep * 1.7 + 1)) * 0.9, brush = 0.86 + 0.28 * Lumps(float3(q.x * 900, q.y * 22, q.z * 900));
                half open = smoothstep(-0.10, 0.62, r.y); half3 sky = SkyBase(float3(r.x, abs(r.y), r.z), w); sky = lerp(dot(sky, half3(0.33, 0.34, 0.33)).xxx, sky, 0.30); half3 cold = f0 * brush * (sky * (0.10 + 0.95 * open * open) + half3(0.50, 0.55, 0.66) * band * band * 0.80 * lerp(1, 1.4, w)) + alb * 0.12 * (saturate(dot(n, MOON)) * moonC + C_AMB + saturate(dot(n, f)) * fire * FIRELIT);
                float3 along = TransformObjectToWorldDir(_Flat > 0.5 ? float3(1, 0, 0) : float3(0, 1, 0)); half shine = Streak(along, n, v, MOON), warmth = Streak(along, n, v, f) * fire;
                cold += f0 * brush * (shine * 2.6 * moonC + Streak(along, n, v, SUN) * 1.8 * sunC + warmth * 2.2 * FIRELIT); cold += f0 * (pow(saturate(dot(r, MOON)), 140) * 3.0 * moonC + pow(saturate(dot(r, SUN)), 90) * 2.6 * sunC + pow(saturate(dot(r, f)), 70) * fire * C_FIRE * 1.5); [unroll] for (int k = 0; k < 2; k++) { float3 e = float3(k ? 4.14 : -4.14, 1.75, 6.13) - i.ws; half ed = dot(e, e); cold += f0 * pow(saturate(dot(r, e / sqrt(ed))), 40) * FIRELIT * _MfWake.w * 1.4 / (1 + ed * 0.3); }
                half bevel = smoothstep(0.46, 0.54, thin), lip = bevel * (1 - smoothstep(0.56, 0.72, thin)); cold += solid * ((thin * thin * 0.55 + lip * 0.75) * half3(0.26, 0.29, 0.35) * (0.4 + 0.6 * open) + bevel * (shine * 0.8 * moonC + warmth * 0.6 * FIRELIT));
                half chip = smoothstep(0.06, 0.0, abs(Lumps(q * float3(48, 30, 48)) - 0.5)) * smoothstep(0.35, 1, _Worn + 0.35 * Lumps(q * 14)) ; cold *= 1 - 0.85 * chip;
                if (_Stone > 0.5)
                {
                    float3 fx = ddx(i.ws), fy = ddy(i.ws), flat_ = normalize(cross(fy, fx)); flat_ *= dot(flat_, v) < 0 ? -1 : 1; float cell = Lumps(q * 34), facet = Lumps(q * float3(95, 60, 95)); float3 m = normalize(lerp(n, flat_, 0.55) + 0.55 * float3(cell - 0.5, 0, facet - 0.5)); half grain = Lumps(q * 420), band2 = Lumps(q * float3(22, 6, 22)); half3 rock = lerp(half3(0.105, 0.110, 0.125), half3(0.30, 0.295, 0.28), band2 * 0.55 + thin * 0.55) * (0.72 + 0.5 * grain); float3 h2 = normalize(f + v);
                    cold = rock * (saturate(dot(m, MOON)) * moonC * 1.1 + saturate(dot(m, SUN)) * sunC + C_AMB * 1.6 + saturate(dot(m, f)) * fire * C_FIRE * 0.9) + pow(saturate(dot(m, h2)), 22) * fire * 0.20 * FIRELIT + pow(saturate(dot(m, normalize(MOON + v))), 26) * 0.14 * moonC;
                }
                float t = _Time.y; half crust = Lumps(q * 34) * 0.6 + Lumps(q * 95) * 0.4, crack = smoothstep(0.11, 0.015, abs(crust - 0.5)), core = saturate(i.c.a * 3.2), chill = 1 - smoothstep(0.80, 1.0, heat);
                half scale = smoothstep(0, 0.14, heat), temper = smoothstep(0, 0.06, heat) * (1 - smoothstep(0.14, 0.36, heat)); cold = cold * lerp(half3(1, 1, 1), half3(0.20, 0.20, 0.22), scale) + temper * thin * half3(0.012, 0.035, 0.070);
                half warm = heat + 0.06 * core - (1 - core) * lerp(0.03, 0.24, chill) - (1 - crack) * (0.25 + crust) * lerp(0.03, 0.27, chill) + crack * core * chill * 0.05;
                half facing = saturate(dot(n, v)); half3 hot = (Hot(saturate(warm)) * (0.84 + 0.24 * facing) + pow(1 - facing, 2) * half3(0.55, 0.12, 0.02) * heat * heat) * smoothstep(0, 0.08, heat);
                half3 c = cold + hot;
                half run = Lumps(float3(q.x * 40, q.y * 16 - t * 2.6, q.z * 40)) , vein = smoothstep(0.17, 0, abs(run - 0.5)); if (_Older.a > 0) { half go = smoothstep(0.15, 0.55, _Older.a * 1.25 + (run - 0.5) * 0.6 - 0.25), lip3 = go * (1 - go) * 4; c += _Older.rgb * (go * (vein * 1.5 + thin * 1.2 + 0.16) * _Older.a + lip3 * 0.9); } half spread = _Magic.a > 0 ? smoothstep(0.30, 0.62, Coat(q.y) + (run - 0.5) * 0.45) : 0, lip2 = spread * (1 - spread) * 4; half pulse = 0.90 + 0.10 * sin(t * 5 - q.y * 7), inner = saturate(1 - thin * 1.3); half3 pale = lerp(_Magic.rgb, half3(1, 1, 1), 0.74); c = lerp(c, pale * (1.05 + 0.35 * vein), spread * _Magic.a * (0.42 + 0.46 * inner) * pulse); c += _Magic.rgb * _Magic.a * (spread * (vein * 0.35 + thin * 1.3 + fr * 0.6) + lip2 * 1.2) * pulse;
                return half4(Finish(c + ember), 1);
            }
            ENDHLSL
        }
    }
}
