Shader "Misforged/Far"
{
    Properties { _Color ("Rock", 2D) = "gray" {} _Glow ("Glow", Range(0,6)) = 2.6 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_Color); SAMPLER(sampler_Color);
            CBUFFER_START(UnityPerMaterial) half _Glow; CBUFFER_END
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; half4 fog : TEXCOORD0; float2 uv : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(w); half3 n = TransformObjectToWorldNormal(i.n); half3 v = normalize(_WorldSpaceCameraPos - w);
                half wake = _MfWake.y; half3 a = Lin2(i.c.rgb); half rim = 1 - saturate(dot(n, v)); rim *= rim;
                half3 c = a * (saturate(dot(n, MOON) * 0.8 + 0.2) * C_MOON * 1.25 * (1 - wake * 0.75) + saturate(dot(n, SUN) * 0.8 + 0.2) * C_SUN * 1.15 * wake + lerp(C_AMB, C_DAY, wake) * (0.8 + 0.4 * n.y));
                c += a * rim * (C_MOON * (1 - wake) * 0.6 + C_SUN * wake * 0.5);
                half pulse = 0.80 + 0.13 * sin(_Time.y * 1.3 + w.y * 0.06 + w.x * 0.045) + 0.09 * sin(_Time.y * 2.9 + w.x * 0.11 - w.z * 0.07);
                o.fog = Fog(w, wake); o.fog.a *= 0.74 - 0.45 * i.c.a; o.c = half4(lerp(c, a * _Glow * pulse * Lamp(w), i.c.a), i.c.a); o.uv = i.uv; return o;
            }
            half4 frag(V i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); 
                half3 t = SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uv).rgb * (0.4 + SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uv * 0.23).rgb * 1.6) * 2.9;
                return half4(Unband(Finish(lerp(i.c.rgb * lerp(t, 1, i.c.a), i.fog.rgb, i.fog.a)), i.p.xy), 1); }
            ENDHLSL
        }
    }
}
