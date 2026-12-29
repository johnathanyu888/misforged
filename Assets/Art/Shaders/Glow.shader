Shader "Misforged/Glow"
{
    Properties { _Power ("Power", Range(0,8)) = 2.5  _Rune ("Floor rune", Range(0,1)) = 0 _Burn ("Burned away", Range(0,1)) = 0 _Crust ("Cooling crust", Range(0,1)) = 0 }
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
            CBUFFER_START(UnityPerMaterial) half _Power, _Rune, _Burn, _Crust; CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half3 c : COLOR; float3 ws : TEXCOORD0; float3 os : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = TransformObjectToWorld(i.p.xyz); o.ws = w; o.os = i.p.xyz; o.p = TransformWorldToHClip(w);
                half wave = pow(saturate(0.5 + 0.5 * sin(i.c.a * 7 - _Time.y * 0.9)), 4);
                half ember = i.c.a * (0.65 + 0.35 * sin(_Time.y * 2.1 + w.x * 7 + w.z * 5)) * _MfWake.w;
                o.c = Lin2(i.c.rgb) * _Power * lerp(ember * Lamp(w), (0.34 + wave * 0.95) * (1 + 2.6 * _MfMagic.x) + _MfMagic.z * 3 * exp(-abs(length(w.xz) - _MfMagic.y) * 0.6), _Rune); return o;
            }
            half4 frag(V i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half n = _Crust > 0 ? Lumps(i.os * 24 + float3(0, _Time.y * .05, 0)) * .65 + Lumps(i.os * 61) * .35 : 1; half3 c = i.c * lerp(half3(1, 1, 1), lerp(half3(.16, .07, .05), half3(1.15, 1.1, 1), smoothstep(.30, .66, n)), _Crust); half3 ember = _Burn > 0 ? Burn(i.ws, _Burn) : 0; return half4(Finish(c * (1 - _Burn) + ember), 1); }
            ENDHLSL
        }
    }
}
