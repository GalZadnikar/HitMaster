// Low-poly things of a map hazard with their light painted into the colours, like the trees around the arenas, plus the ink
// line the heroes have. The pieces of one mesh come out of the ground one after the other (_Rise), roots close around a hero
// (_Squeeze). uv = order of the piece and height in it, uv2 = where the piece stands. Alpha under 1 = that part glows.
Shader "HitMaster/Hazard Prop" {
    Properties {
        _Rise ("Out of the ground", Range(0,1)) = 1
        _Squeeze ("Closed (roots)", Range(0,1)) = 0
        _Sway ("Moves in the wind", Range(0,.3)) = 0
        _Flash ("Hit", Range(0,1)) = 0
        _Ink ("Outline", Color) = (.065,.05,.16,1)
        _Width ("Outline in metres", Range(0,.08)) = .026
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Ink;
            float _Rise, _Squeeze, _Sway, _Flash, _Width;
        CBUFFER_END
        float3 Grow(float3 p, float2 piece, float2 foot) {
            float k = saturate(_Rise * 1.6 - piece.x * .6), back = k - 1;
            float size = max(.0001, 1 + 2.5 * back * back * back + 1.5 * back * back);    // past its size, then back
            float3 root = float3(foot.x, 0, foot.y);
            p = root + (p - root) * size;
            float high = piece.y * piece.y;
            p.xz *= 1 - .34 * _Squeeze * piece.y;
            float t = _Time.y * 2.1 + piece.x * 23;
            p.xz += float2(sin(t), cos(t * .83)) * _Sway * high;
            return p;
        }
        ENDHLSL
        Pass {
            Name "Ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex InkVert
            #pragma fragment InkFrag
            float4 InkVert(float3 p:POSITION, float3 normal:NORMAL, float2 piece:TEXCOORD0, float2 foot:TEXCOORD1):SV_POSITION {
                float3 n = TransformObjectToWorldNormal(normal);
                float3 view = TransformWorldToView(TransformObjectToWorld(Grow(p, piece, foot)));
                float height = 2 * max(.05, -view.z) / max(.01, abs(UNITY_MATRIX_P._m11));
                float width = clamp(_Width, height * .0018, height * .0042) * saturate(_Rise * 4);
                float2 side = mul((float3x3)UNITY_MATRIX_V, n).xy;
                float len = max(length(side), .0001);
                view.xy += side / len * saturate(len * 3) * width;
                view.z -= width * .9;
                return TransformWViewToHClip(view);
            }
            half4 InkFrag():SV_Target { return _Ink; }
            ENDHLSL
        }
        Pass {
            Name "Paint"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; };
            Varyings Vert(float3 p:POSITION, half4 color:COLOR, float2 piece:TEXCOORD0, float2 foot:TEXCOORD1) {
                Varyings o;
                o.positionCS = TransformObjectToHClip(Grow(p, piece, foot));
                half3 paint = SRGBToLinear(color.rgb);
                paint *= 1 + (1 - color.a) * (.55 + .4 * sin(_Time.y * 4.6 + piece.x * 19));
                o.color = half4(lerp(paint, half3(1, 1, 1), _Flash), 1);
                return o;
            }
            half4 Frag(Varyings i):SV_Target { return i.color; }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
