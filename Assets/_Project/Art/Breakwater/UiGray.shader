// A picture without its colours, like a good black and white photo: heroes the player does not have yet (HeroBackdrop.Grey, RarityFrame.Grey).
// Bright things stay bright and dark ones dark, and he gets darker towards his feet, so his face comes first. Works inside masks and scroll lists.
Shader "HitMaster/UI Gray" {
    Properties {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _Bright ("The brightest grey", Color) = (.95,.96,.98,1)
        _Dark ("The darkest grey", Color) = (.055,.063,.09,1)
        _Contrast ("Contrast", Range(.5,2)) = 1.34
        _Lift ("Brighter or darker altogether", Range(-.3,.3)) = .015
        _Feet ("Light at his feet", Range(0,1)) = .74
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
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            half4 _Bright, _Dark;
            half _Contrast, _Lift, _Feet;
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
            half4 Frag(Varyings i):SV_Target {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                // all of it on the square root of the light, close to how bright things look
                half3 e = sqrt(max(c.rgb, 0));
                // strong colours would all become the same dark grey: the brightest channel counts too
                half grey = lerp(dot(e, half3(.30, .56, .14)), max(e.r, max(e.g, e.b)), .25);
                grey = saturate((grey - .5) * _Contrast + .5 + _Lift) * lerp(_Feet, 1, smoothstep(.05, .62, i.uv.y));
                half3 col = lerp(sqrt(_Dark.rgb), sqrt(_Bright.rgb), grey);
                #ifdef UNITY_UI_CLIP_RECT
                float2 inside = step(_ClipRect.xy, i.local) * step(i.local, _ClipRect.zw);
                c.a *= inside.x * inside.y;
                #endif
                return half4(col * col, c.a);
            }
            ENDHLSL
        }
    }
}
