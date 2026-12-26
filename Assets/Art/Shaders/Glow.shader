Shader "Misforged/Glow"
{
    Properties { _Power ("Power", Range(0,8)) = 2.5  _Rune ("Floor rune", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" } Offset -1, -1
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half _Power, _Rune; CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half3 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(w);
                half wave = pow(saturate(0.5 + 0.5 * sin(i.c.a * 7 - _Time.y * 0.9)), 4);          // light rolls outward through the runes
                half ember = i.c.a * (0.65 + 0.35 * sin(_Time.y * 2.1 + w.x * 7 + w.z * 5)) * _MfWake.w;
                o.c = Lin2(i.c.rgb) * _Power * lerp(ember, 0.05 + wave * 0.75, _Rune); return o;
            }
            half4 frag(V i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return half4(Finish(i.c), 1); }
            ENDHLSL
        }
    }
}
