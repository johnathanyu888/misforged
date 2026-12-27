Shader "Misforged/Smelt"
{
    Properties { _Melt ("Melted, molten line height, ore height", Vector) = (0,0,0.1,0) }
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
            CBUFFER_START(UnityPerMaterial) float4 _Melt; CBUFFER_END
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half3 c : COLOR; float3 ws : TEXCOORD0; float3 os : TEXCOORD1; half3 n : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 w = TransformObjectToWorld(i.p.xyz); float up = saturate((w.y - _Melt.y) / max(_Melt.z, 0.01));
                w.xz += normalize(i.n).xz * 0.006 * _Melt.x * (1 - up); o.ws = w; o.os = i.p.xyz; o.p = TransformWorldToHClip(w); o.c = Lin2(i.c.rgb); o.n = TransformObjectToWorldNormal(i.n); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float up = (i.ws.y - _Melt.y) / max(_Melt.z, 0.01); half lump = Lumps(i.os * 90), left = up - 0.10 + 0.34 * lump * (0.3 + _Melt.x); clip(left);
                half heat = saturate(_Melt.x * 1.5 + 0.55 - up * 0.9), crack = smoothstep(0.14, 0, abs(Lumps(i.os * 60) - 0.5)); half3 c = i.c * (0.25 + 0.75 * saturate(i.n.y * 0.5 + 0.6)) * half3(1.1, 0.75, 0.5) * (1 - 0.6 * heat);
                c += half3(3.2, 0.78, 0.10) * heat * heat * (0.35 + crack) + half3(3.6, 1.9, 0.55) * pow(saturate(1 - left * 5), 2); return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
