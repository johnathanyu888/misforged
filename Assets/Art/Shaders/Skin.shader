Shader "Misforged/Skin"
{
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
            static const float3 FORGE = float3(10, 1.7, 0); float4 _Hot, _HotLine;
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; half3 n : TEXCOORD1; float3 ws : TEXCOORD2; float3 uv : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.c = i.c; o.n = TransformObjectToWorldNormal(i.n); o.uv = float3(i.uv, 0); return o; }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float3 n = normalize(i.n) * (face ? 1 : -1), v = normalize(_WorldSpaceCameraPos - i.ws); half skin = i.c.a, w = _MfWake.x; float2 u = i.uv.xy;
                if (skin < .5) clip(saturate((distance(_WorldSpaceCameraPos, i.ws) - .20) / .14) - frac(52.9829189 * frac(dot(i.p.xy, float2(.06711056, .00583715)))) - .001);
                half blotch = Noise(u * 38) * .6 + Noise(u * 95) * .4, pore = Noise(u * 1400), vein = smoothstep(.10, 0, abs(Noise(u * float2(26, 9) + 7) - .5)) * smoothstep(.3, .8, Noise(u * 11 + 3));
                half hair = smoothstep(.82, 1, Noise(float2(u.x * 900 + u.y * 260, u.y * 70))) * saturate(n.y + .3); float2 yarn = u * 4200, thin = fwidth(yarn); half weave = .82 + .10 * (sin(yarn.x) + sin(yarn.y)) * saturate(1.4 - max(thin.x, thin.y) * .55);
                half3 skinC = Lin2(i.c.rgb) * lerp(.80, 1.14, blotch) * lerp(half3(1, 1, 1), half3(.80, .93, 1.02), vein * .55) * lerp(1, .62, hair * .5) * lerp(.94, 1.05, pore); half3 alb = lerp(Lin2(i.c.rgb) * weave * lerp(.8, 1.1, blotch), skinC, skin);
                float3 f = FORGE - i.ws; float fd = dot(f, f); f /= sqrt(fd); half fire = _MfWake.w * Flicker(1) * (1.6 / (1 + fd * .10)); half3 moonC = C_MOON * (1 - w * .75), sunC = C_SUN * w, amb = lerp(C_AMB * 1.5, C_DAY, w) * (.72 + .42 * n.y);
                half3 near = 0; [unroll] for (int k = 0; k < 2; k++) { float3 e = float3(k ? 4.14 : -4.14, 1.75, 6.13) - i.ws; half ed = dot(e, e); near += _MfWake.w * Flicker(3 + k) * 1.5 / (1 + ed * .35) * saturate(dot(n, e / sqrt(ed)) * .85 + .15); }
                float3 ho = _Hot.xyz - i.ws; ho -= _HotLine.xyz * clamp(dot(ho, _HotLine.xyz) / max(dot(_HotLine.xyz, _HotLine.xyz), .0001), -1, 1); float hd = dot(ho, ho); near += _Hot.w * 1.1 / (1 + hd * 45) * saturate(dot(n, ho / sqrt(hd + .0001)) * .8 + .2); half3 bleed = half3(.42, .16, .10) * skin; half m = dot(n, MOON), s = dot(n, SUN), g = dot(n, f);
                half3 c = alb * ((saturate((m + bleed) / (1 + bleed)) * moonC + saturate((s + bleed) / (1 + bleed)) * sunC) * .85 + amb + (saturate((g + bleed) / (1 + bleed)) * fire + .05 + near) * C_FIRE + CastLight(i.ws, n));
                float3 h = normalize(v + MOON); c += lerp(.02, .10, skin) * pow(saturate(dot(n, h)), 28) * moonC * (.6 + .8 * pore); half rim = pow(1 - saturate(dot(n, v)), 3); c += rim * half3(.14, .13, .22) * (.35 + .65 * saturate(n.y + .4)) * (1 - w * .5);
                if (!face) c *= .35; return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
