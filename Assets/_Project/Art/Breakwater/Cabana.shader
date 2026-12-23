Shader "HitMaster/Cabana" {
 Properties {
 _Hero ("Takes the light of the heroes (scarves, cleavers)", Range(0,1)) = 0
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 CBUFFER_START(UnityPerMaterial)
    float _Hero;
 CBUFFER_END
 float _HeroLight; // global, see MenuStage
 struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; };
 Varyings vert(float3 positionOS : POSITION, half4 color : COLOR) {
    Varyings o;
    o.positionCS = TransformObjectToHClip(positionOS);
    o.color = half4(SRGBToLinear(color.rgb),1);
    return o;
 }
 half4 frag(Varyings i) : SV_Target { return half4(i.color.rgb*(1+_HeroLight*_Hero),1); }
 ENDHLSL
 }
 }
}
