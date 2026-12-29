Shader "Misforged/Veil"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Tint ("Tint, A strength", Color) = (1,1,1,1) _Move ("Tiling xy, scroll zw", Vector) = (1,1,0,0)
        _Sky ("Use sky color", Range(0,1)) = 1  _Shape ("0 mist, 1 water, 2 shaft, 3 ground", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial) half4 _Tint; float4 _Move; half _Sky, _Shape; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(w); o.uv = float4(i.uv, i.uv * _Move.xy + _Time.y * _Move.zw);
                float3 v = w - _WorldSpaceCameraPos; float d = length(v); if (_Shape > 2.5) o.uv.zw = w.xz * _Move.x - WIND * _Time.y * _Move.z; half wake = _Shape > 1.5 ? _MfWake.x : _MfWake.y;
                half3 sky = SkyBase(normalize(float3(v.x, abs(v.y) * 0.3, v.z)), wake);
                o.c.rgb = lerp(_Tint.rgb * lerp(half3(1, 1, 1), half3(1.6, 1.05, 0.6), wake), sky * 1.25 + 0.02, _Sky); half m = saturate(dot(normalize(v), MOON_DISC)); m *= m; m *= m; m *= m; o.c.rgb += half3(0.16, 0.20, 0.27) * m * _Sky * (1 - wake); if (_Shape > 2.5) o.c.rgb = Murk(m, wake) * 1.7 + min(length(Hearth(w)), 1) * C_FIRE * 0.05 * _MfWake.w + half3(.04, .03, .07) * _MfMagic.x + half3(.5, .25, 1.2) * _MfMagic.z * exp(-abs(length(w.xz) - _MfMagic.y) * .3); o.c.a = _Tint.a * saturate((d - 1.5) * 0.25); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv.zw); if (_Shape < 0.5) n.r = lerp(n.r, n.g, 0.5 + 0.5 * sin(_Time.y * 0.06 + i.uv.x * 19)); half2 u = i.uv.xy; half x = u.x * (1 - u.x) * 4, a;
                if (_Shape < 0.5) { half y = u.y * (1 - u.y) * 4; a = smoothstep(0.15, 0.95, n.r * 0.75 + y * 0.45) * y; }
                else if (_Shape < 1.5) a = smoothstep(0.1, 0.6, n.r * x + 0.25 * x) * smoothstep(1, 0.55, u.y) * smoothstep(0, 0.04, u.y);
                else if (_Shape > 2.5) { half n2 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv.zw * 2.3 + 0.4).g; half r = saturate(1 - dot(u * 2 - 1, u * 2 - 1)); a = smoothstep(0.42, 0.80, n.r * 0.7 + n2 * 0.42) * smoothstep(0, 0.65, r); }
                else a = x * x * (0.55 + 0.6 * n.r) * smoothstep(0, 0.25, u.y) * smoothstep(1, 0.35, u.y);
                a *= i.c.a; half3 c = Unband(Finish(i.c.rgb), i.p.xy); return half4(c * a, _Shape > 1.5 && _Shape < 2.5 ? 0 : a);
            }
            ENDHLSL
        }
    }
}
