Shader "Misforged/Foliage"
{
    Properties { _Color ("Leaf or cloth", 2D) = "white" {} _Detail ("RG direction, B depth", 2D) = "bump" {} _Turf ("Ground turf", 2D) = "gray" {} _Noise ("Noise", 2D) = "gray" {} _Cloth ("Cloth trim", Range(0,1)) = 0  _Wind ("Wind", Range(0,2)) = 1  _Valley ("In the valley", Range(0,1)) = 0  _Lum ("Inner light", Range(0,1)) = 0  _Up ("Lit like the ground", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" } Cull Off AlphaToMask On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            #define AREA lerp(_MfWake.x, _MfWake.y, _Valley)
            TEXTURE2D(_Color); SAMPLER(sampler_Color); TEXTURE2D(_Detail); TEXTURE2D(_Turf); TEXTURE2D(_Noise);
            CBUFFER_START(UnityPerMaterial) half _Cloth, _Wind, _Valley, _Lum, _Up; CBUFFER_END
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 t : TANGENT; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; half3 n : TEXCOORD1; float3 ws : TEXCOORD2; half4 fog : TEXCOORD3; half4 t : TEXCOORD4; half h : TEXCOORD5; half4 fire : TEXCOORD6; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = TransformObjectToWorld(i.p.xyz); float t = _Time.y; half k = i.c.a * _Wind;
                float g = Gust(w);
                if (_Cloth > 0.5) { float a = i.uv.y * 9 + t * 2.1 + w.x; w.xz += k * (WIND * (0.12 + 0.55 * g) + float2(0.36, 0.93) * sin(a) * (0.14 + 0.26 * g)); w.y += k * g * 0.10; }
                else { w.xz += k * (WIND * (0.10 + 0.62 * g) + (0.05 + 0.10 * g) * float2(sin(t * 2.3 + w.x * 1.7 + w.y * 2), cos(t * 1.9 + w.z * 1.9 + w.y * 1.6))); w.y -= k * g * 0.10; }
                o.ws = w; o.p = TransformWorldToHClip(w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.fog = Fog(w, AREA);
                o.h = saturate((i.c.a - 0.088) * 7.6); float3 e = _Valley > 0.5 ? 0 : Hearth(w); float el = length(e); o.fire = half4(e / max(el, 0.001), min(el, 1.2) * _MfWake.w * Flicker(dot(w.xz, float2(0.23, 0.17)))); half glow = _Lum; o.c = half4(Lin2(i.c.rgb), glow * (0.55 + 0.45 * i.c.a)); return o;
            }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float side = face ? 1.0 : -1.0; float3 flat = normalize(i.n * side), v = normalize(_WorldSpaceCameraPos - i.ws); half4 tex = SAMPLE_TEXTURE2D(_Color, sampler_Color, _Cloth > 0.5 ? i.uv * float2(3, 9) : i.uv); half a = 1; half3 alb = i.c.rgb * tex.rgb * (_Cloth > 0.5 ? 1.6 : lerp(1.5, 1.9, _Up)); half ao = 1;
                float3 n = flat;
                if (_Cloth < 0.5) { half4 q = SAMPLE_TEXTURE2D(_Detail, sampler_Color, i.uv); q.xy = q.xy * 2 - 1; float3 tn = normalize(i.t.xyz), bn = cross(normalize(i.n), tn) * i.t.w; q.xy *= _Valley > 0.5 ? 0.45 : 1.3; n = normalize(tn * q.x + bn * q.y + flat * lerp(0.5, 0.05, _Up) + float3(0, lerp(0.5, 1.5, _Up), 0) + v * 0.2); ao = q.b * (0.35 + 0.65 * q.b); if (_Up > 0.5) { ao = lerp(1, q.b, 0.5) * lerp(0.62, 1.15, i.h); tex.a *= smoothstep(0.02, 0.34, i.h + (tex.g - 0.30) * 0.9); } }
                if (_Cloth < 0.5) { tex.a *= smoothstep(0.02, 0.30, abs(dot(flat, v))); alb = lerp(alb, dot(alb, 0.333) * half3(0.86, 1.04, 1.02), (_Lum + _Up > 0 ? 0 : 0.28) * (1 - AREA)); a = saturate((tex.a - 0.42) / max(fwidth(tex.a), 0.001) + 0.5); clip(a - 0.02); }
                if (_Cloth > 0.5)
                {
                    float2 q = float2(i.uv.x - 0.5, i.uv.y); float trim = step(0.41, abs(q.x)) * step(abs(q.x), 0.445);
                    float2 e = float2(q.x - (q.y - 0.60) * 0.35, q.y - 0.60);
                    float cut = abs(abs(e.x) < 0.07 ? e.x : abs(e.x) - 0.15); trim = max(trim, step(cut, 0.030 * saturate(1.0 - abs(e.y) / (abs(e.x) < 0.07 ? 0.15 : 0.11))));
                    alb = lerp(alb, half3(0.62, 0.36, 0.11), trim);
                }
                half cloud = 1; if (_Lum > 0 && _Up < 0.5 && _Valley < 0.5) alb = lerp(dot(alb, half3(0.3, 0.6, 0.1)).xxx, alb, 0.58) * half3(0.86, 0.80, 0.80);
                if (_Up > 0.5)
                {
                    half4 z = SAMPLE_TEXTURE2D(_Noise, sampler_Color, i.ws.xz * 0.0042 - WIND * _Time.y * 0.0055); half3 root = i.c.rgb * SAMPLE_TEXTURE2D_BIAS(_Turf, sampler_Color, i.ws.xz * 0.61, 3).rgb * (1.25 + 0.9 * z.g);
                    alb = Dusk(lerp(root, alb * (0.75 + 0.5 * z.g), smoothstep(0.05, 0.75, i.h)), AREA) * lerp(half3(0.42, 0.55, 0.62), 1, AREA); cloud = 0.12 + 1.5 * Sqr(smoothstep(0.36, 0.66, z.r));
                }
                half3 bloom = 0; if (_Up > 0.5) { float2 cell = floor(i.ws.xz * 2.3); half pick = Hash2(cell + 5.3), drift = smoothstep(0.38, 0.58, SAMPLE_TEXTURE2D(_Noise, sampler_Color, i.ws.xz * 0.021).g); half tip = smoothstep(0.50, 0.95, i.h) * step(1 - 0.80 * drift, pick); half3 hue = lerp(half3(0.55, 0.28, 1.25), half3(0.10, 0.85, 1.05), step(0.5, frac(pick * 57.3))); alb = lerp(alb, hue * 0.45, tip * 0.8); bloom = hue * tip * 0.4 * (1.25 + 0.5 * sin(_Time.y * 0.9 + pick * 90)) * (1 - 0.8 * AREA); }
                half back = saturate(dot(-v, MOON_DISC)), leaf = 1 - _Cloth * 0.7; back *= back; back = (back * (0.55 + 1.1 * back) + saturate(dot(-n, MOON)) * 0.75) * (1 - _Valley * 0.6);
                half3 moonC = C_MOON * (1 - AREA * 0.75) * cloud, sunC = C_SUN * AREA;
                half3 c = alb * ao * ((saturate(dot(n, MOON)) * 0.6 + back) * (moonC + sunC) + lerp(C_AMB, C_DAY, AREA) * (0.75 + 0.35 * n.y) + (_Valley > 0.5 ? 0 : CastLight(i.ws, n)));
                half thru = saturate(dot(-n, i.fire.xyz)) * leaf; c += alb * i.fire.w * C_FIRE * (saturate(dot(n, i.fire.xyz)) * ao + 0.10) + alb * sqrt(alb) * i.fire.w * thru * C_FIRE * 1.3;
                half body = 1; if (_Valley * _Lum > 0.5) { body = saturate(0.42 + 0.40 * n.y + 0.30 * dot(n, MOON) + (ao - 0.5) * 0.7); c += alb * back * half3(1.0, 0.72, 0.40) * 0.9; alb *= lerp(half3(0.62, 0.26, 0.10), half3(1, 0.92, 0.74), body); body = 0.12 + 1.15 * body * body; } c += alb * i.c.a * 0.42 * body * (0.85 + 0.25 * sin(_Time.y * 0.8 + i.ws.x + i.ws.y * 0.7));
                if (_Up > 0.5) { half g = Gust(i.ws); c += bloom + alb * i.h * i.h * g * g * (moonC * 0.75 + sunC * 0.5); }
                float lv = _MfMagic.x; float sr = length(i.ws.xz), sd = sr - _MfMagic.y; c += (alb * 5 + 0.03) * half3(0.9, 0.45, 2.2) * _MfMagic.z * exp(-abs(sd) * (sd > 0 ? 2.5 : 0.4)); c += lerp(alb, alb.ggg, 0.6) * (i.h * (1 - _Cloth) + i.c.a * 0.7) * lerp(half3(0.5, 0.25, 1.5), half3(0.15, 1.0, 1.1), 0.5 + 0.5 * sin(i.ws.x * 0.3 + i.ws.z * 0.21)) * lv * (0.5 + 1.5 * pow(0.5 + 0.5 * sin(sr * 0.35 - _Time.y * 1.1), 4));
                c = lerp(c, i.fog.rgb, i.fog.a); return half4(Unband(Finish(c), i.p.xy), a);
            }
            ENDHLSL
        }
    }
}
