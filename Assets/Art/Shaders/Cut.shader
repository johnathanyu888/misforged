Shader "Misforged/Cut"
{
    Properties { _Power ("Power", Range(0,8)) = 2.7 _Burn ("Burned away", Range(0,1)) = 0 }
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
            CBUFFER_START(UnityPerMaterial) half _Power, _Burn; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half3 c : COLOR; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 k : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n);
                half ember = i.c.a * (0.65 + 0.35 * sin(_Time.y * 2.1 + o.ws.x * 7 + o.ws.z * 5)) * _MfWake.w; o.c = Lin2(i.c.rgb) * _Power * ember;
                o.k = float4((i.c.g - 0.30) / 0.24 * 0.4, (i.c.b - 0.04) / 0.12 * 0.4, i.uv.x - 2, max(_Time.y - i.uv.y, 0)); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half3 c = i.c, ember = _Burn > 0 ? Burn(i.ws, _Burn) : half3(0, 0, 0);
                if (i.k.z > -0.5)
                {
                    half wet = step(3.0, i.k.z); float3 q = float3(i.k.xy, 0.37); float age = i.k.w; half r = saturate(i.k.z - 4 * wet), g1 = Lumps(q * 48), g2 = Lumps(q * 170), ring = 0.72 + 0.28 * sin(r * 34 + g1 * 9), w = _MfWake.x;
                    half heat = saturate((lerp(0.30, 1.05, r * r) + (g1 - 0.5) * 0.55 + (g2 - 0.5) * 0.25) * exp(-age * (1.55 - 0.75 * r)) + 0.45 * exp(-age * 6));
                    half coal = smoothstep(0.66, 0.90, g2 * 0.7 + g1 * 0.3) * (0.7 + 0.3 * sin(_Time.y * 7 + g1 * 40)) * exp(-age * 0.55), h2 = heat * heat;
                    float3 n = normalize(i.n); half3 amb = lerp(C_AMB * 1.5, C_DAY, w) * (0.72 + 0.42 * n.y) + saturate(dot(n, MOON)) * C_MOON * (0.7 - 0.5 * w) + saturate(dot(n, SUN)) * C_SUN * w * 0.7;
                    c = lerp(half3(0.030, 0.022, 0.020), half3(0.17, 0.095, 0.060), g1 * ring) * lerp(1, 0.45, r * r) * amb;
                    c += half3(2.9, 0.50, 0.05) * h2 * (0.65 + 0.35 * ring) + half3(3.2, 2.7, 1.6) * h2 * h2 * h2 + half3(3.4, 0.95, 0.12) * coal;
                    half shine = pow(saturate(dot(n, normalize(MOON + normalize(_WorldSpaceCameraPos - i.ws)))), 24) * (0.4 + g2);
                    half3 meat = lerp(lerp(half3(0.50, 0.42, 0.30), half3(0.15, 0.010, 0.009), smoothstep(0.16, 0.24, r + (g1 - 0.5) * 0.1)), half3(0.30, 0.09, 0.055), smoothstep(0.84, 0.95, r + (g2 - 0.5) * 0.12)) * (0.6 + 0.7 * g1) * amb * 1.5 + shine * half3(0.5, 0.35, 0.33); c = lerp(c, meat, wet);
                }
                return half4(Finish(c * (1 - _Burn) + ember), 1);
            }
            ENDHLSL
        }
    }
}
