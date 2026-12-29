Shader "Misforged/Sky"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Photo ("RGB sunrise, A moonlit cloud", 2D) = "black" {} _Moon ("Moon", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+400" } Cull Front ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise); TEXTURE2D(_Photo); SAMPLER(sampler_Photo); TEXTURE2D(_Moon); SAMPLER(sampler_Moon);
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.d = i.p.xyz;
                o.p = TransformWorldToHClip(_WorldSpaceCameraPos + i.p.xyz * 1000);
                #if UNITY_REVERSED_Z
                o.p.z = 1e-6 * o.p.w;
                #else
                o.p.z = 0.99999 * o.p.w;
                #endif
                return o;
            }
            half4 N(float2 u) { return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, u); }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.d); half wake = _MfWake.z, night = 1 - wake; half3 c = SkyBase(d, wake); float t = _Time.y; half up = saturate(d.y);
                float2 p = d.xz / (d.y + 0.35);
                half4 n1 = N(p * 0.42 + float2(t * 0.0012, 0)), n2 = N(p * 0.16 + n1.rg * 0.05 - float2(0, t * 0.0009));
                float band = p.x * 0.75 - p.y * 0.28 + 0.62 + (n2.r - 0.5) * 0.9; half river = exp(-band * band * 7.0) * smoothstep(0.05, 0.4, up);
                c += night * river * (0.35 + n1.r * 1.1) * lerp(half3(0.05, 0.13, 0.19), half3(0.10, 0.08, 0.20), n2.g) * (0.78 + 0.95 * _MfMagic.x + 0.8 * _MfMagic.z);
                float cur = p.x * 1.2 + (n2.a - 0.5) * 1.3 - 0.25 + 0.05 * sin(t * 0.11 + p.y * 3); half au = (exp(-abs(frac(cur * 0.8) - 0.5) * 9) + 0.10) * smoothstep(0.12, 0.3, up) * smoothstep(0.85, 0.4, up) * (0.80 + 0.20 * sin(p.y * 23 + n2.b * 14 + t * 0.35));
                c += night * au * n1.a * lerp(half3(0.05, 0.34, 0.25), half3(0.34, 0.10, 0.44), smoothstep(0.28, 0.7, up)) * 0.45 * (0.35 + 1.3 * N(float2(cur * 2.6, p.y * 0.05 + t * 0.006)).r) * (0.92 + 1.25 * _MfMagic.x + 1.5 * _MfMagic.z);
                float2 sq = p * 40, id = floor(sq), sd = frac(sq) - 0.5, ra = normalize(d.xz + 0.0001); float h = Hash2(id), h2 = Hash2(id + 71.7), px = max(length(fwidth(d)) * 0.7, 0.0008); sd -= (float2(frac(h2 * 53.1), frac(h * 91.7)) - 0.5) * 0.7;
                float off = length(float2(dot(sd, ra) * (d.y + 0.35) / (1 + 0.35 * d.y), dot(sd, float2(-ra.y, ra.x)))) * (d.y + 0.35) / 40; half mag = pow(h, 9);
                half star = smoothstep(px * (1.25 + 0.8 * mag), px * 0.15, off) * step(0.80 - 0.34 * river, h2) * (0.05 + 1.3 * mag) * (1 - 0.85 * pow(saturate(dot(d, MOON_DISC)), 12)) * (0.82 + 0.18 * sin(t * (1.5 + 3 * h) + h2 * 90));
                c += night * star * lerp(half3(1.0, 0.82, 0.66), half3(0.72, 0.86, 1.15), frac(h2 * 37.3)) * smoothstep(0.08, 0.45, up);
                { float sh = floor(t / 7), st = frac(t / 7) * 7; float2 go = normalize(float2(Hash2(float2(sh, 3)) - 0.5, -0.45)), at = float2(Hash2(float2(sh, 7)) * 1.6 - 0.8, 0.75 + 0.6 * Hash2(float2(sh, 11))) + go * st * 1.5, q = p - at; float back = clamp(-dot(q, go), 0, 0.42), far = length(q + go * back); c += night * smoothstep(0.0045, 0, far) * Sqr(1 - back / 0.42) * smoothstep(0, 0.08, st) * smoothstep(0.75, 0.35, st) * half3(1.6, 1.9, 2.4); }
                float3 e = d - MOON_DISC; float3 mr = normalize(cross(float3(0, 1, 0), MOON_DISC)), mu = cross(MOON_DISC, mr); float2 m = float2(dot(e, mr), dot(e, mu)) / 0.118; float r2 = dot(m, m);
                c += night * exp(-Sqr(sqrt(r2) * 0.118 - 0.265) * 1500) * step(0, d.z) * half3(0.030, 0.036, 0.050); float aa = fwidth(r2); half disc = smoothstep(1 + aa, 1 - aa, r2) * step(0, dot(d, MOON_DISC)); half mt = SAMPLE_TEXTURE2D(_Moon, sampler_Moon, m * 0.497 + 0.5).r;
                half3 moonS = half3(1.02, 1.0, 0.95) * (mt * mt * 3.6 + 0.10) * (0.72 + 0.28 * sqrt(saturate(1 - r2)));
                c = lerp(c, moonS * lerp(1.25, 0.6, wake) + c * 0.25, disc * lerp(1, 0.35, wake));
                float az = atan2(d.x, d.z) * 0.159155, el = saturate(asin(clamp(d.y, -1, 1)) * 0.63662);
                if (night > 0.004)
                {
                    float2 cu = float2(az + 0.60 + t * 0.00025, el); half cl = SAMPLE_TEXTURE2D_LOD(_Photo, sampler_Photo, cu, 0).a, sun = SAMPLE_TEXTURE2D_LOD(_Photo, sampler_Photo, cu + normalize(float2(-0.005 - az, 0.189 - el) + 0.0001) * 0.022, 3).a;
                    half thick = cl; cl = smoothstep(0.12, 0.95, cl) * smoothstep(0.0, 0.05, el) * smoothstep(1.0, 0.75, el); half md = saturate(dot(d, MOON_DISC)), lit = pow(md, 10), rim = saturate(0.80 + (thick - sun) * 1.1) * (1.15 - 0.30 * thick);
                    c = lerp(c, half3(0.030, 0.042, 0.082) * (0.6 + 0.8 * rim) + lit * rim * half3(0.46, 0.53, 0.66) + half3(0.03, 0.03, 0.045) * n2.g, cl * (0.68 - 0.36 * disc) * night);
                }
                if (wake > 0.004) { half3 ph = SAMPLE_TEXTURE2D_LOD(_Photo, sampler_Photo, float2(az + 0.25 - 0.0555, max(el, 0.004)), 0).rgb; c = lerp(c, ph * ph * half3(1.75, 1.55, 1.40), wake * 0.86); }
                half md2 = saturate(dot(d, MOON_DISC)); md2 *= md2; md2 *= md2; md2 *= md2; c = lerp(c, Murk(md2, wake) * 1.5, 0.80 * exp(-up * 7));
                return half4(Unband(Finish(c), i.p.xy), 1);
            }
            ENDHLSL
        }
    }
}
