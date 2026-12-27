Shader "Misforged/Spark"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #define MF_LUCID
            #include "Misforged.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; half4 c : COLOR; float2 q : TEXCOORD0; float4 k : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float4 q : TEXCOORD0; half mip : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = TransformObjectToWorld(i.p.xyz); float t = _Time.y, s = i.k.y, k = i.k.x; float2 q = i.q; half f = 1; half3 tint = 1;
                if (k > 1.5 && k < 2.5) { w += float3(sin(t * .31 + s * 40), sin(t * .43 + s * 71) * .6, cos(t * .27 + s * 53)) * .9; f = pow(saturate(.5 + .5 * sin(t * (.7 + s) + s * 90)), 3); }
                else if (k > 2.5 && k < 3.5) { float l = frac(t * .055 + s); w.y -= l * i.k.w; w.xz += float2(sin(t * .8 + s * 30), cos(t * .6 + s * 50)) * .5 + WIND * (l * 6 + 2.2 * Gust(w)); w.y += .5 * sin(t * .7 + s * 44) * l; f = saturate(l * 8) * saturate((1 - l) * 8);
                    float a = t * 1.3 + s * 60; q = float2(q.x * cos(a) - q.y * sin(a), (q.x * sin(a) + q.y * cos(a)) * (.35 + .65 * abs(sin(t * 1.7 + s * 20)))); }
                else if (k > 7.5) { float n = s * 9, a = i.q.x, t2 = t * (.16 + .05 * frac(n)) + n * 5, th = t2 + a * 1.5; float2 c2 = float2(cos(th), sin(th)); float rr = 6.5 + 7 * frac(n * 3.7) + 1.5 * sin(th * 2.3 + n * 7); w = float3(c2.x * rr, 2.6 + 3.8 * frac(n * 1.9) + 1.1 * sin(th * 1.7 + n * 11) + .35 * sin(th * 6 + t), c2.y * rr); w.y += i.q.y * i.k.z * (.35 + .65 * sin(a * 3.14)); f = saturate(_MfMagic.x * 1.35 - i.k.w); }
                else if (k > 6.5) { float l = frac(t * (.05 + s * .05) + s * 7), th = s * 60 + l * 5; w += float3(cos(th) * .7 * l, l * (2.4 + 2 * frac(s * 13)), sin(th) * .7 * l) + float3(sin(t * .7 + s * 40), 0, cos(t * .6 + s * 53)) * .12; f = saturate(l * 7) * (1 - l) * saturate((_MfMagic.x - i.k.w) * 6) * (.6 + .4 * sin(t * 3 + s * 80)); float sd = length(w.xz) - _MfMagic.y; f += _MfMagic.z * 2.5 * exp(-abs(sd) * .9); }
                else if (k > 5.5) { float l = frac(t * (.045 + s * .03) + s * 7); w += float3(0, l * (1.6 - .6 * l) * i.k.w, 0) + float3(WIND.x, 0, WIND.y) * l * l * i.k.w * .7 + float3(sin(t * .5 + s * 40), 0, cos(t * .4 + s * 60)) * .5 * l; q *= .35 + 1.65 * sqrt(l); f = saturate(l * 6) * (1 - l) * (1 - l); }
                else if (k > 4.5) { float l = frac(t * .085 + s * 3); w.xz += WIND * 17 * (l - .5); w.y += .55 * sin(l * 8 + s * 50 + i.q.x * .5); f = sin(3.14159 * l) * sin(3.14159 * l) * Gust(w); }
                else if (k > 3.5) { float l = frac(t * (.22 + s * .2) + s * 7); w += float3(sin(t * 2 + s * 40) * .22 * l, l * (1.5 - .5 * l) * i.k.w, cos(t * 1.6 + s * 60) * .22 * l) + float3(WIND.x, 0, WIND.y) * l * l * 1.3; f = (1 - l) * saturate(l * 10) * _MfWake.w; tint = half3(1.25 - .3 * l, 1.25 - .95 * l, 1.2 - l); }
                else f = _MfWake.w * (k < .5 ? 1 : Flicker(s * 20) * Lamp(w));
                float3 keep = w; float3 v = _WorldSpaceCameraPos - w; float far = length(v); float3 r = normalize(cross(float3(0, 1, 0), v)); float3 u = k < .5 ? float3(0, 1, 0) : normalize(cross(v, r));
                if (k > .5 && k < 1.5) { w += normalize(v) * i.k.z * .3; f *= smoothstep(i.k.z * .5, i.k.z * 2.2, far); }
                if (k < .5) f *= smoothstep(.35, 1.1, far);
                if (k > 4.5 && k < 5.5) { r = float3(WIND.x, 0, WIND.y); u = normalize(cross(v, r)) * .012; }
                w += (r * q.x + u * q.y) * i.k.z * (k < .5 ? float3(.62, 1, .62) : 1); if (k < .5) w.y += i.k.z * .82;
                if (k > 1.5 && k < 6.5) f *= saturate(far * .6 - 1.2); if (k > 6.5) f *= saturate(far * 1.2 - .5);
                if (k > 7.5) w = keep;
                o.p = TransformWorldToHClip(w); o.q = float4(i.q, k, s); o.c = half4(Lin2(i.c.rgb) * tint * f, i.c.a * f); o.mip = max(0, log2(far * .7 / i.k.z)); return o;
            }
            half4 Flame(float2 q, float seed, half cold, half mip)
            {
                float2 u = q * .5 + .5; float t = _Time.y * (.85 + .3 * seed);
                half n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(u.x * .22 + seed * 3.7, u.y * .22 - t * .34), mip - 2.6).r;
                half m = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(u.x * .62 + (n - .5) * .22 - seed * 2.3, u.y * .34 - t * .66), mip - 1.6).g;
                half e = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(u.x * 1.35 + (m - .5) * .30 + seed * 5.1, u.y * .62 - t * 1.15), mip).r;
                half x = abs(q.x + ((n - .5) * 1.7 + (m - .5) * .8) * u.y), wide = .62 * sqrt(saturate(u.y * 6 + .10)) * pow(saturate(1 - u.y), .8) + .02;
                half d = 1 - x / wide + (m - .52) * 2.2 * u.y + (e - .5) * 1.1 * (.25 + u.y) - u.y * .28, ends = smoothstep(0, .07, u.y) * smoothstep(1, .78, u.y);
                half body = smoothstep(0, .42, d) * ends, heat = saturate(d * .78 + (e - .5) * .55 - u.y * .42 + .16);
                half3 c = half3(.12, .008, .001) + half3(.72, .17, .012) * smoothstep(.02, .40, heat) + half3(.95, .36, .035) * smoothstep(.34, .84, heat) + half3(.8, .72, .24) * smoothstep(.78, 1.15, heat);
                c = lerp(c, c.bgr * half3(.5, .3, .6) + half3(.22, .07, .62) * c.r, cold);
                half base = smoothstep(.15, .02, u.y) * saturate(1.3 - heat * .5); c = lerp(c, half3(.012, .07, .42), base * .9);
                half soot = smoothstep(-.55, .12, d) * smoothstep(.34, .72, u.y) * ends * (1 - body) * (.25 + e * .6);
                half cover = body * lerp(.62, .94, smoothstep(.1, .6, heat)) * (1 - base * .25);
                return half4(Finish(c) * cover + half3(.030, .016, .010) * soot * (1 - cover), cover + soot * .34 * (1 - cover));
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float2 q = i.q.xy; half k = i.q.z;
                if (k < .5) return Flame(q, i.q.w, i.c.b > i.c.r * 1.3 ? 1 : 0, i.mip) * saturate(i.c.a * 1.2);
                half r = saturate(1 - dot(q, q)), a = 0; half3 c;
                if (k < 1.5) c = i.c.rgb * r * r * r * i.c.a;
                else if (k > 2.5 && k < 3.5) { half s = step(q.x * q.x * (2.2 + 1.6 * q.y) + q.y * q.y + saturate(.10 - abs(q.x)) * saturate(q.y) * 3, .9); c = i.c.rgb * s * (.45 + .4 * (q.y * .5 + .5) + .15 * abs(q.x)); a = s * i.c.a; }
                else if (k > 7.5) { half n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(q.x * .55 - _Time.y * .16 + i.q.w * 3, q.y * .10 + i.q.w * 7), 0).g, m = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(q.x * 1.6 - _Time.y * .30, q.y * .22 + i.q.w), 0).r; half thin = saturate(1 - abs(q.y + (n - .46) * 1.6)); a = 0; c = i.c.rgb * i.c.a * sin(3.1416 * saturate(q.x)) * (thin * thin * thin * thin * (.5 + 2.2 * smoothstep(.55, .85, m)) + saturate(1 - q.y * q.y) * smoothstep(.40, .75, n) * .16); }
                else if (k > 6.5) { half star = saturate(1 - abs(q.x * q.y) * 26 - dot(q, q)); c = i.c.rgb * i.c.a * (r * r * r * .7 + star * star * star * 1.5) + r * r * r * r * r * r * i.c.a * .8; }
                else if (k > 5.5) { half n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, q * .16 + i.q.w * 5 + _Time.y * .012, 0).r; a = r * r * saturate(n * 1.9 - .35) * i.c.a; c = i.c.rgb * a; }
                else if (k > 4.5) c = i.c.rgb * (1 - q.x * q.x) * (1 - abs(q.y)) * i.c.a;
                else c = i.c.rgb * (r * r * .35 + pow(r, 14) * 3);
                return half4(Finish(c), saturate(a));
            }
            ENDHLSL
        }
    }
}
