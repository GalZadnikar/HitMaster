// The stage behind the hero in the main menu: a wall and a floor that share one light, so there is no visible corner.
// _Floor 0 = wall (gradient, light rays, faint icons), 1 = floor (spot light, rings, the hero's real shadow).
Shader "HitMaster/Menu Stage" {
    Properties {
        [Toggle] _Floor ("Floor", Float) = 0
        [NoScaleOffset] _IconA ("Pattern icon A (alpha)", 2D) = "black" {}
        [NoScaleOffset] _IconB ("Pattern icon B (alpha)", 2D) = "black" {}
        _Top ("Top", Color) = (.07,.12,.45,1)
        _Mid ("Middle", Color) = (.08,.35,.85,1)
        _Low ("Horizon", Color) = (.12,.75,.92,1)
        _Near ("Floor in front", Color) = (.05,.12,.42,1)
        _Tint ("Spot light (hero colour)", Color) = (1,.6,.2,1)
        _Hero ("Hero position", Vector) = (0,0,-5.9,0)
        _Pattern ("Pattern strength", Range(0,.3)) = .07
        _Calm ("Hero page: how muted the colour is", Range(0,1)) = .55
        _Cosmic ("Night sky for the legendary hero", Range(0,1)) = 0
        [NoScaleOffset] _Clouds ("Its clouds (CardClouds)", 2D) = "gray" {}
        _Event ("That night sky in the event's colours", Range(0,1)) = 0
        _Hall ("Hero page look (0 = home, 1 = sunburst in the hero's colour)", Range(0,1)) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_IconA); SAMPLER(sampler_IconA);
            TEXTURE2D(_IconB); SAMPLER(sampler_IconB);
            TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds);
            #include "CardSky.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Mid, _Low, _Near, _Tint;
                float4 _Hero;
                float _Floor, _Pattern, _Hall, _Calm, _Cosmic, _Event;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; };

            Varyings Vert(float3 p:POSITION) {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.world);
                return o;
            }

            // the hero page: bright behind the hero, dark at the edges, all in the hero's own colour like its roster card
            // muted towards slate blue, so the hero and the buttons keep the strongest colours on the screen
            half3 HallTint() {
                half3 tint = lerp(_Tint.rgb, dot(_Tint.rgb, half3(.3, .5, .2)), _Calm * .45);
                return lerp(tint, half3(.085, .13, .33), _Calm * .62) * (1 - _Calm * .22);
            }
            half3 Hall(float2 d) {
                half3 tint = HallTint(), dark = lerp(tint * .35, half3(.012, .012, .06), .45), light = lerp(tint, 1, .2);
                float r = length(d);
                half3 col = lerp(light, tint, smoothstep(.2, 2.6, r));
                return lerp(col, dark, smoothstep(1.5, 6.4, r));
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Stars(float2 p, float t) {
                float2 cell = floor(p), f = frac(p) - .5;
                float seed = Hash(cell + 3.7);
                float size = lerp(.1, .34, Hash(cell + 5.3));
                f -= (float2(Hash(cell), Hash(cell + 9.1)) - .5) * (1 - 2 * size);
                size *= .6 + .4 * sin(t * (1.2 + seed * 3) + seed * 40);
                float v = size * size * .14 - abs(f.x) * abs(f.y), w = max(fwidth(v), .0008);
                return step(.5, seed) * smoothstep(-w, w, v) * step(max(abs(f.x), abs(f.y)), size);
            }
            // the legendary hero stands in front of the same living sky as on his card
            half3 Galaxy(float2 d, float t) {
                half3 col = CardSky(d / 2.7, t * .7, 1.7, half3(.012, .003, .085), half3(.24, .035, .90), half3(.72, .035, .72), half3(.04, .10, .88), TEXTURE2D_ARGS(_Clouds, sampler_Clouds));
                // towards the floor it gets as dark as the floor
                return lerp(half3(.05, .016, .25), col * 1.1, smoothstep(-1.0, 1.4, d.y));
            }

            // the event is chosen: deep space, light streaming out of a warp gate behind the hero
            half3 Rift(float2 d, float t) {
                float r = length(d), a = atan2(d.y, d.x);
                half3 col = lerp(half3(.23, .05, .62), half3(.022, .014, .115), smoothstep(.5, 5.6, r));
                float drift = sin(a * 3 + log(max(r, .1)) * 2.6 + t * .3);
                col += half3(.30, .03, .42) * smoothstep(.1, 1, drift) * smoothstep(5.2, 1, r) * .7;
                col += half3(.0, .20, .38) * smoothstep(.2, 1, -drift) * smoothstep(6, 1.6, r) * .6;
                float ray = sin(a * 13 - t * .16), edge = max(fwidth(ray), .001);
                col += half3(.16, .10, .52) * smoothstep(-edge, edge, ray) * smoothstep(5.8, .8, r) * .42;
                // the gate: two rings of light
                float g = abs(r - 2.05 - .03 * sin(a * 6 + t * 2)), h = abs(r - 2.42);
                col += lerp(half3(.95, .22, 1), half3(.16, .85, 1), .5 + .5 * sin(a + t * .5)) * (smoothstep(.075, .045, g) + .30 * exp(-g * 5) + .45 * smoothstep(.03, .015, h));
                col += half3(.42, .10, .85) * exp(-r * r * .42) * .8;
                return col + (Stars(d * 1.5 + float2(0, -t * .03), t) + Stars(d * 2.9 + float2(5, -t * .05), t * 1.4) * .6) * smoothstep(2.3, 3.0, r);
            }

            half4 Frag(Varyings i):SV_Target {
                float t = _Time.y;
                half3 col;
                if (_Floor < .5) {
                    float2 p = i.world.xy - _Hero.xy;
                    col = lerp(_Low.rgb, _Mid.rgb, smoothstep(0, 2.4, p.y));
                    col = lerp(col, _Top.rgb, smoothstep(1.7, 5.6, p.y));
                    float2 d = p - float2(0, .9);
                    float r = length(d);
                    float ray = sin(atan2(d.y, d.x) * 9 + t * .1);
                    col += smoothstep(-.12, .12, ray) * .055 * smoothstep(.4, 2.2, r) * (1 - smoothstep(3.6, 6.5, r));
                    col = lerp(col, _Tint.rgb, .72 * exp(-r * r * .34) * smoothstep(0, 1.3, p.y));
                    // icons drifting up in staggered rows
                    float2 uv = p * 1.55 + float2(0, -t * .06);
                    float row = floor(uv.y);
                    uv.x += fmod(abs(row), 2) * .5;
                    float2 cell = float2(floor(uv.x), row);
                    float2 f = (frac(uv) - .5) * 1.75;
                    float turn = (fmod(abs(cell.x + row), 2) < .5 ? -.3 : .3), s, c;
                    sincos(turn, s, c);
                    f = float2(f.x * c - f.y * s, f.x * s + f.y * c) + .5;
                    half a = fmod(abs(cell.x + row * 2), 2) < .5
                        ? SAMPLE_TEXTURE2D_LOD(_IconA, sampler_IconA, saturate(f), 0).a
                        : SAMPLE_TEXTURE2D_LOD(_IconB, sampler_IconB, saturate(f), 0).a;
                    a *= all(f > 0) && all(f < 1);
                    col += a * _Pattern * smoothstep(1.0, 2.6, r);
                    if (_Hall > 0) {
                        half3 hall = Hall(d);
                        float turning = sin(atan2(d.y, d.x) * 11 - t * .16), edge = max(fwidth(turning), .001);
                        hall *= 1 + (smoothstep(-edge, edge, turning) * .10 - .035) * smoothstep(.3, 1.8, r);
                        // the picture on his card, larger: dots that grow towards the edges, and streaks of light
                        float2 g = mul(float2x2(.7071, .7071, -.7071, .7071), p) * 4.6;
                        float dots = length(frac(g) - .5), size = .46 * smoothstep(1.5, 6.2, r), soft = max(fwidth(g.x), .001);
                        hall *= 1 - .27 * smoothstep(size + soft, size - soft, dots) * step(.02, size);
                        float away = r / 2.7, around = atan2(d.y, d.x) * (26 / 6.2831853) + 26 + t * .12, n = floor(around);
                        float3 own = frac(sin(fmod(n, 26.0) * float3(12.9898, 78.233, 37.719) + 1.7) * float3(437.5453, 291.731, 613.17));
                        float reach = away - lerp(.88, 1.24, own.z), px = max(fwidth(away), .0005);
                        float wide = reach * lerp(.016, .058, own.y), off = abs(around - n - .5 - (own.x - .5) * .5) * away * (6.2831853 / 26);
                        hall = lerp(hall, 1, saturate((wide - off) / px + .5) * step(0, reach) * .26);
                        col = lerp(col, hall, _Hall);
                    }
                    if (_Cosmic > 0) col = lerp(col, _Event > .5 ? Rift(d, t) : Galaxy(d, t), _Cosmic);
                } else {
                    float2 p = i.world.xz - _Hero.xz;
                    float r = length(p);
                    col = lerp(_Near.rgb, _Low.rgb, smoothstep(-3.4, 3.2, p.y));
                    col = lerp(col, _Tint.rgb, .3 * exp(-r * r * .5));
                    col = lerp(col, Hall(float2(p.x, -.9 - max(0, 3.3 - p.y) * .8)), _Hall);
                    float w = fwidth(r) * 1.2;
                    float rings = smoothstep(1.62 - w, 1.62, r) * (1 - smoothstep(1.7, 1.7 + w, r))
                                + smoothstep(2.35 - w, 2.35, r) * (1 - smoothstep(2.39, 2.39 + w, r)) * .6;
                    col += rings * .16 + (1 - smoothstep(1.62 - w, 1.62, r)) * .05;
                    // on the hero page the inner ring is a lit podium
                    col = lerp(col, lerp(HallTint(), 1, .16), _Hall * .7 * (1 - smoothstep(1.62 - w, 1.62, r)));
                    if (_Cosmic > 0) {
                        half3 night = lerp(half3(.36, .08, .78), half3(.035, .012, .21), smoothstep(.3, 4.4, r));
                        night += rings * half3(1, .72, .2) * .8;
                        night = lerp(night, half3(1, .60, .22), .36 * exp(-r * r * .7));
                        if (_Event > .5) {
                            // no corner between wall and floor: the same dark further out
                            night = lerp(half3(.25, .07, .62), half3(.030, .018, .145), smoothstep(.3, 4.8, r));
                            night += rings * lerp(half3(.9, .25, 1), half3(.16, .85, 1), .5 + .5 * sin(atan2(p.y, p.x) + t * .5)) * 1.15;
                        }
                        col = lerp(col, night, _Cosmic);
                    }
                    // soft shadow: many taps in a disc, wider further from the feet, turned per pixel
                    float spread = .035 + .06 * saturate(r - .35);
                    float turn = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(.06711056, .00583715)))) * 6.2831853;
                    // first four just outside of it: where all of them say the same (nearly everywhere) that is the answer
                    half lit = 0;
                    for (int e = 0; e < 4; e++) {
                        float a = e * 1.5707963 + turn;
                        lit += MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world + float3(cos(a), 0, sin(a)) * spread * 1.15));
                    }
                    [branch] if (lit > .01 && lit < 3.99) {
                        lit = 0;
                        for (int k = 0; k < 16; k++) {
                            float a = k * 2.3999632 + turn, d = sqrt((k + .5) / 16.0) * spread;
                            lit += MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world + float3(cos(a) * d, 0, sin(a) * d)));
                        }
                        lit /= 16;
                    } else lit = step(2, lit);
                    col *= lerp(half3(.5,.52,.74), 1, lit);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
