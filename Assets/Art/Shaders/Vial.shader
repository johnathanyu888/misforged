Shader "Misforged/Vial"
{
    Properties { _Level ("Full", Range(0,1)) = 1 _Low ("Running out", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+16" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half _Level, _Low; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = (i.uv - 0.5) * float2(8, 1); float cap = abs(q.x) - 3.4 + abs(q.y) * 0.75, soft = fwidth(q.y) + 1e-4;
                half slab = saturate((0.44 - max(abs(q.y), cap)) / soft), well = saturate((0.26 - max(abs(q.y), cap + 0.16)) / soft);
                half dent = Lumps(float3(q * 5, 2)), lip = saturate(1 - abs(max(abs(q.y), cap + 0.16) - 0.30) * 16);
                half3 steel = lerp(half3(0.030, 0.034, 0.046), half3(0.15, 0.16, 0.20), dent * 0.6 + 0.4 * saturate(q.y + 0.5)) + lip * half3(0.42, 0.30, 0.14);
                float x = (q.x + 3.1) / 6.2, t = _Time.y; half flow = Lumps(float3(q.x * 2.2 - t * 0.9, q.y * 5, t * 0.5)), full = saturate((_Level - x + (flow - 0.5) * 0.02) * 60), face = saturate(1 - abs(x - _Level) * 34);
                half3 mana = lerp(half3(0.05, 0.16, 0.80), half3(0.35, 0.85, 1.60), flow * flow), low = lerp(half3(0.55, 0.05, 0.02), half3(1.5, 0.35, 0.10), flow) * (0.6 + 0.4 * sin(t * 7)); mana = lerp(mana, low, _Low);
                half3 inside = lerp(half3(0.006, 0.010, 0.022), mana * (0.55 + 0.9 * (1 - saturate(abs(q.y) * 3.6))) + face * mana, full) + pow(saturate(1 - abs(q.y - 0.14) * 14), 2) * 0.10;
                half notch = saturate(1 - abs(frac(x * 4 + 0.5) - 0.5) * 40) * step(0.06, x) * step(x, 0.94); inside *= 1 - 0.55 * notch; return half4(Finish(lerp(steel, inside, well)) * slab, slab);
            }
            ENDHLSL
        }
    }
}
