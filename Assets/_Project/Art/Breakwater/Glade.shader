// Ground of the forest arena: a shallow brook around the two islands, mossy banks, and dim forest floor further out.
Shader "HitMaster/Glade" {
 Properties {
    _Tide ("Ripple pattern", 2D) = "white" {} }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "TeamWater.hlsl"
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
    float t = _Time.y * .016;
    half3 wide = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,p*.043+.31).rgb;
    half3 fine = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,p*.19+wide.r*.05).rgb;
    // how far from the shore of the nearer island, in metres; the bank wobbles
    float shore = length(float2(p.x*.93, abs(p.y)-6.9)) - 6;
    float bank = shore - 2.05 - 1.15*(wide.r-.5) - .35*(fine.g-.5);
    if (_TeamCourt > .5)
    {
        // around the wide courts the brook is narrower, and it widens where the channel comes out at the sides
        shore = TeamShore(p);
        bank = shore - 1.12 - .55*exp(-p.y*p.y*.35) - .85*(wide.r-.5) - .35*(fine.g-.5);
    }

    // ---- the brook
    half3 a = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,p*float2(.085,.12)+float2(t,t*.4)).rgb;
    half3 b = SAMPLE_TEXTURE2D(_Tide,sampler_Tide,p.yx*.17-float2(t*.5,t*1.2)).rgb;
    half deep = saturate(.25+.5*shore*.6*saturate(-bank*.9)+.35*a.r);
    half3 water = lerp(half3(.065,.48,.38),half3(.012,.20,.23),deep);
    water += half3(.16,.42,.32)*(.55*smoothstep(.62,.86,a.b*b.r*1.5)+.10*b.g);
    // a pale line where the water touches wood and moss
    half touch = 1-smoothstep(.0,.16,abs(bank+.13+.07*sin(_Time.y*1.1+p.x*1.7+p.y)));
    half ring = 1-smoothstep(.0,.14,abs(shore-.34-.05*sin(_Time.y*1.3+p.x*2)));
    water = lerp(water,half3(.40,.78,.60),.38*max(touch,ring));
    water *= 1-.45*_TeamCourt*(1-smoothstep(.0,.42,shore));     // the bank throws its shade on it

    // ---- moss, leaves and shade
    half patch = smoothstep(.32,.72,wide.g*.6+fine.r*.5);
    half3 moss = lerp(half3(.036,.112,.060),half3(.11,.25,.070),patch);
    moss = lerp(moss,half3(.21,.105,.028),.55*smoothstep(.66,.80,fine.b*.7+wide.b*.4));
    moss *= .62+.38*smoothstep(-.1,.9,bank);              // wet and dark at the bank
    moss += half3(.05,.10,.02)*(1-smoothstep(.0,.35,abs(bank-.35)));
    half3 col = lerp(water,moss,smoothstep(-.04,.05,bank));

    // sun through the leaves, wandering slowly; the forest closes in further out
    half sun = wide.b + .07*sin(_Time.y*.45+p.x*.42+p.y*.31);
    col *= .84+.42*smoothstep(.42,.72,sun);
    float2 open = _TeamCourt > .5 ? float2(10.2,14.2) : float2(6.5,12.2);
    half away = saturate(max(abs(p.x)-open.x,abs(p.y-.8)-open.y)*.17);
    col = lerp(col,half3(.006,.028,.040),away*.86);
    return half4(col,1);
 }
 ENDHLSL
 }
 }
}
