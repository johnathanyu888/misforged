Shader "Misforged/Spell"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Kind ("Fire, flow, rock, spark", Vector) = (1,0,0,0) _Trait ("Gas, wet, ice, crust", Vector) = (0,0,0,0) _Drift ("Which way it streams", Vector) = (0,1,0,0) _Core ("Heart", Color) = (1,.8,.3,1) _Edge ("Edge", Color) = (1,.2,.02,1) _Seed ("Seed", Float) = 0 _Gone ("Fading", Range(0,1)) = 0 _Wild ("Lumpiness", Range(0,1)) = .4 _Shell ("1 outer flames, -1 crystals", Range(-1,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" } Cull Off AlphaToMask On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Kind, _Trait, _Drift, _Core, _Edge; float _Seed; half _Gone, _Wild, _Shell; CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct A { float4 p : POSITION; half3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half3 n : TEXCOORD0; float3 ws : TEXCOORD1; float3 os : TEXCOORD2; half3 d : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float t = _Time.y; float3 q = i.p.xyz * 2, d = normalize(TransformWorldToObjectDir(_Drift.xyz, false) + float3(0, 1e-4, 0));
                float rise = Lumps(q * 2.2 - d * t * 2.4 + _Seed), swim = Lumps(q * 1.5 + float3(t * .8, _Seed, t * .6)), rock = floor(Lumps(q * 2.3 + _Seed) * 5) / 5, buzz = Lumps(q * 3 + float3(0, t * 3, _Seed));
                half h = dot(_Kind, half4(rise, swim, rock, buzz)), back = saturate(dot(q, d) + .15), spike = Lumps(q * 3.4 + _Seed);
                float3 p = i.p.xyz * (1 + (h - .45) * _Wild * (1 - .55 * _Trait.y) + _Trait.z * (spike * spike - .22) * .9);
                p += d * back * back * (_Kind.x * (.18 + rise * .75) + _Trait.y * .22 + _Trait.x * swim * .35) * .8;
                if (_Shell < -.5) p = i.p.xyz; o.ws = TransformObjectToWorld(p); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.os = q; o.d = d; return o;
            }
            half3 Tex(float2 u) { return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, u).rgb; }
            half4 Look(float3 q, half3 n, half3 v, half3 d, half front, half w)
            {
                float t = _Time.y; half face = saturate(abs(dot(n, v))), rim = Sqr(1 - face), back = saturate(dot(q, d) * .5 + .5), along = dot(q, d); float3 g = q - d * along * .55; float2 u = float2(g.x * .8 + g.z * .6, g.y + g.z * .35 - g.x * .3), run = float2(dot(d, float3(.8, -.3, .35)), dot(d, float3(0, 1, .6))) * t;
                half3 x = Tex(u * .21 - run * .26 + _Seed * .17), y = Tex(u.yx * float2(-.47, .47) - run.yx * float2(-.62, .62) + (x.g - .46) * .22 + _Seed * .31), z = Tex(float2(q.x + q.z * .7, q.y - q.z * .5) * .24 + _Seed * .23);
                half a = saturate((x.g - .46) * 1.2 + .5), b = saturate((y.g - .46) * 1.3 + .5), e = saturate((z.g - .46) * 1.3 + .5); half3 c = half3(0, 0, 0); half cover = 0;

                half flame = a * .60 + b * .40, heat = saturate((flame - .50) * 2.5 + face * .55 - back * .50 + .16 + (1 - front) * .12);
                half3 fire = _Edge.rgb * half3(.10, .05, .04) + _Edge.rgb * half3(1.3, .75, .6) * smoothstep(.12, .48, heat) + _Core.rgb * 1.7 * smoothstep(.55, 1, heat);
                c += fire * _Kind.x; cover += _Kind.x * smoothstep(.30, .46, flame + face * .42 - back * .34);

                half swirl = abs(frac(a * 2.2 + e * 1.1 + along * .4 - t * .35) * 2 - 1), wisp = smoothstep(.38, .95, swirl * .62 + b * .55);
                half3 facet = normalize(lerp(n + (half3(a, b, e) - .5) * 1.1, floor(n * 2.2 + (e - .5) * 1.4 + .5) + half3(.13, .21, .17), _Trait.z)), sky = SkyBase(refract(-v, facet, .75), w); half shine = saturate(dot(normalize(MOON + v), facet)); shine *= shine; shine *= shine; shine *= shine; shine *= shine * shine;
                half3 gas = lerp(_Edge.rgb, _Core.rgb, saturate(wisp * .8 + rim * .3)) * (.40 + .85 * wisp + .25 * saturate(n.y)), water = sky * (_Core.rgb * .95 + .05) + _Edge.rgb * (.20 + .4 * back) + _Core.rgb * (smoothstep(.13, .02, abs(a - .5)) * .28 + Sqr(1 - saturate(abs(dot(facet, v)))) * .60) + shine * half3(2.6, 2.8, 3);
                half3 flow = lerp(lerp(_Edge.rgb * .8 + _Core.rgb * (rim + a * .2), gas, _Trait.x), water, _Trait.y); c += flow * _Kind.y; cover += _Kind.y * lerp(1, saturate(wisp * 1.25 + .05 - rim * .5), _Trait.x);

                half lit = .22 + .95 * saturate(dot(facet, MOON) * .6 + .4), crack = smoothstep(.060, .008, abs(e - .5)), ember = .75 + .25 * sin(t * 2.4 + q.y * 3);
                half3 stone = _Edge.rgb * lit * (.35 + .9 * z.r * b) * (1 - .6 * crack) + _Core.rgb * (crack * lerp(.10, 2.6 * ember, _Trait.w) + _Trait.w * smoothstep(.62, .40, e) * .14 * ember), ice = sky * (_Core.rgb * .75 + .05) + _Edge.rgb * lit * lit * .45 + _Core.rgb * (rim * .8 + crack * .45) + shine * 2.2;
                c += lerp(stone, ice, _Trait.z) * _Kind.z; cover += _Kind.z;

                half arc = smoothstep(.055, .006, abs(x.g - .46)), thread = smoothstep(.040, .004, abs(y.g - .46)), star = _Kind.x * _Kind.w;
                c += (_Edge.rgb * (.30 + rim * 1.6) + (_Core.rgb * 2.6 + _Edge.rgb) * arc + (_Core.rgb + _Edge.rgb) * thread * .9) * _Kind.w; cover += _Kind.w * saturate(.12 + arc * 1.2 + thread * .7 + rim * .4 + (1 - front) * .2);
                half heart = face * face * face; if (_Shell == 0) c += (_Core.rgb + .35) * heart * heart * (_Kind.x * 1.5 + _Kind.w * 1.3) * (.8 + .2 * sin(t * 11 + _Seed));
                if (_Shell > .5) { half m1 = Tex(u * .52 - run * .55 + _Seed * .13).g, m2 = Tex(u.yx * float2(-1.1, 1.1) - run.yx * float2(-1.05, 1.05) + _Seed * .29).g, zap = 1 - saturate(abs(m1 - .46) * 13); half lick = lerp((m1 * .58 + m2 * .42 - .46) * 1.7 + .47 + rim * .14 - .12 * back, .30 + .60 * zap, saturate(_Kind.w * 1.5)) - .07 * _Kind.z; c = lerp(_Edge.rgb * .05, lerp(_Edge.rgb * 1.5, _Core.rgb * 2.1 + .1, smoothstep(.66 + .12 * _Kind.z, .84 + .16 * _Kind.z, lick)), smoothstep(.55, .63, lick)); cover = smoothstep(.50, .55, lick); star = 0; }
                clip(z.r * .8 + .2 - _Gone * 1.05); return half4(c * (1 + star * 3 * (.2 + face)), saturate(cover + star));
            }
            half4 frag(V i, FRONT_FACE_TYPE side : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half3 v = normalize(_WorldSpaceCameraPos - i.ws), n = normalize(i.n); n = dot(n, v) < 0 ? -n : n; half4 c = Look(i.os, n, v, normalize(i.d), IS_FRONT_VFACE(side, 1, 0), _MfWake.x); clip(c.a - .08); return half4(Finish(c.rgb), c.a);
            }
            ENDHLSL
        }
    }
}
