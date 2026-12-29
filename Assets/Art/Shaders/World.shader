Shader "Misforged/World"
{
    Properties { _Color ("Color, A smoothness", 2D) = "gray" {} _Detail ("RG normal, B crevices, A height", 2D) = "bump" {} _Light ("Baked light", 2D) = "black" {}
        _Bump ("Relief", Range(0,3)) = 1.3  _Gloss ("Gloss", Range(0,2)) = 1  _Metal ("Metal", Range(0,1)) = 0  _Moss ("Moss", Range(0,1)) = 1  _Age ("Weathering", Range(0,1)) = 0  _Deep ("Depth of joints", Range(0,.1)) = 0  _Wet ("Puddles", Range(0,1)) = 0 }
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
            TEXTURE2D(_Color); SAMPLER(sampler_Color); TEXTURE2D(_Detail); SAMPLER(sampler_Detail); TEXTURE2D(_Light); SAMPLER(sampler_Light);
            CBUFFER_START(UnityPerMaterial) half _Bump, _Gloss, _Metal, _Moss, _Wet, _Age, _Deep; CBUFFER_END
            struct A { float4 p : POSITION; half3 n : NORMAL; half4 t : TANGENT; half4 c : COLOR; float2 uv : TEXCOORD0; float2 lm : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; half3 n : TEXCOORD1; half4 t : TEXCOORD2; float3 ws : TEXCOORD3; half4 fog : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.uv = float4(i.uv, i.lm);
                o.c = half4(Lin2(i.c.rgb), i.c.a); o.n = TransformObjectToWorldNormal(i.n);
                o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.fog = Fog(o.ws, _MfWake.x); return o;
            }
            half Lit(float3 w, float3 r, float3 f, half tight) { float3 o = f - w; float3 m = r * max(dot(o, r), 0) - o; m.y *= 0.34; float q = dot(m, m); return exp(-q * tight) + 0.20 * exp(-q * tight * 0.12); }
            half3 Mirror(float3 w, float3 r, half wake)
            {
                r.y = abs(r.y); half3 c = SkyBase(r, wake) * 1.5 + smoothstep(0.9905, 0.9940, dot(r, MOON_DISC)) * half3(1.5, 1.55, 1.6) * (1 - wake);
                float a = max(dot(r.xz, r.xz), 0.0001), b = dot(w.xz, r.xz), t = (sqrt(max(b * b - a * (dot(w.xz, w.xz) - 169), 0)) - b) / a; float3 h = w + r * t; float tall = 4.6 + 1.5 * sin(h.x * 0.55 + 1) + 0.7 * sin(h.z * 1.3); tall = lerp(tall, 0.8, smoothstep(3.7, 3.0, abs(h.x)) * step(0, h.z));
                half wall = smoothstep(tall + 0.25, tall - 0.25, h.y); c = lerp(c, half3(0.020, 0.026, 0.046) + C_FIRE * 0.012 * saturate(2.5 - h.y * 0.5), wall);
                float3 o = float3(-8.2, 5.2, 3.0) - w; float tc = dot(o, r); half leaf = smoothstep(15, 5, dot(o, o) - tc * tc + (Lumps((w + r * tc) * 1.7) - 0.5) * 12) * step(0, tc); c = lerp(c, half3(0.62, 0.30, 0.50) * lerp(0.55, 1, wake), leaf * 0.8);
                half f = Lit(w, r, float3(4.14, 1.95, 6.13), 9) + Lit(w, r, float3(-4.14, 1.95, 6.13), 9) + Lit(w, r, float3(5.63, 1.95, -4.16), 9) + Lit(w, r, float3(-5.63, 1.95, -4.16), 9) + 1.3 * Lit(w, r, float3(10.9, 1.45, 0), 2.6);
                return c + f * C_FIRE * 0.85 * Flicker(w.x) * _MfWake.w;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 v = normalize(_WorldSpaceCameraPos - i.ws); half3 ng = normalize(i.n); half3 bt = cross(ng, i.t.xyz) * i.t.w;
                half3 vt = half3(dot(v, i.t.xyz), dot(v, bt), dot(v, ng)); half2 sl = vt.xy / max(vt.z, 0.35) * _Deep; i.uv.xy += sl * (SAMPLE_TEXTURE2D(_Detail, sampler_Detail, i.uv.xy).a - 0.6); 
                half4 d = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, i.uv.xy);
                half4 tex = SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uv.xy); half4 l = SAMPLE_TEXTURE2D(_Light, sampler_Light, i.uv.zw); l *= l * 2;
                half2 b = (d.rg * 2 - 1) * _Bump;
                half flat_ = _Wet * step(0.8, ng.y), out_ = length(i.ws.xz), pool = flat_ * smoothstep(0.43, 0.56, Patches(i.ws.xz * 0.42 + 1.7) + (0.52 - d.a) * 0.55) * smoothstep(15, 12, out_); half3 n = normalize(ng + (i.t.xyz * b.x + bt * b.y) * (1 - 0.94 * pool));
                half nv = saturate(dot(n, v));
                half moss = _Moss * smoothstep(0.50, 0.68, i.c.a * 0.55 + n.y * 0.26 + (0.55 - d.a) * 0.45 + (tex.g - 0.3) * 0.22 + flat_ * (smoothstep(0.50, 0.22, d.a) * 0.20 + smoothstep(6, 12.5, out_) * 0.10 * Patches(i.ws.zx * 0.6)) * smoothstep(2.5, 7, out_)) * (1 - pool);
                half4 big = SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uv.xy * half2(0.13, 0.11) + 0.37), run = SAMPLE_TEXTURE2D(_Color, sampler_Color, i.uv.xy * half2(0.62, 0.045));
                half age = _Moss * (1 - abs(ng.y)); half3 alb = i.c.rgb * tex.rgb * lerp(1, 0.45 + 1.7 * big.g, 0.75 * _Age) * lerp(1, 0.30 + 2.1 * run.g, 0.55 * age * _Age); half lum = dot(tex.rgb, half3(0.3, 0.6, 0.1)); half tuft = saturate(big.g * 1.5 + d.a * 0.7 + lum * 0.8 - 0.55);
                alb *= 1 - 0.75 * smoothstep(0, 0.35, moss) * (1 - smoothstep(0.35, 0.8, moss));
                alb = lerp(alb, lerp(half3(0.022, 0.036, 0.010), half3(0.155, 0.205, 0.048), tuft * tuft * 1.3), smoothstep(0.3, 0.75, moss));
                half soil = _Age * smoothstep(0.75, 0.05, i.ws.y + d.a * 0.55 + big.g * 0.5) * (0.35 + 0.65 * saturate(1 - abs(ng.y))) * step(-0.2, ng.y); alb = lerp(alb, half3(0.060, 0.046, 0.034) * (0.6 + lum), soil * 0.75 * _Moss);
                alb += _Age * saturate(d.a - 0.62) * saturate(1 - moss) * lum * 0.35;
                half gl = saturate(tex.a * _Gloss + _Wet * smoothstep(0.55, 0.15, d.a + (i.c.a - 0.2) * 0.35)) * (1 - moss * 0.8); gl = lerp(gl, 0.97, pool); alb *= 1 - 0.80 * pool;
                half moon = l.r * clamp(1 + (dot(n, MOON) - dot(ng, MOON)) * 1.7, 0.1, 2.2);
                half sun = l.a * clamp(1 + (dot(n, SUN) - dot(ng, SUN)) * 1.7, 0.1, 2.2);
                half sky = l.g * (1 + (n.y - ng.y) * 0.6); half fire = l.b * saturate(0.5 + l.b * 1.6) * Flicker(i.ws.x) * _MfWake.w * (1 + dot(b, b) * 0.2);
                half3 moonC = C_MOON * (1 - _MfWake.x * 0.75), ambC = lerp(C_AMB, C_DAY, _MfWake.x), sunC = C_SUN * _MfWake.x;
                half3 c = alb * d.b * (moon * moonC + sun * sunC + sky * ambC + fire * C_FIRE + CastLight(i.ws, n) + Fae(i.ws, n)) * (1 - _Metal * 0.6); c += alb * d.b * fire * C_FIRE * 0.55 * flat_;
                [branch] if (i.ws.x > 3 && out_ < 15 && abs(i.ws.z) < 8) { float3 hl = float3(8.7, 1.25, 0) - i.ws; float hd = dot(hl, hl); c += (alb + 0.012) * lerp(0.4, 1, d.b) * C_FIRE * (saturate(dot(n, hl / sqrt(hd + 0.0004)) * 0.75 + 0.25) * 2.1 / (1 + hd * 0.42) * Flicker(2) * _MfWake.w); }
                [branch] if (i.ws.x < -1 && out_ < 15) { float3 tl = float3(-8.0, 3.6, 3.0) - i.ws; float td = dot(tl, tl); c += alb * d.b * half3(1.5, 0.55, 1.35) * (saturate(dot(n, tl / sqrt(td + 0.0004)) * 0.7 + 0.3) * 1.5 / (1 + td * 0.09)) * (1 - 0.7 * _MfWake.x); }
                half3 r = reflect(-v, n); half fr = (1 - nv); fr *= fr; half fz = fr; fr = 0.045 + 0.955 * fr * fr * (1 - nv);
                half3 f0 = lerp(fr.xxx, saturate(alb * 1.5 + fr), _Metal);
                half ex = exp2(gl * 8 + 1);
                c += moss * tuft * half3(0.10, 0.14, 0.04) * fz * (sky * ambC + moon * moonC + fire * C_FIRE) * 6 * d.b;
                c += f0 * gl * SkyBase(float3(r.x, abs(r.y), r.z), _MfWake.x) * lerp((0.15 + sky * 1.5) * 1.5, 0.62, pool); c += pool * f0 * Fae(i.ws + r * 1.2, r) * 1.6;
                c += gl * gl * lerp(0.55, 1.6, _Metal) * (pow(saturate(dot(r, MOON)), ex) * l.r * moonC + pow(saturate(dot(r, SUN)), ex) * l.a * sunC) * (0.4 + f0 * 3);
                [branch] if (_MfCast[2].w > 0) { float3 cl = _MfCast[2].xyz - i.ws; float cd = dot(cl, cl); c += _MfCastC[2].rgb * (_MfCast[2].w / (1 + cd * _MfCastC[2].a)) * gl * gl * pow(saturate(dot(r, cl / sqrt(cd + 0.0004))), max(ex * 0.12, 1)) * (0.06 + f0); }
                c += gl * fire * C_FIRE * f0 * 0.9;
                float3 hearth = 0; if (l.b > 0.01) hearth = Hearth(i.ws); float heat = length(hearth); if (heat > 0.001) c += saturate(heat * 4) * gl * gl * pow(saturate(dot(r, hearth / heat)), max(ex * 0.35, 1)) * (0.5 + f0 * 3) * fire * C_FIRE * 2.5;
                c += gl * gl * gl * pow(saturate(dot(r, MOON_DISC)), 90) * l.r * moonC * 2 * saturate(ng.y);
                [branch] if (flat_ > 0 && out_ < 15) { float2 k = i.ws.xz * 7; half3 rr = normalize(half3(r.x + 0.010 * sin(k.x + 1.3 * sin(k.y + _Time.y * 0.9)), r.y, r.z + 0.016 * sin(k.y * 1.3 - _Time.y * 0.7))); half near = 1 - nv, g4 = near * near * near; c = lerp(c, Mirror(i.ws, rr, _MfWake.x), saturate(pool * (0.24 + 0.76 * g4) + (1 - pool) * gl * gl * (0.03 + 0.30 * g4))); }
                c += Arcane(i.ws, saturate(ng.y)); c = lerp(c, i.fog.rgb, i.fog.a); return half4(Finish(c), 1);
            }
            ENDHLSL
        }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half _Bump, _Gloss, _Metal, _Moss, _Wet, _Age, _Deep; CBUFFER_END
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); return o; }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL }
    }
}
