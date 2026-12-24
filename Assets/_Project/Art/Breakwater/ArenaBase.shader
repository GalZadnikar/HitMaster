// The base of the Arena mode: a round stage in four parts, one per team. Everything is drawn from the position (metres from the
// middle, the player's part is towards -z). BrawlBase hands over the teams' colours; a = 0 is out, above 1 is the next opponent.
Shader "HitMaster/Arena Base"
{
    Properties
    {
        _Radius ("Metres to the edge", Float) = 8.9
        _Floor ("Floor", Color) = (0.17,0.21,0.42,1)
        _Metal ("Rim and joints", Color) = (0.42,0.48,0.72,1)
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
                half4 _Floor, _Metal;
                float _Radius;
            CBUFFER_END
            float4 _Teams[4];
            struct Varyings { float4 pos : SV_POSITION; float2 p : TEXCOORD0; float3 world : TEXCOORD1; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(o.world);
                o.p = p.xz;
                return o;
            }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.p, a = abs(p);
                float t = _Time.y, r = length(p);
                int k = a.x > a.y ? (p.x > 0 ? 1 : 3) : (p.y < 0 ? 0 : 2);
                float4 team = _Teams[k];
                float2 away = k == 0 ? float2(0, -1) : k == 1 ? float2(1, 0) : k == 2 ? float2(0, 1) : float2(-1, 0);
                float u = dot(p, away), v = dot(p, float2(-away.y, away.x));
                float px = max(fwidth(r), .004);
                half3 tint = team.rgb;
                float in_ = saturate(team.a), next = saturate(team.a - 1) * 1.6;

                // ---- tiles: rings, cut into pieces, every second ring turned by half a piece
                float ring = r / 1.42, row = floor(ring), across = frac(ring);
                float n = 6 + row * 4, turn = frac(atan2(v, u) / TWO_PI + 1) * n + fmod(row, 2) * .5;
                float piece = floor(turn), side = frac(turn);
                float2 joint = float2(min(across, 1 - across) * 1.42, min(side, 1 - side) * TWO_PI * r / n);
                float gap = min(joint.x, joint.y), rnd = Hash(float2(piece + k * 31, row));
                half3 col = lerp(_Floor.rgb, tint, .30 + .10 * rnd) * (.80 + .24 * rnd);
                col = lerp(col * .52, col, smoothstep(.025, .025 + px * 1.6, gap));
                col += tint * .10 * (1 - smoothstep(0, .05, abs(gap - .075)));
                col *= lerp(.82, 1.14, smoothstep(1.5, _Radius, r));

                // ---- arrows that point out of the part, very soft; brighter for whoever comes next
                float run = u * .55 - abs(v) * .42 - t * .45;
                float arrow = smoothstep(.30, .36, abs(frac(run) - .5)) * smoothstep(3.6, 2.4, abs(v)) * smoothstep(4.0, 5.2, u);
                col += tint * arrow * (.07 + .22 * next);
                col += tint * next * (.10 + .08 * sin(t * 5));

                // ---- the mat under the dummy: a target
                float d = length(float2(u - 3.1, v));
                float target = smoothstep(.02, .02 + px, abs(frac(d * 1.55 + .25) - .5) - .18);
                col = lerp(col, lerp(tint, half3(1, 1, 1), .35) * .82, target * step(d, 1.13) * .42);

                // ---- the walls stand on a metal strip with a light in it
                float wall = abs(a.x - a.y) * .70711;
                half3 metal = _Metal.rgb * (.55 + .25 * step(.5, frac(r * 1.4)));
                col = lerp(metal, col, smoothstep(.27, .27 + px * 1.4, wall));
                col += half3(.55, .75, 1) * .55 * (1 - smoothstep(.03, .03 + px * 1.5, wall)) * (.75 + .25 * sin(r * 3 - t * 3));

                // ---- the middle: a plate with a ring that turns in all four colours
                float hub = 1.75 - r;
                half3 plate = _Metal.rgb * (.46 + .10 * step(.5, frac(atan2(p.y, p.x) * 12 / TWO_PI)));
                float wheel = atan2(p.y, p.x) / TWO_PI + t * .06;
                half3 four = _Teams[(int)(frac(wheel) * 4)].rgb;
                plate = lerp(plate, four * 1.1, (1 - smoothstep(.10, .10 + px * 1.4, abs(r - 1.42))) * step(.06, frac(wheel * 4)) * step(frac(wheel * 4), .94));
                col = lerp(col, plate, smoothstep(0, px * 1.5, hub));

                // ---- the rim: a groove, a rail in the team's colour, and a line of light
                float inside = _Radius - r;
                col *= 1 - .5 * (1 - smoothstep(.52, .86, inside));
                half3 rail = lerp(_Metal.rgb * .35, tint, .82) * (.34 + .55 * saturate(1 - abs(inside - .26) / .26));
                float core = 1 - smoothstep(.04, .04 + px * 1.5, abs(inside - .26));
                rail = lerp(rail, lerp(tint, 1, .35) * 1.35, core * lerp(.15, 1, in_));
                col = lerp(rail, col, smoothstep(.54 - px, .54 + px, inside));

                // ---- a team that is out leaves its part in the dark
                float grey = dot(col, half3(.3, .55, .15));
                col = lerp(half3(grey, grey, grey * 1.25) * .42, col, in_);

                half light = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                col *= lerp(half3(.46, .48, .70), 1, light);
                return half4(col, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
