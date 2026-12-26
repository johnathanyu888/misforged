Shader "Misforged/Sky"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Photo ("RGB sunrise, A moonlit cloud", 2D) = "black" {} _Moon ("Moon", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+400" } Cull Front ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise); TEXTURE2D(_Photo); SAMPLER(sampler_Photo); TEXTURE2D(_Moon); SAMPLER(sampler_Moon);
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.d = i.p.xyz;
                o.p = TransformWorldToHClip(_WorldSpaceCameraPos + i.p.xyz * 1000);
                #if UNITY_REVERSED_Z
                o.p.z = 1e-6 * o.p.w;
                #else
                o.p.z = 0.99999 * o.p.w;
                #endif
                return o;
            }
            half4 N(float2 u) { return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, u); }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.d); half wake = _MfWake.z, night = 1 - wake; half3 c = SkyBase(d, wake); float t = _Time.y; half up = saturate(d.y);
                float2 p = d.xz / (d.y + 0.35);                                             // flat map of the sky, no seam
                half4 n1 = N(p * 0.42 + float2(t * 0.0012, 0)), n2 = N(p * 0.16 + n1.rg * 0.05 - float2(0, t * 0.0009));
                // a river of violet and teal across the sky
                float band = p.x * 0.75 - p.y * 0.28 + 0.62 + (n2.r - 0.5) * 0.9; half river = exp(-band * band * 7.0) * smoothstep(0.05, 0.4, up);
                c += night * river * (0.35 + n1.r * 1.1) * lerp(half3(0.05, 0.22, 0.30), half3(0.24, 0.10, 0.46), n2.g) * 0.42;
                // aurora curtains
                float cur = p.x * 1.2 + (n2.a - 0.5) * 1.3 - 0.25; half au = exp(-abs(frac(cur * 0.8) - 0.5) * 9) * smoothstep(0.12, 0.3, up) * smoothstep(0.85, 0.4, up);
                c += night * au * n1.a * half3(0.05, 0.30, 0.25) * 0.34;
                // stars
                half4 s = N(p * 8.3), s2 = N(p * 4.1 + 0.37); half tw = 0.7 + 0.3 * sin(t * 2 + n1.b * 60);
                c += night * exp(-Sqr(sqrt(dot(float2(dot(d - MOON_DISC, normalize(cross(float3(0, 1, 0), MOON_DISC))), d.y - MOON_DISC.y), float2(dot(d - MOON_DISC, normalize(cross(float3(0, 1, 0), MOON_DISC))), d.y - MOON_DISC.y))) - 0.265) * 1500) * step(0, d.z) * half3(0.030, 0.036, 0.050);     // faint ring of ice around the moon
                c += night * (pow(saturate(s.b), 70) * 0.8 * tw + pow(saturate(s2.b), 130) * 2.2) * smoothstep(0.02, 0.3, up) * (0.4 + river * 2.4);
                // the moon
                float3 e = d - MOON_DISC; float3 mr = normalize(cross(float3(0, 1, 0), MOON_DISC)), mu = cross(MOON_DISC, mr); float2 m = float2(dot(e, mr), dot(e, mu)) / 0.118; float r2 = dot(m, m);
                float aa = fwidth(r2); half disc = smoothstep(1 + aa, 1 - aa, r2) * step(0, dot(d, MOON_DISC)); half mt = SAMPLE_TEXTURE2D(_Moon, sampler_Moon, m * 0.497 + 0.5).r;
                half3 moonS = half3(1.02, 1.0, 0.95) * (mt * mt * 3.6 + 0.10) * (0.72 + 0.28 * sqrt(saturate(1 - r2)));
                c = lerp(c, moonS * lerp(1.25, 0.6, wake) + c * 0.25, disc * lerp(1, 0.35, wake));
                // photographed clouds, drifting very slowly in front of moon and stars
                float az = atan2(d.x, d.z) * 0.159155, el = saturate(asin(clamp(d.y, -1, 1)) * 0.63662); half cl = SAMPLE_TEXTURE2D_LOD(_Photo, sampler_Photo, float2(az + 0.60 + t * 0.00025, el), 0).a; cl = smoothstep(0.12, 0.95, cl) * smoothstep(0.0, 0.05, el) * smoothstep(1.0, 0.75, el);
                half lit = pow(saturate(dot(d, MOON_DISC)), 10); c = lerp(c, half3(0.030, 0.042, 0.082) + lit * half3(0.42, 0.48, 0.60) + half3(0.05, 0.03, 0.09) * n2.g, cl * (0.62 - 0.30 * disc) * night);
                half3 ph = SAMPLE_TEXTURE2D_LOD(_Photo, sampler_Photo, float2(az + 0.25 - 0.0555, max(el, 0.004)), 0).rgb; c = lerp(c, ph * ph * half3(1.75, 1.55, 1.40), wake * 0.86);
                return half4(Finish(c), 1);
            }
            ENDHLSL
        }
    }
}
