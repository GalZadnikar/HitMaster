// What lies below the floating platforms of the event arena: a violet nebula, stars at two depths that move against each other
// when the camera slides, and a planet with a ring. Drawn on the "water" plane, which this arena lowers (StageSelector.drop).
Shader "HitMaster/Warp Space" {
 Properties {
    _Planet ("Planet: x, z, radius", Vector) = (-10.2,9.4,4.3,0)
    _Moon ("Moon: x, z, radius", Vector) = (11.8,17.5,1.5,0)
    [NoScaleOffset] _Noise ("Random greys, 128 x 128 (made by WarpStage.cs)", 2D) = "gray" {}
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
    float4 _Planet, _Moon;
 CBUFFER_END
 TEXTURE2D(_Noise);
 SAMPLER(sampler_Noise);
 struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; };
 Varyings vert(float3 positionOS : POSITION) {
    Varyings o;
    o.world = TransformObjectToWorld(positionOS);
    o.positionCS = TransformWorldToHClip(o.world);
    return o;
 }
 float Hash(float2 p) { p = frac(p*float2(123.34,456.21)); p += dot(p,p+45.32); return frac(p.x*p.y); }
 // one look at the picture instead of four numbers worked out: the smoothing between its dots is the filter's
 float Noise(float2 p) {
    float2 i = floor(p), f = frac(p);
    f = f*f*(3-2*f);
    return SAMPLE_TEXTURE2D_LOD(_Noise,sampler_Noise,(i+f+.5)/128,0).r;
 }
 float Cloud(float2 p) { return Noise(p)*.64+Noise(p*2.3+5.1)*.36; }
 // four-pointed stars, one per cell at most
 float Stars(float2 p, float t, float few) {
    float2 cell = floor(p), f = frac(p)-.5;
    float seed = Hash(cell+3.7), size = lerp(.07,.26,pow(Hash(cell+5.3),2));
    f -= (float2(Hash(cell),Hash(cell+9.1))-.5)*(1-2*size);
    size *= .7+.3*sin(t*(1.1+seed*2.6)+seed*40);
    float v = size*size*.15-abs(f.x)*abs(f.y), w = max(fwidth(v),.0006);
    return step(few,seed)*smoothstep(-w,w,v)*step(max(abs(f.x),abs(f.y)),size);
 }
 half4 frag(Varyings i) : SV_Target {
    float2 p = i.world.xz;
    float3 look = i.world-_WorldSpaceCameraPos;
    float2 deeper = look.xz/max(.2,-look.y);                    // one metre further down
    float t = _Time.y;

    // ---- nebula: two soft layers, far below
    float2 n = p+deeper*9;
    float c1 = Cloud(n*.085+float2(t*.006,3)), c2 = Cloud(n.yx*.21+c1*1.3-float2(t*.011,9));
    half cloud = saturate(c1*.72+c2*.42);
    half3 col = lerp(half3(.011,.010,.060),half3(.038,.024,.170),smoothstep(.15,.55,cloud));
    col = lerp(col,half3(.150,.036,.370),smoothstep(.46,.86,cloud)*.9);
    col += half3(.46,.06,.40)*smoothstep(.70,1.0,cloud)*.45;
    col += half3(.0,.12,.20)*smoothstep(.50,.85,Cloud(n*.13+21-t*.004))*.75;

    // ---- stars, far and near
    col += Stars((p+deeper*13)*.80,t,.62)*half3(.55,.75,1.25)*1.1;
    col += Stars((p+deeper*4+7.3)*.40,t*1.3,.80)*half3(1.5,1.3,1.6);

    // ---- the planet: flat bands with a hard shadow, and its ring in front of the lower half
    float2 c = p+deeper*2.5-_Planet.xy;
    float r = length(c)/_Planet.z, soft = max(fwidth(r),.001)*1.2;
    float2 lean = float2(c.x*.94+c.y*.34,c.y*.94-c.x*.34)/_Planet.z;
    float ringAt = length(float2(lean.x,lean.y*3.3));
    float ring = smoothstep(1.30-soft*2,1.30,ringAt)*(1-smoothstep(1.86,1.86+soft*2,ringAt));
    ring *= .55+.45*step(.12,abs(ringAt-1.55));
    half halo = exp(-max(0,r-1)*5.5);
    col += half3(.12,.30,.62)*halo*.55*step(1,r+soft);
    float band = lean.y*4.6+.35*sin(lean.x*3.1)+.18*sin(lean.x*7.3+1);
    half3 ball = lerp(half3(.060,.33,.60),half3(.13,.62,.78),smoothstep(-.12,.12,sin(band*1.9)));
    ball = lerp(ball,half3(.52,.88,.92),smoothstep(.80,.92,sin(band*1.9+.9))*.8);
    float dark = length(lean-float2(-.36,.42));
    ball *= lerp(1,half3(.20,.22,.46),smoothstep(1.02,1.10,dark));
    ball += half3(.10,.26,.36)*smoothstep(.80,1,r)*step(dark,1.02);
    col = lerp(col,ball,1-smoothstep(1-soft,1+soft,r));
    half3 dust = lerp(half3(.62,.24,.74),half3(1,.58,.60),saturate((ringAt-1.3)*1.8));
    col = lerp(col,dust*(.55+.45*step(lean.x,.9)),ring*.92*step(min(lean.y,1-r),0));

    // ---- a small moon
    float2 m = (p+deeper*3.5-_Moon.xy)/_Moon.z;
    float mr = length(m), ms = max(fwidth(mr),.001)*1.2;
    half3 stone = lerp(half3(.80,.50,.62),half3(.30,.15,.42),smoothstep(1.0,1.08,length(m-float2(-.34,.36))));
    stone *= 1-.22*(1-smoothstep(.20,.24,length(m-float2(.18,-.10))))-.22*(1-smoothstep(.12,.16,length(m-float2(-.36,.34))));
    col = lerp(col,stone,1-smoothstep(1-ms,1+ms,mr));
    return half4(col,1);
 }
 ENDHLSL
 }
 }
}
