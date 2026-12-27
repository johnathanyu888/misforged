Shader "Misforged/Tear"
{
    Properties { _Open ("How open", Range(0,1)) = 1 _Home ("Leads home", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" } Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Open; half _Home; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.uv = i.uv * 2 - 1; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Time.y; float2 u = i.uv; half ragged = Lumps(float3(u.y * 5, t * 0.7, u.x * 1.5)) - 0.5, fine = Lumps(float3(u.y * 17, t * 1.6, 4)) - 0.5; float tall = lerp(0.2, 1, saturate(_Open * 1.6)), y = u.y / tall, wide = saturate(1 - y * y) * _Open * 0.62;
                float off = wide + (ragged * 0.22 + fine * 0.09) * saturate(1 - y * y) - abs(u.x + ragged * 0.12); clip(min(off, 1 - abs(y)));
                float3 d = normalize(i.ws - _WorldSpaceCameraPos); float2 s = float2(atan2(u.x, u.y * 0.5), length(u * float2(1, 0.5))); half flow = Lumps(float3(d.xy * 7, t * 0.12)), curl = Lumps(float3(cos(s.x + s.y * 5 - t) * 2, sin(s.x + s.y * 5 - t) * 2, s.y * 6 - t * 0.5));
                half3 there = lerp(lerp(half3(0.012, 0.025, 0.09), half3(0.10, 0.20, 0.55), flow * curl * 1.8), lerp(half3(0.05, 0.012, 0.004), half3(0.62, 0.15, 0.02), pow(flow * curl * 1.9, 1.6)), _Home);
                float3 g = d * 46; half star = step(0.965, Hash3(floor(g))) * saturate(1 - length(frac(g) - 0.5) * 2.4); there += star * lerp(half3(0.7, 0.9, 1.4), half3(1.6, 0.9, 0.3), _Home) * (0.6 + 0.4 * sin(t * 3 + Hash3(floor(g) + 3) * 40));
                half rim = saturate(1 - off * 9), hot = rim * rim; half3 c = there + half3(3.6, 1.35, 0.30) * hot * hot + half3(0.9, 0.16, 0.05) * rim; return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
