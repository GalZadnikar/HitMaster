Shader "HitMaster/Cabana" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; };
 Varyings vert(float3 positionOS : POSITION, half4 color : COLOR) {
    Varyings o;
    o.positionCS = TransformObjectToHClip(positionOS);
    o.color = half4(SRGBToLinear(color.rgb),1);
    return o;
 }
 half4 frag(Varyings i) : SV_Target { return i.color; }
 ENDHLSL
 }
 }
}
