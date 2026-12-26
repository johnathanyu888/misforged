Shader "Misforged/Hero"
{
    // Characters and hero props with their own baked pictures. Same light as Gear, but metal, wear and relief are per pixel.
    Properties { _Color ("Color, A smoothness", 2D) = "gray" {} _Detail ("RG relief, B crevices, A metal", 2D) = "bump" {} _Bump ("Relief", Range(0,3)) = 1 _Power ("Glow", Range(0,8)) = 2 _Stone ("Carved from stone", Range(0,1)) = 0 _Rock ("Rock", 2D) = "gray" {} }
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
            TEXTURE2D(_Color); SAMPLER(sampler_Color); TEXTURE2D(_Detail); TEXTURE2D(_Rock); SAMPLER(sampler_Detail);
            CBUFFER_START(UnityPerMaterial) half _Bump, _Power, _Stone; CBUFFER_END
            static const float3 FORGE = float3(10, 1.7, 0);
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 t : TANGENT; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; half3 n : TEXCOORD1; half4 t : TEXCOORD2; float3 ws : TEXCOORD3; half4 fog : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.uv = float4(i.uv, 0, 0);
                o.c = i.c; o.n = TransformObjectToWorldNormal(i.n); o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.fog = Fog(o.ws, _MfWake.x); return o;
            }
            half4 frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex = SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uv.xy), d = SAMPLE_TEXTURE2D(_Detail, sampler_Color, i.uv.xy); half cold = 0;
                float3 ng = normalize(i.n) * (face ? 1 : -1); float2 b = (d.rg * 2 - 1) * _Bump; float3 n = normalize(ng * sqrt(saturate(1.02 - dot(b, b) * 0.5)) + i.t.xyz * b.x + cross(normalize(i.n), i.t.xyz) * i.t.w * b.y);
                float3 v = normalize(_WorldSpaceCameraPos - i.ws), r = reflect(-v, n); half metal = d.a, w = _MfWake.x, shade = i.c.r * (i.c.a > 0.02 ? 1 : 1); d.b = lerp(0.35, 1, d.b); if (i.c.a < 0.02) d.b *= i.c.r;
                half3 alb = lerp(dot(tex.rgb, half3(0.3, 0.6, 0.1)), tex.rgb, 0.92); half gl = tex.a;
