Shader "Misforged/Aura"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Fade ("Shown", Range(0,1)) = 1 _Kind ("Fire, flow, rock, spark", Vector) = (1,0,0,0) _Trait ("Gas, wet, ice, crust", Vector) = (0,0,0,0) _Core ("Heart", Color) = (1,.8,.3,1) _Edge ("Edge", Color) = (1,.2,.02,1) _Flow ("Along, outward", Vector) = (0,1,0,0) }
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
            struct V { float4 p : SV_POSITION; float4 u : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformWorldToHClip(i.p.xyz); o.u = i.u; o.c = i.c; return o; }
            half N(float2 u) { return (SAMPLE_TEXTURE2D(_Noise, sampler_Noise, u).g - .46) * 2.4; }
            half3 Ramp(half h) { return _Edge.rgb * half3(.13, .07, .15) + _Edge.rgb * half3(1.05, 1.1, 1) * smoothstep(.02, .34, h) + _Core.rgb * half3(1.25, .85, .5) * smoothstep(.28, .70, h) + half3(1.4, 1.25, .7) * smoothstep(.68, 1.1, h); }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float t = _Time.y; float2 u = i.u.xy * float2(1, i.u.z); half v = i.u.y, on = saturate(i.c.a), front = saturate(i.c.r), wet = step(.6, _Trait.y), puff = saturate(_Trait.x) , hard = step(.5, _Kind.z); float2 run = _Flow.xy * t; half n1 = N(u * float2(.22, .13) - run * .16), n2 = N(u * float2(.55, .30) - run * .37 + float2(.31, n1 * .10)), n3 = N(u * float2(.12, .10) - run * .07 + .7); if (_Flow.w > .5) { half tube = sqrt(saturate(1 - v * v)), bark = .5 + .5 * n2; half3 g = _Edge.rgb * (.10 + .80 * tube * tube) * (.30 + .9 * bark) + _Core.rgb * (tube * tube * tube * tube * .14 + front * .5); half ga = smoothstep(1, .86, v) * i.c.g; return half4(Finish(g) * ga, ga); } half3 add = 0; half4 sum = 0; half lift = lerp(.55, 1, on);
                half s = (1 - v / lift) + (n1 * .62 + n2 * .34) * (.28 + 1.1 * v);
                { half heat = saturate(s * i.c.b - .05 + n2 * .16 + front * .4), a = smoothstep(.05, .22, s) * smoothstep(1, .86, v) * _Kind.x; sum += half4(Ramp(heat) * a, a * .80); }
                [branch] if (_Kind.y * (1 - hard) > .05)
                {
                    half body = 1 - v / lift + n3 * .22 + n1 * .10, lace = smoothstep(.13, .01, abs(n1)) * .55 + smoothstep(.10, .01, abs(n2)) * .45, foam = smoothstep(.34, .04, body) * smoothstep(0, .05, body) * saturate(.75 + n2); half3 wc = _Edge.rgb * (.75 + .5 * n3) + _Core.rgb * (lace * .75 + .10) + half3(1.5, 1.8, 2.1) * foam; half wa = smoothstep(0, .06, body) * (.66 + .34 * foam);
                    float row = v * 9 + n3 * 1.3 + n1 * .25, cell = floor(row), along = frac(u.x * .11 - t * (.55 + .5 * Hash2(float2(cell, 3))) * sign(_Flow.z + .5) + Hash2(float2(cell, 7))), f = abs(frac(row) - .5) * 2; half tail = along * along * smoothstep(1, .92, along), gust = smoothstep(1, .15, f / max(tail * 1.6, .05)) * smoothstep(0, .5, tail) * smoothstep(1, .7, v), haze = saturate(.9 - v + n1 * .4) * .22 * (1 + 1.4 * puff * step(1.5, _Trait.x)); half3 gc = lerp(_Edge.rgb * 1.2, _Core.rgb * 2.2, saturate(gust * 1.3)); half ga = saturate(gust * 1.5 + haze * 1.3);
                    if (_Flow.w < -.5)
                    {
                        half silk = saturate(1 - v * (1.02 - .28 * n1)), run2 = .5 + .5 * N(float2(u.x * .16 - t * .75, i.u.w * .31)), glint = smoothstep(.55, .95, run2), heart = silk * silk * silk; ga = saturate(silk * silk * (.50 + .55 * run2) + heart * .3); gc = lerp(_Edge.rgb * (.9 + .4 * n2), _Core.rgb * 1.25, saturate(heart * .75 + glint * silk * .7)) + _Core.rgb * heart * heart * glint * 1.3;
                        wa = saturate(smoothstep(1, .72, v) * .92); half tube = sqrt(saturate(1 - v * v)); wc = _Edge.rgb * (.7 + 1.1 * tube) + _Core.rgb * (heart * .35 + pow(saturate(1 - abs(v - .42 - n1 * .10) * 6), 3) * 1.6 + smoothstep(.80, .98, v) * .55);
                    }
                    half4 flow = lerp(half4(gc * ga, ga * .65), half4(wc * wa, wa), wet) * _Kind.y * (1 - .5 * _Kind.w); sum.rgb = flow.rgb + sum.rgb * (1 - flow.a); sum.a = saturate(flow.a + sum.a * (1 - flow.a));
                }
                [branch] if (_Kind.w > .05)
                {
                    float tick = floor(t * 13); half a = N(u * float2(.16, .20) + tick * float2(.137, .311)), b = N(u * float2(.33, .38) - tick * float2(.271, .173) + a * .06), arc = smoothstep(.10, .015, abs(a)), thin = smoothstep(.07, .008, abs(b)) * .6, glow = smoothstep(.55, 0, abs(a)) * .30, fade = saturate((1 - v) * 1.6); add += (_Core.rgb * 3.4 * (arc + thin) + _Edge.rgb * (1.9 * glow + arc)) * fade * _Kind.w * 1.6; sum.a = saturate(sum.a + (arc + thin) * fade * .5 * _Kind.w);
                }
                [branch] if (hard > .5)
                {
                    half4 rock = 0; [unroll] for (int k = 0; k < 2; k++) { float x = u.x * i.u.w * (k ? .85 : .55) + k * .37, cell = floor(x), f = frac(x), tip = .5 + .28 * (Hash2(float2(cell, k + 2)) - .5); half high = (.40 + .58 * Hash2(float2(cell, k))) * (k ? .72 : 1) * lift, ridge = f < tip ? f / tip : (1 - f) / (1 - tip), top = high * ridge, in_ = smoothstep(0, .025, top - v), lit = (f < tip ? 1.15 : .55) * (.75 + .25 * n1), brim = smoothstep(.09, .01, top - v) + smoothstep(.05, 0, abs(f - tip)) * .5, vein = smoothstep(.10, .01, abs(n2)) * lerp(.35, 1.4, saturate(_Trait.w * 1.5)); half3 c = lerp(_Edge.rgb * lit, SkyBase(float3(f - .5, .5, .6), 0) + _Edge.rgb * lit, saturate(_Trait.z)) + _Core.rgb * (brim * lerp(.22, .9, saturate(_Trait.z)) + vein * .8); rock.rgb = lerp(rock.rgb, c, in_ * (k ? 1 : 1)); rock.a = max(rock.a, in_ * lerp(1, .78, saturate(_Trait.z))); }
                    sum.rgb = rock.rgb * rock.a + sum.rgb * (1 - rock.a); sum.a = saturate(rock.a + sum.a); add += lerp(_Edge.rgb, _Core.rgb, .6) * saturate(.40 - v) * .15;
                }
                add += lerp(_Edge.rgb, _Core.rgb, .4) * (Sqr(saturate(1 - v)) * lerp(.26, .07 + .30 * _Trait.w, hard) + front * Sqr(saturate(1 - v)) * 2.2); half k = smoothstep(0, .35, on) * i.c.g * _Fade; half3 c = Finish(sum.rgb / max(sum.a, .02)) * sum.a + Finish(add); return half4(c * k, sum.a * k * .85);
            }
            ENDHLSL
        }
    }
}
