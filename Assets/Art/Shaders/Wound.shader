Shader "Misforged/Wound"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off Offset -2, -2
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 c : COLOR; float4 uv : TEXCOORD0; float4 k : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float4 k : TEXCOORD1; half3 n : TEXCOORD2; float3 ws : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uv = i.uv; o.k = i.k; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float s = i.uv.x, along = i.uv.z, seed = i.uv.w; half x = i.uv.y, wet = i.k.y; float age = max(0, _Time.y - i.k.x);
                half a = Lumps(float3(s * 55, 3, seed)), b = Lumps(float3(s * 150, x * 5, seed + 7)), f = Lumps(float3(s * 340, x * 16, seed + 3)); half taper = pow(saturate(4 * along * (1 - along)), 0.42), open = 1 - exp(-age * 16);
                half w = taper * (0.17 + 0.13 * a) * open * lerp(0.80, 1.1, wet), d = abs(x + (a - 0.5) * 0.20 * taper + (b - 0.5) * 0.05), hole = smoothstep(w, w * 0.60, d), lip = smoothstep(w + 0.17, w + 0.05, d) * (1 - hole), far = saturate((d - w) / max(0.01, 0.95 - w));
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); if (dot(n, v) < 0) n = -n; half3 amb = lerp(C_AMB * 1.6, C_DAY, _MfWake.x) + saturate(dot(n, MOON)) * C_MOON * 0.7; half shine = pow(saturate(dot(reflect(-v, normalize(n + (b - 0.5) * 0.9)), MOON)), 18) + pow(1 - saturate(dot(n, v)), 3) * 0.35;
                half heat = exp(-age * 0.95), flash = exp(-age * 11), glow = saturate(heat * (1.25 - d / max(w, 0.01) * 0.75) + (f - 0.5) * 0.35 * heat);
                half3 molten = i.c.rgb * i.c.rgb * glow * 2.6 + half3(3.4, 2.3, 1.1) * glow * glow * glow * 1.3; half coal = smoothstep(0.62, 0.86, f * 0.6 + b * 0.4) * exp(-age * 0.35) * (0.7 + 0.3 * sin(_Time.y * 6 + b * 40));
                half3 dry = half3(0.010, 0.008, 0.008) + molten + i.c.rgb * coal * 1.5, bent = half3(0.24, 0.23, 0.24) * amb * (0.45 + 1.1 * f) + shine * amb * 1.6 + i.c.rgb * heat * 1.5 * lip; half scorch = (1 - far) * (1 - far) * (0.62 + 0.45 * (b - 0.5)) * taper;
                half3 deep = half3(0.050, 0.0022, 0.0022) * (0.5 + 1.2 * b) * amb * 2.4 + shine * half3(0.55, 0.30, 0.28) * 0.5, torn = half3(0.27, 0.030, 0.022) * (0.40 + 1.0 * f) * amb * 1.1 + shine * half3(0.6, 0.35, 0.32) * 0.6; half run = smoothstep(0.52, 0.72, Lumps(float3(s * 95, seed, 1))) * smoothstep(0.98, 0.35, far) * step(0, x) * saturate(age * 1.6), smear = saturate((1 - far) * (1 - far) * (0.50 + 0.9 * (b - 0.35)) + run * 0.75) * taper;
                half3 inside = lerp(dry, deep, wet), edge = lerp(bent, torn, wet), around = lerp(half3(0.012, 0.010, 0.010) + i.c.rgb * heat * heat * 0.35 * (1 - far), half3(0.16, 0.010, 0.008) * amb * 1.6 + shine * 0.10, wet); half cover = max(max(hole, lip * taper), lerp(scorch, smear, wet));
                half3 c = lerp(lerp(around, edge, lip), inside, hole) + half3(3.0, 2.7, 2.2) * flash * hole; return half4(Finish(c) * cover, cover) * i.c.a;
            }
            ENDHLSL
        }
    }
}
