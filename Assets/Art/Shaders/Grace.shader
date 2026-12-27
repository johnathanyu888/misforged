Shader "Misforged/Grace"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" } Blend OneMinusDstColor One ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #define MF_LUCID
            #include "Misforged.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; float4 u : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 u : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformWorldToHClip(i.p.xyz); o.u = i.u; o.c = i.c; return o; }
            half N(float2 u) { return (SAMPLE_TEXTURE2D(_Noise, sampler_Noise, u).g - .46) * 2.4; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float t = _Time.y; float2 q = i.u.xy; float k = i.u.z, s = i.u.w; half a = 0, r = length(q), hot = 0;
                if (k < .5) { half n = N(float2(q.x * .22 + s, q.y * .05 - t * .018)), m = N(float2(q.x * .55 - s, q.y * .07 + t * .025)); a = exp(-q.x * q.x * 3.4) * smoothstep(0, .10, q.y) * Sqr(1 - q.y) * saturate(.62 + n * .55 + m * .35) * smoothstep(1, .8, abs(q.x)); }
                else if (k < 1.5) { float2 d = q / max(r, 1e-3); half ray = saturate(.42 + N(d * .30 + s + t * .010) * .75 + N(d * .62 - s - t * .016) * .45); a = (exp(-r * 4.4) * (.25 + 1.5 * ray * ray) + exp(-r * r * 46) * .10) * smoothstep(1, .55, r) * smoothstep(0, .16, r); }
                else if (k < 2.5) { half turn = frac(atan2(q.y, q.x) * .159155 + .25), off = r - .78, drawn = smoothstep(turn, turn + .06, s * 1.08); a = (exp(-off * off * 2600) * 1.5 + exp(-abs(off) * 13) * .30) * drawn * (.80 + .20 * sin(turn * 18.85 + t * 1.4)) * smoothstep(1, .9, r); hot = exp(-off * off * 5000) * .6; }
                else if (k < 3.5) { a = exp(-r * r * 11) + exp(-abs(q.x * q.y) * 90) * exp(-r * 4.5) * .9; a *= smoothstep(1, .7, r); hot = exp(-r * r * 40); }
                else if (k < 4.5) { half n = N(float2(q.x * .20 + s, q.y * .30 - t * .10)), m = N(float2(q.x * .12 - s, q.y * .16 - t * .06)); a = (exp(-q.x * q.x * 3) * saturate(.42 + n * .6) * .75 + exp(-Sqr((q.x - m * .5) * 7)) * .55 + exp(-Sqr((q.x + .35 - n * .3) * 10)) * .3) * smoothstep(1, .75, abs(q.x)); }
                else if (k < 5.5) a = exp(-r * r * 4.2) * smoothstep(1, .7, r);
                else { half e = abs(q.x); a = (.20 + .30 * (1 - q.y) + smoothstep(.45, .92, e) * .65 + exp(-q.x * q.x * 70) * .35) * smoothstep(1, .93, e) * smoothstep(0, .12, q.y); hot = smoothstep(.75, .95, e) * .25; }
                half3 c = (i.c.rgb + hot * half3(.6, .55, .45)) * a * i.c.a; return half4(Finish(c), 0);
            }
            ENDHLSL
        }
    }
}
