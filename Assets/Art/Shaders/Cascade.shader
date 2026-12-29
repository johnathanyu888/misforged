Shader "Misforged/Cascade"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 c : COLOR; float4 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; half3 n : TEXCOORD1; float3 ws : TEXCOORD2; half4 fog : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; o.fog = Fog(o.ws, i.uv.z > 0.5 && i.uv.z < 1.5 ? _MfWake.y : _MfWake.x); return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float t = _Time.y; half kind = i.uv.z; half3 v = normalize(_WorldSpaceCameraPos - i.ws), c; half a; half wake = kind > 0.5 && kind < 1.5 ? _MfWake.y : _MfWake.x;
                half3 moonC = lerp(C_MOON, C_SUN * 0.6, wake);
                if (kind < 1.5)
                {
                    float far = kind > 0.5 ? 1 : 0; float2 u = i.uv.xy; half x = u.x * (1 - u.x) * 4; float run = far ? 0.055 : 0.24, fast = far ? 0.30 : 0.62;
                    half n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(u.x * (far ? 0.9 : 1.9) + i.uv.w, u.y * run * 0.35 - t * fast * 0.5)).r, m = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(u.x * (far ? 2.2 : 6.5) + n * 0.09, u.y * run - t * fast)).g;
                    half sheet = smoothstep(0.10, 0.75, x * 0.55 + n * 0.75 - 0.15), line1 = smoothstep(0.42, 0.98, m * 0.75 + n * 0.42), base = i.c.a;
                    half glow = far ? 0 : 1; c = lerp(half3(0.03, 0.26, 0.34), half3(0.22, 0.72, 0.92), line1) * (0.55 + 0.12 * glow) * lerp(1, 0.7, wake) + half3(0.75, 0.90, 1.0) * line1 * line1 * line1 * (0.22 + 0.28 * moonC.g) + base * half3(0.35, 0.72, 0.80) * (0.5 + n);
                    if (far) c = lerp(c, half3(0.85, 0.95, 1.10) * (0.45 + 0.75 * line1), 0.7) * lerp(half3(0.75, 0.85, 1.05), half3(1.35, 1.05, 0.8), wake);
                    a = saturate(sheet * (0.26 + 0.50 * line1) + base * 0.45 * x) * smoothstep(0, 0.12, x) * i.c.r;
                    [branch] if (!far)
                    {
                        float s = sqrt(max(u.y, 0) + 0.06) * 0.92, id = i.uv.w * 3.1; half2 big = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(u.x * 0.62 + id, s * 0.42 - t * 0.40)).rg, mid = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(u.x * 1.9 + id + big.r * 0.10, s * 0.80 - t * 0.74)).rg, fine = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(u.x * 5.2 - id, s * 1.7 - t * 1.45)).rg;
                        half body = big.r * 0.55 + mid.g * 0.60, thread = smoothstep(0.40, 0.78, mid.g * 0.55 + fine.r * 0.55), torn = x + (mid.r - 0.5) * 0.85 + (big.g - 0.5) * 0.5; half thick = smoothstep(0.30, 0.80, body) * smoothstep(0.16, 0.52, torn), warm = saturate(length(Hearth(i.ws)) * 1.6);
                        half3 light = half3(0.34, 0.42, 0.52) + 0.30 * moonC + half3(0.55, 0.28, 0.10) * warm; c = lerp(half3(0.05, 0.10, 0.13), half3(0.62, 0.72, 0.78), thread * 0.75 + base * 0.35) * light + thread * thread * fine.g * half3(0.30, 0.36, 0.40); a = saturate(thick * (0.22 + 0.62 * thread) + base * 0.50 * smoothstep(0.1, 0.7, torn) * (0.4 + fine.r)) * i.c.r;
                    } c = lerp(c, i.fog.rgb, i.fog.a * (far ? 0.75 : 1));
                }
                else if (kind < 2.5)
                {
                    float2 q = i.uv.xy; float r = length(q), th = atan2(q.y, q.x); half2 n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.ws.xz * 0.31 + float2(t * 0.021, -t * 0.016)).rg, m = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.ws.zx * 0.83 - float2(t * 0.040, t * 0.031)).rg;
                    float2 hit = i.ws.xz - _FaeP[0].xz; float hr = length(hit); float2 s = (n + m - 1) * 0.30 + hit / max(hr, 0.05) * cos(hr * 21 - t * 7.5) * 0.16 * exp(-hr * 1.1); float3 nn = normalize(float3(s.x, 1, s.y)); half3 rr = reflect(-v, nn); half fr = 0.03 + 0.97 * pow(1 - saturate(dot(v, nn)), 5);
                    float2 k = i.ws.xz * 2.6 + s * 1.8; half net = 1 - abs(sin(k.x + 1.3 * sin(k.y * 0.9 + t * 0.7)) + sin(k.y * 1.2 + 1.1 * sin(k.x * 0.8 - t * 0.6))) * 0.85; net = saturate(net); net *= net; half deep = saturate(1 - r);
                    c = lerp(half3(0.01, 0.13, 0.15), half3(0.02, 0.34, 0.44), deep) * lerp(1, 0.75, wake) + half3(0.12, 0.62, 0.72) * net * (0.08 + 0.32 * exp(-hr * 0.7)) ; c = lerp(c, SkyBase(half3(rr.x, abs(rr.y), rr.z), _MfWake.x) * 1.6, fr); c += pow(saturate(dot(rr, MOON)), 220) * moonC * 3.5;
                    half foam = smoothstep(0.55, 0.85, n.r * 0.6 + m.g * 0.55 + exp(-hr * 2.2) * 0.55) * exp(-hr * 0.9) + smoothstep(0.90, 0.99, r + (n.g - 0.5) * 0.16) * smoothstep(0.42, 0.62, m.r) * 0.5; c += foam * half3(0.58, 0.72, 0.80) * 0.55; a = lerp(0.80, 1, fr) * smoothstep(1.0, 0.965, r + (n.r - 0.5) * 0.05); c = lerp(c, i.fog.rgb, i.fog.a);
                }
                else { half n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv.xy * 0.22 + float2(i.uv.w + t * 0.018, -t * 0.045)).r; float2 q = i.uv.xy * 2 - 1; half r = saturate(1 - dot(q, q)); a = 0; c = i.c.rgb * i.c.a * r * r * (0.35 + n) * 1.5; return half4(Finish(c), 0); }
                return half4(Unband(Finish(c), i.p.xy) * a, a);
            }
            ENDHLSL
        }
    }
}
