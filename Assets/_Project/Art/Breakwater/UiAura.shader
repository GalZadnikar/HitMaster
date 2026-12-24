// Flames that stand all around a round button (a RawImage without a texture, larger than the button).
Shader "HitMaster/UI Aura" {
    Properties {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Ink ("Edge", Color) = (.20,.02,.36,1)
        _Outer ("Outer flame", Color) = (.62,.16,.98,1)
        _Main ("Flame", Color) = (1,.36,.85,1)
        _Hot ("Hottest", Color) = (1,.93,.6,1)
        _Inner ("Where the button ends", Range(0,1)) = .56
        _High ("How high the flames are", Range(0,1)) = .36
        _Clock ("Time", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            half4 _Ink, _Outer, _Main, _Hot;
            float _Inner, _High, _Clock;
            struct Input { float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 q:TEXCOORD0; };
            Varyings Vert(Input v) {
                Varyings o;
                o.positionCS = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.q = v.uv * 2 - 1;
                return o;
            }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            // 'n' pointed tongues around the circle: every one has its own size and beat, and sways
            float Tongues(float turn, float h, float n, float t, float seed) {
                float x = turn * n + min(h, .8) * .4 * sin(t * 5 - h * 3.2 + turn * 12.566), best = 0;
                for (int k = -1; k <= 1; k++) {
                    float cell = floor(x) + k, r = Hash(float2(fmod(cell + n * 4, n) + 1.7, seed));
                    float tall = (.62 + .38 * r) * (.76 + .24 * sin(t * (6 + 4 * r) + r * 40));
                    float side = saturate(1 - abs(x - cell - .5 - (r - .5) * .35) / .86);
                    best = max(best, tall * side * (.55 + .45 * side));
                }
                return best;
            }
            float Cut(float edge, float v) { float w = max(fwidth(v), .003); return smoothstep(edge - w, edge + w, v); }
            half4 Frag(Varyings i):SV_Target {
                float d = length(i.q), turn = atan2(i.q.y, i.q.x) / 6.2831853 + .5, t = _Clock;
                float h = (d - _Inner) / max(.01, _High);
                float up = saturate(.5 + .5 * i.q.y / max(.2, d));    // they stand higher at the top
                float n = max(Tongues(turn, h, 11, t, 3.1), Tongues(frac(turn + .045), h, 9, t * 1.15 + 5, 8.7) * .92);
                float f = n * (.74 + .5 * up) + .05 - h;
                half4 col = half4(_Ink.rgb, 1) * Cut(0, f);
                col.rgb = lerp(col.rgb, _Outer.rgb, Cut(.055, f));
                col.rgb = lerp(col.rgb, _Main.rgb, Cut(.2, f));
                col.rgb = lerp(col.rgb, _Hot.rgb, Cut(.42, f));
                float glow = saturate(1 - (d - _Inner) / (1 - _Inner));
                col.rgb += _Main.rgb * glow * glow * .34 * (1 - col.a);
                return half4(col.rgb * i.color.rgb, col.a) * i.color.a;
            }
            ENDHLSL
        }
    }
}
