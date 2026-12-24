// Painted things of the Arena mode (walls, flags, chains, the training dummy): vertex colours with the light already in them, times a
// tint that can be set for each one. Where the vertex alpha is 0 the tint takes over completely (cloth of the flags).
Shader "HitMaster/Arena Prop"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Dye ("How much of the tint where alpha is 0", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Dye;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; half3 color : COLOR; };
            Varyings Vert(float3 p : POSITION, half4 color : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                half3 c = SRGBToLinear(color.rgb);
                half light = max(c.r, max(c.g, c.b));
                o.color = lerp(lerp(c * _Tint.rgb, light * _Tint.rgb * 1.25, _Dye), c * lerp(1, _Tint.rgb, 1 - _Dye), color.a);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(i.color, 1); }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
