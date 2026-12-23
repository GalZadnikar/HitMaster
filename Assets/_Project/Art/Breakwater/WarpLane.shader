// Arrows on the ground in front of a warp gate: a shot is about to come out here and will fly this way. On the strip mesh of
// the aim lines (1 wide, 1 long). _Lane: how close it is (0..1), how visible, length and width in metres.
Shader "HitMaster/Warp Lane" {
    Properties {
        _Tint ("Thrower's colour", Color) = (1,.3,.3,1)
        _Lane ("Close, visible, length, width", Vector) = (0,1,10,1.2)
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float4 _Lane;
            CBUFFER_END
            struct V { float4 at:SV_POSITION; float2 p:TEXCOORD0; };
            V Vert(float3 p:POSITION) {
                V o;
                o.at = TransformObjectToHClip(p);
                o.p = float2(p.x * _Lane.w, p.z * _Lane.z);     // metres: across, along
                return o;
            }
            half4 Frag(V i):SV_Target {
                float across = abs(i.p.x), far = i.p.y, half_ = _Lane.w * .5;
                float run = far / 1.15 + across * .62 - _Time.y * 3.4;
                float soft = max(fwidth(run), .01);
                float arrow = 1 - smoothstep(.21 - soft, .21 + soft, abs(frac(run) - .5));
                float inside = half_ - across, aa = max(fwidth(across), .004) * 1.3;
                float body = smoothstep(0, aa, inside);
                float edge = body * (1 - smoothstep(.05, .05 + aa, inside));
                // it fills up from the gate on
                float filled = 1 - smoothstep(0, .5, far - _Lane.x * _Lane.z * 1.15 - .4);
                float fade = saturate(1.15 - far / max(.1, _Lane.z)) * filled;
                float a = max(edge * .95, body * (.30 + .62 * arrow)) * fade * _Lane.y;
                half3 col = lerp(_Tint.rgb * lerp(.75, 1.25, arrow), 1, .10 * arrow + .30 * edge) * (1 + .45 * _Lane.x);
                return half4(col, saturate(a));
            }
            ENDHLSL
        }
    }
}
