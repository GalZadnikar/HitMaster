// The living sky behind a legendary hero, on every card and wherever HeroBackdrop shows him: a galaxy that turns, clouds of
// light, rings that run outwards, stars that twinkle, a shooting star now and then and gold dust that rises. Works inside masks and scroll lists.
Shader "HitMaster/UI Cosmic" {
    Properties {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        [NoScaleOffset] _Clouds ("Clouds (two different ones in red and green, tileable)", 2D) = "gray" {}
        _Night ("Night", Color) = (.1,.03,.27,1)
        _Violet ("Light in the middle", Color) = (.62,.30,1,1)
        _Pink ("Clouds, warm", Color) = (1,.24,.80,1)
        _Blue ("Clouds, cold", Color) = (.18,.50,1,1)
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
            #include "CardSky.hlsl"
            TEXTURE2D(_Clouds);
            SAMPLER(sampler_Clouds);
            half4 _Night, _Violet, _Pink, _Blue;
            float4 _ClipRect;
            struct Input { float4 p:POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            Varyings Vert(Input v) {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.p.xyz);
                o.local = v.p.xy;
                o.color = v.color;
                o.uv = v.uv.xy;
                return o;
            }
            half4 Frag(Varyings i):SV_Target {
                // uv: -1..1 along the shorter side, the middle of the picture is 0
                half3 col = CardSky(i.uv, _Time.y, 1, _Night.rgb, _Violet.rgb, _Pink.rgb, _Blue.rgb, TEXTURE2D_ARGS(_Clouds, sampler_Clouds));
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
