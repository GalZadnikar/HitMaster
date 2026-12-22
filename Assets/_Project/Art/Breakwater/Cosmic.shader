// The skin of the legendary hero: night sky with drifting nebula and twinkling stars, a hot pink edge, and a black hole
// turning in the belly. Everything is painted in the pose the body was modelled in (kept in TEXCOORD2 of its own mesh),
// so it stays on the skin while he moves. Same ink outline and hard light steps as HitMaster/League.
Shader "HitMaster/Cosmic" {
    Properties {
        [Toggle] _SmoothHull ("Outline directions are in the tangents", Float) = 1
        [HideInInspector] _BaseMap ("Unused", 2D) = "white" {}
        [HideInInspector] _Cull ("Cull", Float) = 2
        _Ink ("Outline", Color) = (.09,.02,.2,1)
        _Width ("Outline in metres", Range(0,.08)) = .032
        _Night ("Night", Color) = (.06,.03,.17,1)
        _Dusk ("Lit side", Color) = (.2,.09,.47,1)
        _Violet ("Nebula 1", Color) = (.42,.13,.95,1)
        _Pink ("Nebula 2", Color) = (1,.25,.72,1)
        _Gold ("Hot", Color) = (1,.74,.2,1)
        _Edge ("Edge light", Color) = (1,.42,.86,1)
        _Belly ("Belly: x, height, radius, speed", Vector) = (0,.63,.27,1)
        _Eyes ("Eyes: distance from the middle, height, size", Vector) = (.112,1.462,.06,0)
        _Stars ("Stars per metre", Float) = 9
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Ink, _Night, _Dusk, _Violet, _Pink, _Gold, _Edge;
            float4 _Belly, _Eyes;
            float _Width, _SmoothHull, _Stars;
        CBUFFER_END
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
                float3 view = TransformWorldToView(TransformObjectToWorld(p));
                float height = 2 * max(.05, -view.z) / max(.01, abs(UNITY_MATRIX_P._m11));
                float k = _InkScale > 0 ? _InkScale : 1;
                float width = clamp(_Width * k, height * .0021 * k, height * .0028 * k);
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
            Name "Sky"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Varyings {
                float4 positionCS:SV_POSITION;
                float3 rest:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half3 view:TEXCOORD2;
            };
            Varyings Vert(float3 p:POSITION,float3 normal:NORMAL,float3 rest:TEXCOORD2) {
                Varyings o;
                float3 world=TransformObjectToWorld(p);
                o.positionCS=TransformWorldToHClip(world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.view=GetWorldSpaceNormalizeViewDir(world);
                o.rest=rest;
                return o;
            }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p) {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }
            float Cut(float edge, float v) { float w = max(fwidth(v), .0008); return smoothstep(edge - w, edge + w, v); }
            // four-pointed stars, one per cell at most
            float Stars(float2 p, float t) {
                float2 cell = floor(p), f = frac(p) - .5;
                float seed = Hash(cell + 3.7);
                float size = lerp(.1, .3, Hash(cell + 5.3));
                f -= (float2(Hash(cell), Hash(cell + 9.1)) - .5) * (1 - 2 * size);    // never over the edge of its cell
                size *= .65 + .35 * sin(t * (1.5 + seed * 3) + seed * 40);
                float star = size * size * .16 - abs(f.x) * abs(f.y);
                return step(.42, seed) * Cut(0, star) * step(max(abs(f.x), abs(f.y)), size);
            }
            float _HeroLight;
            float _HeroLamp; // global, 0 = none: a lamp from the camera's side, only in the menu (MenuStage)
            half4 Frag(Varyings i):SV_Target {
                float t = _Time.y;
                half3 n=normalize(i.normal);
                half key=dot(n,normalize(GetMainLight().direction + half3(-.25,.42,-.18)));
                half lamp=dot(n,normalize(mul(half3(-.35,.45,.85),(half3x3)UNITY_MATRIX_V)))*_HeroLamp;
                half lit=max(smoothstep(.01,.1,key),smoothstep(.42,.5,lamp));
                half3 col=lerp(_Night.rgb,_Dusk.rgb,lit);

                // the side the skin faces in the modelled pose decides which plane the sky is painted on
                float3 r=i.rest;
                float2 p=float2(r.x + r.y * .55, r.z + r.y * .3);
                float cloud=Noise(p*3.1+float2(t*.11,-t*.07))*.62+Noise(p*6.7+float2(-t*.09,t*.12)+4)*.38;
                col=lerp(col,_Violet.rgb*(.55+.45*lit),Cut(.53,cloud)*.75);
                col=lerp(col,_Pink.rgb*(.55+.45*lit),Cut(.66,cloud)*.8);
                // stars lie flat on the face they are on
                float3 side=abs(cross(ddx(r),ddy(r)));
                float2 q=side.y>=side.x&&side.y>=side.z?r.xz:side.x>=side.z?r.yz+3:r.xy+7;
                col+=Stars(q*_Stars,t)*lerp(_Gold.rgb,1,.6);
                col+=Stars(q*_Stars*1.9+17,t*1.3)*.6;

                // the black hole in the belly
                float2 b=float2(r.x-_Belly.x,(r.z-_Belly.y)*1.02)/_Belly.z;
                float d=length(b)+step(-.05,r.y)*9;
                float a=atan2(b.y,b.x), turn=t*_Belly.w;
                float arms=sin(a*3+log(max(d,.05))*5.5+turn*4.2);
                half3 disc=lerp(_Violet.rgb*.55,_Pink.rgb,Cut(-.25,arms));
                disc=lerp(disc,_Gold.rgb,Cut(.55,arms+(.75-d)*.9));
                disc=lerp(disc,half3(1,.97,.85),1-Cut(.52,d));
                disc=lerp(disc,half3(.01,0,.03),1-Cut(.44+.015*sin(t*5),d));
                col=lerp(col,_Ink.rgb*.5,1-Cut(1.1,d));
                col=lerp(col,disc,1-Cut(1,d));
                col+=_Pink.rgb*saturate(1.75-d)*saturate(d-1.02)*.55;

                // two burning eyes over the jaw; they blink now and then
                float2 e=float2(abs(r.x)-_Eyes.x,r.z-_Eyes.y)/_Eyes.z;
                float blink=1-.92*smoothstep(.96,.985,sin(t*1.45)*sin(t*.53+1.2)+.02);
                e.y/=max(.05,blink);
                float brow=e.y+e.x*-.42-.38;                                       // slanted towards the middle: hungry
                float eye=max(length(e*float2(.8,1.25))-1,brow);
                float face=step(r.y,-.02)*step(1.2,r.z);
                float shade=length(float2(r.x,(r.z-_Eyes.y+.035)*1.55))/.215;               // a dark face, so the eyes burn
                col=lerp(col,_Ink.rgb*.55,(1-smoothstep(.72,1.02,shade))*.94*face);
                col=lerp(col,_Gold.rgb,(1-Cut(0,eye))*face);
                col=lerp(col,half3(1,.99,.9),(1-Cut(-.42,eye))*face);
                col+=half3(1,.35,.75)*saturate(1-eye*.9)*face*(.3-.2*_HeroLamp)*step(0,eye);

                // hot edge
                half rim=1-saturate(dot(n,normalize(i.view)));
                col=lerp(col,_Edge.rgb,Cut(.7,rim)*.9*smoothstep(-.7,.1,key)*saturate(d-.9));
                col=lerp(col,lerp(_Violet.rgb*1.5,1,.35),smoothstep(.86,.9,key)*.2*saturate(d-.9)*(1-step(1.2,r.z)));   // violet, not grey; none on the head, it hid the eyes
                return half4(col*(1+_HeroLight*.5),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
