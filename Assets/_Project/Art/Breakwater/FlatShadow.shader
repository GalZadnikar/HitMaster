// The shadow of a thing on flat ground, drawn by pressing its mesh flat along the sun's rays. For the boxes in the menu (BoxStage):
// their ground is a photo that cannot receive a real shadow. Every pixel is darkened only once (stencil).
Shader "HitMaster/Flat Shadow" {
    Properties {
        _Shade ("Shade", Color) = (.24,.13,.2,.36)
        _Ground ("Height of the ground", Float) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            Stencil { Ref 1 Comp NotEqual Pass Replace }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shade;
                float _Ground;
            CBUFFER_END
            float4 Vert(float3 p:POSITION):SV_POSITION {
                float3 world = TransformObjectToWorld(p), sun = GetMainLight().direction;
                world.xz -= sun.xz / max(sun.y, .1) * (world.y - _Ground);
                world.y = _Ground + .004;
                return TransformWorldToHClip(world);
            }
            half4 Frag():SV_Target { return _Shade; }
            ENDHLSL
        }
    }
}
