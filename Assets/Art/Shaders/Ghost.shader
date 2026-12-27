Shader "Misforged/Ghost"
{
    Properties { _Seen ("Seen", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" } Blend One One ZWrite Off Cull Back
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half _Seen; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 v = normalize(_WorldSpaceCameraPos - i.ws), n = normalize(i.n); half rim = pow(1 - saturate(dot(n, v)), 1.8), run = pow(0.5 + 0.5 * sin(i.ws.y * 26 - _Time.y * 5), 6); return half4(Finish((half3(0.30, 0.62, 1.05) * (rim * 1.5 + 0.10) + half3(0.9, 0.55, 0.2) * run * (rim + 0.08) * 0.7) * _Seen), 0);
            }
            ENDHLSL
        }
    }
}
