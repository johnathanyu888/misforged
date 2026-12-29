Shader "Misforged/Surge"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Fade ("Shown", Range(0,1)) = 1 _Kind ("Fire, flow, rock, spark", Vector) = (1,0,0,0) _Trait ("Gas, wet, ice, crust", Vector) = (0,0,0,0) _Core ("Heart", Color) = (1,.8,.3,1) _Edge ("Edge", Color) = (1,.2,.02,1) _Flow ("Clear air", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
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
            struct V { float4 p : SV_POSITION; float4 u : TEXCOORD0; half4 c : COLOR; float3 ws : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = i.p.xyz; o.p = TransformWorldToHClip(i.p.xyz); o.u = i.u; o.c = i.c; return o; }
            half2 T(float2 u) { return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, u).rg; }
            half N(float2 u) { return (T(u).g - .46) * 2.4; }
            half3 Ramp(half h) { return _Edge.rgb * half3(.13, .07, .15) + _Edge.rgb * half3(.95, 1.05, 1) * smoothstep(.02, .36, h) + _Core.rgb * half3(1.15, .72, .35) * smoothstep(.30, .74, h) + half3(1.3, 1.15, .55) * smoothstep(.70, 1.12, h); }
            void Under(inout half4 sum, half3 c, half a) { a = saturate(a) * (1 - sum.a); sum.rgb += c * a; sum.a += a; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float t = _Time.y, seed = i.u.z, along = i.u.w; float2 p = float2(i.u.x, i.u.y * 2 - 1); float y = i.u.y; half gone = i.c.a, young = i.c.r; half4 sum = 0; half3 glow = 0; half wet = step(.6, _Trait.y), flow = _Kind.y * step(.05, _Kind.y), hard = step(.5, _Kind.z);
                float rise = y * .9 - t * 1.1 + seed; half n = T(float2(p.x * .20 + seed * 3.7, y * .20 - t * .30 + seed)).r, m = N(float2(p.x * .42 + n * .3 + seed * 1.3, y * .36 - t * .62)), e = N(float2(p.x * .95 + m * .12 - seed * 2.1, y * .80 - t * 1.05));
                half ends = smoothstep(0, .10, y) * smoothstep(1, .86, y), sides = smoothstep(1, .72, abs(p.x));
                [branch] if (_Kind.x > .05)
                {
                    half x = abs(p.x + (n - .5) * 1.7 * y * y + m * .16 * y), wide = .82 * sqrt(saturate(y * 7 + .12)) * pow(saturate(1.02 - y), .72) + .01, d = 1 - x / wide + m * .95 * (.12 + y) + e * .52 * (.20 + y) - y * .18 - gone * 1.6; half body = smoothstep(.02, .26, d) * smoothstep(.02, .22, y + m * .09 + e * .05 - p.x * p.x * .16) * smoothstep(1, .82, y) * sides, heat = saturate(d * .72 + e * .26 + m * .14 - y * .40 + .20 + young * .25);
                    Under(sum, Ramp(heat), body * lerp(.50, .93, smoothstep(.08, .5, heat)) * _Kind.x); glow += _Edge.rgb * exp(-dot(p * float2(1.5, 1.1), p * float2(1.5, 1.1)) * 1.9) * .16 * _Kind.x * (1 - gone);
                }
                [branch] if (flow * wet > .05)
                {
                    float2 w = float2(along * .26 + p.x * .07, i.ws.y * .13); half a = N(w + float2(t * .05, -t * .26)), b = N(w * float2(2.6, 1.5) + float2(a * .12 + .3, -t * .55)), c1 = N(p * float2(.55, .30) + float2(seed * 1.9 + b * .06, -t * .95)); half crest = .84 + .22 * c1 + .14 * b - p.x * p.x * .46, top = crest - y, d = min(top * 2.6, (y - .10 - .16 * c1 - .10 * p.x * p.x) * 3.4) + .16 * c1 - gone * 2.2;
                    half body = smoothstep(.0, .34, d) * smoothstep(1, .55, abs(p.x) + c1 * .12); float3 nn = normalize(float3(b * .55 + c1 * .30, .55 + a * .35, .9)); half lit = saturate(dot(nn, normalize(float3(-.3, .8, .5)))), foam = saturate(smoothstep(.34, .02, top + b * .12) * .9 + smoothstep(.55, 1.05, b * .8 + c1 * .5) * .5 + smoothstep(.40, .05, d) * .35), thin = smoothstep(.0, .6, top);
                    half3 c = lerp(_Edge.rgb * 1.9 + _Core.rgb * .22, _Edge.rgb * .85, thin) * (.45 + .9 * lit) + SkyBase(reflect(float3(0, -.3, 1), nn), _MfWake.x) * .35 + pow(lit, 22) * 1.3; c = lerp(c, half3(.72, .88, .98) * (.55 + .55 * lit), foam * (.62 + .38 * c1)); Under(sum, c, body * lerp(.66, .88, foam) * flow);
                }
                [branch] if (flow * (1 - wet) > .05 || hard > .5)
                {
                    half gas = saturate(_Trait.x) * (1 - _Flow.x), thick = max(saturate(gas * .8), .30); half a = N(p * .17 + float2(seed * 1.7, seed - t * .10)), b = N(p * .42 + float2(a * .14, -t * .22) + seed), c1 = N(p * .95 + float2(b * .1, -t * .34)); half d = 1.0 - length(p * float2(1.05, .98) + float2(a * .30, .10 + b * .10)) + a * .38 + b * .26 + c1 * .12 - gone * 1.5, lit = saturate(.50 + p.y * .32 + b * .50 + c1 * .28 - a * .15); half3 c = lerp(_Edge.rgb * .60, _Core.rgb * .82, lit); half soft = smoothstep(0, .95, d) * sides * ends;
                    [branch] if (gas < .3) { float2 q = p * float2(1, .82); float r = length(q) + .02, th = atan2(q.y, q.x) * .159155; half s1 = N(float2(th * 2 + log(r) * .55 + seed, r * .35 - t * .55)), s2 = N(float2(th * 3 - log(r) * .8 - seed * 2, r * .5 - t * .9 + .4)); half curl = (smoothstep(.16, .0, abs(s1)) + smoothstep(.10, .0, abs(s2)) * .6) * smoothstep(1, .45, r) * smoothstep(.05, .25, r); c = lerp(lerp(half3(.50, .55, .56), _Edge.rgb, .25) * (.55 + .6 * lit), _Core.rgb * 1.1, saturate(curl * .9)); soft = soft * .58 + curl * .42 * sides * ends * (1 - gone); glow += _Core.rgb * curl * .16 * ends * sides * (1 - gone); }
                    Under(sum, c, soft * lerp(thick, .86, gas) * max(flow, hard));
                }
                [branch] if (_Kind.w > .05) { float tick = floor(t * 15) + seed * 7; half a = N(p * .24 + tick * float2(.137, .311)), b = N(p * .50 - tick * float2(.271, .173) + a * .08), arc = smoothstep(.11, .015, abs(a)) + smoothstep(.07, .01, abs(b)) * .6, halo = smoothstep(.6, 0, abs(a)); half k = ends * sides * smoothstep(1, .3, length(p)) * (1 - gone) * _Kind.w; glow += (_Core.rgb * 3 * arc + _Edge.rgb * (.9 * halo + arc)) * k; Under(sum, _Edge.rgb * .5, halo * k * .30); }
                glow += lerp(_Edge.rgb, _Core.rgb, .5) * young * exp(-dot(p, p) * 3.2) * .35; half k = i.c.g * _Fade * smoothstep(-.02, .42, i.ws.y + n * .12); return half4((Finish(sum.rgb / max(sum.a, .002)) * sum.a + Finish(glow) * (1 - sum.a * .6)) * k, sum.a * k);
            }
            ENDHLSL
        }
    }
}
