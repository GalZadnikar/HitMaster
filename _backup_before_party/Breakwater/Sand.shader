Shader "HitMaster/Sand" {
    Properties {
        [MainTexture] _BaseMap ("Court", 2D) = "white" {}
        _Sand ("Sand tint", Color) = (.864,.802,.746,1)
        _Edge ("Outer sand tint", Color) = (.715,.615,.612,1)
        _Border ("Paint tint", Color) = (.89,.865,.91,1)
        _Shade ("Cast shadow tint", Color) = (.55,.51,.72,1)
        [HideInInspector] _Cull ("Cull", Float) = 2
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass {
            Name "Court"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Sand, _Edge, _Border, _Shade;
            CBUFFER_END
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0) {
                Varyings o;
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target {
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                // The painted rim starts at 90% of the radius. Keep it independent of the sand.
                float2 offset = i.uv * 2 - 1;
                float r2 = dot(offset, offset);
                half3 tint = lerp(_Sand.rgb, _Edge.rgb, smoothstep(.16, .79, r2));
                tint = lerp(tint, _Border.rgb, smoothstep(.795, .82, r2));
                half light = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.positionWS));
                return half4(paint * tint * lerp(_Shade.rgb, 1, light), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
