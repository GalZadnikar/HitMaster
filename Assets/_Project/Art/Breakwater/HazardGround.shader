// The painted spot on the ground of a map hazard (Trap): torn earth with a violet glow (roots), dark glossy ice, or a pool of
// lava. One quad flat on the ground; 1 = the hazard's radius, _Reach = half the quad. Everything grows, warns and closes by
// the numbers Trap sets: _Open size, _Warn 0..1 while it is harmless, _Arm 0..1 the moment it is live.
Shader "HitMaster/Hazard Ground" {
    Properties {
        [Enum(Roots,1,Ice,2,Lava,3)] _Kind ("Kind", Float) = 1
        _Reach ("Half width of the quad, in radii", Float) = 2
        _WarnColor ("Ring that closes in", Color) = (1,.74,.18,1)
        _Open ("Open", Float) = 1
        _Arm ("Live", Range(0,1)) = 1
        _Warn ("Warning", Range(0,1)) = 1
        _Hit ("Somebody was caught", Range(0,1)) = 0
        _Seed ("Seed", Float) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-30" "RenderType"="Transparent" }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _WarnColor;
                float _Kind, _Reach, _Open, _Arm, _Warn, _Hit, _Seed;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; float2 q:TEXCOORD0; };
            Varyings Vert(float3 p:POSITION, float2 uv:TEXCOORD0) {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p);
                o.q = (uv - .5) * 2 * _Reach;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float2 Hash2(float2 p) { return float2(Hash(p), Hash(p + 17.31)); }
            float Noise(float2 p) {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }
            float Fbm(float2 p) { return Noise(p) * .64 + Noise(p * 2.13 + 7.7) * .36; }
            float Cut(float edge, float v) { float w = max(fwidth(v), .0005); return smoothstep(edge - w, edge + w, v); }
            // x = distance to the nearest edge between cells, y = a number for the cell
            float2 Cells(float2 p, float move) {
                float2 n = floor(p), f = frac(p), best = 0, id = 0;
                float near = 8;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
                    float2 g = float2(x, y), h = Hash2(n + g);
                    float2 r = g + .5 + .4 * sin(move + 6.2831 * h) - f;
                    float d = dot(r, r);
                    if (d < near) { near = d; best = r; id = n + g; }
                }
                float edge = 8;
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
                    float2 g = float2(i, j), h = Hash2(n + g);
                    float2 r = g + .5 + .4 * sin(move + 6.2831 * h) - f;
                    if (dot(best - r, best - r) > .00001) edge = min(edge, dot(.5 * (best + r), normalize(r - best)));
                }
                return float2(edge, Hash(id + 3.3));
            }
            // how far out a point is: 0 in the middle, 1 on the uneven rim
            float Rim(float2 q, float rough, float detail) {
                float r = length(q);
                float2 way = q / max(r, .0001);
                return r / (max(_Open, .001) * (1 + rough * (Fbm(way * detail + _Seed) * 2 - 1)));
            }

            half4 Over(half4 low, half3 color, float a) { return half4(lerp(low.rgb, color, a), lerp(low.a, 1, a)); }

            half4 Roots(float2 q, float t) {
                float d = Rim(q, .2, 2.6);
                float2 p = q * 1.0 + _Seed;
                half4 col = 0;
                // turned earth, clods at the edge
                float clods = Fbm(q * 5.2 + _Seed);
                float soil = 1 - Cut(1, d + (clods - .5) * .16);
                col = Over(col, half3(.055, .03, .045), soil);
                half3 earth = lerp(half3(.13, .062, .058), half3(.23, .118, .085), Cut(.5, clods));
                earth = lerp(earth, half3(.33, .19, .12), Cut(.66, clods) * .8);
                col = Over(col, earth, 1 - Cut(.9, d + (clods - .5) * .2));
                // cracks that run from the middle; the light in them grows until it is live
                float a = atan2(q.y, q.x), r = length(q) / max(_Open, .001);
                float bend = a + .55 * (Fbm(float2(r * 3.1, _Seed)) - .5) + .3 * (Noise(float2(a * 3, r * 5 + _Seed)) - .5);
                float ray = abs(frac(bend / 6.2831 * 7 + Hash(float2(_Seed, 2))) - .5) * 2;   // 0 on a crack
                float wide = lerp(.30, .04, saturate(r / .92)) * lerp(.55, 1, _Arm);
                float crack = (1 - Cut(wide, ray * saturate(r * 1.5 + .16))) * (1 - Cut(.86, d));
                float pulse = .72 + .28 * sin(t * 5.2 - r * 5);
                float heat = lerp(_Warn * .75, 1, _Arm) * pulse + _Hit * 1.2;
                half3 glow = lerp(half3(.42, .08, .75), half3(1, .55, 1), saturate(1 - r * 1.25) * .8 + _Hit * .4);
                col = Over(col, half3(.03, .01, .04), (1 - Cut(wide * 1.7, ray * saturate(r * 1.5 + .16))) * (1 - Cut(.9, d)));
                col = Over(col, glow * heat, crack);
                float halo = saturate(1 - abs(d - .55) / .75);
                col.rgb += half3(.42, .1, .7) * halo * halo * .22 * heat * col.a;
                return col;
            }

            float Star(float2 p, float size) {
                float2 a = abs(p) / size;
                return saturate(1 - (sqrt(a.x) + sqrt(a.y)));
            }

            half4 Ice(float2 q, float t) {
                float d = Rim(q, .13, 3.1);
                half4 col = 0;
                // frost creeping out over the ground, then snow at the rim, then the dark sheet
                float frost = Fbm(q * 7 + _Seed);
                col = Over(col, half3(.92, .98, 1), (1 - Cut(1.12, d + (frost - .5) * .34)) * .55);
                col = Over(col, half3(.05, .22, .5), 1 - Cut(1.0, d));
                col = Over(col, half3(.95, .99, 1), (1 - Cut(.975, d)));
                float body = 1 - Cut(.86, d + (frost - .5) * .12);
                half3 deep = lerp(half3(.012, .12, .36), half3(.05, .36, .68), smoothstep(.0, .95, d));
                deep = lerp(deep, half3(.13, .56, .84), Cut(.60, Fbm(q * 2.3 + 11 + _Seed)) * .55);
                col = Over(col, deep, body);
                // cracks: white lines, most of them near the rim, more of them while it freezes
                float2 cells = Cells(q * 1.55 + _Seed, 0);
                float wide1 = 1 - Cut(.022 + .012 * _Arm, cells.x);
                float2 small = Cells(q * 3.4 + 5 + _Seed, 0);
                float thin1 = (1 - Cut(.02, small.x)) * step(.62, small.y) * smoothstep(.2, .8, d);
                col = Over(col, half3(.72, .95, 1), max(wide1 * .85, thin1 * .6) * body);
                // the sky slides over it
                float glare = q.x * .8 + q.y * .6 + .06 * sin(t * .7);
                float band = max(Cut(.86, 1 - abs(glare + .28) * 1.6), Cut(.93, 1 - abs(glare - .05) * 1.6));
                col = Over(col, half3(.8, .97, 1), band * .34 * body);
                // twinkles
                float2 grid = q * 2.6 + _Seed, n = floor(grid), f = frac(grid) - .5;
                float h = Hash(n), blink = saturate(sin(t * (1.6 + h * 2) + h * 40));
                col = Over(col, half3(1, 1, 1), Cut(.12, Star(f - (Hash2(n) - .5) * .5, .42 * blink + .001)) * step(.45, h) * body);
                // while it freezes: a white bloom that clears
                col = Over(col, half3(.9, .98, 1), body * .7 * (1 - _Arm) * (.55 + .45 * _Warn));
                return col;
            }

            half4 Lava(float2 q, float t) {
                float d = Rim(q, .17, 2.4);
                float inside = 1 - Cut(1, d);
                half4 col = 0;
                float r = length(q) / max(_Open, .001);
                // before it breaks: scorched ground with glowing cracks
                float2 cells = Cells(q * 2.3 + _Seed, 0);
                float beat = .75 + .25 * sin(t * 9);
                half3 burnt = lerp(half3(.05, .02, .045), half3(.12, .05, .075), Cut(.5, cells.y));
                half4 warn = Over(0, burnt, inside * .92);
                half3 vein = lerp(half3(1, .16, .01), half3(1, .72, .12), saturate(_Warn * 1.2 - d * .5));
                warn = Over(warn, vein * lerp(.35, 1.35, _Warn) * beat, inside * (1 - Cut(lerp(.03, .16, _Warn * _Warn), cells.x)) * smoothstep(1.02, .75, d));
                // the pool: a dark crust, then red, orange and yellow that flow
                half4 pool = Over(0, half3(.045, .018, .05), inside);
                float2 flow = q * 1.7 + _Seed;
                float swirl = Fbm(flow + float2(t * .17, -t * .11));
                float heat = Fbm(flow * 1.25 + swirl * 1.6 + float2(-t * .12, t * .2)) + (1 - d) * .34;
                half3 melt = half3(.72, .045, .008);
                melt = lerp(melt, half3(1, .2, .01), Cut(.40, heat));
                melt = lerp(melt, half3(1, .47, .025), Cut(.56, heat));
                melt = lerp(melt, half3(1, .83, .22), Cut(.75, heat));
                pool = Over(pool, melt * (1.12 + .1 * sin(t * 3)), 1 - Cut(.875, d + (swirl - .5) * .12));
                // plates of crust that drift
                float2 plates = Cells(q * 1.9 - _Seed + float2(t * .05, 0), t * .22);
                pool = Over(pool, half3(.13, .035, .045), step(.70, plates.y) * Cut(.13, plates.x) * (1 - Cut(.80, d)));
                // bubbles swell and burst
                float2 g = q * 2.5 + 9 + _Seed, n = floor(g), f = frac(g) - .5;
                float h = Hash(n + 1.7), age = frac(t * (.35 + h * .3) + h * 7);
                float2 at = f - (Hash2(n + floor(t * (.35 + h * .3) + h * 7)) - .5) * .5;
                float size = .24 * smoothstep(0, .8, age), b = length(at);
                float up = step(.42, h) * (1 - Cut(.78, d));
                pool = Over(pool, half3(1, .92, .45), up * (1 - Cut(size, b)) * step(age, .86));
                pool = Over(pool, half3(1, .56, .05), up * (1 - Cut(size * .72, length(at - size * .12))) * step(age, .86));
                float pop = saturate((age - .86) / .14);
                pool = Over(pool, half3(1, .95, .6), up * step(.86, age) * (1 - Cut(.035 * (1 - pop), abs(b - .24 - .12 * pop))));
                col = lerp(warn, pool, _Arm);
                // light on the ground around it
                float halo = saturate(1 - (d - .9) / .75) * (1 - inside);
                col.rgb += half3(1, .3, .03) * halo * halo * (.5 + .1 * sin(t * 4)) * lerp(_Warn * .6, 1, _Arm);
                return col;
            }

            half4 Frag(Varyings i):SV_Target {
                float t = _Time.y;
                half4 col = _Kind < 1.5 ? Roots(i.q, t) : _Kind < 2.5 ? Ice(i.q, t) : Lava(i.q, t);
                col *= saturate(_Open * 6);
                // the ring that closes in, the same sign as under a falling box
                float w = 1 - (1 - _Warn) * (1 - _Warn), r = length(i.q);
                float ring = lerp(_Reach * .94, 1.06, w), mark = 1 - Cut(.045, abs(r - ring));
                float seen = saturate(_Warn * 5) * (1 - _Arm) * (_Warn > .6 && frac(_Warn * 9) < .35 ? .45 : 1);
                return lerp(col, half4(_WarnColor.rgb, 1), mark * seen);
            }
            ENDHLSL
        }
    }
}
