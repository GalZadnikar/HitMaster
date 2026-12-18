Shader "HitMaster/Lagoon" {
 Properties {
    _Tide ("Ripple pattern", 2D) = "white" {}
    _Shallow ("Shallow", Vector) = (.015,.72,.69,1)
    _Channel ("Channel depth variation", Range(0,1)) = 0
    _Deep ("Deep", Vector) = (.008,.127,.38,1)
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
    float4 _Shallow;
    float4 _Deep;
    float _Channel;
 CBUFFER_END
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
    float t = _Time.y * .017;
    half3 a = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,uv+float2(t,t*.5)).rgb;
    half3 b = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,uv.yx*1.6-float2(t*.48,t)).rgb;
    half depth = saturate((abs(i.p.y)-7)*.09 + abs(i.p.x)*.052 + .32*a.r);
    // Deepen the outer channel and break up the surface with slowly moving pools.
    half basin = saturate(.13 + abs(i.p.x)*.062 + (abs(i.p.y)-7)*.055 + .32*a.r + .16*b.b);
    depth = lerp(depth, basin, _Channel);
    half3 col = lerp(_Shallow.rgb,_Deep.rgb,depth);
    col += (1 - _Channel*.42) * (.064*a.g + .032*b.g + .04*b.r + .36*smoothstep(.81,.9,a.b*b.r))*half3(.7,1,1);
    return half4(col,1);
 }
 ENDHLSL
 }
 }
}