half bowl = 0; half3 near = 0; float3 fireDir = 0;
                if (_Stone < 0.5)
                {   // the two fire bowls light and glint on whoever walks past them
                    [unroll] for (int k = 0; k < 2; k++) { float3 e = float3(k ? 4.14 : -4.14, 1.75, 6.13) - i.ws; half ed = dot(e, e); e /= sqrt(ed); half a = _MfWake.w * Flicker(3 + k) * 1.5 / (1 + ed * 0.35); near += a * saturate(dot(n, e) * 0.85 + 0.15); fireDir += e * a; }
                }
                if (_Stone > 0.5)
                {   // pale carved limestone: dark in the cuts, streaked by rain, moss only where water sits
                    float2 q = abs(ng.x) > abs(ng.z) ? i.ws.zy : i.ws.xy; half3 k = SAMPLE_TEXTURE2D(_Rock, sampler_Color, q * 0.9).rgb; half grain = dot(k, 0.333), streak = SAMPLE_TEXTURE2D(_Rock, sampler_Color, q * float2(0.45, 0.11) + 0.3).g, speck = SAMPLE_TEXTURE2D(_Rock, sampler_Color, q * 3.7).g;
                    alb = half3(0.47, 0.49, 0.50) * lerp(0.55, 1.25, saturate(grain * 2.4)) * lerp(0.62, 1.18, saturate(speck * 2.6)) * lerp(0.78, 1.05, saturate(streak * 2.8)); alb = lerp(alb * half3(0.36, 0.33, 0.30), alb, smoothstep(0.10, 0.75, d.b * lerp(1, i.c.r, 0.5))); half moss = smoothstep(0.62, 0.95, n.y * 0.8 + grain * 0.7) * 0.75; alb = lerp(alb, half3(0.075, 0.105, 0.035) * (0.5 + 2 * grain), moss); gl = 0.10; metal = 0;
                    float3 e = float3(4.14 * sign(i.ws.x), 1.75, 6.13) - i.ws; half ed = dot(e, e); bowl = saturate(dot(n, normalize(e)) * 0.85 + 0.15) * _MfWake.w * Flicker(3) * 1.5 / (1 + ed * 0.35);      // lit from below by the fire bowl beside it
                }
                float3 f = FORGE - i.ws; float fd = dot(f, f); f /= sqrt(fd); half fire = _MfWake.w * Flicker(1) * (1.6 / (1 + fd * 0.10));
                half3 moonC = C_MOON * (1 - w * 0.75), sunC = C_SUN * w, amb = lerp(C_AMB * 1.5, C_DAY, w) * (0.72 + 0.42 * n.y);
                half3 c = alb * d.b * ((saturate(dot(n, MOON)) * moonC + saturate(dot(n, SUN)) * sunC) * 0.85 + amb + (saturate(dot(n, f)) * fire + 0.05 + bowl + near) * C_FIRE + cold * half3(0.55, 0.32, 1.5) * (0.85 + 0.15 * sin(_Time.y * 2.3))) * (1 - metal * 0.90);
                // cloth: soft fuzz along its edges, and light glowing through where the moon or sun is behind it
                half soft = (1 - metal) * saturate(1 - gl * 2.2) * (1 - _Stone), away = 1 - saturate(dot(n, v)); c += alb * soft * d.b * (away * away * (amb * 1.0 + moonC * 0.10 + sunC * 0.12) + saturate(-dot(n, MOON)) * pow(saturate(dot(-v, MOON)), 3) * moonC * 0.5);
                c *= lerp(half3(1, 1, 1), lerp(half3(0.62, 0.50, 0.52), 1, d.b), 1 - metal);                  // creases go warm and deep instead of gray
                half fr = pow(1 - saturate(dot(n, v)), 5); half3 f0 = lerp(0.045 + 0.6 * fr, saturate(alb * 1.9 + fr * 0.6), metal); half ex = exp2(gl * 7 + 1);
                half blurry = lerp(0.75, 0.16, gl), open = smoothstep(0.30 - blurry, 0.30 + blurry, r.y);                  // metal mirrors its surroundings: open sky above, dark walls and floor below
                c += f0 * gl * (SkyBase(float3(r.x, abs(r.y), r.z), w) * lerp(1.6 * saturate(0.55 + r.y), 0.16 + 2.3 * open, metal) + C_FIRE * _MfWake.w * 0.035 * saturate(0.7 - r.y)) * d.b;
                c += f0 * gl * (gl * 5) * (pow(saturate(dot(r, MOON)), ex) * moonC + pow(saturate(dot(r, SUN)), ex) * sunC + pow(saturate(dot(r, f)), ex) * fire * C_FIRE);
                half nf = length(fireDir); if (nf > 0.01) c += f0 * gl * (pow(saturate(dot(r, fireDir / nf)), 3 + ex * 0.25) * 2.2 * min(nf, 1.5) * C_FIRE) * d.b;      // firelight sliding over the steel
                c *= lerp(0.50, 1, saturate(i.ws.y * 2.2 + 0.25 + _Stone));                                                                    // feet sit in their own shade
                c += pow(1 - saturate(dot(n, v)), 3) * saturate(dot(n, MOON) + 0.35) * moonC * 0.10;       // thin moon rim keeps shapes readable at night
                half rim = pow(1 - saturate(dot(n, v)), 2.6) * (1 - _Stone) * d.b; c += rim * (half3(0.20, 0.24, 0.46) * (1 - w) + half3(0.42, 0.26, 0.20) * w) * (0.35 + 0.65 * saturate(n.y + 0.4)) * lerp(0.55, 1.0, metal);        // a colored edge of light lifts models off the dark, as in a painted game
                if (!face) c *= 0.38;          // the inside of a hood or cape is dark
                half g = i.c.a; float flow = i.ws.y * 9 - _Time.y * 1.5 + sin(i.ws.x * 13 + _Time.y * 0.6) * 1.1; half beat = 0.80 + 0.26 * sin(flow) + 0.14 * sin(flow * 2.7 + i.ws.z * 11), hot = dot(alb, 0.45); half facet = 0.22 + 0.55 * saturate(dot(ng, half3(-0.3, 0.75, 0.55))) + 0.5 * pow(saturate(dot(ng, v)), 3);     // crystals keep their cut faces
                c = lerp(c, c * 0.5 + (alb + hot * hot * 0.35) * _Power * g * g * facet * beat, saturate(g * 3));          // magic runs up through the cracks, hotter at its heart
                c = lerp(c, i.fog.rgb, i.fog.a); return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
