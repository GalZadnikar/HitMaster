// The stage behind the hero in the main menu: a wall and a floor that share one light, so there is no visible corner.
// _Floor 0 = wall (gradient, light rays, faint icons), 1 = floor (spot light, rings, the hero's real shadow).
Shader "HitMaster/Menu Stage" {
    Properties {
        [Toggle] _Floor ("Floor", Float) = 0
        [NoScaleOffset] _IconA ("Pattern icon A (alpha)", 2D) = "black" {}
        [NoScaleOffset] _IconB ("Pattern icon B (alpha)", 2D) = "black" {}
        _Top ("Top", Color) = (.07,.12,.45,1)
        _Mid ("Middle", Color) = (.08,.35,.85,1)
        _Low ("Horizon", Color) = (.12,.75,.92,1)
        _Near ("Floor in front", Color) = (.05,.12,.42,1)
        _Tint ("Spot light (hero colour)", Color) = (1,.6,.2,1)
        _Hero ("Hero position", Vector) = (0,0,-5.9,0)
        _Pattern ("Pattern strength", Range(0,.3)) = .07
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_IconA); SAMPLER(sampler_IconA);
            TEXTURE2D(_IconB); SAMPLER(sampler_IconB);
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Mid, _Low, _Near, _Tint;
                float4 _Hero;
                float _Floor, _Pattern;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; };

            Varyings Vert(float3 p:POSITION) {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.world);
                return o;
            }

            half4 Frag(Varyings i):SV_Target {
                float t = _Time.y;
                half3 col;
                if (_Floor < .5) {
                    float2 p = i.world.xy - _Hero.xy;
                    col = lerp(_Low.rgb, _Mid.rgb, smoothstep(0, 2.4, p.y));
                    col = lerp(col, _Top.rgb, smoothstep(1.7, 5.6, p.y));
                    float2 d = p - float2(0, .9);
                    float r = length(d);
                    float ray = sin(atan2(d.y, d.x) * 9 + t * .1);
                    col += smoothstep(-.12, .12, ray) * .055 * smoothstep(.4, 2.2, r) * (1 - smoothstep(3.6, 6.5, r));
                    col = lerp(col, _Tint.rgb, .72 * exp(-r * r * .34) * smoothstep(0, 1.3, p.y));
                    // icons drifting up in staggered rows
                    float2 uv = p * 1.55 + float2(0, -t * .06);
                    float row = floor(uv.y);
                    uv.x += fmod(abs(row), 2) * .5;
                    float2 cell = float2(floor(uv.x), row);
                    float2 f = (frac(uv) - .5) * 1.75;
                    float turn = (fmod(abs(cell.x + row), 2) < .5 ? -.3 : .3), s, c;
                    sincos(turn, s, c);
                    f = float2(f.x * c - f.y * s, f.x * s + f.y * c) + .5;
                    half a = fmod(abs(cell.x + row * 2), 2) < .5
                        ? SAMPLE_TEXTURE2D_LOD(_IconA, sampler_IconA, saturate(f), 0).a
                        : SAMPLE_TEXTURE2D_LOD(_IconB, sampler_IconB, saturate(f), 0).a;
                    a *= all(f > 0) && all(f < 1);
                    col += a * _Pattern * smoothstep(1.0, 2.6, r);
                } else {
                    float2 p = i.world.xz - _Hero.xz;
                    float r = length(p);
                    col = lerp(_Near.rgb, _Low.rgb, smoothstep(-3.4, 3.2, p.y));
                    col = lerp(col, _Tint.rgb, .3 * exp(-r * r * .5));
                    float w = fwidth(r) * 1.2;
                    float rings = smoothstep(1.62 - w, 1.62, r) * (1 - smoothstep(1.7, 1.7 + w, r))
                                + smoothstep(2.35 - w, 2.35, r) * (1 - smoothstep(2.39, 2.39 + w, r)) * .6;
                    col += rings * .16 + (1 - smoothstep(1.62 - w, 1.62, r)) * .05;
                    half shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                    col *= lerp(half3(.42,.46,.66), 1, shadow);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
