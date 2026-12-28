Shader "Misforged/Page"
{
    Properties { _Row ("Lit line", Float) = -1 }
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
            CBUFFER_START(UnityPerMaterial) float _Row; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 u = i.uv, d = u * 2 - 1, q = abs(d); half fine = Lumps(float3(u * float2(9, 150), 1)), coarse = Lumps(float3(u * float2(3, 26), 4)), pits = Lumps(float3(u * 46, 7)); float edge = max(q.x, q.y), corner = min(q.x, q.y); clip(1.0 - edge - pits * 0.010 * step(0.985, edge)); float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.ws); half lamp = pow(saturate(1.05 - length(d - float2(0, 0.35)) * 0.55), 2) * (0.92 + 0.08 * Flicker(2));
                float plank = u.y * 6, seam = abs(frac(plank) - 0.5); half3 c = lerp(half3(0.020, 0.012, 0.007), half3(0.062, 0.034, 0.018), fine * 0.6 + coarse * 0.5) * (0.80 + 0.35 * frac(floor(plank) * 0.37)) * lerp(0.35, 1, smoothstep(0.5, 0.485, seam)) * (0.45 + lamp);
                half3 iron = lerp(half3(0.020, 0.022, 0.026), half3(0.085, 0.085, 0.092), pits * 0.7 + 0.3 * smoothstep(0.895, 0.93, edge)) * (0.5 + 0.9 * lamp); half band = smoothstep(0.890, 0.900, edge); iron += half3(0.30, 0.24, 0.16) * smoothstep(0.018, 0.0, abs(edge - 0.905)) * lamp;
                float2 cell = float2(abs(q.x - 0.945), abs(q.y - 0.945)); float stud = min(length(float2(q.x - 0.945, q.y - 0.945)), min(length(float2(q.x - 0.945, q.y)), length(float2(q.x, q.y - 0.945)))); half rivet = smoothstep(0.030, 0.024, stud); iron = lerp(iron, half3(0.34, 0.24, 0.11) * (0.35 + lamp) * (1.25 - stud * 26), rivet); c = lerp(c, iron, band);
                half beat = 0.85 + 0.15 * sin(_Time.y * 1.3 + u.x * 5), gold = smoothstep(0.0065, 0.0025, abs(edge - 0.862)); float2 k = 0.862 - q; float dia = abs(k.x) + abs(k.y); half curl = max(smoothstep(0.0075, 0.003, abs(dia - 0.105)), smoothstep(0.030, 0.022, abs(k.x - 0.028) + abs(k.y - 0.028))) * step(0, k.x) * step(0, k.y); c += half3(0.95, 0.52, 0.16) * max(gold, curl * 0.8) * beat * (0.45 + 0.7 * lamp);
                if (_Row >= 0) { half on = smoothstep(0.036, 0.018, abs(u.y - _Row)) * smoothstep(0.84, 0.55, q.x); c += half3(0.42, 0.18, 0.035) * on * (0.85 + 0.3 * fine); } return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
