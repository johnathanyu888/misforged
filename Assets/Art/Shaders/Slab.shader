Shader "Misforged/Slab"
{
    Properties { _Color ("Color, A smoothness", 2D) = "gray" {} _Detail ("RG relief, B crevices, A metal", 2D) = "bump" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_Color); SAMPLER(sampler_Color); TEXTURE2D(_Detail);
            float4 _Hot, _HotLine; static const float3 FORGE = float3(10, 1.7, 0);
            struct A { float4 p : POSITION; half3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half3 n : TEXCOORD1; float3 ws : TEXCOORD2; float3 os : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.n); o.os = i.p.xyz; return o; }
            float3 Dents(float2 q)
            {
                float2 c = floor(q), f = frac(q) - 0.5; float3 s = 0;
                [unroll] for (int x = -1; x <= 1; x++) [unroll] for (int y = -1; y <= 1; y++) { float2 o = float2(x, y); float h = Hash3(float3(c + o, 1)), k = Hash3(float3(c + o, 7)); float2 d = f - o - (float2(h, k) - 0.5) * 0.7; float r = 0.42 + 0.35 * k, m = saturate(1 - dot(d, d) / (r * r)); s += float3(d * m * 2.2, m * m); }
                return s;
            }
            float Scratch(float2 q, float seed)
            {
                float2 c = floor(q), f = frac(q) - 0.5; float s = 0;
                [unroll] for (int x = -1; x <= 1; x++) [unroll] for (int y = -1; y <= 1; y++) { float2 o = float2(x, y); float h = Hash3(float3(c + o, seed)), k = Hash3(float3(c + o, seed + 4)); if (h < 0.45) continue; float a = k * 6.283, l = 0.25 + 0.65 * frac(h * 7.7); float2 d = f - o - (float2(frac(h * 31), frac(k * 17)) - 0.5) * 0.8, w = float2(cos(a), sin(a)); float along = dot(d, w), off = abs(dot(d, float2(-w.y, w.x)) + along * along * 0.12); s = max(s, smoothstep(0.022, 0.0, off) * smoothstep(l, l * 0.4, abs(along)) * (0.35 + 0.65 * frac(h * 13))); }
                return s;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half4 tex = SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uv), d = SAMPLE_TEXTURE2D(_Detail, sampler_Color, i.uv); float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); half w = _MfWake.x, iron = smoothstep(0.3, 0.7, d.a), up = smoothstep(0.7, 0.95, n.y);
                float2 q = i.os.xz; float near = saturate(1.6 - length(_WorldSpaceCameraPos - i.ws) * 0.35); float3 dent = Dents(q * 21) * 0.75 + Dents(q * 47 + 9) * 0.35; float3 tx = TransformObjectToWorldDir(float3(1, 0, 0)), tz = TransformObjectToWorldDir(float3(0, 0, 1));
                n = normalize(n + up * iron * 0.42 * (tx * dent.x + tz * dent.y)); half soot = Lumps(float3(q * 3.1, 2)) * 0.45 + Lumps(float3(q * 23, 5)) * 0.25 + (1 - dent.z) * 0.30, fine = Lumps(float3(q * 260, 1)), worn = smoothstep(0.38, 0.80, 1 - soot);
                float3 a = _Hot.xyz - i.ws; a -= _HotLine.xyz * clamp(dot(a, _HotLine.xyz) / max(dot(_HotLine.xyz, _HotLine.xyz), 0.0001), -1, 1); float hd = dot(a, a), away = sqrt(hd); half burnt = up * iron * smoothstep(0.08, 0.45, _Hot.w) * 0.6;
                half line_ = saturate(Scratch(q * 7, 1) + Scratch(q * 17, 2) * 0.6) * near * up;
                half3 black = half3(0.040, 0.038, 0.040) * (0.65 + 0.7 * fine), bare = half3(0.150, 0.142, 0.136), rust = half3(0.105, 0.046, 0.022); half3 metal = lerp(black, bare, worn * 0.42); metal = lerp(metal, rust, smoothstep(0.62, 0.86, Lumps(float3(q * 11, 8))) * 0.22 * (1 - worn)); metal *= 1 - 0.45 * saturate(dent.z) * up; metal = lerp(metal, half3(0.34, 0.33, 0.32), line_ * 0.45);
                metal *= lerp(half3(1, 1, 1), half3(1.18, 0.82, 0.60), burnt * saturate(1 - abs(away - 0.085) / 0.030)); metal *= lerp(half3(1, 1, 1), half3(0.62, 0.90, 1.36), burnt * saturate(1 - abs(away - 0.132) / 0.032));
                half3 stone = tex.rgb * lerp(0.55, 1.1, fine * 0.5 + soot * 0.5), alb = lerp(stone, metal, iron); half gl = lerp(0.12, 0.20 + 0.28 * worn + 0.3 * line_, iron);
                float3 r = reflect(-v, n), f = FORGE - i.ws; float fd = dot(f, f); f /= sqrt(fd); half fire = _MfWake.w * Flicker(1) * (1.6 / (1 + fd * 0.10)); half3 moonC = C_MOON * (1 - w * 0.75), sunC = C_SUN * w, amb = lerp(C_AMB * 1.5, C_DAY, w) * (0.72 + 0.42 * n.y); half ao = lerp(0.35, 1, d.b);
                half3 c = alb * ao * ((saturate(dot(n, MOON)) * moonC + saturate(dot(n, SUN)) * sunC) * 0.85 + amb + (saturate(dot(n, f)) * fire + 0.05) * C_FIRE + CastLight(i.ws, n)); half fr = pow(1 - saturate(dot(n, v)), 5); half3 f0 = lerp(half3(0.03, 0.03, 0.03), alb * 0.9 + 0.03, iron) + fr * 0.10;
                half3 sky = SkyBase(float3(r.x, abs(r.y), r.z), w); sky = lerp(dot(sky, half3(0.33, 0.34, 0.33)).xxx, sky, 0.45); c += f0 * gl * sky * 1.6 * ao;
                half ex = exp2(gl * 9 + 1.5); c += f0 * gl * 7 * (pow(saturate(dot(r, MOON)), ex) * moonC * 0.6 + pow(saturate(dot(r, SUN)), ex) * sunC + pow(saturate(dot(r, f)), ex) * fire * C_FIRE * 1.6);
                half3 warm = lerp(half3(2.6, 0.34, 0.04), half3(3.4, 1.20, 0.28), smoothstep(0.25, 1.0, _Hot.w)) * _Hot.w * (0.93 + 0.07 * sin(_Time.y * 9)); half spread = up / (1 + hd * 95); c += (alb * 1.1 + 0.012) * warm * spread * 1.5 + f0 * warm * pow(saturate(dot(r, normalize(a + float3(0, 0.03, 0)))), 5) * spread * 4 * (0.5 + worn) + iron * up * _Hot.w * exp2(-hd * 420) * half3(0.42, 0.050, 0.006) * (0.6 + 0.4 * fine);
                c *= lerp(0.55, 1, saturate(i.ws.y * 2.2 + 0.25)); half rim = pow(1 - saturate(dot(n, v)), 3); c += rim * half3(0.09, 0.10, 0.16) * (1 - w * 0.5) * ao * 0.5; half4 fog = Fog(i.ws, w); return half4(Finish(lerp(c, fog.rgb, fog.a)), 1);
            }
            ENDHLSL
        }
    }
}
