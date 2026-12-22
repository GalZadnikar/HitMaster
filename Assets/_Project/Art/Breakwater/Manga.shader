// The INK skin: a hero drawn in black ink on paper. Dots for the half tones, hatching in the shade, and an outline that is drawn
// anew eight times a second, like in a hand-made film. Colours that are strong and red in the atlas can stay red.
Shader "HitMaster/Manga" {
    Properties {
        [MainTexture] _BaseMap ("Atlas", 2D) = "white" {}
        [Toggle] _SmoothHull ("Outline directions are in the tangents", Float) = 1
        [HideInInspector] _Cull ("Cull", Float) = 2
        _Ink ("Ink", Color) = (.045,.035,.06,1)
        _Paper ("Paper", Color) = (1,.975,.92,1)
        _Red ("The one colour", Color) = (.95,.08,.13,1)
        _Keep ("How much of the reds stays", Range(0,1)) = 0
        _Dark ("Darkness of the atlas colours", Range(0,1)) = .35
        _Width ("Outline in metres", Range(0,.12)) = .05
        _Dot ("Size of a dot in metres", Range(.01,.2)) = .052
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Ink, _Paper, _Red;
            float _Width, _SmoothHull, _Keep, _Dark, _Dot;
        CBUFFER_END
        float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
        // a new drawing every eighth of a second
        float Drawing() { return floor(_Time.y * 8); }
        ENDHLSL
        Pass {
            Name "Ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex InkVert
            #pragma fragment InkFrag
            float _InkScale;
            float4 InkVert(float3 p:POSITION,float3 normal:NORMAL,float4 tangent:TANGENT):SV_POSITION {
                float3 n = TransformObjectToWorldNormal(lerp(normal,tangent.xyz,_SmoothHull));
                float3 world = TransformObjectToWorld(p);
                float3 view = TransformWorldToView(world);
                float height = 2 * max(.05, -view.z) / max(.01, abs(UNITY_MATRIX_P._m11));
                float k = _InkScale > 0 ? _InkScale : 1;
                float width = clamp(_Width * k, height * .0026 * k, height * .0042 * k);
                // the pen presses harder here and there
                float t = Drawing();
                float press = sin(p.x * 19 + t * 2.1) + sin(p.y * 23 - t * 3.7) + sin(p.z * 17 + t * 1.3);
                width *= 1 + .22 * press;
                float2 side = mul((float3x3)UNITY_MATRIX_V, n).xy;
                float len = max(length(side), .0001);
                view.xy += side / len * saturate(len * 3) * width;
                view.z -= width * .9;
                return TransformWViewToHClip(view);
            }
            half4 InkFrag():SV_Target {return _Ink;}
            ENDHLSL
        }
        Pass {
            Name "Paper"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Varyings {
                float4 positionCS:SV_POSITION;
                float2 uv:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half3 view:TEXCOORD2;
                float3 sheet:TEXCOORD3;    // metres on a sheet of paper that goes along with the hero; z = height of the picture in metres
            };
            Varyings Vert(float3 p:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0) {
                Varyings o;
                float3 world=TransformObjectToWorld(p);
                o.positionCS=TransformWorldToHClip(world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.view=GetWorldSpaceNormalizeViewDir(world);
                o.uv=uv;
                float3 v=TransformWorldToView(world), at=TransformWorldToView(UNITY_MATRIX_M._m03_m13_m23);
                float height=2*max(.05,-at.z)/max(.01,abs(UNITY_MATRIX_P._m11));
                o.sheet=float3(v.xy*(at.z/min(v.z,-.05))-at.xy,height);
                return o;
            }
            float Cut(float edge, float v) { float w = max(fwidth(v), .0008); return smoothstep(edge - w, edge + w, v); }
            half4 Frag(Varyings i):SV_Target {
                half3 n=normalize(i.normal);
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half value=dot(albedo,half3(.35,.5,.15));
                // a drawing is lit from the upper left of the page, with only a little of the arena's own light
                half3 lamp=mul(half3(-.5,.62,.6),(half3x3)UNITY_MATRIX_V);
                half key=lerp(dot(n,normalize(GetMainLight().direction + half3(-.25,.42,-.18))),dot(n,normalize(lamp)),.72);
                half rim=1-saturate(dot(n,normalize(i.view)));

                // never smaller than a few pixels, so the pattern stays a pattern from far away
                float cell=max(_Dot,i.sheet.z*.006);
                float2 q=i.sheet.xy/cell;
                float t=Drawing();

                // dots at 45 degrees: they grow with the darkness
                float2 d=float2(q.x+q.y,q.x-q.y)*.7071;
                float dist=length(frac(d)-.5);
                float dark=saturate((1-value)*_Dark+(.32-key)*.62);
                float size=sqrt(saturate(dark-.06))*.78;
                float ink=1-Cut(size,dist);
                ink*=step(.09,dark);

                // hatching where the light doesn't reach: lines of uneven thickness
                float stroke=abs(frac((q.x*.62+q.y*.9)*.8+.06*sin(q.x*.7+t))-.5);
                float deep=saturate((-.08-key)*2.4);
                ink=max(ink,(1-Cut(.12+.4*deep,stroke))*step(.02,deep));
                // the darkest side is all ink, with a thin light edge so arms and body stay apart
                ink=max(ink,Cut(.62,-key+value*-.12));
                ink*=1-Cut(.86,rim)*step(key,-.2);
                // features that are black in the atlas stay black
                ink=max(ink,1-Cut(.075,value));
                half3 col=lerp(_Paper.rgb,_Ink.rgb,ink);

                // reds, flat with a black shade
                half red=saturate((albedo.r-max(albedo.g,albedo.b)*1.6)*3)*_Keep;
                half3 warm=lerp(_Red.rgb,_Ink.rgb,Cut(.5,(1-Cut(.3,dist))*step(key,.1)+Cut(.35,-key)));
                col=lerp(col,warm,Cut(.3,red));
                return half4(col,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
