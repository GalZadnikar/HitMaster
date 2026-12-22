// The forest islands: a painted glade inside a ring of team coloured logs.
Shader "HitMaster/Wild Court"
{
    Properties
    {
        [MainTexture] _BaseMap ("Court", 2D) = "white" {}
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
                half3 col = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                // The second UV stores the distance from the rim in metres and the log's number around it.
                float d = i.rim.x;
                float aa = max(.008, fwidth(d)*.55);
                col *= lerp(half3(.50,.62,.66),1,smoothstep(.45,2.6,d));
                float along = frac(i.rim.y);
                float ends = min(along,1-along);
                // a round log: light on top, dark towards its sides, pale cut faces where two meet
                half round = saturate(1-abs(d-.25)/.25);
                half3 rail = _Rail.rgb*(.34+.78*round);
                rail += .30*(1-smoothstep(.02,.02+aa,abs(d-.30)))*smoothstep(.05,.12,ends);
                rail *= 1-.16*step(.5,frac(i.rim.y*5+d*1.3));
                rail = lerp(half3(.60,.40,.20)*(.55+.6*round),rail,smoothstep(.040,.052,ends));
                rail *= smoothstep(.0,.016,ends)*.8+.2;
                rail *= .35+.65*smoothstep(.0,.05,d);
                col *= 1-.55*(1-smoothstep(.5,.66,d));
                col = lerp(rail,col,smoothstep(.5-aa,.5+aa,d));
                half light = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                return half4(col * lerp(half3(.46,.52,.66),1,light),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
