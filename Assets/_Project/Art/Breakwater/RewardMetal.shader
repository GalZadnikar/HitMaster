Shader "HitMaster/Reward Metal"
{
 Properties { _Tint("Enamel",Color)=(1,1,1,1) }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint;
 CBUFFER_END
 struct Input {float4 pos:POSITION; float3 n:NORMAL;};
 struct Output {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 w:TEXCOORD1;};
 Output vert(Input i) {
    Output o; o.w=TransformObjectToWorld(i.pos.xyz); o.pos=TransformWorldToHClip(o.w);
    o.n=TransformObjectToWorldNormal(i.n); return o;
 }
 float4 frag(Output i):SV_Target {
    float3 n=normalize(i.n), v=normalize(_WorldSpaceCameraPos-i.w);
    float3 l=normalize(float3(-.5,.85,-.56));
    float f=saturate(dot(n,l));
    float3 c=_Tint.rgb*(.25+.94*f+.12*i.w.y);
    c+=float3(1,.93,.71)*pow(saturate(dot(n,normalize(l+v))),24)*.88;
    c+=float3(.22,.59,1)*pow(1-saturate(dot(n,v)),4)*.68;
    return float4(c,1);
 }
 ENDHLSL
 }
 }
}
