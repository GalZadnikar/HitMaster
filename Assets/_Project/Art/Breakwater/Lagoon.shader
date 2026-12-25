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
 #include "TeamWater.hlsl"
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
    float2 p = TeamPlace(i.p);
    float2 uv = p * float2(.086,.119);
    float t = _Time.y * .017;
    half3 a = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,uv+float2(t,t*.5)).rgb;
    half3 b = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,uv.yx*1.6-float2(t*.48,t)).rgb;
    float side = abs(p.x) * (_TeamCourt > .5 ? .72 : 1);        // wider islands, wider shallows
    half depth = saturate((abs(p.y)-7)*.09 + side*.052 + .32*a.r);
    // Deepen the outer channel and break up the surface with slowly moving pools.
    half basin = saturate(.13 + side*.062 + (abs(p.y)-7)*.055 + .32*a.r + .16*b.b);
    depth = lerp(depth, basin, _Channel);
    half3 col = lerp(_Shallow.rgb,_Deep.rgb,depth);
    col += (1 - _Channel*.42) * (.064*a.g + .032*b.g + .04*b.r + .36*smoothstep(.81,.9,a.b*b.r))*half3(.7,1,1);
    if (_TeamCourt > .5)
    {
        // the surf of the wide courts: light shallows, a breaking line that comes and goes, and a thin one further out
        float shore = TeamShore(p);
        float swell = .5+.5*sin(_Time.y*1.15 + p.x*.55 + p.y*.38 + 2.2*b.r);
        float wob = .12*swell + .16*(a.g-.5) + .05*sin(p.x*2.3+p.y*1.9+_Time.y*.7);
        col = lerp(col, half3(.10,.80,.72), .55*(1-smoothstep(.1,1.7,shore)));
        half foam = 1-smoothstep(.10,.16,abs(shore-.24-wob*.6));
        half thin = (1-smoothstep(.015,.055,abs(shore-.72-wob*1.7)))*smoothstep(.30,.42,a.b+.25*swell);
        thin *= .22+.40*smoothstep(.9,1.7,abs(p.y));        // between the courts two of them cross: only a hint there
        col = lerp(col, half3(.84,.97,.94), saturate(max(foam,thin)));
        col *= 1-.42*(1-smoothstep(.0,.13,shore));
    }
    return half4(col,1);
 }
 ENDHLSL
 }
 }
}
