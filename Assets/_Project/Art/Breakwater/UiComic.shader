// The picture behind a hero on a card, like in a comic: light in the middle, dots that grow towards the edge, streaks of light.
// One colour (the graphic's own) makes all of it. Used by HeroBackdrop; also works inside masks and scroll lists.
Shader "HitMaster/UI Comic" {
    Properties {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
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
            float4 _ClipRect;
            struct Input { float4 p:POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float3 uv:TEXCOORD0; float2 local:TEXCOORD1; half3 deep:TEXCOORD2; };
            Varyings Vert(Input v) {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.p.xyz);
                o.local = v.p.xy;
                // all mixing happens on the square root of the light, close to how a painter's colours mix
                o.color = half4(sqrt(max(v.color.rgb, 0)), v.color.a);
                o.deep = o.color.rgb * half3(.74, .60, .84);
                o.uv = v.uv.xyz;
                return o;
            }
            half4 Frag(Varyings i):SV_Target {
                // uv: -1..1 along the shorter side, the middle of the picture is 0; z = distance between two dots
                float2 q = i.uv.xy;
                float r = length(q), px = max(fwidth(q.x), .0005);
                half3 col = lerp(i.color.rgb, 1, r < .75 ? lerp(.55, .12, r / .75) : .12 * saturate((1.55 - r) / .8));
                col = lerp(col, i.deep, saturate((r - 1.55) / .95));
                // dots on a turned grid, each a little larger than its neighbour further in
                float2 cell = frac(float2(q.x + q.y, q.x - q.y) * .7071 / i.uv.z) - .5;
                float big = .48 * saturate((r - .62) / 1.55);
                half spot = saturate((big - length(cell)) * i.uv.z / px + .5) * step(.03, big);
                col = lerp(col, i.deep, spot * .62);
                // 26 streaks, each with its own place, width and beginning
                float turn = atan2(q.y, q.x) * (26 / 6.2831853) + 26.0, n = floor(turn);
                float3 own = frac(sin(fmod(n, 26.0) * float3(12.9898, 78.233, 37.719) + 1.7) * float3(437.5453, 291.731, 613.17));
                float reach = r - lerp(.88, 1.24, own.z);
                float wide = reach * lerp(.016, .058, own.y), off = abs(turn - n - .5 - (own.x - .5) * .5) * r * (6.2831853 / 26);
                half streak = saturate((wide - off) / px + .5) * step(0, reach);
                col = lerp(col, 1, streak * .5);
                half alpha = i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                float2 inside = step(_ClipRect.xy, i.local) * step(i.local, _ClipRect.zw);
                alpha *= inside.x * inside.y;
                #endif
                return half4(col * col, alpha);
            }
            ENDHLSL
        }
    }
}
