// The poison gas of the Arena mode seen from above (BrawlGas): billowing clouds that cover everything outside of a free place in the middle.
// Two flat layers use it: a thick one on the ground, and a thin one above the heroes' feet, so they stand in it.
Shader "HitMaster/Poison Gas" {
    Properties {
        [NoScaleOffset] _Puffs ("Red height, green light, blue large clouds", 2D) = "gray" {}
        _Deep ("Between the clouds", Color) = (.05,.35,.28,1)
        _Main ("Clouds", Color) = (.2,.63,.27,1)
        _Light ("Their tops", Color) = (.6,.9,.28,1)
        _Rim ("Where it ends", Color) = (.92,1,.5,1)
        _Metres ("One picture covers (metres)", Float) = 7.5
        _Pace ("How fast it moves", Float) = .035
        _Thick ("How much it hides", Range(0,1)) = .9
        _Inset ("It ends this much further out (metres)", Float) = 0
        _Soft ("Width of its edge (metres)", Float) = .28
        _Zone ("Middle x z, half of the free place x z", Vector) = (0,0,6,7)
        _Show ("Fades in", Range(0,1)) = 1
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Puffs); SAMPLER(sampler_Puffs);
            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Main, _Light, _Rim, _Zone;
                float _Metres, _Pace, _Thick, _Inset, _Soft, _Show;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; float2 world:TEXCOORD0; };
            Varyings Vert(float3 p:POSITION) {
                Varyings o;
                float3 w = TransformObjectToWorld(p);
                o.world = w.xz;
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }
            half4 Frag(Varyings i):SV_Target {
                float2 at = i.world - _Zone.xy;
                // metres to the edge of the free place, positive in the gas
                float corner = max(0, min(2.2, min(_Zone.z, _Zone.w)));
                float2 q = abs(at) - (_Zone.zw - corner);
                float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - corner - _Inset;

                float2 uv = at / _Metres;
                float t = _Time.y * _Pace;
                half3 a = SAMPLE_TEXTURE2D(_Puffs, sampler_Puffs, uv + float2(.9, .35) * t).rgb;
                half3 b = SAMPLE_TEXTURE2D(_Puffs, sampler_Puffs, uv * .62 + float2(.41, .13) - float2(.45, .8) * t).rgb;

                float edge = d + (a.r * .7 + b.r * .3 - .55) * 1.2;
                half cover = smoothstep(0, _Soft, edge);
                // round clouds in large slow swells. Further out it gets darker, so the eye goes to the free place
                half s = a.g * .46 + b.g * .24 + b.b * .46 - smoothstep(1, 9, d) * .2;
                half3 c = lerp(_Deep.rgb, _Main.rgb, smoothstep(.26, .66, s));
                c = lerp(c, _Light.rgb, smoothstep(.68, .98, s));
                // light along the edge, so it is plain where it begins
                half rim = smoothstep(0, _Soft * .7, edge) * (1 - smoothstep(_Soft, _Soft + .5, edge));
                c = lerp(c, _Rim.rgb, rim * .8);
                return half4(c, cover * _Thick * lerp(.86, 1, smoothstep(0, 4, d)) * _Show);
            }
            ENDHLSL
        }
    }
}
