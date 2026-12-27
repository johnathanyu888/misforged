Shader "Misforged/Coat"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Core ("Heart", Color) = (1,.8,.3,1) _Edge ("Edge", Color) = (1,.3,.05,1) _Kind ("Fire, flow, rock, spark", Vector) = (1,0,0,0) _CoatA ("Painted 1", Vector) = (0,0,0,0) _CoatB ("Painted 2", Vector) = (0,0,0,0) _CoatC ("Painted 3", Vector) = (0,0,0,0) _CoatD ("Painted 4", Vector) = (0,0,0,0) _CoatY ("Where the blade starts, one over its length", Vector) = (0,1,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest+5" "RenderType"="TransparentCutout" } Cull Off AlphaToMask On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Core, _Edge, _Kind, _CoatA, _CoatB, _CoatC, _CoatD; float4 _CoatY; CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; half3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 os : TEXCOORD0; half2 k : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            half Coat(float y)
            {
                float u = clamp((y - _CoatY.x) * _CoatY.y * 16 - 0.5, 0, 14.999); int a = (int)u; half s[16] = { _CoatA.x, _CoatA.y, _CoatA.z, _CoatA.w, _CoatB.x, _CoatB.y, _CoatB.z, _CoatB.w, _CoatC.x, _CoatC.y, _CoatC.z, _CoatC.w, _CoatD.x, _CoatD.y, _CoatD.z, _CoatD.w }; return lerp(s[a], s[a + 1], frac(u));
            }
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 ws = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n); half puff = Lumps(i.p.xyz * 26 - float3(0, _Time.y * 3, 0));
                ws += n * (0.0035 + 0.013 * puff * (1 - _Kind.z * 0.6)) + float3(0, _Kind.x * 0.018 * puff, 0); o.p = TransformWorldToHClip(ws); o.os = i.p.xyz; o.k = half2(puff, saturate(dot(n, float3(0, 1, 0)) * 0.5 + 0.5)); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half span = (i.os.y - _CoatY.x) * _CoatY.y; clip(min(min(span, 1.04 - span), 0.075 - abs(i.os.x))); half on = Coat(i.os.y); clip(on - 0.05); float t = _Time.y; float2 u = float2(i.os.x + i.os.z * 1.7, i.os.y);
                half a = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, u * float2(5.5, 1.5) - float2(0, t * 0.55)).g, b = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, u * float2(11, 3.4) + float2(0.31, -t * 0.95)).g; half n = (a * 0.55 + b * 0.45 - 0.46) * 1.6 + 0.5, arc = 1 - saturate(abs(a - 0.46) * 16);
                half lick = lerp(n, 0.32 + 0.62 * arc, _Kind.w), front = on * (1 - on) * 4, need = lerp(1.02, 0.56, smoothstep(0, 0.85, on)) - front * 0.10; half cover = smoothstep(need - 0.05, need + 0.02, lick); clip(cover - 0.1);
                half3 c = lerp(_Edge.rgb * 0.10, lerp(_Edge.rgb * 1.5, _Core.rgb * 2.2 + 0.1, smoothstep(0.10, 0.26, lick - need)), smoothstep(0, 0.07, lick - need)) * (1 + front * 0.7); return half4(Finish(c), cover);
            }
            ENDHLSL
        }
    }
}
