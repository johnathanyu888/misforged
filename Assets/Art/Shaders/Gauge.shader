Shader "Misforged/Gauge"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #define MF_VIVID
            #include "Misforged.hlsl"
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 k : TEXCOORD1; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 k : TEXCOORD1; half4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; o.k = i.k; o.c = i.c; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = i.uv * float2(6, 1); float t = _Time.y, ay = abs(q.y), ax = abs(q.x), soft = fwidth(q.y) + 1e-4;
                float tall = 0.62 * saturate((5.9 - ax) / 1.5) + 0.34 * saturate(1 - ax * 2.6), rim = tall - ay; half slab = saturate(rim / soft), core = saturate((0.62 * saturate((5.35 - ax) / 1.5) - 0.20 - ay) / soft), dent = Lumps(float3(q * float2(1.3, 2.4), 5));
                half3 iron = lerp(half3(0.016, 0.015, 0.020), half3(0.10, 0.095, 0.11), dent) + saturate(1 - rim / 0.16) * lerp(half3(0.10, 0.065, 0.035), half3(0.55, 0.36, 0.16), step(0, q.y));
                float x = (q.x + 5.0) / 10.0; half flow = Lumps(float3(q.x * 0.9 - t * 0.6, q.y * 2, t * 0.4)), full = saturate((i.k.x - x + (flow - 0.5) * 0.04) * 40), lost = saturate((i.k.y - x) * 40) * (1 - full), face = saturate(1 - abs(x - i.k.x) * 18) * full;
                half3 ember = i.c.rgb * lerp(0.18, 0.95, saturate(flow * 1.4 - 0.2)) + (i.c.rgb * 0.25 + half3(0.10, 0.05, 0.01)) * saturate(1 - ay * 3.2) + face * half3(1.1, 0.75, 0.35), cold = lerp(half3(0.010, 0.009, 0.012), half3(1.7, 1.25, 0.70), lost);
                half stud = saturate((0.30 - ax - ay * 0.55) / soft); half3 col = lerp(lerp(iron, lerp(cold, ember, full), core), half3(0.70, 0.42, 0.15) * (0.7 + dent * 0.6), stud * step(0.34, ay)); return half4(Finish(col) * slab, slab) * i.k.z;
            }
            ENDHLSL
        }
    }
}
