Shader "Misforged/Timber"
{
    Properties { _Moon ("Glows from inside", Range(0,1)) = 0 }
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
            static const float3 FORGE = float3(10, 1.7, 0);
            CBUFFER_START(UnityPerMaterial) half _Moon; CBUFFER_END
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; half3 n : TEXCOORD0; float3 ws : TEXCOORD1; float3 os : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.os = i.p.xyz; o.c = i.c; return o; }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float3 n = normalize(i.n) * (face ? 1 : -1), v = normalize(_WorldSpaceCameraPos - i.ws), q = i.os; half w = _MfWake.x;
                float warp = Lumps(q * float3(30, 7, 30)) * 2.4, ring = length(q.xz + (Lumps(q * float3(9, 4, 9)) - 0.5) * 0.02) * 420 + warp * 2; half grain = 0.5 + 0.5 * sin(ring), fine = Lumps(q * float3(420, 24, 420)), bark = Lumps(q * float3(120, 34, 120)), close = saturate(1.7 - distance(_WorldSpaceCameraPos, i.ws) * 0.45); fine = lerp(0.5, fine, close); half pore = smoothstep(0.70, 0.86, fine) * close;
                half3 cut = Lin2(i.c.rgb) * lerp(0.55, 1.12, grain * 0.6 + fine * 0.4) * (1 - 0.35 * pore), skin = Lin2(i.c.rgb) * 0.34 * lerp(0.4, 1.5, bark), alb = lerp(skin, cut, i.c.a);
                float3 f = FORGE - i.ws; float fd = dot(f, f); f /= sqrt(fd); half fire = _MfWake.w * Flicker(1) * (1.6 / (1 + fd * 0.10)); half3 moonC = C_MOON * (1 - w * 0.75), sunC = C_SUN * w, amb = lerp(C_AMB * 1.5, C_DAY, w) * (0.72 + 0.42 * n.y);
                half3 c = alb * ((saturate(dot(n, MOON)) * moonC + saturate(dot(n, SUN)) * sunC) * 0.85 + amb + (saturate(dot(n, f)) * fire + 0.05) * C_FIRE + CastLight(i.ws, n)); float3 r = reflect(-v, normalize(n + (fine - 0.5) * 0.16)); half sheen = i.c.a * (0.55 + 0.75 * grain) * (1 - 0.8 * pore); c += sheen * (0.10 * pow(saturate(dot(r, MOON)), 18) * moonC + 0.09 * pow(saturate(dot(r, f)), 22) * fire * C_FIRE); half rim = pow(1 - saturate(dot(n, v)), 3); c += rim * half3(0.10, 0.12, 0.22) * (1 - w * 0.5);
                c += _Moon * half3(0.28, 0.42, 1.1) * (smoothstep(0.75, 1, grain) * 0.9 + 0.12) * (0.75 + 0.25 * sin(_Time.y * 1.6 + q.y * 30)); return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
