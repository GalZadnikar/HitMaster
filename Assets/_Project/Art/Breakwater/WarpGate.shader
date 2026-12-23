// The curtain of light of a warp gate. A quad in metres: x from the middle, y = height. WarpCourt (the script) tells it where
// somebody aims, where a shot goes in or comes out, and how far the ripple around that spot has run.
Shader "HitMaster/Warp Gate" {
    Properties {
        _Low ("Colour at the ground", Color) = (1,.32,.95,1)
        _High ("Colour above", Color) = (.42,.36,1,1)
        _Half ("Half width", Float) = 5.1
        _Height ("Height", Float) = 2.5
        _Spot ("Height of the shots", Float) = 1.02
        _Strength ("Strength of the curtain", Range(0,1)) = .55
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Low, _High;
                float _Half, _Height, _Spot, _Strength;
            CBUFFER_END
            float4 _Spots[8];       // x, radius of the portal, strength, ripple 0..1
            float4 _SpotTints[8];
            struct V { float4 at:SV_POSITION; float2 p:TEXCOORD0; };
            V Vert(float3 p:POSITION) {
                V o;
                o.at = TransformObjectToHClip(p);
                o.p = p.xy;
                return o;
            }
            half4 Frag(V i):SV_Target {
                float2 p = i.p;
                float t = _Time.y, up = saturate(p.y / _Height);
                half3 hue = lerp(_Low.rgb, _High.rgb, smoothstep(0, .8, up));

                // threads of light rising from the ground, denser towards the pillars
                float side = saturate(abs(p.x) / _Half);
                float w1 = sin(p.x * 5.1 + sin(p.y * 1.7 - t * 2.1) * .9 + t * .4), w2 = sin(p.x * 11.7 - sin(p.y * 2.6 - t * 3.3) * 1.1 - t * .7);
                float threads = smoothstep(.45, 1, w1) * .55 + smoothstep(.62, 1, w2) * .4;
                float scan = smoothstep(.93, 1, sin(p.y * 7.5 - t * 4.2)) * .35;
                float fall = pow(1 - up, 1.6);
                float body = (.30 + threads + scan + .55 * pow(side, 6)) * fall + .9 * exp(-p.y * 13);
                float a = saturate(body * _Strength);
                half3 col = hue * a * 1.25;
                a *= .55;

                // spots: aim, portal and ripple
                float2 ring = float2(p.x, p.y - _Spot);
                for (int k = 0; k < 8; k++) {
                    float4 s = _Spots[k];
                    if (s.z <= 0) continue;
                    float2 d = ring - float2(s.x, 0);
                    float r = length(d), soft = max(fwidth(r), .004);
                    half3 tint = _SpotTints[k].rgb;
                    if (s.y > .01) {
                        // a hole with a turning rim
                        float hole = 1 - smoothstep(s.y - soft, s.y + soft, r);
                        float swirl = .5 + .5 * sin(atan2(d.y, d.x) * 3 + r / s.y * 5 - t * 13);
                        half3 deep = lerp(half3(.05, .01, .16), tint * .85, swirl * smoothstep(.15, 1, r / s.y));
                        deep = lerp(deep, lerp(tint, 1, .6) * 1.7, smoothstep(.36, .0, r / s.y));
                        col = lerp(col, deep, hole * .9 * s.z);
                        a = lerp(a, .92, hole * s.z);
                        float rim = 1 - smoothstep(.05, .05 + soft * 1.5, abs(r - s.y));
                        col += (lerp(tint, 1, .12) * rim * 2.6 + tint * 1.1 * exp(-abs(r - s.y) * 6)) * s.z;
                    }
                    if (s.w > 0) {
                        float at = .35 + s.w * 3.3, band = exp(-pow((r - at) * 4.5, 2)) + .5 * exp(-pow((r - at * .66) * 6, 2));
                        col += lerp(tint, 1, .06) * band * (1 - s.w) * (1 - s.w) * 2.2 * (1 - up * .5);
                    }
                }
                float ends = smoothstep(_Half, _Half - .12, abs(p.x));
                float top = smoothstep(1, .82, up);
                return half4(col * ends * top, a * ends * top);
            }
            ENDHLSL
        }
    }
}
