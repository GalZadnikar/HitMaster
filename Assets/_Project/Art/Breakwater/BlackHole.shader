// A black hole on the ground (HitMaster/BlackHole.cs). One flat quad: the edge of the pull with streaks running in, the
// bright ring you have to be outside of when it closes, and the black middle. _Open and _Close come from the script.
Shader "HitMaster/Black Hole" {
    Properties {
        _Ink ("Ink", Color) = (.07,.01,.16,1)
        _Violet ("Outer swirl", Color) = (.36,.1,.85,1)
        _Pink ("Swirl", Color) = (1,.25,.72,1)
        _Gold ("Ring", Color) = (1,.72,.18,1)
        _Hot ("Hottest", Color) = (1,.97,.84,1)
        _Bite ("Bright ring (part of the whole radius)", Range(.3,.95)) = .69
        _Open ("Open", Range(0,1)) = 1
        _Close ("Close", Range(0,1)) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-4" "RenderType"="Transparent" }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink, _Violet, _Pink, _Gold, _Hot;
                float _Bite, _Open, _Close;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; float2 q:TEXCOORD0; };
            Varyings Vert(float3 p:POSITION, float2 uv:TEXCOORD0) {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p);
                o.q = (uv * 2 - 1) * 1.06;
                return o;
            }
            float Cut(float edge, float v) { float w = max(fwidth(v), .0008); return smoothstep(edge - w, edge + w, v); }
            half4 Frag(Varyings i):SV_Target {
                float t = _Time.y;
                float shut = _Close * _Close;
                float grow = max(.001, _Open * (1 - shut));
                float r = length(i.q) / grow;
                float a = atan2(i.q.y, i.q.x);
                float fall = log(max(r, .03));
                half4 col = 0;
                // ---- the pull: see-through dark, streaks sliding inwards, a dashed edge
                float zone = 1 - Cut(1, r);
                float streak = sin(a * 7 + fall * 7 + t * 3.2) * .5 + .5;
                float dash = Cut(.1, sin(a * 18 - t * 2.4));
                float haze = lerp(.42, .72, smoothstep(1, _Bite, r));
                col = half4(lerp(_Ink.rgb, _Violet.rgb, .35), 1) * haze;
                col = lerp(col, half4(_Violet.rgb, 1), Cut(.74, streak) * smoothstep(1.02, .82, r) * .85);
                col = lerp(col, half4(_Pink.rgb, 1), Cut(.955, r) * dash);
                col *= zone;
                // ---- inside the bright ring
                float k = r / _Bite;
                float arms = sin(a * 3 + fall * 5.5 + t * 6.5);
                half3 inner = lerp(_Ink.rgb, _Violet.rgb, Cut(-.35, arms));
                inner = lerp(inner, _Pink.rgb, Cut(.35, arms + (k - .6) * .5));
                inner = lerp(inner, _Gold.rgb, Cut(.86, arms + (.75 - k) * .55));
                inner = lerp(inner, _Hot.rgb, 1 - Cut(.45, k));
                inner = lerp(inner, half3(.008, 0, .02), 1 - Cut(.385 + .012 * sin(t * 11), k));
                col = lerp(col, half4(inner, 1), 1 - Cut(1, k));
                // the ring itself: ink on both sides so it reads on sand, snow and lava
                float ring = abs(k - 1);
                col = lerp(col, half4(_Ink.rgb, 1), 1 - Cut(.085, ring));
                col = lerp(col, half4(lerp(_Gold.rgb, _Hot.rgb, .5 + .5 * sin(a * 2 + t * 7)), 1), 1 - Cut(.05, ring));
                // it turns white as it falls shut
                col.rgb = lerp(col.rgb, _Hot.rgb * col.a, _Close * .85);
                return col;
            }
            ENDHLSL
        }
    }
}
