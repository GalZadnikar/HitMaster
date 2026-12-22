// A solid cartoon ribbon behind a shot: ink edge, three colours and a hot core, eaten away towards its end.
// Vertex colour red = how fresh the ribbon is (1 at the shot, 0 at its end), alpha = fade.
Shader "HitMaster/Toon Trail" {
    Properties {
        _Ink ("Ink edge", Color) = (.2,.03,.05,1)
        _Deep ("Outer", Color) = (.85,.12,.03,1)
        _Main ("Main", Color) = (1,.42,.05,1)
        _Bright ("Bright", Color) = (1,.8,.15,1)
        _Hot ("Core", Color) = (1,.98,.8,1)
        _Rough ("Ragged edges", Range(0,1.5)) = .8
        _Scroll ("Scroll speed", Range(0,8)) = 3
        _Lines ("Thin streaks", Range(0,1)) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink, _Deep, _Main, _Bright, _Hot;
                float _Rough, _Scroll, _Lines;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Varyings Vert(float3 p:POSITION, float2 uv:TEXCOORD0, half4 color:COLOR) {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p);
                o.uv = uv;
                o.color = color;
                return o;
            }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p) {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }
            float Cut(float edge, float v) { float w = max(fwidth(v), .001); return smoothstep(edge - w, edge + w, v); }
            half4 Frag(Varyings i):SV_Target {
                float fresh = i.color.r;
                float across = abs(i.uv.y * 2 - 1);
                float2 n = float2(i.uv.x * 2.4 + _Time.y * _Scroll, i.uv.y * 3.2);
                float noise = Noise(n) * .65 + Noise(n * 2.3 + 5) * .35;
                float f = 1 - across - noise * _Rough * (1.12 - fresh);
                f -= _Lines * .5 * Cut(.62, Noise(float2(i.uv.x * .7 + _Time.y * _Scroll * .5, i.uv.y * 11))) * (1 - fresh * .6);
                half3 col = lerp(_Ink.rgb, _Deep.rgb, Cut(.13, f));
                col = lerp(col, _Main.rgb, Cut(.27, f + fresh * .06));
                col = lerp(col, _Bright.rgb, Cut(.55, f + fresh * .16));
                col = lerp(col, _Hot.rgb, Cut(.83, f + fresh * .2));
                return half4(col, Cut(0, f) * smoothstep(0, .16, fresh) * i.color.a);
            }
            ENDHLSL
        }
    }
}
