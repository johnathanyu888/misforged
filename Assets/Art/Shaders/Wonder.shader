Shader "Misforged/Wonder"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} }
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
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 c : COLOR; float4 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; half3 n : TEXCOORD1; float3 ws : TEXCOORD2; half4 fog : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = half4(Lin2(i.c.rgb), i.c.a); o.fog = Fog(o.ws, _MfWake.x); return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); float2 q = i.uv.xy; half under = i.uv.z, seed = i.uv.w, t = _Time.y;
                half g = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, q * 0.55 + seed).r, s = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, q * 1.9 + seed * 3).g;
                half r = length(q), beat = 0.72 + 0.28 * sin(t * (0.7 + 0.5 * frac(seed * 7)) + seed * 40), spots = smoothstep(0.60, 0.68, s) * step(under, 0.5) * step(i.uv.z, 0.5);
                half gills = 0.55 + 0.45 * sin(atan2(q.y, q.x) * 26); half3 alb = lerp(half3(0.34, 0.27, 0.20), i.c.rgb, 0.65) * (0.45 + 0.75 * g);
                half3 c = alb * (saturate(dot(n, MOON) * 0.6 + 0.4) * C_MOON * 0.55 * (1 - _MfWake.x * 0.75) + lerp(C_AMB, C_DAY, _MfWake.x) * 1.3 + Fae(i.ws, n));
                half fr = 1 - saturate(dot(n, v)); half rim = smoothstep(0.55, 1, r) * (1 - under);
                half lit = under > 0.5 ? gills * (0.55 + 0.6 * r) * 1.5 : rim * 1.1 + spots * 0.85 + fr * fr * 0.55 + 0.10;
                c += i.c.rgb * lit * i.c.a * beat * (1.5 + _MfMagic.x) * lerp(1, 0.45, _MfWake.x); c += i.c.rgb * i.c.rgb * lit * lit * i.c.a * 0.6;
                c = lerp(c, i.fog.rgb, i.fog.a); return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
