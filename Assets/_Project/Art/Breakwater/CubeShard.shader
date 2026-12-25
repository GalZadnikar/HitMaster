// The pieces of a power cube that breaks (VFX_Cube_Break): flat splinters of glass in the colour of their particles, with an outline.
Shader "HitMaster/Cube Shard" {
    Properties {
        _Ink ("Outline", Color) = (.066,.05,.16,1)
        _Width ("Outline in metres", Range(0,.08)) = .03
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Ink;
            float _Width;
        CBUFFER_END
        ENDHLSL
        Pass {
            Name "Ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex InkVert
            #pragma fragment InkFrag
            float4 InkVert(float3 p:POSITION, float3 normal:NORMAL):SV_POSITION {
                float3 n = TransformObjectToWorldNormal(normal);
                float3 view = TransformWorldToView(TransformObjectToWorld(p));
                float height = 2 * max(.05, -view.z) / max(.01, abs(UNITY_MATRIX_P._m11));
                float2 side = mul((float3x3)UNITY_MATRIX_V, n).xy;
                view.xy += side / max(length(side), .0001) * clamp(_Width, height * .0015, height * .0034);
                view.z -= _Width * .9;
                return TransformWViewToHClip(view);
            }
            half4 InkFrag():SV_Target { return _Ink; }
            ENDHLSL
        }
        Pass {
            Name "Glass"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; half3 color:TEXCOORD1; };
            Varyings Vert(float3 p:POSITION, half4 color:COLOR) {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.world);
                o.color = color.rgb;
                return o;
            }
            half4 Frag(Varyings i):SV_Target {
                // every facet one flat tone; mixed on the square root of the light like the cube
                float3 n = normalize(cross(ddx(i.world), ddy(i.world)));
                n *= sign(dot(n, GetCameraPositionWS() - i.world));
                half light = dot(n, normalize(float3(-.35, .85, -.45)));
                half3 base = sqrt(saturate(i.color)), deep = base * lerp(base, 1, .25) * .92;
                half3 col = light > .72 ? lerp(base, 1, .62) : light > .25 ? base : deep;
                col *= col;
                return half4(col * .84 * (1 + 1.38 * col * col * col), 1);     // only ever seen in a match, see _Match in Power Cube
            }
            ENDHLSL
        }
    }
}
