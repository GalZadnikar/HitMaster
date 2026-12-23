// Flying through a warp gate, in the interface: streaks of light that rush past, rings, a bright middle. Used by UiWarp (works
// inside masks). uv: x, y = the pattern's own units from the middle, z = how far it is open, w = strength.
Shader "HitMaster/UI Warp" {
    Properties {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Night ("Far out", Color) = (.09,.03,.30,1)
        _Violet ("Violet", Color) = (.46,.16,.98,1)
        _Pink ("Pink", Color) = (1,.30,.86,1)
        _Cyan ("Cyan", Color) = (.25,.88,1,1)
        _Speed ("Speed", Float) = 1
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Night, _Violet, _Pink, _Cyan;
            float _Speed;
            float4 _ClipRect;
            struct Input { float4 p:POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            Varyings Vert(Input v) {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.p.xyz);
                o.local = v.p.xy;
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            float Hash(float n) { return frac(sin(n * 91.345) * 47453.5453); }
            // one layer of streaks: every slice of the circle has its own speed, length and colour
            half3 Rush(float a, float r, float slices, float t, float seed) {
                float x = a * slices, id = floor(x), f = abs(frac(x) - .5) * 2;
                float h = Hash(id + seed), z = log(max(r, .02)) * .62 - t * (.42 + .5 * h) + h * 9;
                float s = frac(z), long_ = lerp(.18, .5, Hash(id * 1.7 + seed));
                float streak = smoothstep(1 - long_, .96, s) * smoothstep(1, .955, s) * step(.42, Hash(id * 3.1 + seed + floor(z)));
                float thin = smoothstep(.85, .1, f);
                return lerp(lerp(_Pink.rgb, _Violet.rgb, h), _Cyan.rgb, step(.62, Hash(id * 2.3 + seed))) * streak * thin;
            }
            half4 Frag(Varyings i):SV_Target {
                float t = _Time.y * _Speed;
                float2 q = i.uv.xy;
                float r = length(q), a = atan2(q.y, q.x) / 6.2831853 + .5, strong = i.uv.w;
                half3 col = lerp(_Violet.rgb * .82, _Night.rgb, smoothstep(.1, 2.0, r));
                float rings = sin(log(max(r, .03)) * 5.2 - t * 2.6);
                col += _Violet.rgb * smoothstep(.55, 1, rings) * .22 * strong;
                float out_ = smoothstep(.12, .75, r);
                col += Rush(a, r, 26, t, 3) * out_ * strong;
                col += Rush(a, r, 47, t * 1.35, 17) * out_ * .7 * strong;
                col = lerp(col, lerp(_Pink.rgb, 1, .45), exp(-r * r * 5.5) * strong);
                half alpha = i.color.a;
                // the hole it opens with, and its burning edge
                float edge = i.uv.z - r - .06 * sin(a * 56.5 + t * 7);
                alpha *= smoothstep(-.02, .03, edge);
                col = lerp(lerp(_Cyan.rgb, 1, .6), col, smoothstep(.0, .24, edge));
                #ifdef UNITY_UI_CLIP_RECT
                float2 inside = step(_ClipRect.xy, i.local) * step(i.local, _ClipRect.zw);
                alpha *= inside.x * inside.y;
                #endif
                return half4(col * i.color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
