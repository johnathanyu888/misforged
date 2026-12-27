Shader "Misforged/Page"
{
    Properties { _Row ("Lit line", Float) = -1 }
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
            CBUFFER_START(UnityPerMaterial) float _Row; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 u = i.uv, q = abs(u * 2 - 1); half grain = Lumps(float3(u * 38, 1)) * 0.6 + Lumps(float3(u * 9, 4)) * 0.4, edge = max(q.x, q.y); clip(1.0 - edge - grain * 0.035);
                half3 c = half3(0.012, 0.015, 0.026) * (0.6 + 0.9 * grain); half line_ = smoothstep(0.012, 0.002, abs(edge - 0.93 - (grain - 0.5) * 0.008)); half beat = 0.7 + 0.3 * sin(_Time.y * 1.7 + u.x * 9 + u.y * 7);
                c += half3(1.5, 0.55, 0.10) * (line_ * beat + pow(saturate(edge), 14) * 0.10); if (_Row >= 0) c += half3(0.34, 0.13, 0.03) * smoothstep(0.034, 0.020, abs(u.y - _Row)) * smoothstep(0.92, 0.70, q.x); return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
