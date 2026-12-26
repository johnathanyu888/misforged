Shader "Misforged/Water"
{
    // Lake with real wave shapes. Mountains, city and sword are mirrored from two pictures taken once at the lake (night and sunrise), corrected for where you stand.
    Properties { _Waves ("RG slope, B height", 2D) = "bump" {} _Night ("Mirror, night", Cube) = "black" {} _Dawn ("Mirror, sunrise", Cube) = "black" {} _Eye ("Where the mirror was taken", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+15" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_Waves); SAMPLER(sampler_Waves); TEXTURECUBE(_Night); SAMPLER(sampler_Night); TEXTURECUBE(_Dawn);
            CBUFFER_START(UnityPerMaterial) float4 _Eye; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; half shore : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.shore = i.uv.x; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half wake = _MfWake.y; float t = _Time.y; float3 v = i.ws - _WorldSpaceCameraPos; float d = length(v); v /= d; float2 u = i.ws.xz;
                half3 a = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, u * 0.021 + WIND * t * 0.012).rgb, b = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, float2(u.y, -u.x) * 0.0083 + float2(t * 0.0046, t * 0.0031)).rgb, e = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, u * 0.093 - float2(t * 0.027, t * 0.019)).rgb;
                half calm = smoothstep(0.35, 0.65, SAMPLE_TEXTURE2D(_Waves, sampler_Waves, u * 0.0021 + t * 0.0006).b);                    // wind leaves glassy lanes between ruffled ones
                float2 s = (a.rg * 2 - 1) * 0.55 + (b.rg * 2 - 1) * 0.5 + (e.rg * 2 - 1) * 0.35 * calm; s *= lerp(0.045, 0.16, calm); float3 n = normalize(float3(s.x, 1, s.y)), r = reflect(v, n); r.y = abs(r.y) + 0.004;
                half fr = 0.03 + 0.97 * pow(1 - saturate(dot(-v, n)), 5);
                float k = r.z > 0 ? (615 - i.ws.z) / max(r.z, 0.02) : 900; float3 q = i.ws + r * clamp(k, 0, 1600) - _Eye.xyz;                    // aim at the far shore, not at infinity
                half blur = 0.6 + calm * 1.8; half3 m = lerp(SAMPLE_TEXTURECUBE_LOD(_Night, sampler_Night, q, blur).rgb, SAMPLE_TEXTURECUBE_LOD(_Dawn, sampler_Night, q, blur).rgb, wake);
                half3 deep = lerp(half3(0.004, 0.016, 0.028), half3(0.035, 0.060, 0.070), wake) + max(0, a.b + b.b - 1) * half3(0.006, 0.026, 0.030);
                half3 L = lerp(MOON_DISC, SUN, wake); half g = saturate(dot(r, L)); half3 glint = (pow(g, 90) * 0.16 + pow(g, 900) * 2.2 * calm + pow(g, 4000) * 14) * lerp(half3(0.80, 0.90, 1.05), half3(1.9, 1.0, 0.5), wake);
                half edge = smoothstep(0.62, 1.0, i.shore), crest = smoothstep(0.52, 0.72, a.b * 0.6 + e.b * 0.4 + 0.05 * sin(i.shore * 90 - t * 0.8)); deep += edge * (crest * half3(0.02, 0.34, 0.42) + half3(0.0, 0.030, 0.042)) * (1 - wake);       // living light in the shallows
                half4 f = Fog(i.ws, wake); half3 c = lerp(Finish(deep), m, fr * 0.94) + Finish(glint) * 0.9; return half4(lerp(c, Finish(f.rgb), f.a * 0.45), 1);
            }
            ENDHLSL
        }
    }
}
