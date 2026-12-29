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
                float2 u = i.uv, d = u * 2 - 1, m = d * float2(0.5, 0.37), half_ = float2(0.5, 0.37); half wake = _MfWake.x, beat = 0.90 + 0.10 * sin(_Time.y * 1.1), dent = Lumps(float3(u * float2(14, 10), 2));
                half soft = Lumps(float3(u * float2(5, 4), 3)) * 0.6 + Lumps(float3(u * float2(17, 13), 5)) * 0.3 + Lumps(float3(u * float2(60, 44), 7)) * 0.1; half lamp = saturate(1.12 - length(d * float2(0.75, 0.9) - float2(0, 0.25)) * 0.62);
                half3 c = lerp(half3(0.016, 0.019, 0.034), half3(0.040, 0.044, 0.072), soft) * (0.55 + 0.85 * lamp); float2 e = half_ - abs(m); float near = min(e.x, e.y); c *= lerp(0.45, 1, smoothstep(0.0, 0.05, near));
                float2 g = e - 0.022; float corner = length(max(0.055 - g, 0)) - 0.055; float line1 = abs(max(corner, -min(g.x, g.y))), line2 = abs(min(e.x, e.y) - 0.034); half gold = smoothstep(0.0030, 0.0012, line1) + 0.45 * smoothstep(0.0016, 0.0006, line2) * step(0.085, max(e.x, e.y) * step(0.085, min(max(e.x, 0.085), max(e.y, 0.085))));
                float2 r = m - float2(0, 0.256); float rule = max(abs(r.y) - 0.0008, abs(r.x) - 0.30); float gem = abs(r.x) + abs(r.y) * 1.2; half trim = smoothstep(0.0012, 0, rule) * smoothstep(0.30, 0.05, abs(r.x)) * step(0.018, gem), stone = smoothstep(0.0115, 0.0095, gem), rim = smoothstep(0.0016, 0.0004, abs(gem - 0.0155));
                c += half3(0.95, 0.60, 0.24) * (saturate(gold) * (0.35 + 0.75 * lamp) + (trim * 0.75 + rim)) * beat; c = lerp(c, half3(0.75, 0.45, 1.65) * (0.8 + 0.5 * soft) * beat, stone);
                if (_Row >= 0) { float ry = abs(u.y - _Row); half bar = smoothstep(0.034, 0.026, ry + (dent - 0.5) * 0.006) * smoothstep(0.90, 0.70, abs(d.x)), hot = saturate(1 - ry * 34), flow = Lumps(float3(u.x * 7 - _Time.y * 0.5, u.y * 26, _Time.y * 0.3)); c = lerp(c, half3(0.10, 0.018, 0.004) + half3(1.15, 0.26, 0.030) * hot * (0.35 + 0.75 * flow) + half3(1.3, 0.75, 0.22) * smoothstep(0.62, 0.95, flow) * hot * 0.5, bar * 0.92); c += half3(1.9, 0.72, 0.12) * smoothstep(0.0035, 0.001, abs(ry - 0.0285)) * smoothstep(0.90, 0.40, abs(d.x)) * beat; c += half3(0.42, 0.09, 0.012) * smoothstep(0.09, 0.02, ry) * (1 - bar) * smoothstep(0.90, 0.4, abs(d.x)); } return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
