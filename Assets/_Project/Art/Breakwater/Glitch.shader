// The GLITCH skin: a hero out of a broken computer. Every edge of the model glows (corner numbers of each triangle are in TEXCOORD3
// of its own meshes), bands of light run up the body, and now and then slices of him jump sideways and the colours come apart.
Shader "HitMaster/Glitch" {
    Properties {
        [MainTexture] _BaseMap ("Atlas", 2D) = "white" {}
        [Toggle] _SmoothHull ("Outline directions are in the tangents", Float) = 1
        [HideInInspector] _Cull ("Cull", Float) = 2
        _Deep ("Body in the shade", Color) = (.02,.015,.09,1)
        _Body ("Body in the light", Color) = (.07,.05,.27,1)
        _Low ("Edges below", Color) = (.05,.95,1,1)
        _High ("Edges above", Color) = (1,.16,.85,1)
        _Left ("Left ghost", Color) = (.0,.9,1,1)
        _Right ("Right ghost", Color) = (1,.05,.55,1)
        _Width ("Outline in metres", Range(0,.08)) = .036
        _Split ("How far the ghosts stand apart", Range(0,.1)) = .02
        _Fill ("Colour of the atlas that shines through", Range(0,1)) = .25
        _Lines ("Edges glow", Range(0,1)) = 1
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Deep, _Body, _Low, _High, _Left, _Right;
            float _Width, _SmoothHull, _Split, _Fill, _Lines;
        CBUFFER_END
        float _InkScale;
        float Hash1(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
        // 0 most of the time, 1 for a fifth of a second every few seconds. Only the shape jumps then: nothing gets brighter, so nothing blinks.
        float Burst() { float k = floor(_Time.y * .55); float at = frac(_Time.y * .55); return step(.3, Hash1(float2(k, 3))) * step(at, .11); }
        // sideways jump of the slice at this height, in metres
        float Jump(float y) {
            float tick = floor(_Time.y * 16);
            float slice = floor(y * 9 + Hash1(float2(tick, 7)) * 9);
            float r = Hash1(float2(slice, tick));
            return Burst() * step(.55, r) * (r * 2 - 1.55) * .3;
        }
        float4 Hull(float3 p, float3 normal, float4 tangent, float shift) {
            float3 n = TransformObjectToWorldNormal(lerp(normal,tangent.xyz,_SmoothHull));
            float3 world = TransformObjectToWorld(p);
            float3 view = TransformWorldToView(world);
            float height = 2 * max(.05, -view.z) / max(.01, abs(UNITY_MATRIX_P._m11));
            float k = _InkScale > 0 ? _InkScale : 1;
            float width = clamp(_Width * k, height * .0021 * k, height * .0028 * k);
            float2 side = mul((float3x3)UNITY_MATRIX_V, n).xy;
            float len = max(length(side), .0001);
            view.xy += side / len * saturate(len * 3) * width;
            float apart = max(_Split, height * .0022) * (1 + 2.5 * Burst());
            view.x += Jump(world.y) * (1 + shift * .35) + shift * apart;
            view.z -= width * .9 + .004 * (shift + 1);
            return TransformWViewToHClip(view);
        }
        ENDHLSL
        Pass {
            Name "Left"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            float4 V(float3 p:POSITION,float3 normal:NORMAL,float4 tangent:TANGENT):SV_POSITION { return Hull(p,normal,tangent,-1); }
            half4 F():SV_Target {return _Left;}
            ENDHLSL
        }
        Pass {
            Name "Right"
            Tags { "LightMode"="UniversalForward" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            float4 V(float3 p:POSITION,float3 normal:NORMAL,float4 tangent:TANGENT):SV_POSITION { return Hull(p,normal,tangent,1); }
            half4 F():SV_Target {return _Right;}
            ENDHLSL
        }
        Pass {
            Name "Body"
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
                float3 corner:TEXCOORD3;
                float2 at:TEXCOORD4;    // height over the ground, metres per picture height
            };
            Varyings Vert(float3 p:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0,float3 corner:TEXCOORD3) {
                Varyings o;
                float3 world=TransformObjectToWorld(p);
                float3 v=TransformWorldToView(world);
                v.x+=Jump(world.y);
                o.positionCS=TransformWViewToHClip(v);
                o.normal=TransformObjectToWorldNormal(normal);
                o.view=GetWorldSpaceNormalizeViewDir(world);
                o.uv=uv;
                o.corner=corner;
                o.at=float2(world.y,2*max(.05,-v.z)/max(.01,abs(UNITY_MATRIX_P._m11)));
                return o;
            }
            float Cut(float edge, float v) { float w = max(fwidth(v), .0008); return smoothstep(edge - w, edge + w, v); }
            float _HeroLamp; // global, 0 = none: a lamp from the camera's side, only in the menu (MenuStage)
            half4 Frag(Varyings i):SV_Target {
                float t=_Time.y, y=i.at.x;
                half3 n=normalize(i.normal);
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half value=max(max(albedo.r,albedo.g),albedo.b);
                half key=dot(n,normalize(GetMainLight().direction + half3(-.25,.42,-.18)));
                half lamp=dot(n,normalize(mul(half3(-.35,.45,.85),(half3x3)UNITY_MATRIX_V)))*_HeroLamp;
                half3 neon=lerp(_Low.rgb,_High.rgb,smoothstep(.15,1.75,y+.18*sin(t*1.3)));
                half3 col=lerp(_Deep.rgb,_Body.rgb,max(smoothstep(.01,.1,key),smoothstep(.42,.5,lamp))*.65+max(smoothstep(.6,.72,key),smoothstep(.8,.87,lamp)*.7)*.5);
                col+=neon*value*value*_Fill;

                // thin lines of a screen, never finer than the pixels can show
                float gap=max(.028,i.at.y*.006);
                float scan=Cut(.5,frac(y/gap-t*1.2));
                col*=.72+.28*scan;

                // glowing edges of the triangles; a wide band of light runs up over them
                float band=frac(y*.42-t*.42);
                band=smoothstep(.72,.97,band)*(1-smoothstep(.97,1,band));
                // at the rim of a small triangle the numbers run past its corners (anti-aliasing): without the limit it glows like a lamp
                float3 corner=saturate(i.corner);
                float3 w=max(fwidth(i.corner),.0001);
                float3 e=corner/w;
                // from far away the lines would melt into one bright patch: there the body shows its shape instead
                float close=1-smoothstep(.1,.42,max(w.x,max(w.y,w.z)));
                float near=min(e.x,min(e.y,e.z));
                float thick=1.1+max(0,.9*(.010/i.at.y)*100);
                float edge=(1-smoothstep(thick-.6,thick+.6,near))*_Lines*lerp(.3,1,close);
                float glow=exp(-min(corner.x,min(corner.y,corner.z))*11)*_Lines*lerp(.45,1,close);
                col+=neon*glow*(.2+.35*band);
                col=lerp(col,lerp(neon,1,.15+.25*band),edge*(.62+.2*band));
                col+=neon*band*.12;

                half rim=1-saturate(dot(n,normalize(i.view)));
                col=lerp(col,lerp(neon,1,.35),Cut(.7,rim)*.8);
                // never brighter than a painted colour, so the camera's bloom leaves him alone
                return half4(min(col,.92),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
