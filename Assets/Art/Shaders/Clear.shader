Shader "Misforged/Clear"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Fade ("Shown", Range(0,1)) = 1 _Kind ("Fire, flow, rock, spark", Vector) = (1,0,0,0) _Trait ("Gas, wet, ice, crust", Vector) = (0,0,0,0) _Core ("Heart", Color) = (1,1,1,1) _Edge ("Edge", Color) = (.6,.8,1,1) _Flow ("Speed, tint, unused, 0 wave 1 shield", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+18" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #define MF_LUCID
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Kind, _Trait, _Core, _Edge, _Flow; half _Fade; CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; float4 u : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 u : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformWorldToHClip(i.p.xyz); o.u = i.u; o.c = i.c; return o; }
            half2 T(float2 u) { return SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, u, 0).rg; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float t = _Time.y; half on = i.c.a * _Fade; half3 white = lerp(_Core.rgb, half3(1, 1, 1), .72), hue = _Edge.rgb;
                [branch] if (_Flow.w < .5)
                {
                    float x = i.u.x, y = i.u.y; half ends = smoothstep(1, .55, abs(x)), old = i.c.r, n = T(float2(x * .9 + i.u.w, y * .22 - t * .5)).r, m = T(float2(x * 2.6 + i.u.w, y * .35 - t * 1.1)).g;
                    half line1 = exp(-(1 - y) * 30), glow = exp(-(1 - y) * 7), threads = smoothstep(.56, .82, m) * y * y, body = y * (.35 + .65 * n); half k = on * ends;
                    half3 c = white * (line1 * 1.9 + threads * .34) + hue * (glow * .75 + body * .34); half a = saturate(line1 * .75 + glow * .16 + threads * .14 + body * .16); return half4(Finish(c * k), a * k);
                }
                float2 q = i.u.xy; half r = length(q), show = i.c.r, n = T(q * .34 + float2(t * .03, -t * .05)).r, m = T(q * .95 + n * .12 - float2(t * .07, t * .02)).g; clip(1.02 - r);
                half grown = show * 1.25, front = exp(-abs(r - grown) * 26) * (1 - show) * 1.2, in_ = smoothstep(0, .12, grown - r) * smoothstep(0, .25, show - (n - .5) * .5 * (1 - show)); float swirl = atan2(q.y, q.x) * .159 + r * .35 - t * .06; half arcs = smoothstep(.60, .92, T(float2(swirl * 2, r * .5 - t * .04)).r) * r * r * r * r;
                half rim = exp(-abs(r - .965) * 70) * 1.5 + exp(-abs(r - .90) * 120) * .35, veil = r * r * r * r * (.05 + .16 * m) + .006, veins = smoothstep(.030, .0, abs(m - .5)) * .10 * r * r; float2 to = q - i.u.zw; half hit = i.c.g, ring = hit > 0 ? (exp(-abs(length(to) - (1 - hit) * 1.4) * 34) * 1.0 + exp(-dot(to, to) * 60) * .9) * hit * hit : 0;
                half3 c = white * (rim * .75 + arcs * .10 + veins * .5 + ring * .8) + hue * (veil + arcs * .28 + ring * .5 + rim * .7); half a = saturate(rim * .5 + veil * .3 + arcs * .06 + ring * .25); return half4(Finish(c * in_ + white * front), saturate(a * in_ + front * .3)) * on;
            }
            ENDHLSL
        }
    }
}
