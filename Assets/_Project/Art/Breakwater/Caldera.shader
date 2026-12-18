Shader "HitMaster/Caldera" {
 Properties { _Tide ("Ripple pattern", 2D) = "white" {} }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Tide);
 SAMPLER(sampler_Tide);
 struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };
 Varyings vert(float3 positionOS : POSITION) {
    Varyings o;
    float3 world = TransformObjectToWorld(positionOS);
    o.positionCS = TransformWorldToHClip(world);
    o.p = world.xz;
    return o;
 }
 half4 frag(Varyings i) : SV_Target {
    float2 uv = i.p * float2(.086,.119);
    float t = _Time.y * .009;
    half3 a = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,uv+float2(t,t*.5)).rgb;
    half3 b = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,uv.yx*1.6-float2(t*.48,t)).rgb;
    half depth = saturate((abs(i.p.y)-7)*.09 + abs(i.p.x)*.052 + .32*a.r);
    half crust = smoothstep(.18,.68,a.r*.57 + b.r*.43);
    half3 col = lerp(half3(.98,.17,.028), half3(.15,.024,.062), crust);
    col = lerp(col,half3(1,.55,.055),smoothstep(.15,.8,a.g + .13*b.g));
    col *= 1 - .58*depth;
    return half4(col,1);
 }
 ENDHLSL
 }
 }
}
