// A thin circle on the ground: where a lobbed shot lands, and the spot of a thrown trap. Put on a quad; the line keeps its width
// in the world however big the circle is, and its outside is exactly as far out as the shot reaches.
Shader "HitMaster/Ground Ring" {
    Properties {
        _BaseColor ("Color", Color) = (1,1,1,1)
        _Width ("Width of the line (at 1 m radius)", Float) = .09
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Width;
            CBUFFER_END
            struct V { float4 at:SV_POSITION; float3 p:TEXCOORD0; };
            V Vert(float3 p:POSITION, float2 uv:TEXCOORD0) {
                V o;
                o.at = TransformObjectToHClip(p);
                float4x4 m = GetObjectToWorldMatrix();
                o.p = float3(uv * 2 - 1, .5 * length(float3(m._m00, m._m10, m._m20))); // the quad is 1 wide: half its scale is the radius
                return o;
            }
            half4 Frag(V i):SV_Target {
                float inside = (1 - length(i.p.xy)) * i.p.z;                            // metres in from the outside
                float soft = max(fwidth(inside), .0001), width = _Width * (.7 + .3 * i.p.z);
                half a = saturate(inside / soft) * saturate((width - inside) / soft + 1);
                return half4(_BaseColor.rgb, _BaseColor.a * a);
            }
            ENDHLSL
        }
    }
}
