Shader "HitMaster/League" {
    Properties {
        [MainTexture] _BaseMap ("Monster atlas", 2D) = "white" {}
        [Toggle] _SmoothHull ("Use welded glove normals in tangents", Float) = 0
        [HideInInspector] _Cull ("Cull", Float) = 2
        _Ink ("Outline", Color) = (.065,.05,.16,1)
        _Width ("Outline in metres", Range(0,.08)) = .032
        _Rim ("Edge light", Color) = (.75,.92,1,1)
        _Team ("Team accent", Color) = (.1,.5,1,1)
        _Accent ("Team tint", Range(0,1)) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Ink, _Rim, _Team;
            float _Width, _Accent, _SmoothHull;
        CBUFFER_END
        ENDHLSL
        Pass {
            Name "Ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex InkVert
            #pragma fragment InkFrag
            float _InkScale; // global, 0 = normal: thicker lines for pictures that are shown small (hero cards)
            float4 InkVert(float3 p:POSITION,float3 normal:NORMAL,float4 tangent:TANGENT):SV_POSITION {
                float3 n = TransformObjectToWorldNormal(lerp(normal,tangent.xyz,_SmoothHull));
                float3 view = TransformWorldToView(TransformObjectToWorld(p));
                // Even line on screen: _Width in metres, but never thinner or thicker than a share of the
                // picture's height. So a hero up close and one across the water have the same clean line.
                float height = 2 * max(.05, -view.z) / max(.01, abs(UNITY_MATRIX_P._m11));
                float k = _InkScale > 0 ? _InkScale : 1;
                float width = clamp(_Width * k, height * .0021 * k, height * .0028 * k);
                float2 side = mul((float3x3)UNITY_MATRIX_V, n).xy;
                float len = max(length(side), .0001);
                view.xy += side / len * saturate(len * 3) * width;
                // a little further away than the surface: no stray lines across the body, only the silhouette
                view.z -= width * .9;
                return TransformWViewToHClip(view);
            }
            half4 InkFrag():SV_Target {return _Ink;}
            ENDHLSL
        }
        Pass {
            Name "Cel"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float _HeroLight; // global, 0 = normal: a little more light in the menu (MenuStage)
            float _HeroLamp; // global, 0 = none: a lamp from the camera's side, only in the menu (MenuStage)
            struct Varyings {
                float4 positionCS:SV_POSITION;
                float2 uv:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half3 view:TEXCOORD2;
            };
            Varyings Vert(float3 p:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0) {
                Varyings o;
                float3 world=TransformObjectToWorld(p);
                o.positionCS=TransformWorldToHClip(world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.view=GetWorldSpaceNormalizeViewDir(world);
                o.uv=uv;
                return o;
            }
            half4 Frag(Varyings i):SV_Target {
                half3 n=normalize(i.normal);
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half value=max(max(albedo.r,albedo.g),albedo.b);
                half3 base=lerp(albedo,_Team.rgb*(.54h+value),_Accent);
                half key=dot(n,normalize(GetMainLight().direction + half3(-.25,.42,-.18)));
                half lamp=dot(n,normalize(mul(half3(-.35,.45,.85),(half3x3)UNITY_MATRIX_V)))*_HeroLamp;
                half3 shade=lerp(half3(.43,.34,.58)+half3(.15,.15,.12)*_HeroLamp,half3(.94,.88,1.04),max(smoothstep(.01,.1,key),smoothstep(.42,.5,lamp)));
                shade+=half3(.48,.43,.32)*max(smoothstep(.68,.76,key),smoothstep(.72,.79,lamp)*.8);
                half rim=1-saturate(dot(n,normalize(i.view)));
                half edge=smoothstep(.58,.78,rim)*smoothstep(-.5,.4,key);
                return half4((base*shade+_Rim.rgb*edge*.22h)*(1+_HeroLight),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
