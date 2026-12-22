// The spell a hero holds: a solid cartoon orb with an ink edge, drawn on one quad that always faces the camera.
// _Kind 0 = molten ball with flames, 1 = ice ball, 2 = arcane ball. Solid on purpose: it has to read against
// sand, snow and water, on the menu close-up as well as from the match camera.
Shader "HitMaster/Hand Spell" {
    Properties {
        [Enum(Fire,0,Ice,1,Arcane,2)] _Kind ("Kind", Float) = 0
        [NoScaleOffset] _Emblem ("Emblem (alpha)", 2D) = "black" {}
        _EmblemSize ("Emblem size", Range(.3,2)) = 1
        _Ink ("Ink edge", Color) = (.2,.03,.05,1)
        _Deep ("Shadow", Color) = (.85,.12,.03,1)
        _Main ("Main", Color) = (1,.42,.05,1)
        _Bright ("Bright", Color) = (1,.8,.15,1)
        _Hot ("Hottest", Color) = (1,.98,.8,1)
        _Glow ("Glow around it", Range(0,1)) = .4
        _Speed ("Speed", Range(0,3)) = 1
        [Toggle] _Align ("In flight: flames point away from the object's forward", Float) = 0
        _Long ("In flight: length of the flames", Range(1,3)) = 1
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Emblem);
            SAMPLER(sampler_Emblem);
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink, _Deep, _Main, _Bright, _Hot;
                float _Kind, _EmblemSize, _Glow, _Speed, _Align, _Long;
            CBUFFER_END

            struct Varyings { float4 positionCS:SV_POSITION; float2 q:TEXCOORD0; };

            Varyings Vert(float3 p:POSITION) {
                Varyings o;
                float size = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float3 view = TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
                o.q = p.xy * 2;
                if (_Align > .5) {
                    // the ball stays on the object; "up" of the picture points back along the path
                    o.q.y = (p.y + .5) * 2 * _Long - 1;
                    float2 back = -mul((float3x3)UNITY_MATRIX_V, float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22)).xy;
                    back = dot(back, back) > 1e-6 ? normalize(back) : float2(0, 1);
                    float2 c = o.q - (_Kind < .5 ? float2(0, -.42) : float2(0, 0));
                    view.xy += (float2(back.y, -back.x) * c.x + back * c.y) * size * .5;
                }
                else view.xy += p.xy * size;
                o.positionCS = TransformWViewToHClip(view);
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p) {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }
            float Fbm(float2 p) { return Noise(p) * .64 + Noise(p * 2.13 + 7.7) * .36; }
            // crisp cartoon step with one pixel of smoothing
            float Cut(float edge, float v) { float w = max(fwidth(v), .0005); return smoothstep(edge - w, edge + w, v); }

            half4 Fire(float2 q, float t) {
                const float2 c = float2(0, -.42);
                const float R = .43;
                float2 p = q - c;
                float L = _Align > .5 ? _Long : 1;
                float h = saturate(p.y / (1.3 * L));
                // the flames: wider than the ball, licking up in separate tongues
                float2 s = p;
                s.x += (Fbm(float2(p.x * 2.1 + 9, p.y * 1.6 - t * 2.1)) - .5) * 1.05 * h;
                float top = (.6 + .74 * Fbm(float2(s.x * 4.2 + 3, p.y * .7 - t * 1.35))) * L;
                float wide = R * 1.3 * pow(saturate(1 - h * .8), .8);
                float f = 1 - length(float2(s.x / wide, p.y > 0 ? p.y / top : p.y / (R * 1.24)));
                half4 col = half4(_Ink.rgb, 1) * Cut(0, f);
                col.rgb = lerp(col.rgb, _Deep.rgb, Cut(.085, f));
                col.rgb = lerp(col.rgb, _Main.rgb, Cut(.24, f));
                col.rgb = lerp(col.rgb, _Bright.rgb, Cut(.43, f));
                // the hot ball
                float2 b = p / R;
                float d = length(b);
                float z = sqrt(saturate(1 - d * d));
                float2 uv = b / (z + .75);
                float lava = Fbm(uv * 2.6 + float2(t * .28, -t * .55));
                half3 ball = lerp(_Deep.rgb, _Main.rgb, Cut(-.52, dot(b, float2(-.45, .8)) + (lava - .5) * .5));
                ball = lerp(ball, _Bright.rgb, Cut(.53, lava + z * .08));
                ball = lerp(ball, _Hot.rgb, Cut(.7, lava + z * .08));
                ball = lerp(ball, _Hot.rgb, Cut(-.17, -length((b - float2(-.36, .42)) * float2(1, 1.35))));
                col.rgb = lerp(col.rgb, lerp(_Ink.rgb, _Deep.rgb, .35), 1 - Cut(1.0, d));
                col.rgb = lerp(col.rgb, ball, 1 - Cut(.905, d));
                col.a = max(col.a, 1 - Cut(1.0, d));
                float glow = saturate(1 - length(p * float2(1, .8) - float2(0, .1)) / .95);
                col.rgb += _Main.rgb * glow * glow * _Glow * (1 - col.a);
                return col;
            }

            half4 Orb(float2 q, float t, bool arcane) {
                const float R = .7;
                float2 b = q / R;
                float d = length(b);
                float z = sqrt(saturate(1 - d * d));
                float2 uv = b / (z + .8);
                float light = dot(float3(b, z), normalize(float3(-.5, .75, .45)));
                float pattern;
                if (arcane) {
                    float a = atan2(b.y, b.x) + d * 3.1 - t * 1.6;
                    pattern = sin(a * 3) * .5 + .5;
                    pattern = pattern * smoothstep(.2, .55, d) + .15;
                }
                else pattern = Fbm(uv * 3.1 + float2(t * .22, t * .1));
                half3 ball = lerp(_Deep.rgb, _Main.rgb, Cut(-.12, light));
                ball = lerp(ball, lerp(_Main.rgb, _Bright.rgb, .6), Cut(.62, pattern) * .85);
                ball = lerp(ball, _Bright.rgb, Cut(.86, light) * .55);
                // emblem, with a small drop shadow so it stands off the ball
                float turn = arcane ? t * .8 : t * .45;
                float s, k;
                sincos(turn, s, k);
                float grow = _EmblemSize * (arcane ? 1 + .12 * sin(t * 4.2) : 1);
                float2 e = q / (R * 1.62 * grow);
                float2 shadow = e - float2(.035, -.045);
                e = float2(e.x * k - e.y * s, e.x * s + e.y * k) + .5;
                shadow = float2(shadow.x * k - shadow.y * s, shadow.x * s + shadow.y * k) + .5;
                float mark = SAMPLE_TEXTURE2D_LOD(_Emblem, sampler_Emblem, saturate(e), 0).a;
                float under = SAMPLE_TEXTURE2D_LOD(_Emblem, sampler_Emblem, saturate(shadow), 0).a;
                ball = lerp(ball, _Deep.rgb, smoothstep(.3, .55, under) * .75);
                ball = lerp(ball, _Hot.rgb, smoothstep(.22, .5, mark));
                // glass highlight
                ball = lerp(ball, _Hot.rgb, Cut(-.13, -length((b - float2(-.47, .56)) * float2(.8, 1.25))));
                half4 col = 0;
                col.a = 1 - Cut(1.0, d);
                col.rgb = lerp(_Ink.rgb, ball, 1 - Cut(.885, d)) * col.a;
                float glow = saturate(1 - (length(q) - R * .9) / .34);
                col.rgb += _Main.rgb * glow * glow * _Glow * (1 - col.a);
                return col;
            }

            half4 Frag(Varyings i):SV_Target {
                float t = _Time.y * _Speed;
                return _Kind < .5 ? Fire(i.q, t) : Orb(i.q, t, _Kind > 1.5);
            }
            ENDHLSL
        }
    }
}
