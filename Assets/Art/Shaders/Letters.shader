Shader "Misforged/Letters"
{
    Properties { [HideInInspector] _Test ("Depth test", Float) = 4 _MainTex ("Letters", 2D) = "white" {} _GradientScale ("Spread", Float) = 10 _TextureWidth ("Width", Float) = 1024 _TextureHeight ("Height", Float) = 1024 _Rim ("Outline", Color) = (.03,.02,.02,1) _Wide ("Outline width", Range(0,.4)) = .16 _Bevel ("Bevel", Range(0,1)) = .55 _Glow ("Glow", Color) = (0,0,0,.55) _Fat ("Boldness", Range(0,.2)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off ZTest [_Test] Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; half4 _Rim, _Glow; float _GradientScale, _TextureWidth, _TextureHeight; half _Wide, _Bevel, _Fat; CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float3 os : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.c = half4(i.c.rgb * i.c.rgb, i.c.a); o.uv = i.uv.xy; o.os = i.p.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float2 size = float2(_TextureWidth, _TextureHeight), fw = fwidth(i.uv) * size; float per = 2 * _GradientScale / max(max(fw.x, fw.y), 0.001);
                half d = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a, under = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + float2(-1.6, 1.6) / size).a; d += _Fat; float2 slope = float2(ddx(d), ddy(d)); slope.y *= _ProjectionParams.x < 0 ? 1 : -1; slope /= length(slope) + 1e-4;
                half face = saturate((d - 0.5) * per + 0.5), rim = saturate((d - 0.5 + _Wide) * per + 0.5), glow = smoothstep(0.08, 0.5, under) * _Glow.a, edge = 1 - smoothstep(0.52, 0.72, d); half lit = 1 + _Bevel * edge * dot(slope, half2(0.6, -0.8));
                half gone = 1 - i.c.a, ash = gone > 0.001 ? Lumps(i.os * 60) * 0.7 + Lumps(i.os * 170) * 0.3 : 1, stay = gone > 0.001 ? smoothstep(gone * 1.2 - 0.15, gone * 1.2, ash) : 1, burn = gone > 0.001 ? saturate(1 - abs(ash - gone * 1.2) * 9) : 0;
                half3 c = i.c.rgb * lit * 1.15 + edge * 0.05 + burn * i.c.rgb * 1.5; half a = max(rim, glow); c = lerp(lerp(_Glow.rgb, _Rim.rgb, rim), c, face); return half4(c * a, a) * stay * saturate(i.c.a * 3);
            }
            ENDHLSL
        }
    }
}
