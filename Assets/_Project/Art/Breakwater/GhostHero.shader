// A hero of the Arena mode whose team is out already and who fights once more as a ghost (BrawlFight.ghosts, Fighter.ghost).
// Pale light in one colour, brighter along the edges, and it dissolves towards the feet in a fine pattern. Not see-through: a hero is made
// of many parts that lie in each other, and all of them would show. The eyes and the mouth keep their own colours, so everybody knows who it is.
Shader "HitMaster/Ghost Hero" {
    Properties {
        _Deep ("In the shade", Color) = (.25,.36,.80,1)
        _Main ("Body", Color) = (.52,.72,1,1)
        _Rim ("Edge", Color) = (.92,1,1,1)
        _Feet ("It is whole above (metres)", Float) = .95
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Main, _Rim;
                float _Feet;
            CBUFFER_END
            struct Attributes { float3 p:POSITION; float3 n:NORMAL; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; };
            Varyings Vert(Attributes i) {
                Varyings o;
                o.world = TransformObjectToWorld(i.p);
                o.positionCS = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(i.n);
                return o;
            }
            half4 Frag(Varyings i):SV_Target {
                // towards the feet there is less and less of him: a fine pattern of holes, and it wavers a little
                float2 px = fmod(floor(i.positionCS.xy), 4);
                static const float order[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                float hole = (order[(int)px.y * 4 + (int)px.x] + .5) / 16;
                float wave = sin(i.world.x * 7 + _Time.y * 3) * .05 + sin(i.world.z * 9 - _Time.y * 2.3) * .05;
                clip(smoothstep(0, 1, (i.world.y + wave) / max(.05, _Feet)) - hole + .02);

                half3 n = normalize(i.n);
                half3 v = normalize(GetWorldSpaceViewDir(i.world));
                half edge = 1 - saturate(dot(n, v));
                half light = saturate(n.y * .55 + .5);
                half3 c = lerp(_Deep.rgb, _Main.rgb, light);
                c = lerp(c, _Rim.rgb, saturate(edge * edge * 1.25));
                // a band of light glides up now and then
                half band = smoothstep(.86, 1, sin(i.world.y * 3.2 - _Time.y * 2.6));
                return half4(c + _Rim.rgb * band * .16, 1);
            }
            ENDHLSL
        }
    }
}
