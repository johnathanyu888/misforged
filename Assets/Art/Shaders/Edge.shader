Shader "Misforged/Edge"
{
    Properties { _Tint ("Color", Color) = (0,0,0,1) _Hole ("Clear middle", Range(0,1)) = 0.35 _Ring ("Only a ring", Range(0,1)) = 0 _Way ("Where the blow came from", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Tint, _Way; half _Hole, _Ring; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = i.uv * 2 - 1; half r = length(q), a = _Ring > 0.5 ? smoothstep(0.80, 0.90, r) * smoothstep(1.0, 0.92, r) : smoothstep(_Hole, 0.95, r + Lumps(float3(q * 3, _Time.y * 0.6)) * 0.10); a *= 1 + _Way.z * dot(_Way.xy, q / max(r, 0.01)); return half4(Finish(_Tint.rgb), saturate(a * _Tint.a));
            }
            ENDHLSL
        }
    }
}
