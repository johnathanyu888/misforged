Shader "Misforged/Vial"
{
    Properties { _Level ("Full", Range(0,1)) = 1 _Low ("Running out", Range(0,1)) = 0 _Life ("0 mana, 1 health, 2 medallion", Range(0,2)) = 0 _Ghost ("Just lost", Range(0,1)) = 0 _Fade ("Shown", Range(0,1)) = 1 _Stir ("Just changed", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+16" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half _Level, _Low, _Life, _Ghost, _Fade, _Stir; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_Life > 1.5)
                {
                    float2 m = i.uv * 2 - 1; float r = length(m), s = fwidth(r) + 1e-4, turn = atan2(m.x, m.y) / 6.2832, at = turn < 0 ? turn + 1 : turn, bump = 0.93 + 0.035 * cos(turn * 6.2832 * 8); half all = saturate((bump - r) / s), grain = Lumps(float3(m * 4, 9)), flow2 = Lumps(float3(m * 3, _Time.y * 0.7));
                    half3 face2 = lerp(half3(0.014, 0.014, 0.020), half3(0.060, 0.058, 0.074), grain) * (1.1 - 0.5 * r), rim2 = lerp(half3(0.12, 0.062, 0.018), half3(0.80, 0.46, 0.14), saturate(0.45 + m.y * 0.5 + grain * 0.3)); half outer = saturate((r - 0.80) / s), inner = saturate((r - 0.52) / s) * saturate((0.58 - r) / s), lane = saturate((r - 0.60) / s) * saturate((0.76 - r) / s), burns = saturate((_Level - at) * 60);
                    half3 c2 = lerp(face2, lerp(half3(0.010, 0.009, 0.012), half3(0.85, 0.13, 0.015) * (0.5 + flow2) + half3(0.18, 0.09, 0.02), burns), lane); c2 = lerp(c2, rim2, max(outer, inner)); return half4(Finish(c2) * all, all) * _Fade;
                }
                float2 q = (i.uv - 0.5) * float2(5, 1); float t = _Time.y, soft = fwidth(q.y) + 1e-4, ay = abs(q.y);
                float tall = 0.19 * saturate((2.42 - q.x) / 0.70), blade = max(ay - tall, -1.62 - q.x), guard = max(abs(q.x + 1.68 - q.y * q.y * 0.7) - 0.075 * (1.25 - ay), ay - 0.40), grip = 1, knob = length(q - float2(-2.06, 0)) - 0.40;
                half inBlade = saturate(-blade / soft), inGuard = saturate(-guard / soft), inGrip = saturate(-grip / soft), inKnob = saturate(-knob / soft), slab = max(max(inBlade, inGuard), max(inGrip, inKnob));
                half dent = Lumps(float3(q * float2(5, 9), 3)), edge = saturate(1 - (tall - ay) / 0.055), core = saturate((tall - 0.045 - ay) / soft) * step(-1.56, q.x);
                half3 iron = lerp(half3(0.020, 0.021, 0.028), half3(0.085, 0.085, 0.105), dent), steel = iron + edge * half3(0.34, 0.32, 0.34) * (0.55 + 0.45 * step(0, q.y)), gold = lerp(half3(0.16, 0.085, 0.025), half3(0.85, 0.50, 0.16), saturate(0.35 + q.y * 1.6 + dent * 0.4));
                float x = (q.x + 1.56) / 3.80; half flow = Lumps(float3(q.x * 2.4 - t * 0.55, q.y * 7, t * 0.35)), full = saturate((_Level - x + (flow - 0.5) * 0.035) * 45), face = saturate(1 - abs(x - _Level) * 22), mid = saturate(1 - ay / max(tall, 0.01));
                half3 heat = lerp(half3(0.20, 0.006, 0.004), half3(0.80, 0.105, 0.012), saturate(flow * 1.3 - 0.25 + mid * 0.35)) + mid * mid * saturate(flow * 2 - 0.7) * half3(0.55, 0.30, 0.06), rune = lerp(half3(0.006, 0.028, 0.15), half3(0.03, 0.20, 0.62), saturate(flow * 1.3 - 0.25 + mid * 0.35));
                float cell = frac(q.x * 2.6), zig = abs(q.y - (abs(cell - 0.5) * 2 - 0.5) * 0.13); rune += saturate(1 - zig * 34) * half3(0.30, 0.75, 1.0);
                half beat = 0.55 + 0.75 * saturate(0.5 + 0.5 * sin(t * 6.6)); half3 lit = lerp(rune * lerp(1, 0.45 * beat, _Low), heat * lerp(1, beat, _Low), _Life);
                half crack = saturate(1 - abs(Lumps(float3(q * float2(3.5, 8), 7)) - 0.5) * 26); half3 cold = iron * 0.55 + crack * lerp(half3(0.01, 0.05, 0.12), half3(0.26, 0.035, 0.008), _Life); half lost = saturate((_Ghost - x) * 45) * (1 - full); cold = lerp(cold, half3(1.9, 1.45, 0.85), lost);
                half3 col = lerp(steel, lerp(cold, lit, full) + face * full * lerp(half3(0.4, 0.9, 1.2), half3(0.9, 0.6, 0.22), _Life), core); col = lerp(col, half3(0.10, 0.045, 0.022) * (0.6 + 0.5 * sin(q.x * 60)), inGrip * (1 - inBlade)); col = lerp(col, gold, max(inGuard, inKnob)); float2 h = (q - float2(-2.06, 0)) / 0.40; float well = length(h) - 0.80; float2 u = float2(abs(h.x), h.y + 0.10) * 1.55; float heart = (u.x + u.y > 1) ? length(u - float2(0.25, 0.75)) - 0.354 : min(length(u - float2(0, 1)), length(u - 0.5 * max(u.x + u.y, 0))) * sign(u.x - u.y);
                float2 k = abs(h); float spark = pow(k.x + 1e-4, 0.55) + pow(k.y + 1e-4, 0.55) - 0.80; float mark = lerp(spark * 0.5, heart, _Life), ms = soft * 3; half inMark = saturate(-mark / ms), glow3 = saturate(1 - max(mark, 0) * 2.2); half3 tone = lerp(half3(0.10, 0.50, 1.05), half3(1.05, 0.07, 0.035), _Life) * lerp(1, 0.6 + 0.8 * beat, _Low);
                half3 dish = lerp(half3(0.010, 0.010, 0.016), tone * 0.35, glow3 * glow3); col = lerp(col, lerp(dish, tone * (0.75 + 0.45 * flow) + 0.16 * saturate(h.y), inMark), inKnob * saturate(-well / ms));
                col *= 1 + 0.45 * _Stir; half shade = max(saturate(1 - max(blade, 0) / 0.22), saturate(1 - max(knob, 0) / 0.10)); shade *= shade * 0.62; return half4(Finish(col) * slab, max(slab, shade)) * _Fade;
            }
            ENDHLSL
        }
    }
}
