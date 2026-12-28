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
                half wake = _MfWake.x, beat = 0.86 + 0.14 * sin(_Time.y * 1.3 + u.x * 5); half dent = Lumps(float3(u * 15, 2)), brush = Lumps(float3(u.x * 5 + dent, u.y * 190, 3)); float2 e2 = float2(ddx(dent), ddy(dent)); half facet = saturate(0.5 + (dent - Lumps(float3(u * 15 + float2(0.12, 0.17), 2))) * 2.6);
                half3 c = lerp(half3(0.010, 0.012, 0.017), half3(0.052, 0.058, 0.075), facet * 0.75 + brush * 0.25) * (0.40 + 1.05 * lamp); c += half3(0.10, 0.13, 0.20) * pow(facet, 6) * 0.35 * lamp;
                float2 w = u * float2(3.1, 3.3); w += 0.35 * float2(Lumps(float3(u * 4, 8)), Lumps(float3(u * 4, 11))); float2 id = floor(w), fr = frac(w); float near = 9, next = 9; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 g = float2(x, y); float2 o = g + 0.15 + 0.7 * float2(Hash2(id + g + 3), Hash2(id + g + 47)) - fr; float dd = dot(o, o); if (dd < near) { next = near; near = dd; } else next = min(next, dd); }
                float split = sqrt(next) - sqrt(near); half rim = smoothstep(0.52, 0.98, max(edge, length(d) * 0.80)), crack = smoothstep(0.075 * rim + 0.004, 0.0, split) * rim, warm = smoothstep(0.34, 0.0, split) * rim; half live = 0.55 + 0.45 * Lumps(float3(u * 5, _Time.y * 0.35)); c *= 1 - 0.6 * warm * rim; c += (half3(3.0, 0.72, 0.09) * crack + half3(1.6, 1.25, 0.6) * crack * crack * crack + half3(0.55, 0.10, 0.012) * warm * warm) * live * beat;
                float2 b = float2(d.x + (d.y > -0.10 ? 0.0 : 0.028), d.y); float blade = max(abs(b.x) - 0.070 * saturate((b.y + 0.96) * 3.2), max(b.y - 0.40, -0.96 - b.y)); float jag = abs(b.y + 0.10 + 0.10 * abs(frac(b.x * 9) - 0.5) + b.x * 0.5) - 0.022; blade = max(blade, -jag); float guard = max(abs(b.y - 0.43 - 0.55 * b.x * b.x) - 0.024, abs(b.x) - 0.30), grip = max(abs(b.x) - 0.026, abs(b.y - 0.60) - 0.15), ring = abs(length(b - float2(0, 0.82)) - 0.052) - 0.014, sd = min(min(blade, guard), min(grip, ring)); half etch = smoothstep(0.0085, 0.002, abs(sd)); c += half3(0.95, 0.62, 0.26) * etch * 0.11 * (0.5 + lamp) - c * smoothstep(0.004, -0.01, sd) * 0.22; c += half3(1.9, 0.42, 0.05) * smoothstep(0.045, 0, abs(jag)) * smoothstep(0.02, -0.02, max(abs(b.x) - 0.08, 0)) * 0.10 * live;
                float line1 = abs(edge - 0.880), line2 = abs(edge - 0.862); half gold = smoothstep(0.0060, 0.0020, line1) + 0.45 * smoothstep(0.0035, 0.0010, line2); float2 k = 0.870 - q; float dia = abs(k.x) + abs(k.y); half notch = smoothstep(0.0085, 0.003, abs(dia - 0.090)) * step(-0.02, k.x) * step(-0.02, k.y), gem = smoothstep(0.034, 0.026, dia); float tick = abs(frac((q.x > q.y ? d.y : d.x) * 18) - 0.5); half rune = smoothstep(0.08, 0.02, tick - 0.02) * step(0.900, edge) * step(edge, 0.935) * step(corner, 0.80) * step(0.45, Hash2(floor((q.x > q.y ? d.y : d.x) * 18) + floor(d * 0.99) * 7));
                c = lerp(c, half3(0.95, 0.56, 0.18) * (0.30 + 0.95 * lamp) * beat, saturate(max(gold, notch) * (1 - crack))); c = lerp(c, half3(1.1, 0.42, 1.9) * beat, gem); c += half3(0.42, 0.24, 0.95) * rune * 0.55 * beat;
                half worn = smoothstep(0.955, 0.999, edge + (dent - 0.5) * 0.03); c += half3(0.30, 0.36, 0.48) * worn * (0.4 + 0.8 * lamp) * (1 - crack);
                if (_Row >= 0) { float ry = abs(u.y - _Row); half bar = smoothstep(0.034, 0.026, ry + (dent - 0.5) * 0.006) * smoothstep(0.82, 0.60, q.x), hot = saturate(1 - ry * 34), flow = Lumps(float3(u.x * 7 - _Time.y * 0.5, u.y * 26, _Time.y * 0.3)); c = lerp(c, half3(0.10, 0.018, 0.004) + half3(1.15, 0.26, 0.030) * hot * (0.35 + 0.75 * flow) + half3(1.3, 0.75, 0.22) * smoothstep(0.62, 0.95, flow) * hot * 0.5, bar * 0.92); c += half3(1.9, 0.72, 0.12) * smoothstep(0.0035, 0.001, abs(ry - 0.0285)) * smoothstep(0.82, 0.55, q.x) * beat; c += half3(0.42, 0.09, 0.012) * smoothstep(0.09, 0.02, ry) * (1 - bar) * smoothstep(0.86, 0.4, q.x); } return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
