// What lies around the base of the Arena mode: a dark hall with rings of light that run outwards. One large flat mesh, nothing else.
Shader "HitMaster/Arena Ground"
{
    Properties
    {
        _Near ("Close to the stage", Color) = (0.16,0.13,0.42,1)
        _Far ("Far away", Color) = (0.035,0.045,0.16,1)
        _Light ("Rings and beams", Color) = (0.40,0.50,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Near, _Far, _Light;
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
                float r = length(i.p), t = _Time.y, turn = atan2(i.p.y, i.p.x);
                float px = max(fwidth(r), .01);
                half3 col = lerp(_Near.rgb, _Far.rgb, smoothstep(8.5, 24, r));
                // beams of light, slowly turning
                float beam = smoothstep(.55, 1, sin(turn * 9 + t * .10)) * smoothstep(26, 10, r);
                col += _Light.rgb * beam * .10;
                // steps of the hall
                float step_ = frac((r - 10) / 2.1);
                col *= .86 + .14 * smoothstep(.0, .06, min(step_, 1 - step_));
                // rings that run away from the stage
                float run = frac(r / 7.5 - t * .16);
                col += _Light.rgb * .32 * exp(-run * 9) * smoothstep(24, 11, r);
                float edge = 1 - smoothstep(.05, .05 + px * 1.5, abs(r - 9.95));
                col += _Light.rgb * edge * .8;
                return half4(col, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
