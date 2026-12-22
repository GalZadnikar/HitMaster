// Blaze's burning ball on a UI picture (a RawImage without a texture): the same fire as in his hand, always moving.
Shader "HitMaster/UI Fire" {
    Properties {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Ink ("Ink edge", Color) = (.2,.03,.05,1)
        _Deep ("Shadow", Color) = (.85,.12,.03,1)
        _Main ("Main", Color) = (1,.42,.05,1)
        _Bright ("Bright", Color) = (1,.8,.15,1)
        _Hot ("Hottest", Color) = (1,.98,.8,1)
        _Glow ("Glow around it", Range(0,1)) = .4
        _Speed ("Speed", Range(0,3)) = 1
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
            half4 _Ink, _Deep, _Main, _Bright, _Hot;
            float _Glow, _Speed;
            static const float _Align = 0, _Long = 1;
            struct Input { float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 q:TEXCOORD0; };

            Varyings Vert(Input v) {
                Varyings o;
                o.positionCS = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.q = v.uv * 2 - 1;
                return o;
            }

            #include "SpellFire.hlsl"

            half4 Frag(Varyings i):SV_Target {
                half4 col = Fire(i.q, _Time.y * _Speed);
                col.rgb *= i.color.rgb;
                return col * i.color.a;
            }
            ENDHLSL
        }
    }
}
