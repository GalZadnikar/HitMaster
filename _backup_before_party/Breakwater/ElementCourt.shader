Shader "HitMaster/Element Court"
{
    Properties
    {
        [MainTexture] _BaseMap ("Court", 2D) = "white" {}
        _Ice ("Ice", Float) = 0
        _Rail ("Team rail", Color) = (0.1,0.6,1,1)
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Rail;
                half _Ice;
            CBUFFER_END
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float2 rim : TEXCOORD2;
            };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0, float2 rim : TEXCOORD1)
            {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(o.world);
                o.uv = uv;
                o.rim = rim;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                // The second UV stores inset distance in metres and the panel index around the rim.
                float d = i.rim.x;
                float aa = max(.008, fwidth(d)*.55);
                half3 accent = lerp(half3(1,.39,.09), half3(.52,.98,1), _Ice);
                half3 tint = lerp(half3(1.34,1.14,1.34),half3(.84,.89,.99),_Ice);
                half3 edge = lerp(half3(.49,.36,.63),half3(.27,.53,.85),_Ice);
                half3 floorColor = paint * lerp(edge,tint,smoothstep(.55,3.8,d));
                half fissure = smoothstep(.10,.36,paint.r-paint.b)*(1-_Ice);
                floorColor += accent*fissure*(.65+.14*sin(_Time.y*1.6+i.world.x));
                float r = length(i.uv-.5)*12;
                float ring = min(abs(r-2.24),abs(r-2.38));
                floorColor *= 1-.17*(1-smoothstep(.014,.014+aa,ring));
                floorColor += accent*.21*(1-smoothstep(.012,.012+aa,abs(d-.82)));
                float panel = abs(frac(i.rim.y)-.5);
                half3 rail = _Rail.rgb * (.44+.55*smoothstep(.03,.15,d));
                rail += .36*(1-smoothstep(.012,.012+aa,abs(d-.34)));
                rail *= 1-.73*smoothstep(.437,.485,panel);
                rail += .53*(1-smoothstep(.02,.02+aa,abs(d-.12)))*(1-smoothstep(.19,.26,panel));
                rail *= 1-.74*smoothstep(.37,.445,d);
                half3 col = lerp(rail,floorColor,smoothstep(.485-aa,.485+aa,d));
                half light = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                return half4(col * lerp(half3(.46,.48,.68),1,light),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
