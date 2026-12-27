Shader "Misforged/Rift"
{
    Properties { _Open ("Seconds since the cut", Float) = -1 _See ("Show the real room", Range(0,1)) = 0 _Cut ("Cut plane", Vector) = (0,1,0,0) _Eye ("Cut from", Vector) = (0,0,0,0) _Mid ("Middle of the cut", Vector) = (0,0,1,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+50" } Cull Front
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Open; half _See; float4 _Cut, _Eye, _Mid; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.ws - _WorldSpaceCameraPos); half3 glow = 0; half t = _Time.y;
                if (_Open >= 0)
                {
                    float3 e = normalize(i.ws - _Eye.xyz); float along = acos(clamp(dot(normalize(e - _Cut.xyz * dot(e, _Cut.xyz)), _Mid.xyz), -1, 1)), off = abs(dot(e, _Cut.xyz) + (Lumps(e * 9) - 0.5) * 0.10 * saturate(_Open * 1.5)); float len = saturate(_Open * 3.2) * 3.3, wide = (0.006 + pow(saturate((_Open - 0.30) / 2.0), 2) * 1.25) * saturate(1 - pow(along / max(len, 0.01), 2) * (1 - saturate((_Open - 1.2) * 0.9)));
                    clip(off - wide); half h = saturate(1 - (off - wide) * lerp(26, 9, saturate(_Open))); glow = half3(5, 1.7, 0.35) * h * h * h + half3(0.9, 0.12, 0.03) * h; if (along > len) glow = 0;
                }
                half a = Lumps(d * 3.2 + float3(0, t * 0.05, 0)), b = Lumps(d * 8.5 - float3(t * 0.04, 0, 0)); half3 c = lerp(half3(0.004, 0.005, 0.013), half3(0.020, 0.022, 0.055), a * b * 1.6); float3 s = d * 60; half star = step(0.985, Hash3(floor(s))) * saturate(1 - length(frac(s) - 0.5) * 2.6); c += star * half3(0.8, 0.5, 0.25) * (0.5 + 0.5 * sin(t * 2 + Hash3(floor(s) + 3) * 40)); c += half3(0.10, 0.035, 0.008) * pow(saturate(1 - abs(d.y + 0.25)), 6) * (0.6 + 0.4 * a);
                if (_See > 0.5) return half4(Finish(glow), saturate(dot(glow, 0.4))); return half4(Finish(c + glow), 1);
            }
            ENDHLSL
        }
    }
}
