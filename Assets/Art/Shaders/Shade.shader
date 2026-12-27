Shader "Misforged/Shade"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" } Blend DstColor Zero, Zero One ZWrite Off Cull Off Offset -1, -1
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            static const float3 SHADE = float3(0.30, 0.345, 0.47);
            struct A { float4 p : POSITION; float4 k : TEXCOORD0; float4 h : TEXCOORD1; float2 e : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 k : TEXCOORD0; float3 h : TEXCOORD1; float2 e : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformWorldToHClip(TransformObjectToWorld(i.p.xyz)); o.k = i.k; o.h = i.h.xyz; o.e = i.e; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float len = i.k.z, r = i.k.w, rise = i.h.y - i.h.x, t = saturate(i.h.z < 0 ? i.k.x * len / (len * len + 0.00001) : (i.k.x * len - i.h.x * rise) / (len * len + rise * rise + 0.00001)); float2 d = float2(i.k.x - t * len, i.k.y); float dd = dot(d, d), h = max(lerp(i.h.x, i.h.y, t), r);
                float near = rsqrt(dd + h * h), touch = saturate((r * r * h * near * near * near - 0.04) * 1.0417);
                float soft = 0.012 + 0.12 * h, moon = smoothstep(0, 1, (r + soft - sqrt(dd)) / (2 * soft)) * saturate(exp(-h / (10 * r)) - 0.1) * 1.11;
                float a = (i.h.z < 0 ? moon : touch) * abs(i.h.z) * step(abs(i.e.x), 1) * step(abs(i.e.y), 1); return half4(lerp(float3(1, 1, 1), SHADE, saturate(a)), 1);
            }
            ENDHLSL
        }
    }
}
