// The animated background of the legendary hero's cards: a turning galaxy with golden rays and twinkling stars.
// Used by HeroBackdrop in the interface (works inside masks and scroll lists).
Shader "HitMaster/UI Cosmic" {
    Properties {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Night ("Night", Color) = (.1,.03,.27,1)
        _Violet ("Violet", Color) = (.45,.12,.92,1)
        _Pink ("Pink", Color) = (1,.24,.66,1)
        _Gold ("Gold", Color) = (1,.72,.16,1)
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
            half4 _Night, _Violet, _Pink, _Gold;
            float4 _ClipRect;
            struct Input { float4 p:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            Varyings Vert(Input v) {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.p.xyz);
                o.local = v.p.xy;
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Cut(float edge, float v) { float w = max(fwidth(v), .0008); return smoothstep(edge - w, edge + w, v); }
            float Stars(float2 p, float t) {
                float2 cell = floor(p), f = frac(p) - .5;
                float seed = Hash(cell + 3.7);
                float size = lerp(.12, .38, Hash(cell + 5.3));
                f -= (float2(Hash(cell), Hash(cell + 9.1)) - .5) * (1 - 2 * size);
                size *= .6 + .4 * sin(t * (1.2 + seed * 3) + seed * 40);
                return step(.45, seed) * Cut(0, size * size * .14 - abs(f.x) * abs(f.y)) * step(max(abs(f.x), abs(f.y)), size);
            }
            half4 Frag(Varyings i):SV_Target {
                // uv: -1..1 along the shorter side, the middle of the picture is 0
                float t = _Time.y;
                float2 q = i.uv;
                float r = length(q), a = atan2(q.y, q.x);
                half3 col = lerp(_Violet.rgb, _Night.rgb, smoothstep(.25, 1.35, r));
                float arms = sin(a * 2 + log(max(r, .05)) * 3.6 + t * .7);
                col = lerp(col, _Pink.rgb, smoothstep(-.1, .9, arms) * smoothstep(1.35, .3, r) * .85);
                float ray = Cut(0, sin(a * 10 - t * .35));
                col = lerp(col, _Gold.rgb, ray * smoothstep(1.55, .1, r) * .5);
                col = lerp(col, lerp(_Gold.rgb, 1, .35), smoothstep(.72, .0, r) * .85);
                col += Stars(q * 4.2 + float2(0, -t * .05), t) * smoothstep(.35, .75, r);
                col += Stars(q * 7.7 + float2(3, -t * .08), t * 1.4) * .7 * smoothstep(.4, .8, r);
                half alpha = i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                float2 inside = step(_ClipRect.xy, i.local) * step(i.local, _ClipRect.zw);
                alpha *= inside.x * inside.y;
                #endif
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
