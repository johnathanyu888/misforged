Shader "Misforged/Essence"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} _Lag ("Trails behind by", Vector) = (0,0,0,0) _Pull ("Speed", Vector) = (0,0,0,0) _Kind ("Fire, flow, rock, spark", Vector) = (1,0,0,0) _Trait ("Gas, wet, ice, crust", Vector) = (0,0,0,0) _Drift ("Which way it streams", Vector) = (0,1,0,0) _Core ("Heart", Color) = (1,.8,.3,1) _Edge ("Edge", Color) = (1,.2,.02,1) _Seed ("Seed", Float) = 0 _Gone ("Fading", Range(0,1)) = 0 _Wild ("Orbit light", Range(0,1)) = .5 _Shell ("Condensed into a ball", Range(0,1)) = 0 _Long ("Pulled long", Range(0,9)) = 0 _Axis ("Which way it is pulled", Vector) = (1,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Back
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #define MF_LUCID
            #include "Misforged.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Lag, _Pull, _Axis; half4 _Kind, _Trait, _Drift, _Core, _Edge; float _Seed; half _Gone, _Wild, _Shell, _Long; CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            #define REACH 2.5
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 q : TEXCOORD0; float3 ws : TEXCOORD1; nointerpolation float4 mid : TEXCOORD2; float2 e : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float2 k = i.p.z < 0 ? i.p.xy * .5 / max(length(i.p.xy), 1e-4) : i.p.xy; float3 mid = TransformObjectToWorld(float3(0, 0, 0)) + _Lag.xyz, f = normalize(_WorldSpaceCameraPos - mid), r = normalize(cross(abs(f.y) > .98 ? float3(0, 0, 1) : float3(0, 1, 0), f)), u = cross(f, r); float size = length(TransformObjectToWorldDir(float3(1, 0, 0), false)); if (_Long > .01) { float2 al = normalize(float2(dot(_Axis.xyz, r), dot(_Axis.xyz, u)) + float2(1e-4, 0)); k = al * k.x + float2(-al.y, al.x) * k.y * min(1, 2.6 / (1 + _Long)); }
                float3 off = (r * k.x + u * k.y) * size * REACH; o.ws = mid + off + f * size * .12; o.p = TransformWorldToHClip(o.ws); float2 d = float2(dot(_Drift.xyz, r), dot(_Drift.xyz, u)); d = d + float2(0, .35 * length(_Drift.xyz) + 1e-3); d = normalize(d); float2 q = k * 2 * REACH, pl = float2(dot(_Pull.xyz, r), dot(_Pull.xyz, u)); float fast = length(pl); if (fast > .02) { pl /= fast; float kk = saturate(fast / 2.4), al = dot(q, pl); q += pl * (al * (1 / (1 + .75 * kk) - 1) + kk * .30); q *= 1 + .14 * kk; } { float2 ax = normalize(float2(dot(_Axis.xyz, r), dot(_Axis.xyz, u)) + float2(1e-4, 0)), pe = float2(-ax.y, ax.x); o.e = float2(dot(q, ax), dot(q, pe) * (1 + _Long)); if (_Long > .001) q = ax * o.e.x + pe * o.e.y; } o.q = float4(q.x * d.y - q.y * d.x, dot(q, d), q); o.mid = float4(mid, size * .5); return o;
            }
            half3 T(float2 u) { return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, u).rgb; }
            half N(float2 u) { return (T(u).g - .46) * 2.4; }
            void Over(inout half4 sum, half3 c, half a) { a = saturate(a) * (1 - sum.a); sum.rgb += c * a; sum.a += a; }
            half3 Ramp(half h) { return _Edge.rgb * half3(.13, .07, .15) + _Edge.rgb * half3(.95, 1.05, 1) * smoothstep(.02, .36, h) + _Core.rgb * half3(1.15, .72, .35) * smoothstep(.30, .74, h) + half3(1.3, 1.15, .55) * smoothstep(.70, 1.12, h); }
            half4 Drawn(float2 e, float seed)
            {
                float t = _Time.y, u = e.x / 1.5, au = sqrt(u * u + .012); half n = T(float2(au * .26 - t * .24 + seed, e.y * .16 + u * .07)).r, m = T(float2(au * .62 - t * .55 + (n - .5) * .16, e.y * .36 + u * .15 - t * .10 + seed * 2.3)).g, g = T(float2(au * 1.30 - t * 1.05 + (m - .5) * .14, e.y * .80 + u * .28 - t * .18 - seed)).r;
                half v = e.y + (n - .5) * .9 * au + .05 * sin(u * 4 - t * 4), wide = .60 * pow(saturate(1.02 - au), .62) + .008, d = 1 - abs(v) / wide + (m - .5) * 1.7 * (.22 + au) + (g - .5) * .95 * (.20 + au); return half4(d, saturate(d * .70 + (g - .5) * .55 + (m - .5) * .35 - au * .34 + .14), smoothstep(1.02, .84, au), saturate(1 - abs(m - .5) * 9) * saturate(d));
            }
            half4 Flame(float2 p, float seed, float fast, half4 long_, half k)
            {
                float2 u = p * .5 + .5; float t = _Time.y * fast; if (k < .01 && (u.y < 0 || u.y > 1)) return 0; half off = u.y < 0 || u.y > 1 ? 1 : 0; u.y = saturate(u.y);
                half n = T(float2(u.x * .22 + seed * 3.7, u.y * .22 - t * .34)).r, m = T(float2(u.x * .62 + (n - .5) * .22 - seed * 2.3, u.y * .34 - t * .66)).g, e = T(float2(u.x * 1.35 + (m - .5) * .30 + seed * 5.1, u.y * .62 - t * 1.15)).r, g = T(float2(u.x * 2.7 - seed + (e - .5) * .2, u.y * 1.3 - t * 1.9)).g;
                half x = abs(p.x + ((n - .5) * 1.5 + (m - .5) * .8) * u.y * u.y * 1.5), wide = .74 * sqrt(saturate(u.y * 5 + .02)) * pow(saturate(1 - u.y), .85) + .01, d = 1 - x / wide + (m - .52) * 2.1 * u.y + (e - .5) * 1.2 * (.18 + u.y) + (g - .5) * .5 * (.1 + u.y) - u.y * .22, ends = smoothstep(0, .06, u.y) * smoothstep(1, .80, u.y); d = lerp(lerp(d, -1, off), long_.x, k); ends = lerp(ends, long_.z, k);
                half body = smoothstep(.02, .20, d) * ends, heat = saturate(d * .80 + (e - .5) * .62 + (g - .5) * .28 - u.y * .46 + .14); heat = lerp(heat, long_.y, k); half3 c = Ramp(heat); half base = (1 - k) * smoothstep(.17, .02, u.y) * saturate(1.3 - heat * .6); c *= 1 - base * .35; return half4(c, body * lerp(.60, .97, smoothstep(.08, .5, heat)));
            }
            static float3 pullAxis = float3(1, 0, 0); static float pullThin = 0;
            float Blob(float3 p) { if (pullThin > 0) { float al = dot(p, pullAxis); float3 off = p - pullAxis * al; off.y += pullThin * (.13 * sin(al * 3.1 - _Time.y * 3.4 + _Seed) + .05 * sin(al * 7.3 + _Time.y * 4.6)); p = pullAxis * al + off * (1 + pullThin * .22 * sin(al * 5.2 - _Time.y * 5.1)) * (1 + pullThin * (.55 * al * al + 1.6 * al * al * al * al)); } float t = _Time.y * 1.1 + _Seed; float d = length(p) - .80 - .035 * sin(p.x * 4.2 + t * 2.3) - .035 * sin(p.y * 5.1 - t * 2.9 + p.z * 2.7) - .018 * sin(p.z * 9 + t * 4); [unroll] for (int k = 0; k < 3; k++) { float a = t * (1.1 + k * .23) + k * 2.1; float3 c = float3(cos(a), sin(a * .7 + k) * .62, sin(a)) * (1.22 + .10 * sin(t * 1.3 + k * 2)); float e = length(p - c) - (.125 - .025 * k), h = saturate(.5 + .5 * (d - e) / .20); d = lerp(d, e, h) - .20 * h * (1 - h); } return d; }
            half4 Liquid(float3 eye, float3 ray)
            {
                float b = dot(eye, ray), c0 = dot(eye, eye) - 2.2, h0 = b * b - c0; if (h0 < 0) return 0; float at = -b - sqrt(h0), d = 1; float3 p = 0; [loop] for (int s = 0; s < 14; s++) { p = eye + ray * at; d = Blob(p); if (d < .008) break; at += d * .92; } if (d > .06) return 0; float2 e = float2(.03, 0); float3 n = normalize(float3(Blob(p + e.xyy), Blob(p + e.yxy), Blob(p + e.yyx)) - d); half nv = saturate(-dot(n, ray)), fr = pow(1 - nv, 3); float t = _Time.y;
                float3 in_ = refract(ray, n, .75), deep = p + in_ * .8; half a = N(deep.xy * .36 + deep.z * .22 + float2(t * .05, -t * .09)), c1 = N(deep.zy * .42 - deep.x * .2 + float2(-t * .07, t * .05) + .4), lace = smoothstep(.1, 1.1, a + c1 + .35) * .6, shade = saturate(dot(n, float3(.25, .85, -.2)) * .5 + .5), under = saturate(-dot(n, float3(.25, .85, -.2))); float3 rf = reflect(ray, n);
                half shine = pow(saturate(dot(rf, normalize(float3(-.35, .8, -.5)))), 60) * 5 + pow(saturate(dot(rf, normalize(float3(.55, .5, -.65)))), 160) * 4; half3 c = _Edge.rgb * lerp(.35, 1.5, shade) + _Core.rgb * (lace * .75 * nv + under * under * .85 + .10) + (SkyBase(rf, _MfWake.x) * 2.2 + _Core.rgb * .75) * fr + shine; return half4(c, saturate(.62 + fr + lace * .2 + shine) * smoothstep(.06, .01, d));
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float t = _Time.y; float2 q = i.q.xy, raw = i.q.zw; float near = length(raw); half4 sum = 0; half k = smoothstep(.10, 1.5, _Long); half4 long_ = k > .01 ? Drawn(i.e, _Seed * .13) : 0; half fire = _Kind.x, hard = step(.5, _Kind.z), wet = step(.6, _Trait.y) * (1 - hard), puff = max(step(1.5, _Trait.x), step(.1, _Kind.w * _Kind.y)), wind = _Kind.y * (1 - wet) * (1 - puff) * (1 - hard), spark = _Kind.w; half3 glow = 0; half star = fire * spark;
                if (spark > .05) { float tick = floor(t * 11); half heart = smoothstep(.34, .10, near + N(raw * .5 + tick * .17) * .05), corona = exp(-near * 3.6); Over(sum, _Core.rgb * 1.7 + .5, heart * (1 - .8 * step(.1, _Kind.y)) * (1 - step(.05, _Kind.x)));  glow += _Edge.rgb * (corona * .85 + exp(-near * 1.5) * .12) * (.85 + .15 * sin(t * 37)) * spark * 1.3; }
                if (wind > .05) { half soft = smoothstep(1.15, .0, near); Over(sum, _Edge.rgb * .75, soft * soft * .42 * wind); glow += _Core.rgb * exp(-near * near * 9) * .55 * wind; }
                if (star > .05)
                {
                    float a = atan2(raw.y, raw.x) * .159155, ball = near / .66; half rays = saturate(.55 + N(float2(a * 4 + t * .05, near * .22 - t * .30)) * .6 + N(float2(a * 9 - t * .08, near * .4 - t * .6)) * .35), loops = N(float2(a * 2.5, near * .8 - t * .22));
                    if (ball < 1) { float z = sqrt(1 - ball * ball); float2 m = raw / (1 + z) * .62; half g1 = N(m + float2(t * .035, t * .02)), g2 = N(m * 2.7 - float2(t * .05, -t * .03) + g1 * .10), cells = smoothstep(.02, .30, abs(g2 + g1 * .5)); half3 c = lerp(_Edge.rgb * half3(1.1, .42, .22), _Edge.rgb * half3(1.7, 1.25, .8), cells) + _Core.rgb * smoothstep(.25, .85, g1 + g2 * .5 + z * .5) * 1.1; Over(sum, c * (.55 + .6 * z), smoothstep(1, .94, ball)); }
                    half out_ = max(near - .62, 0); glow += (_Edge.rgb * half3(1.5, .95, .6) * exp(-out_ * 4.2) * (.35 + 1.3 * rays) + _Core.rgb * exp(-out_ * 13) * 1.3) * smoothstep(.55, .66, near); Over(sum, _Edge.rgb * half3(1.9, .9, .35), smoothstep(.10, .34, rays * exp(-out_ * 3.4) - .42 + loops * .12) * .55);
                }
                else if (fire > .05) { half4 a = Flame(float2(q.x / 1.04, (q.y + .98) / 1.60 - 1), _Seed * .13, 1, long_, k), b = Flame(float2(-q.x / 1.28, (q.y + 1.02) / 1.80 - 1), _Seed * .13 + .43, .8, long_, k); half in_ = lerp(1, .85, hard); Over(sum, a.rgb, a.a * in_); Over(sum, b.rgb * half3(.72, .55, .5), b.a * .80 * in_ * (1 - k)); }
                if (puff * _Kind.y > .05) { half n = N(q * .13 + float2(0, -t * .05)), m = N(q * .31 + float2(n * .12, -t * .11) + .3), e = N(q * .74 + float2(m * .1, -t * .17)); half d = 1.02 - length(q * float2(1, .86) - float2(n * .25, .12)) + n * .34 + m * .22 + e * .10, lit = saturate(.52 + q.y * .34 + m * .55 + e * .30 - n * .2); Over(sum, lerp(_Edge.rgb * .55, _Core.rgb * .92, lit * (1 - .75 * _Kind.w)), smoothstep(.0, .80, d) * .86); }
                if (wet > .5) { float3 mid = TransformWorldToObject(_WorldSpaceCameraPos - _Lag.xyz) * 2, to = TransformWorldToObject(i.ws - _Lag.xyz) * 2, pd = TransformWorldToObjectDir(_Pull.xyz + float3(0, 1e-5, 0), true); float kk = saturate(length(_Pull.xyz) / 2.4), sq = 1 / (1 + .75 * kk) - 1; mid += pd * (dot(mid, pd) * sq + kk * .30); to += pd * (dot(to, pd) * sq + kk * .30); if (_Long > .01) { float3 ax = TransformWorldToObjectDir(_Axis.xyz, true); pullAxis = ax; pullThin = saturate(_Long * .5); mid += (mid - ax * dot(mid, ax)) * _Long; to += (to - ax * dot(to, ax)) * _Long; } half4 w = Liquid(mid, normalize(to - mid)); Over(sum, w.rgb, w.a); }
                [branch] if (_Shell > .02)
                {
                    float b = near / (.80 + .02 * sin(t * 13 + raw.x * 6)); half z = sqrt(saturate(1 - b * b)); float2 m = raw / (1 + z) * .80; half g1 = N(m * .55 + float2(t * .42, t * .10) + _Seed), g2 = N(m * 1.5 + float2(t * .75, -t * .13) + g1 * .16), band = smoothstep(-.35, .85, g1 * .75 + g2 * .65), vein = smoothstep(.12, .0, abs(g2 + g1 * .4)), rim = pow(1 - z, 2.5), shine = pow(saturate(dot(float3(raw / .8, z), normalize(float3(-.4, .6, .7)))), 34);
                    half3 c = lerp(_Edge.rgb * .85, _Core.rgb * 1.30, band) * (.45 + .75 * z) + _Core.rgb * (vein * .9 + rim * 1.5) + half3(1, 1, 1) * (shine * .9 + pow(z, 6) * .35); half on = smoothstep(1.0, .94, b) * saturate(_Shell * 1.25); sum *= lerp(1, smoothstep(1.55, .75, near), _Shell); sum.rgb = c * on + sum.rgb * (1 - on); sum.a = on + sum.a * (1 - on); glow += _Edge.rgb * exp(-max(near - .78, 0) * 7) * .8 * _Shell;
                }
                [branch] if (k > .01 && wet < .5 && (fire < .05 || hard > .5))
                {
                    half gas = saturate(_Trait.x) * step(1.5, _Trait.x + hard * 2 + _Kind.w), a = smoothstep(.02, .42, long_.x) * long_.z * lerp(.72, .90, max(gas, hard)); half3 c = hard > .5 && _Trait.z < .1 ? lerp(_Edge.rgb * .40, _Edge.rgb * 1.10, long_.y) + _Core.rgb * long_.w * .10 : lerp(_Edge.rgb * .80, _Core.rgb * 1.08, long_.y) + _Core.rgb * long_.w * .25;
                    sum = lerp(sum, half4(c * a, a), k); glow *= 1 - .75 * k; glow += _Core.rgb * (long_.w * .35 + long_.y * long_.y * .30) * long_.z * k * (1 - .8 * hard);
                }
                half beat = .92 + .08 * sin(t * 3.1 + _Seed); near = lerp(near, length(i.e * float2(.62, 1.5)), k); glow += lerp(_Edge.rgb, _Core.rgb, .25) * (exp(-near * near * 1.5) * (hard ? .22 : .20) + exp(-near * 1.9) * .16) * beat; glow *= smoothstep(2.5, 1.6, near);
                half left = _Gone > 0 ? smoothstep(0, .16, N(q * .22 + _Seed) * .32 + .5 + (1 - near * .4) * .5 - _Gone * 1.55) * saturate((1 - _Gone) * 4) : 1; return half4((Finish(sum.rgb / max(sum.a, .001)) * sum.a + Finish(glow) * (1 - sum.a * .75)) * left, sum.a * left);
            }
            ENDHLSL
        }
    }
}
