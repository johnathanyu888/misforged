Shader "Misforged/Water"
{
    Properties { _Waves ("RG slope, B height", 2D) = "bump" {} _Night ("Mirror, night", Cube) = "black" {} _Dawn ("Mirror, sunrise", Cube) = "black" {} _Eye ("Where the mirror was taken", Vector) = (0,0,0,0) _Pool ("In a barrel", Range(0,1)) = 0 _Ring ("Ripple: x, z, age, height", Vector) = (0,0,9,0) _Boil ("Boiling", Range(0,1)) = 0 _Dip ("Where the blade is", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+15" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_Waves); SAMPLER(sampler_Waves); TEXTURECUBE(_Night); SAMPLER(sampler_Night); TEXTURECUBE(_Dawn);
            CBUFFER_START(UnityPerMaterial) float4 _Eye, _Ring, _Dip; half _Pool, _Boil; CBUFFER_END
            float4 _Hot, _HotLine; static const float3 FORGE = float3(10, 1.7, 0);
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half shore : TEXCOORD1; float2 os : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.shore = i.uv.x; o.os = i.p.xz; return o; }
            float3 Dice(float2 c) { float3 q = frac(float3(c.xyx) * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yxz + 33.33); return frac((q.xxy + q.yzz) * q.zyx); }
            half3 Bubbles(float2 c, float size, float t, half much)
            {
                float2 g = c / size, id = floor(g); half rim = 0, body = 0, glint = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 k = id + float2(x, y); float3 d = Dice(k + 17); float beat = t * (0.7 + d.z * 0.9) + d.x * 7, life = frac(beat); float3 e = Dice(k + floor(beat) * 3.7); if (e.z > much) continue; float2 q = g - (k + 0.22 + 0.56 * e.xy); float r = (0.16 + 0.26 * e.x) * sqrt(life) , l = length(q); half on = smoothstep(1, 0.93, life), soft = 0.055;
                    rim = max(rim, on * smoothstep(soft, 0, abs(l - r)) * (0.55 + 0.45 * saturate(q.y / max(r, 0.01)))); body = max(body, on * smoothstep(r, r - soft, l)); glint = max(glint, on * smoothstep(0.05, 0, length(q - r * float2(-0.35, 0.45))));
                }
                return half3(rim, body, glint);
            }
            half4 Barrel(V i, float3 v, half wake)
            {
                float2 c = i.os; float t = _Time.y, rr = max(length(c), 0.001); half3 a = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, c * 1.7 + float2(t * 0.021, t * 0.013)).rgb, b = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, c.yx * 4.3 - float2(t * 0.047, t * 0.031)).rgb;
                float2 s = ((a.rg * 2 - 1) * 0.07 + (b.rg * 2 - 1) * 0.05) * (1 + _Boil * 4); float2 d = c - _Ring.xy; float dl = max(length(d), 0.001), gone = 0.28 * _Ring.z, front = dl - gone, back = 0.60 - rr - gone; half fade = _Ring.w * exp(-1.7 * _Ring.z);
                s += d / dl * fade * cos(front * 125) * exp(-front * front * 520) - c / rr * fade * 0.55 * cos(back * 125) * exp(-back * back * 520);
                float3 n = normalize(TransformObjectToWorldDir(normalize(float3(-s.x, 1, -s.y)))), r = reflect(v, n), g = refract(v, n, 0.75); r.y = abs(r.y) + 0.004; half fr = 0.02 + 0.98 * pow(1 - saturate(dot(-v, n)), 5);
                float gg = max(dot(g.xz, g.xz), 0.0001), gc = dot(c, g.xz), far = min((sqrt(max(0, gc * gc - gg * (rr * rr - 0.09))) - gc) / gg, 0.70 / max(-g.y, 0.1)); float2 hit = c + g.xz * far; float deep = -g.y * far;
                half seam = smoothstep(0.02, 0.10, abs(frac(atan2(hit.y, hit.x) * 2.5465 + 0.5) - 0.5)); half3 light = lerp(C_AMB * 1.8 + C_MOON * 0.16, C_DAY + C_SUN * 0.22, wake) + C_FIRE * _MfWake.w * 0.035;
                half3 body = half3(0.16, 0.090, 0.045) * lerp(0.45, 1, seam) * light * exp(-(far + deep) * half3(3.4, 1.7, 1.4)) + half3(0.006, 0.017, 0.021) * (1 - exp(-far * 3)) * (1 + wake * 3);
                float3 w = _Hot.xyz - i.ws - g * min(far, 0.12); w -= _HotLine.xyz * clamp(dot(w, _HotLine.xyz) / max(dot(_HotLine.xyz, _HotLine.xyz), 0.0001), -1, 1); body += _Hot.w * half3(2.6, 0.62, 0.09) / (1 + dot(w, w) * 260);
                float3 f = normalize(FORGE - i.ws); half3 L = lerp(MOON, SUN, wake); half3 top = SkyBase(r, wake); top += pow(saturate(dot(r, L)), 260) * 5 * lerp(C_MOON, C_SUN, wake) + pow(saturate(dot(r, f)), 50) * C_FIRE * _MfWake.w * Flicker(1) * 0.8;
                half3 col = lerp(body, top, fr); half edge = lerp(1, 0.62, smoothstep(0.265, 0.298, rr));
                if (_Boil > 0.01) { float2 o = c - _Dip.xy; half near = exp(-dot(o, o) * 26), much = _Boil * lerp(0.22, 1, near); half3 p = Bubbles(c + s * 0.03, 0.052, t, much), q = Bubbles(c.yx + 3.1, 0.026, t * 1.4, much * 0.9); half3 lit = light * half3(0.95, 1.05, 1.15) + top * 0.35 + _Hot.w * near * half3(0.5, 0.16, 0.04); col = lerp(col, col * 1.25 + lit * 0.10, max(p.y, q.y) * 0.6); col += lit * (p.x * 0.55 + q.x * 0.32) + (light + 0.15) * (p.z * 0.9 + q.z * 0.5); col += lit * 0.22 * _Boil * smoothstep(0.262, 0.292, rr); }
                return half4(Finish(col * edge), 1);
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half wake = _MfWake.y; float t = _Time.y; float3 v = i.ws - _WorldSpaceCameraPos; float d = length(v); v /= d; if (_Pool > 0.5) return Barrel(i, v, _MfWake.x); float2 u = i.ws.xz;
                half3 a = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, u * 0.021 + WIND * t * 0.012).rgb, b = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, float2(u.y, -u.x) * 0.0083 + float2(t * 0.0046, t * 0.0031)).rgb, e = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, u * 0.093 - float2(t * 0.027, t * 0.019)).rgb;
                half calm = smoothstep(0.35, 0.65, SAMPLE_TEXTURE2D(_Waves, sampler_Waves, u * 0.0021 + t * 0.0006).b);
                float2 s = (a.rg * 2 - 1) * 0.55 + (b.rg * 2 - 1) * 0.5 + (e.rg * 2 - 1) * 0.35 * calm; s *= lerp(0.045, 0.16, calm); float3 n = normalize(float3(s.x, 1, s.y)), r = reflect(v, n); r.y = abs(r.y) + 0.004;
                half fr = 0.03 + 0.97 * pow(1 - saturate(dot(-v, n)), 5);
                float k = r.z > 0 ? (615 - i.ws.z) / max(r.z, 0.02) : 900; float3 q = i.ws + r * clamp(k, 0, 1600) - _Eye.xyz;
                half blur = 0.6 + calm * 1.8; half3 m = lerp(SAMPLE_TEXTURECUBE_LOD(_Night, sampler_Night, q, blur).rgb, SAMPLE_TEXTURECUBE_LOD(_Dawn, sampler_Night, q, blur).rgb, wake);
                half3 deep = lerp(half3(0.004, 0.016, 0.028), half3(0.035, 0.060, 0.070), wake) + max(0, a.b + b.b - 1) * half3(0.006, 0.026, 0.030);
                half3 L = lerp(MOON_DISC, SUN, wake); half g = saturate(dot(r, L)); half3 glint = (pow(g, 90) * 0.16 + pow(g, 900) * 2.2 * calm + pow(g, 4000) * 14) * lerp(half3(0.80, 0.90, 1.05), half3(1.9, 1.0, 0.5), wake);
                half shore = i.shore + (s.x + s.y) * 0.22, edge = smoothstep(0.62, 1.0, shore), crest = smoothstep(0.52, 0.72, a.b * 0.6 + e.b * 0.4 + 0.05 * sin(i.shore * 90 - t * 0.8)); deep += edge * (crest * half3(0.02, 0.34, 0.42) + half3(0.0, 0.030, 0.042)) * (1 - wake);
                half4 f = Fog(i.ws, wake); half3 c = lerp(Finish(deep), m, fr * 0.94) + Finish(glint) * 0.9; return half4(lerp(c, Finish(f.rgb), f.a * 0.45), 1);
            }
            ENDHLSL
        }
    }
}
