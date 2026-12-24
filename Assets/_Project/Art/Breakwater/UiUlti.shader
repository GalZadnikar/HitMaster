// The middle of the ulti button (a RawImage with the hero's ulti picture as its texture). While it charges, a bright liquid rises
// in it: under the surface the picture has its colours, above it is only a shadow. When it is full, light turns behind the picture.
Shader "HitMaster/UI Ulti" {
    Properties {
        [PerRendererData] _MainTex ("The ulti's picture", 2D) = "white" {}
        _Dark ("Empty, middle", Color) = (.15,.08,.32,1)
        _Darker ("Empty, edge", Color) = (.06,.02,.16,1)
        _Low ("Liquid, bottom", Color) = (.36,.10,.86,1)
        _High ("Liquid, surface", Color) = (.98,.32,.86,1)
        _Foam ("Light on the surface", Color) = (1,.86,1,1)
        _Fill ("How full", Range(0,1)) = .5
        _Ready ("Full and ready", Range(0,1)) = 0
        _Size ("Size of the picture", Range(.5,1.4)) = .84
        _Clock ("Time", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Dark, _Darker, _Low, _High, _Foam;
            float _Fill, _Ready, _Size, _Clock;
            struct Input { float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 q:TEXCOORD0; };

            Varyings Vert(Input v) {
                Varyings o;
                o.positionCS = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.q = v.uv * 2 - 1;
                return o;
            }

            float Cut(float edge, float v) { float w = max(fwidth(v), .002); return smoothstep(edge - w, edge + w, v); }
            float Hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

            half4 Frag(Varyings i):SV_Target {
                float2 q = i.q;
                float d = length(q), t = _Clock;
                float disc = 1 - Cut(.985, d);

                // ---- the liquid: two waves that run against each other, calm when it is nearly empty or full
                float calm = saturate(_Fill * 8) * saturate((1 - _Fill) * 8);
                float level = lerp(-1.08, 1.12, _Fill);
                float wave = (.055 * sin(q.x * 5.2 + t * 3.1) + .035 * sin(q.x * 9.1 - t * 4.3)) * calm;
                float under = Cut(0, level + wave - q.y);
                float back = Cut(0, level + (.06 * sin(q.x * 4.1 - t * 2.3 + 1.7)) * calm + .05 - q.y);

                half3 col = lerp(_Dark.rgb, _Darker.rgb, smoothstep(.2, 1, d));
                float depth = saturate((level - q.y) * .62);
                half3 liquid = lerp(_High.rgb, _Low.rgb, depth);
                col = lerp(col, liquid * .55, back);
                col = lerp(col, liquid, under);
                // the light along the surface
                float skin = 1 - saturate(abs(level + wave - q.y - .03) / .045);
                col = lerp(col, _Foam.rgb, Cut(.35, skin) * under * calm);
                // bubbles
                for (int k = 0; k < 5; k++) {
                    float life = frac(t * (.22 + .13 * Hash(k + 3.)) + Hash(k + 1.));
                    float2 at = float2((Hash(k * 7. + floor(t * (.22 + .13 * Hash(k + 3.)) + Hash(k + 1.))) - .5) * 1.4 + .05 * sin(t * 4 + k), lerp(-1.1, level - .06, life));
                    float r = .035 + .05 * Hash(k + 11.);
                    float b = length(q - at);
                    col = lerp(col, lerp(liquid, _Foam.rgb, .6), (1 - Cut(r, b)) * Cut(r * .55, b) * under * calm);
                }

                // ---- full: rays that turn, and rings that run outwards
                float a = atan2(q.y, q.x);
                float ray = Cut(.1, sin(a * 7 + t * .8));
                float ring = Cut(.72, sin(d * 9 - t * 2.6));
                half3 bright = lerp(half3(1,.42,.86), half3(.56,.13,.95), smoothstep(.1, 1, d));
                bright = lerp(bright, half3(1,.72,.95), ray * .3);
                bright = lerp(bright, half3(1,.9,1), ring * .1 * (1 - d));
                bright = lerp(bright, half3(1,.97,.8), .85 * smoothstep(.62, 0, d));
                col = lerp(col, bright, _Ready);

                // ---- the picture
                float size = _Size * (1 + _Ready * .03 * sin(t * 4));
                float2 uv = q / size * .5 + .5;
                float inside = step(abs(q.x / size), .995) * step(abs(q.y / size), .995);
                half4 pic = tex2D(_MainTex, saturate(uv)) * inside;
                half grey = dot(pic.rgb, half3(.3, .59, .11));
                half3 off = lerp(half3(.2,.12,.42), half3(.55,.45,.8), grey);
                float lit = max(under, _Ready);
                col = lerp(col, lerp(off, pic.rgb, lit), pic.a * lerp(.9, 1, lit));

                // a shade along the edge: it lies deep in its frame
                col *= lerp(1, .55, smoothstep(.72, 1, d) * saturate(.5 + q.y * .5 + .3));
                half alpha = disc * i.color.a;
                return half4(col * i.color.rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
