// The spell a hero holds: a solid cartoon orb with an ink edge, drawn on one quad that always faces the camera.
// _Kind 0 = molten ball with flames, 1 = ice ball, 2 = arcane ball, 3 = black hole with a ring of light. Solid on purpose: it has to read against
// sand, snow and water, on the menu close-up as well as from the match camera.
Shader "HitMaster/Hand Spell" {
    Properties {
        [Enum(Fire,0,Ice,1,Arcane,2,Void,3)] _Kind ("Kind", Float) = 0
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

            #include "SpellFire.hlsl"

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

            half4 Hole(float2 q, float t) {
                const float R = .5;
                float d = length(q);
                // the ring of light: a flat disc seen from the side, tilted, turning
                float s, k;
                sincos(.42 + .1 * sin(t * .9), s, k);
                float2 e = float2(q.x * k + q.y * s, -q.x * s + q.y * k);
                float front = e.y;
                e.y *= 2.75;
                float er = length(e), ea = atan2(e.y, e.x);
                float streaks = sin(ea * 5 + er * 10 - t * 7) * .5 + .5;
                half3 light = lerp(_Main.rgb, _Bright.rgb, Cut(.5, streaks * .55 + (1.02 - er) * .95));
                light = lerp(light, _Hot.rgb, Cut(.8, streaks * .35 + (1.06 - er) * 1.35));
                light = lerp(light, _Deep.rgb, Cut(.89, er));
                float ink = Cut(.52, er) * (1 - Cut(.99, er));
                light = lerp(_Ink.rgb, light, Cut(.565, er) * (1 - Cut(.945, er)));
                half4 col = half4(light, 1) * ink * step(0, front);
                // the ball: nothing at all, with a burning edge
                half3 ball = lerp(half3(.008, 0, .02), _Hot.rgb, Cut(R * .84, d));
                ball = lerp(ball, _Bright.rgb, Cut(R * .9, d));
                ball = lerp(ball, _Ink.rgb, Cut(R * .97, d));
                float solid = 1 - Cut(R * 1.05, d);
                col = lerp(col, half4(ball, 1), solid);
                col = lerp(col, half4(light, 1), ink * step(front, 0));
                float glow = saturate(1 - (d - R * .8) / .5);
                col.rgb += _Main.rgb * glow * glow * _Glow * (1 - col.a);
                return col;
            }

            half4 Frag(Varyings i):SV_Target {
                float t = _Time.y * _Speed;
                if (_Kind > 2.5) return Hole(i.q, t);
                return _Kind < .5 ? Fire(i.q, t) : Orb(i.q, t, _Kind > 1.5);
            }
            ENDHLSL
        }
    }
}
