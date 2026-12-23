// The floating platforms of the event arena: an octagon whose back is cut off where the warp gate stands. Everything is drawn
// from the position (metres, front = +z, gate = -z). WarpCourt (the script) sends lights along the rim while a shot is on its
// way from gate to gate.
Shader "HitMaster/Warp Court"
{
    Properties
    {
        _Rail ("Team rail", Color) = (0.1,0.6,1,1)
        _Floor ("Floor", Color) = (0.27,0.34,0.55,1)
        _Plate ("Floor, lighter plates", Color) = (0.33,0.41,0.64,1)
        _Gate ("Gate light", Color) = (0.72,0.32,1,1)
        _Back ("Metres from the middle to the cut", Float) = 3.75
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Rail, _Floor, _Plate, _Gate;
                float _Back;
            CBUFFER_END
            float4 _Pulses[4];      // where along the rim (0 = gate, 1 = shore), strength, direction
            float4 _PulseTints[4];
            struct Varyings { float4 pos : SV_POSITION; float2 p : TEXCOORD0; float3 world : TEXCOORD1; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(o.world);
                o.p = p.xz * 12;
                return o;
            }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            // distance to the edge of a honeycomb cell, and which cell
            float Hex(float2 p, out float2 cell)
            {
                const float2 s = float2(1, 1.7320508);
                float4 c = floor(float4(p, p - float2(.5, 1)) / s.xyxy) + .5;
                float4 h = float4(p - c.xy * s, p - (c.zw + .5) * s);
                bool near = dot(h.xy, h.xy) < dot(h.zw, h.zw);
                float2 q = abs(near ? h.xy : h.zw);
                cell = near ? c.xy : c.zw + 7.5;
                return .5 - max(dot(q, s * .5), q.x);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.p;
                float t = _Time.y, ax = abs(p.x), az = abs(p.y);
                float inside = min(min(6 - ax, 6 - p.y), min((8.4853 - ax - az) * .70711, p.y + _Back));
                float aa = max(.006, fwidth(inside) * .75);

                // ---- floor plates
                float2 cell;
                float edge = Hex(p * .74, cell);
                float line_ = max(.004, fwidth(edge));
                half3 col = lerp(_Floor.rgb, _Plate.rgb, smoothstep(.30, .72, Hash(cell)));
                col *= .93 + .14 * Hash(cell + 11);
                col = lerp(col * .58, col, smoothstep(.012, .012 + line_ * 1.5, edge));
                col += _Plate.rgb * .10 * (1 - smoothstep(.0, .03, abs(edge - .042)));     // a lit bevel beside the gap
                col *= lerp(1.10, .80, smoothstep(1.5, 6.4, length(p)));

                // ---- the loop in the middle: two arrows chasing each other
                float2 q = p - float2(0, .55);
                float r = length(q), turn = atan2(q.y, q.x) / PI + t * .035;
                float a = frac(turn), wide = a < .05 ? -1 : a < .175 ? (a - .05) * 3.3 : a < .93 ? .15 : -1;
                float loop = wide - abs(r - 1.72);
                float la = max(fwidth(loop), .004);
                col = lerp(col, col * 1.12 + _Rail.rgb * .13, smoothstep(-la, la, loop) * .8);

                // ---- lines: where the walk ends, and an inner frame
                float dash = step(frac(p.x * .5 + .25), .56) * step(ax, 4.9);
                float walk = abs(p.y + 1.5) - .045;
                col = lerp(col, lerp(col, _Rail.rgb, .35) + .16, (1 - smoothstep(0, aa * 1.6, walk)) * dash * .8);
                float frame = abs(inside - 1.12) - .022;
                col += _Rail.rgb * .22 * (1 - smoothstep(0, aa * 1.6, frame)) * step(-1.3, p.y);

                // ---- in front of the gate: lit arrows that run into it
                float zone = smoothstep(-1.78, -2.05, p.y);
                float lane = (frac(p.x / 2.02 + .5) - .5) * 2.02;
                float run = (-p.y - 1.9) / .74 + abs(lane) * .72 - t * .85;
                float arrow = abs(frac(run) - .5) - .19, ra = max(fwidth(run), .01) * .8;
                float shape = (1 - smoothstep(-ra, ra, arrow)) * (1 - smoothstep(.62, .66, abs(lane)));
                half3 glow = _Gate.rgb;
                col = lerp(col, col * .55 + glow * .10, zone);
                col += glow * shape * zone * lerp(.35, 1.0, saturate((-p.y - 1.9) / 1.4)) * step(.5, inside);
                col += glow * .38 * exp(-abs(p.y + 3.3) * 2.6);

                // ---- the rim: a dark groove, a team coloured rail, and a line of light in it
                float along = 1 - atan2(ax, p.y) / PI;                                         // 0 at the gate, 1 at the shore
                col *= 1 - .45 * (1 - smoothstep(.46, .78, inside));
                float seg = frac(along * 15 + .5);
                half3 rail = _Rail.rgb * (.30 + .55 * saturate(1 - abs(inside - .25) / .25));
                rail *= .62 + .38 * smoothstep(.0, .035, min(seg, 1 - seg));
                float core = 1 - smoothstep(.035, .035 + aa, abs(inside - .25));
                rail = lerp(rail, lerp(_Rail.rgb, 1, .30) * 1.35, core);
                rail *= .30 + .70 * smoothstep(.0, .05, inside);
                rail = lerp(rail, glow * (.42 + .5 * core), smoothstep(-2.9, -3.3, p.y));     // it turns violet where the gate stands
                col = lerp(rail, col, smoothstep(.5 - aa, .5 + aa, inside));

                half light = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                col *= lerp(half3(.46, .48, .70), 1, light);

                // ---- lights on their way to the other gate
                if (inside < 1.6)
                {
                    float on = lerp(1, .38 * exp(-(inside - .5) * 3.4), step(.5, inside));
                    for (int k = 0; k < 4; k++)
                    {
                        if (_Pulses[k].y <= 0) continue;
                        float behind = (_Pulses[k].x - along) * _Pulses[k].z;
                        float comet = step(0, behind) * exp(-behind * 6.5) + exp(-behind * behind * 900);
                        col += lerp(_PulseTints[k].rgb, 1, .30 * core + .05) * comet * on * _Pulses[k].y * 2.8;
                    }
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
