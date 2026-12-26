Shader "Misforged/Spark"
{
    // Every flame, halo, firefly, ember and petal in one draw call, moved on the GPU.
    // POSITION center, TEXCOORD0 corner, TEXCOORD1 (kind, seed, size, height). Kinds: 0 flame, 1 halo, 2 firefly, 3 petal, 4 ember, 5 wind streak, 6 smoke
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
            #include "Misforged.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; half4 c : COLOR; float2 q : TEXCOORD0; float4 k : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float4 q : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = TransformObjectToWorld(i.p.xyz); float t = _Time.y, s = i.k.y, k = i.k.x; float2 q = i.q; half f = 1;
                if (k > 1.5 && k < 2.5) { w += float3(sin(t * .31 + s * 40), sin(t * .43 + s * 71) * .6, cos(t * .27 + s * 53)) * .9; f = pow(saturate(.5 + .5 * sin(t * (.7 + s) + s * 90)), 3); }
                else if (k > 2.5 && k < 3.5) { float l = frac(t * .055 + s); w.y -= l * i.k.w; w.xz += float2(sin(t * .8 + s * 30), cos(t * .6 + s * 50)) * .5 + WIND * (l * 6 + 2.2 * Gust(w)); w.y += .5 * sin(t * .7 + s * 44) * l; f = saturate(l * 8) * saturate((1 - l) * 8);
                    float a = t * 1.3 + s * 60; q = float2(q.x * cos(a) - q.y * sin(a), (q.x * sin(a) + q.y * cos(a)) * (.35 + .65 * abs(sin(t * 1.7 + s * 20)))); }
                else if (k > 5.5) { float l = frac(t * (.045 + s * .03) + s * 7); w += float3(0, l * i.k.w, 0) + float3(WIND.x, 0, WIND.y) * l * l * i.k.w * .7 + float3(sin(t * .5 + s * 40), 0, cos(t * .4 + s * 60)) * .5 * l; q *= .35 + 1.65 * l; f = saturate(l * 6) * (1 - l) * (1 - l); }
                else if (k > 4.5) { float l = frac(t * .085 + s * 3); w.xz += WIND * 17 * (l - .5); w.y += .55 * sin(l * 8 + s * 50 + i.q.x * .5); f = sin(3.14159 * l) * sin(3.14159 * l) * Gust(w); }
                else if (k > 3.5) { float l = frac(t * (.22 + s * .2) + s * 7); w += float3(sin(t * 2 + s * 40) * .22 * l, l * i.k.w, cos(t * 1.6 + s * 60) * .22 * l) + float3(WIND.x, 0, WIND.y) * l * l * 1.3; f = (1 - l) * saturate(l * 10) * _MfWake.w; }
                else f = _MfWake.w * (k < .5 ? 1 : Flicker(s * 20));
                float3 v = _WorldSpaceCameraPos - w; float3 r = normalize(cross(float3(0, 1, 0), v)); float3 u = k < .5 ? float3(0, 1, 0) : normalize(cross(v, r));
                if (k > .5 && k < 1.5) w += normalize(v) * i.k.z * .3;
                if (k > 4.5 && k < 5.5) { r = float3(WIND.x, 0, WIND.y); u = normalize(cross(v, r)) * .012; }
                w += (r * q.x + u * q.y) * i.k.z * (k < .5 ? float3(.52, 1, .52) : 1); if (k < .5) w.y += i.k.z * .82;
                if (k > 1.5) f *= saturate(length(v) * .6 - 1.2);                       // nothing drifts right into your eyes
                o.p = TransformWorldToHClip(w); o.q = float4(i.q, k, s); o.c = half4(Lin2(i.c.rgb) * f, i.c.a * f); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float2 q = i.q.xy; half r = saturate(1 - dot(q, q)); half3 c; half a = 0;
                if (i.q.z < .5)
                {
                    // tongues: noise climbs faster than it widens, pinches the sides in and tears bits off the top
                    float2 u = q * .5 + .5; float t = _Time.y * (.9 + .25 * i.q.w); half n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(u.x * .30 + i.q.w * 3.7, u.y * .20 - t * .42)).r, n2 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(u.x * .85 - i.q.w * 2.3, u.y * .42 - t * .88)).g;
                    half x = abs(q.x + ((n - .5) * 1.9 + (n2 - .5) * .75) * u.y * (1.15 - .35 * u.y)); half wide = .60 * sqrt(saturate(u.y * 7 + .12)) * pow(saturate(1 - u.y), .85) + .015;
                    half core = 1 - x / wide; half d = core + (n2 - .52) * 2.3 * u.y - u.y * .22; half body = smoothstep(0, .28, d) * smoothstep(0, .05, u.y) * smoothstep(1, .82, u.y); half heat = saturate(d * .95 + (1 - u.y) * .30 - .12);
                    c = half3(1.1, .10, .012) * smoothstep(0, .22, heat) + half3(2.6, .78, .07) * smoothstep(.16, .52, heat) + half3(2.4, 2.2, .75) * smoothstep(.50, .92, heat) + half3(1.2, 1.6, 1.5) * smoothstep(.86, 1.1, heat);
                    c = c * body + half3(.05, .16, .55) * body * smoothstep(.16, .02, u.y); a = body * (.35 + .5 * smoothstep(.2, .7, heat));
                }
                if (i.q.z < .5 && i.c.b > i.c.r * 1.3) c = c.bgr * half3(.85, .5, .55) + half3(.25, .12, .6) * c.g;     // the cold forge burns violet
                if (i.q.z < .5) { }
                else if (i.q.z < 1.5) c = i.c.rgb * r * r * r * i.c.a;
                else if (i.q.z > 2.5 && i.q.z < 3.5) { half s = step(q.x * q.x * (2.2 + 1.6 * q.y) + q.y * q.y + saturate(.10 - abs(q.x)) * saturate(q.y) * 3, .9); c = i.c.rgb * s * (.45 + .4 * (q.y * .5 + .5) + .15 * abs(q.x)); a = s * i.c.a; }
                else if (i.q.z > 5.5) { half n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, q * .16 + i.q.w * 5 + _Time.y * .012).r; a = r * r * saturate(n * 1.9 - .35) * i.c.a; c = i.c.rgb * a; }
                else if (i.q.z > 4.5) c = i.c.rgb * (1 - q.x * q.x) * (1 - abs(q.y)) * i.c.a;
                else c = i.c.rgb * (r * r * .35 + pow(r, 14) * 3);
                return half4(Finish(c) * (i.q.z < .5 ? saturate(i.c.a * 1.2) : 1), saturate(a));
            }
            ENDHLSL
        }
    }
}
