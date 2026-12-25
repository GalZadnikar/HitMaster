Shader "HitMaster/Caldera" {
 Properties {
    _Ice ("Frozen channel", Float) = 0
    _Deep ("Deep ice", Vector) = (.027,.035,.255,1)
    _Shallow ("Shallow ice", Vector) = (.019,.357,.88,1)
    _Tide ("Ripple pattern", 2D) = "white" {} }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "TeamWater.hlsl"
 CBUFFER_START(UnityPerMaterial)
    half4 _Deep, _Shallow;
    half _Ice;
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
    float2 p = TeamPlace(i.p);
    float2 uv = p * float2(.076,.097);
    float t = _Time.y * .013;
    half3 a = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,uv+float2(t,t*.5)).rgb;
    half3 b = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,uv.yx*1.65-float2(t*.48,t)).rgb;
    float side = abs(p.x) * (_TeamCourt > .5 ? .72 : 1);
    half depth = saturate(.12 + side*.052 + (abs(p.y)-7)*.053 + .42*a.r + .17*b.b);
    half3 col;
    if (_Ice > .5) {
        col = lerp(_Shallow.rgb * half3(.6,.81,.94), _Deep.rgb, depth);
        col += half3(.01,.17,.13)*(1-depth)*smoothstep(.2,.8,b.b);
        col += half3(.32,.68,1)*(.13*a.g + .05*b.g + .42*smoothstep(.72,.93,a.b*b.r));
    } else {
        // Keep the broken crust dark behind projectiles. Let the seams carry the heat.
        half crust = smoothstep(.10,.62,.62*a.r+.38*b.r);
        col = lerp(half3(.81,.099,.027),half3(.115,.014,.046),crust);
        half heat = smoothstep(.06,.85,a.g+.17*b.g);
        col = lerp(col,half3(1,.41,.035),heat*(.55+.45*b.b));
        col *= 1-.64*depth;
    }
    if (_TeamCourt > .5)
    {
        // brighter where it comes close to the wide courts: thin ice, or the heat under the seam
        float shore = TeamShore(p);
        half close = 1-smoothstep(.3,1.9,shore+.5*(a.g-.5));
        col = _Ice > .5 ? lerp(col, half3(.16,.62,.90), .42*close) : col + half3(.55,.13,.0)*close*(.35+.4*b.g);
    }
    return half4(col,1);
 }
 ENDHLSL
 }
 }
}
