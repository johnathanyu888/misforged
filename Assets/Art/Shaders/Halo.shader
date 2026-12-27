Shader "Misforged/Halo"
{
    Properties { _Wide ("Width", Float) = 0.0035 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "RenderType"="Opaque" } Cull Front ZWrite On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half _Wide; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 ws = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n);
                o.ws = ws + n * _Wide * (0.6 + distance(ws, _WorldSpaceCameraPos)); o.p = TransformWorldToHClip(o.ws); return o;
            }
            half4 frag(V i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half beat = 0.75 + 0.25 * sin(_Time.y * 7), run = 0.5 + 0.5 * sin(i.ws.y * 30 - _Time.y * 6); return half4(Finish(lerp(half3(0.75, 0.38, 2.0), half3(1.5, 1.1, 2.3), run) * beat), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "Rim" Tags { "LightMode"="UniversalForward" } Cull Back ZWrite Off ZTest LEqual Offset -1, -1 Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half _Wide; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half away = 1 - saturate(abs(dot(normalize(i.n + half3(0, 1e-4, 0)), normalize(_WorldSpaceCameraPos - i.ws)))), sweep = smoothstep(0.75, 1, sin(i.ws.y * 9 - _Time.y * 5)); return half4(half3(0.55, 0.30, 1.35) * (away * away * away * 1.6 + 0.05 + sweep * 0.12), 0); }
            ENDHLSL
        }
    }
}
