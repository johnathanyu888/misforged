Shader "Misforged/Land"
{
    Properties { _Grass ("Turf, A depth", 2D) = "gray" {} _GrassN ("Turf relief", 2D) = "bump" {} _Dirt ("Soil", 2D) = "gray" {} _DirtN ("Soil relief", 2D) = "bump" {} _Rock ("Rock", 2D) = "gray" {} _RockN ("Rock relief", 2D) = "bump" {} _Pave ("Cobbles", 2D) = "gray" {} _PaveN ("Cobble relief", 2D) = "bump" {} _Noise ("Noise", 2D) = "gray" {}
        _Relief ("Land direction", 2D) = "bump" {} _Shade ("R moon, G sun, B sky, A woods", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+5" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_Grass); SAMPLER(sampler_Grass); TEXTURE2D(_GrassN); TEXTURE2D(_Dirt); TEXTURE2D(_DirtN); TEXTURE2D(_Rock); TEXTURE2D(_RockN); TEXTURE2D(_Pave); TEXTURE2D(_PaveN); TEXTURE2D(_Noise); SAMPLER(sampler_Noise); TEXTURE2D(_Relief); SAMPLER(sampler_Relief); TEXTURE2D(_Shade);
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; half4 fog : TEXCOORD0; float3 ws : TEXCOORD1; half2 fire : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.fog = Fog(o.ws, _MfWake.y); o.c = half4(Lin2(i.c.rgb), i.c.a); o.fire = i.uv; return o;
            }
            float z4(float3 w) { return 1.6 * sin(w.x * 0.021) + 1.3 * sin(w.z * 0.017 + 1); }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 w = i.ws; float d = distance(w, _WorldSpaceCameraPos); half wake = _MfWake.y, near = saturate(1.4 - d / 45); float2 m = (w.xz + 3600) / 7200;
                half3 n = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, m).rgb * 2 - 1; n = half3(n.x, sqrt(saturate(1 - dot(n.xy, n.xy))), n.y); half4 s = SAMPLE_TEXTURE2D(_Shade, sampler_Relief, m);
                half4 z = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, w.xz * 0.0042 - WIND * _Time.y * 0.0055), z2 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, w.xz * 0.031);
                float2 side = abs(n.x) > abs(n.z) ? w.zy : w.xy; float2 ru = lerp(w.xz, side, step(n.y, 0.72)) * lerp(0.013, 0.11, step(d, 160));
                half4 r = SAMPLE_TEXTURE2D(_Rock, sampler_Grass, ru), rn = SAMPLE_TEXTURE2D(_RockN, sampler_Grass, ru);
                float2 gu = w.xz * lerp(0.045, 0.42, step(d, 44)); half4 g = lerp(SAMPLE_TEXTURE2D(_Grass, sampler_Grass, w.xz * 0.61), SAMPLE_TEXTURE2D(_Grass, sampler_Grass, float2(w.z, -w.x) * 0.23), saturate(d / 40) * 0.8), gn = SAMPLE_TEXTURE2D(_GrassN, sampler_Grass, w.xz * 0.61), q = SAMPLE_TEXTURE2D(_Dirt, sampler_Grass, gu * 0.8), qn = SAMPLE_TEXTURE2D(_DirtN, sampler_Grass, gu * 0.8);
                half town = max(smoothstep(10.6, 8.8, length(w.xz + float2(0, 27.5)) + (z2.r - 0.5) * 3 + (qn.a - 0.5) * 1.5), smoothstep(3.3, 2.3, abs(w.x) + (qn.a - 0.5)) * step(-27, w.z) * step(w.z, -11));
                if (d < 160) { q = lerp(q, SAMPLE_TEXTURE2D_GRAD(_Pave, sampler_Grass, w.xz * 0.40, ddx(gu) * 0.95, ddy(gu) * 0.95), town); qn = lerp(qn, SAMPLE_TEXTURE2D_GRAD(_PaveN, sampler_Grass, w.xz * 0.40, ddx(gu) * 0.95, ddy(gu) * 0.95), town); }
                half rock = smoothstep(0.80, 0.68, n.y + (z2.r - 0.5) * 0.22 + (0.5 - rn.a) * 0.16), bare = smoothstep(0.38, 0.62, i.c.a + town * 0.5 + (qn.a - 0.5) * 0.55 + (z2.g - 0.5) * 0.3) * (1 - rock);
                half snow = smoothstep(300, 520, w.y + (z2.g - 0.5) * 170 + (rn.a - 0.5) * 60) * smoothstep(0.50, 0.70, n.y + (rn.a - 0.5) * 0.35);
                half wood = s.a * smoothstep(0.30, 0.55, z2.b + s.a * 0.35);
                half3 grass = i.c.rgb * g.rgb * (1.25 + 0.9 * z.g) * lerp(1, 0.55, saturate(1.5 - length(w.xz) / 62)), soil = q.rgb * qn.b * lerp(half3(0.66, 0.58, 0.53), half3(0.92, 0.94, 1.02), town) * (0.55 + 0.9 * z2.r), stone = r.rgb * rn.b * (0.24 + 0.62 * z2.a) * (0.86 + 0.28 * smoothstep(0.35, 0.65, frac(w.y * 0.021 + z2.r * 0.8))) * half3(0.98, 0.98, 1.04);
                grass = Dusk(grass, wake) * lerp(half3(0.42, 0.55, 0.62), 1, wake); half3 alb = lerp(lerp(grass, soil, bare), stone, rock); alb = lerp(alb, half3(0.022, 0.036, 0.030) * (0.5 + z2.b), wood * 0.92); alb = lerp(alb, half3(0.66, 0.71, 0.80), snow * (1 - wood * 0.6));
                half3 b = half3(rn.r * 2 - 1, 0, rn.g * 2 - 1) * rock * (1 - snow * 0.6) * lerp(1, 2.4, saturate(d / 300)) + half3(qn.r * 2 - 1, 0, qn.g * 2 - 1) * bare * near * 1.2 + half3(gn.r * 2 - 1, 0, gn.g * 2 - 1) * (1 - bare) * (1 - rock) * near * 0.8 + half3(z2.r - 0.5, 0, z2.g - 0.5) * wood * 1.4; half pool = smoothstep(0.42, 0.30, z2.b + (qn.a - 0.5) * 0.34) * bare * near * (1 - 0.15 * town); alb *= 1 - 0.62 * pool; n = normalize(n + b * (1 - pool));
                half3 v = normalize(_WorldSpaceCameraPos - w); half cloud = 0.12 + 1.5 * Sqr(smoothstep(0.36, 0.66, z.r)), rim = 1 - saturate(dot(n, v)); rim *= rim * rim;
                half3 key = (saturate(dot(n, MOON)) + rim * 0.25 * saturate(dot(-v, MOON) + 0.4)) * C_MOON * (1 - wake * 0.75) * s.r * cloud + (saturate(dot(n, SUN)) + rim * 0.3) * C_SUN * wake * s.g;
                half3 c = alb * (key * 1.15 + lerp(C_AMB, C_DAY, wake) * (0.65 + 0.5 * n.y) * (0.35 + 1.1 * s.b) + (i.fire.x * Lamp(w) * Flicker(floor(w.x * 0.1)) * C_FIRE + i.fire.y * half3(0.55, 0.32, 1.5)) * _MfWake.w * (0.5 + 0.8 * qn.a));
                half wet = max(q.a * bare * near * 0.6, pool); c += wet * wet * (SkyBase(reflect(-v, n), wake) + (i.fire.x * C_FIRE + i.fire.y * half3(0.55, 0.32, 1.5)) * 0.45) * (0.05 + 0.40 * pow(1 - saturate(dot(n, v)), 4));
                float3 h = reflect(-v, n); c += wet * pow(saturate(dot(h, MOON_DISC)), 180) * C_MOON * (1 - wake) * s.r * 1.6;
                half turf = (1 - rock) * (1 - bare); c += turf * key * i.c.rgb * Gust(w) * 0.05 * near + turf * (1 - wood) * grass * pow(saturate(dot(-v, MOON_DISC)), 6) * C_MOON * (1 - wake) * s.r * cloud * (0.35 + 0.65 * Gust(w)) * 0.8;
                { half drift = smoothstep(0.38, 0.58, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, w.xz * 0.021).g) * turf * (1 - wood) * (1 - snow) * smoothstep(700, 120, d) * smoothstep(9, 22, d); c += drift * lerp(half3(0.24, 0.11, 0.52), half3(0.05, 0.34, 0.46), smoothstep(0.35, 0.65, z2.b)) * (0.35 + 1.4 * z.g) * 1.25 * (1 - 0.8 * wake); }
                float sd = length(w.xz) - _MfMagic.y; c += half3(0.55, 0.26, 1.35) * _MfMagic.z * exp(-abs(sd) * (sd > 0 ? 0.30 : 0.045)); c += half3(0.10, 0.20, 0.55) * _MfMagic.x * turf * pow(0.5 + 0.5 * sin(length(w.xz) * 0.06 - _Time.y * 0.7 + z4(w)), 6) * 0.35;
                return half4(Unband(Finish(lerp(c, i.fog.rgb, i.fog.a)), i.p.xy), 1);
            }
            ENDHLSL
        }
    }
}
