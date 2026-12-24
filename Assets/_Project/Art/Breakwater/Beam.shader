// A charged beam on a LineRenderer: ink edge, three colours and a white core, with sparks of lightning winding around it.
// Vertex alpha = how fresh it is (1 when it fires, 0 when it is gone).
Shader "HitMaster/Beam" {
    Properties {
        _Ink ("Ink edge", Color) = (.02,.08,.32,1)
        _Deep ("Outer", Color) = (.07,.4,.91,1)
        _Main ("Main", Color) = (.18,.82,1,1)
        _Bright ("Bright", Color) = (.72,.96,1,1)
        _Hot ("Core", Color) = (1,1,1,1)
        _Speed ("Speed", Range(0,40)) = 18
        _Rough ("Ragged edges", Range(0,1)) = .3
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink, _Deep, _Main, _Bright, _Hot;
                float _Speed, _Rough;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; half4 color:COLOR; };
            Varyings Vert(float3 p:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR) {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.world);
                o.uv = uv;
                o.color = color;
                return o;
            }
            float Hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float Noise(float x) { float i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(Hash(i), Hash(i + 1), f); }
            float Cut(float edge, float v) { float w = max(fwidth(v), .001); return smoothstep(edge - w, edge + w, v); }
            half4 Frag(Varyings i):SV_Target {
                // metres along the beam: the arena is seen from one side, so depth plus width is enough
                float along = i.world.z * .9 + i.world.x * .6, t = _Time.y * _Speed, y = i.uv.y * 2 - 1, fresh = i.color.a;
                float edge = (Noise(along * 3 - t * 2) - .5) * .3 + (Noise(along * 9 + t * 3) - .5) * .18;
                float f = .74 - abs(y) + edge * _Rough;
                half4 col = half4(_Ink.rgb, 1) * Cut(0, f);
                col.rgb = lerp(col.rgb, _Deep.rgb, Cut(.07, f) * col.a);
                col.rgb = lerp(col.rgb, _Main.rgb, Cut(.2, f) * col.a);
                col.rgb = lerp(col.rgb, _Bright.rgb, Cut(.36, f - (1 - fresh) * .1) * col.a);
                col.rgb = lerp(col.rgb, _Hot.rgb, Cut(.5, f - (1 - fresh) * .16) * col.a);
                // two bolts that wind around it
                for (int k = 0; k < 2; k++) {
                    float bolt = (Noise(along * 2.1 - t * (.7 + k * .3) + k * 17) - .5) * 1.9 + (Noise(along * 7 + t * .9 + k * 31) - .5) * .5;
                    float d = abs(y - bolt * .82);
                    float on = Cut(.32, Noise(along * .8 + t * .35 + k * 9)) * fresh;
                    float thin = (1 - Cut(.085, d)) * on, wide = (1 - Cut(.15, d)) * on;
                    col = lerp(col, half4(_Ink.rgb, 1), wide * (1 - col.a));
                    col = lerp(col, half4(_Hot.rgb, 1), thin);
                }
                float glow = saturate(1 - abs(y));
                col.rgb += _Main.rgb * glow * glow * .5 * (1 - col.a) * fresh;
                return col * saturate(fresh * 4);
            }
            ENDHLSL
        }
    }
}
