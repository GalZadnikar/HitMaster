// The ring around a chained hero (Arena mode): it fills once around while he grows.
Shader "HitMaster/Arena Charge"
{
    Properties
    {
        _Tint ("Colour", Color) = (1,0.72,0.18,1)
        _Fill ("How far it is", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Fill;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                o.p = p.xz;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.p), px = max(fwidth(r), .005);
                float turn = frac(atan2(i.p.x, i.p.y) / TWO_PI + 1);
                float band = 1 - smoothstep(.17, .17 + px, abs(r - 2.05));
                float line_ = 1 - smoothstep(.03, .03 + px, abs(abs(r - 2.05) - .20));
                float full = step(turn, _Fill);
                float tip = exp(-abs(turn - _Fill) * 60) * step(turn, _Fill + .02);
                half3 col = lerp(half3(.05, .06, .16), _Tint.rgb, full) + tip * .8;
                half alpha = saturate(band * lerp(.55, .95, full) + line_ * .85);
                col = lerp(col, _Tint.rgb * .75 + .25, line_);
                float glow = smoothstep(2.0, .4, r) * _Fill * .28;
                alpha = max(alpha, glow * (1 - band));
                col = lerp(_Tint.rgb, col, saturate(band + line_));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
