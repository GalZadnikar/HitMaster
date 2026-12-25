// The clear block around a frozen hero (IceBlock): flat facets to look through, brighter where they catch the light and towards the edges.
Shader "HitMaster/Ice Shell" {
    Properties {
        _Clear ("How much covers what is inside", Range(0,1)) = .34
        _Rim ("Edges", Color) = (1,1,1,1)
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Rim;
                float _Clear;
            CBUFFER_END
            struct Varyings { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; float4 color:TEXCOORD1; };
            Varyings Vert(float3 p:POSITION, float4 color:COLOR) {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.world);
                o.color = color;
                return o;
            }
            half4 Frag(Varyings i):SV_Target {
                float3 v = normalize(GetCameraPositionWS() - i.world);
                float3 n = normalize(cross(ddx(i.world), ddy(i.world)));
                n *= sign(dot(n, v));
                float light = dot(n, normalize(float3(-.35, .85, -.45)));
                float lit = smoothstep(.55, .75, light), rim = pow(1 - saturate(dot(n, v)), 2.2);
                float3 col = lerp(i.color.rgb, _Rim.rgb, saturate(lit * .34 + rim));
                // two bands of light run across it, like on glass
                float band = frac((i.world.x * .55 + i.world.y) * .62 + i.world.z * .2);
                float shine = max(smoothstep(.055, .035, abs(band - .5)), smoothstep(.025, .01, abs(band - .615)));
                float a = saturate(_Clear + lit * .3 + rim * .7 + shine * .22) * i.color.a;
                return half4(lerp(col, _Rim.rgb, shine * .6), a);
            }
            ENDHLSL
        }
    }
}
