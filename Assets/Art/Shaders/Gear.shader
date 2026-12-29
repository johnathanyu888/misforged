Shader "Misforged/Gear"
{
    Properties { _Color ("Colors, A smoothness", 2DArray) = "" {} _Detail ("RG normal, B crevices, A height", 2DArray) = "" {} _Bump ("Relief", Range(0,3)) = 1 _Power ("Glow", Range(0,8)) = 2 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D_ARRAY(_Color); SAMPLER(sampler_Color); TEXTURE2D_ARRAY(_Detail); SAMPLER(sampler_Detail);
            CBUFFER_START(UnityPerMaterial) half _Bump, _Power; CBUFFER_END
            static const float3 FORGE = float3(10, 1.7, 0);
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 t : TANGENT; half4 c : COLOR; float2 uv : TEXCOORD0; float2 slice : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; half3 n : TEXCOORD1; half4 t : TEXCOORD2; float3 ws : TEXCOORD3; half4 fog : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.uv = float4(i.uv, i.slice);
                o.c = half4(Lin2(i.c.rgb), i.c.a); o.n = TransformObjectToWorldNormal(i.n); o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.fog = Fog(o.ws, _MfWake.x); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float sl = floor(i.uv.z + 0.02); half cold = saturate(i.uv.z - sl) * 4; half4 tex = SAMPLE_TEXTURE2D_ARRAY(_Color, sampler_Color, i.uv.xy, sl), d = SAMPLE_TEXTURE2D_ARRAY(_Detail, sampler_Detail, i.uv.xy, sl);
                float3 ng = normalize(i.n); float2 b = (d.rg * 2 - 1) * _Bump; float3 n = normalize(ng + i.t.xyz * b.x + cross(ng, i.t.xyz) * i.t.w * b.y);
                float3 v = normalize(_WorldSpaceCameraPos - i.ws), r = reflect(-v, n); half metal = sl < 0.5 ? 0.85 : 0, w = _MfWake.x;
                if (sl < 0.5) tex = lerp(tex, half4(0.17, 0.17, 0.17, 0.66), 0.5);
                half worn = metal > 0 ? smoothstep(0.5, 0.85, d.a) * d.b : 0, rust = metal > 0 ? saturate((1 - d.b) * 2.2) * (1 - worn) : 0; half limed = step(abs(sl - 1), 0.5) * smoothstep(0.26, 0.36, i.c.g) * smoothstep(0.02, 0.05, i.c.r - i.c.b); tex.rgb = lerp(tex.rgb, (0.22 + 0.42 * dot(tex.rgb, 0.333)) * half3(0.84, 0.95, 1.18), limed * 0.88); half3 alb = i.c.rgb * tex.rgb * (sl < 0.5 ? 2.2 : 1.6) * (1 + 0.55 * worn); alb = lerp(alb, half3(0.115, 0.050, 0.024) * (0.5 + tex.g * 2), rust * 0.6); metal *= 1 - 0.7 * rust; half gl = saturate(tex.a * (sl < 0.5 ? 1 : 0.7) * (1 - 0.6 * rust) + 0.14 * worn);
                float3 f = FORGE - i.ws; float fd = dot(f, f); f /= sqrt(fd); half fire = _MfWake.w * Flicker(1) * (1.6 / (1 + fd * 0.10));
                half3 moonC = C_MOON * (1 - w * 0.75), sunC = C_SUN * w, amb = lerp(C_AMB * 1.5, C_DAY, w) * (0.72 + 0.42 * n.y);
                half3 c = alb * d.b * ((saturate(dot(n, MOON)) * moonC + saturate(dot(n, SUN)) * sunC) * 0.85 + amb + (saturate(dot(n, f)) * fire + 0.05 + i.uv.w * Flicker(i.ws.x) * _MfWake.w * (0.75 + 0.5 * n.y)) * C_FIRE + CastLight(i.ws, n) + cold * half3(0.55, 0.32, 1.5) * (0.85 + 0.15 * sin(_Time.y * 2.3))) * (1 - metal * 0.55);
                half fr = pow(1 - saturate(dot(n, v)), 5); half3 f0 = lerp(0.045 + 0.6 * fr, saturate(alb * 1.6 + fr * 0.7), metal); float ex = exp2(gl * 7 + 1);
                c += f0 * gl * SkyBase(float3(r.x, abs(r.y), r.z), w) * 1.5 * saturate(0.6 + r.y);
                c += f0 * gl * (gl * 5) * (pow(saturate(dot(r, MOON)), ex) * moonC + pow(saturate(dot(r, SUN)), ex) * sunC + pow(saturate(dot(r, f)), ex) * fire * C_FIRE);
                c += pow(1 - saturate(dot(n, v)), 3) * saturate(dot(n, MOON) + 0.35) * moonC * 0.10;
                half g = i.c.a; half facet = 0.22 + 0.55 * saturate(dot(ng, half3(-0.3, 0.75, 0.55))) + 0.5 * pow(saturate(dot(ng, v)), 3);
                c = lerp(c, c * 0.5 + i.c.rgb * _Power * g * g * facet, saturate(g * 3));
                c = lerp(c, i.fog.rgb, i.fog.a); return half4(Unband(Finish(c), i.p.xy), 1);
            }
            ENDHLSL
        }
    }
}
