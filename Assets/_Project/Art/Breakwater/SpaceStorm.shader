// What closes in on a long duel in the event arena instead of poison gas (MatchGas, BrawlGas): a storm of light, seen from above.
// Violet clouds that swirl, threads of lightning in them, a honeycomb like that of the floor where it begins, and a sharp bright edge.
// Two flat layers use it, like the gas: a thick one on the ground, and a thin one above the heroes' feet.
Shader "HitMaster/Space Storm" {
    Properties {
        [NoScaleOffset] _Puffs ("Red height, green light, blue large clouds (the picture of the gas)", 2D) = "gray" {}
        _Deep ("Between the clouds", Color) = (.05,.02,.22,1)
        _Main ("Clouds", Color) = (.36,.11,.78,1)
        _Light ("Their tops", Color) = (1,.36,.86,1)
        _Rim ("Edge, honeycomb and lightning", Color) = (.5,1,1,1)
        _Metres ("One picture covers (metres)", Float) = 11
        _Pace ("How fast it moves", Float) = .05
        _Thick ("How much it hides", Range(0,1)) = .95
        _Inset ("It ends this much further out (metres)", Float) = 0
        _Soft ("Width of its edge (metres)", Float) = .12
        _Hex ("Sharp edge, honeycomb and lightning (the upper layer has none of them)", Range(0,1)) = 1
        _Zone ("Middle x z, half of the free place x z", Vector) = (0,0,6,7)
        _Show ("Fades in", Range(0,1)) = 1
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Puffs); SAMPLER(sampler_Puffs);
            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Main, _Light, _Rim, _Zone;
                float _Metres, _Pace, _Thick, _Inset, _Soft, _Show, _Hex;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; float2 world:TEXCOORD0; };
            Varyings Vert(float3 p:POSITION) {
                Varyings o;
                float3 w = TransformObjectToWorld(p);
                o.world = w.xz;
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            // distance to the edge of a honeycomb cell, and which cell (the same as on the floor, see WarpCourt.shader)
            float Comb(float2 p, out float2 cell) {
                const float2 s = float2(1, 1.7320508);
                float4 c = floor(float4(p, p - float2(.5, 1)) / s.xyxy) + .5;
                float4 h = float4(p - c.xy * s, p - (c.zw + .5) * s);
                bool near = dot(h.xy, h.xy) < dot(h.zw, h.zw);
                float2 q = abs(near ? h.xy : h.zw);
                cell = near ? c.xy : c.zw + 7.5;
                return .5 - max(dot(q, s * .5), q.x);
            }
            half4 Frag(Varyings i):SV_Target {
                float2 at = i.world - _Zone.xy;
                // metres to the edge of the free place, positive in the storm
                float corner = max(0, min(2.2, min(_Zone.z, _Zone.w)));
                float2 q = abs(at) - (_Zone.zw - corner);
                float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - corner - _Inset;

                float2 uv = at / _Metres;
                float t = _Time.y * _Pace;
                // (both a step softer than they are drawn: puffs become mist)
                half3 a = SAMPLE_TEXTURE2D_BIAS(_Puffs, sampler_Puffs, uv + float2(.9, .35) * t, 1.6).rgb;
                // the second picture is bent by the first: it swirls like a nebula
                half3 b = SAMPLE_TEXTURE2D_BIAS(_Puffs, sampler_Puffs, uv * .62 + (a.rb - .5) * .20 + float2(.41, .13) - float2(.45, .8) * t, 1.6).rgb;

                // its edge is nearly a line, not a wall of clouds
                float edge = d + (a.r * .6 + b.r * .4 - .5) * .55;
                half cover = smoothstep(0, _Soft, edge);
                half s = a.g * .30 + b.g * .34 + b.b * .50 - smoothstep(1, 9, d) * .16;
                half3 c = lerp(_Deep.rgb, _Main.rgb, smoothstep(.22, .62, s));
                c = lerp(c, _Light.rgb, smoothstep(.62, 1.0, s) * .8);

                // threads of light where the two pictures meet. Here and there they flare up and flicker
                float beat0 = _Time.y * 1.7;
                half flare = smoothstep(.45, .95, sin(at.x * .47 + beat0 + 2 * a.b) * sin(at.y * .39 - beat0 * 1.3));
                flare *= .55 + .45 * sin(_Time.y * 37) * sin(_Time.y * 23);
                half thread = saturate(1 - abs(a.r - b.b) * 9);
                thread *= thread * thread;
                c += _Rim.rgb * thread * (.14 + flare * 1.1) * _Hex;
                c += _Main.rgb * flare * .35 * _Hex;

                // the honeycomb of the floor glows where the storm has just arrived
                float2 cell;
                float comb = Comb(at * .74, cell);
                half fresh = saturate(1 - d / 3.4) * _Hex;
                half beat = .55 + .45 * sin(_Time.y * 3.4 + Hash(cell) * 6.28);
                c += _Rim.rgb * (1 - smoothstep(.014, .034, comb)) * fresh * (.30 + .45 * beat);
                c += _Rim.rgb * fresh * fresh * beat * .10;

                // light along the edge, so it is plain where it begins
                half rim = cover * (1 - smoothstep(_Soft, _Soft + .16, edge)) * _Hex, glow = cover * exp(-max(edge, 0) * 2.6) * _Hex;
                c = lerp(c, lerp(_Rim.rgb, 1, .45), rim);
                c += _Rim.rgb * glow * .35;
                return half4(c, cover * max(rim, _Thick * lerp(.90, 1, smoothstep(0, 4, d))) * _Show);
            }
            ENDHLSL
        }
    }
}
