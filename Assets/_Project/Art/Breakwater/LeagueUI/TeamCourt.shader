// The wide courts of a 2v2: a painted floor (15.6 x 12 m) inside a rim in the team's colour. The rim is the one of the duel's island of the
// same stage: painted wood on the beach, plates on ice and lava stone, logs in the forest (see Sand, ElementCourt, WildCourt).
Shader "HitMaster/Team Court"
{
    Properties
    {
        [MainTexture] _BaseMap ("Floor", 2D) = "gray" {}
        _Team ("Rail", Color) = (.1,.55,1,1)
        _Stage ("Stage", Float) = 0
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
                half4 _Team;
                float _Stage;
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

            // the beach: painted planks with a light stripe, a white line inside
            half3 Beach(half3 paint, float2 p, float d, float s, float aa)
            {
                half3 col = paint * lerp(half3(.715,.615,.612), half3(.864,.802,.746), smoothstep(.67,3.6,d));
                float piece = frac(s), ends = min(piece,1-piece)*1.545;         // metres to the next joint
                float luck = frac(sin(floor(s)*12.9898)*43758.55);
                half3 rail = _Team.rgb*.92;
                rail = lerp(rail, saturate(_Team.rgb*1.12+half3(.16,.20,.14)), smoothstep(.13-aa,.13+aa,d)*(1-smoothstep(.28-aa,.28+aa,d)));
                rail = lerp(rail, half3(.90,.92,.86), .85*step(.62,luck)*smoothstep(.13-aa,.13+aa,d)*(1-smoothstep(.28-aa,.28+aa,d))*smoothstep(.16,.18,ends));
                half3 ink = _Team.rgb*.26+half3(0,.01,.03);
                rail = lerp(ink, rail, smoothstep(.035-aa*.5,.035+aa,ends)*smoothstep(.045-aa,.045+aa,d)*(1-smoothstep(.45-aa,.45+aa,d)));
                return lerp(rail, col, smoothstep(.5-aa,.5+aa,d));
            }

            // ice and lava stone: steel plates, light running along their edge
            half3 Plates(half3 paint, float2 p, float d, float s, float aa, half ice, float x)
            {
                half3 accent = lerp(half3(1,.39,.09), half3(.52,.98,1), ice);
                half3 tint = lerp(half3(1.34,1.14,1.34), half3(.84,.89,.99), ice);
                half3 edge = lerp(half3(.49,.36,.63), half3(.27,.53,.85), ice);
                half3 col = paint * lerp(edge, tint, smoothstep(.55,3.8,d));
                half fissure = smoothstep(.10,.36,paint.r-paint.b)*(1-ice);
                col += accent*fissure*(.65+.14*sin(_Time.y*1.6+x));
                float r = length(p);
                float ring = min(abs(r-2.44), abs(r-2.58));
                col *= 1-.17*(1-smoothstep(.014,.014+aa,ring));
                col += accent*.21*(1-smoothstep(.012,.012+aa,abs(d-.82)));
                float panel = abs(frac(s*1.25)-.5);
                half3 rail = _Team.rgb*(.44+.55*smoothstep(.03,.15,d));
                rail += .36*(1-smoothstep(.012,.012+aa,abs(d-.34)));
                rail *= 1-.73*smoothstep(.437,.485,panel);
                rail += .53*(1-smoothstep(.02,.02+aa,abs(d-.12)))*(1-smoothstep(.19,.26,panel));
                rail *= 1-.74*smoothstep(.37,.445,d);
                return lerp(rail, col, smoothstep(.485-aa,.485+aa,d));
            }

            // the forest: a ring of logs, light on top, pale where they are cut
            half3 Logs(half3 paint, float d, float s, float aa)
            {
                half3 col = paint * lerp(half3(.50,.62,.66), 1, smoothstep(.45,2.6,d));
                float along = frac(s), ends = min(along,1-along);
                half bulge = saturate(1-abs(d-.25)/.25);
                half3 rail = _Team.rgb*(.34+.78*bulge);
                rail += .30*(1-smoothstep(.02,.02+aa,abs(d-.30)))*smoothstep(.05,.12,ends);
                rail *= 1-.16*step(.5,frac(s*5+d*1.3));
                rail = lerp(half3(.60,.40,.20)*(.55+.6*bulge), rail, smoothstep(.040,.052,ends));
                rail *= smoothstep(.0,.016,ends)*.8+.2;
                rail *= .35+.65*smoothstep(.0,.05,d);
                col *= 1-.55*(1-smoothstep(.5,.66,d));
                return lerp(rail, col, smoothstep(.5-aa,.5+aa,d));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                float2 p = (i.uv-.5)*float2(15.6,12), corner = abs(p)-float2(6.25,4.45);
                float d = 1.55-length(max(corner,0))-min(max(corner.x,corner.y),0);     // metres from the outer edge
                float aa = max(.008, fwidth(d)*.55);
                half3 col = _Stage > 2.5 ? Logs(paint,d,i.rim.y,aa) : _Stage < .5 ? Beach(paint,p,d,i.rim.y,aa)
                    : Plates(paint,p,d,i.rim.y,aa,_Stage < 1.5 ? 1 : 0,i.world.x);
                half light = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                return half4(col*lerp(half3(.46,.50,.67),1,light),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
