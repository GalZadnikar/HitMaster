// The MAGMA skin: black rock that is cracked all over, with lava glowing and flowing in the cracks. Painted in the pose the body was
// modelled in (TEXCOORD2 of its own mesh, or the mesh itself for stiff parts), so the cracks stay in place while he moves.
Shader "HitMaster/Magma" {
    Properties {
        [HideInInspector] _BaseMap ("Unused", 2D) = "white" {}
        [Toggle] _SmoothHull ("Outline directions are in the tangents", Float) = 1
        [Toggle] _Rest ("Modelled pose is in TEXCOORD2", Float) = 1
        [HideInInspector] _Cull ("Cull", Float) = 2
        _Ink ("Outline", Color) = (.07,.015,.03,1)
        _Width ("Outline in metres", Range(0,.08)) = .034
        _Rock ("Rock in the shade", Color) = (.055,.03,.06,1)
        _Lit ("Rock in the light", Color) = (.2,.115,.16,1)
        _Red ("Cool lava", Color) = (.85,.06,.02,1)
        _Orange ("Lava", Color) = (1,.36,.03,1)
        _Hot ("Hottest", Color) = (1,.93,.5,1)
        _Cells ("Cracks per metre", Float) = 4.2
        _Heat ("Heat", Range(0,1)) = .45
        _Core ("Core: x, height, radius", Vector) = (0,.72,0,0)
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Ink, _Rock, _Lit, _Red, _Orange, _Hot;
            float4 _Core;
            float _Width, _SmoothHull, _Rest, _Cells, _Heat;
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
            Name "Rock"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float _HeroLight;
            float _HeroLamp; // global, 0 = none: a lamp from the camera's side, only in the menu (MenuStage)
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
                o.rest=lerp(p,rest,_Rest);
                return o;
            }
            float2 Hash2(float2 p) { float3 a = frac(p.xyx * float3(123.34, 234.34, 345.65)); a += dot(a, a + 34.45); return frac(float2(a.x * a.y, a.y * a.z)); }
            float Noise(float2 p) {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash2(i).x, Hash2(i + float2(1,0)).x, f.x), lerp(Hash2(i + float2(0,1)).x, Hash2(i + 1).x, f.x), f.y);
            }
            float Cut(float edge, float v) { float w = max(fwidth(v), .0008); return smoothstep(edge - w, edge + w, v); }
            // distance to the border between two plates of rock, and which plate it is
            float3 Plates(float2 p) {
                float2 i = floor(p), f = frac(p);
                float a = 9, b = 9;
                float2 id = 0;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
                    float2 g = float2(x, y), h = Hash2(i + g);
                    float2 r = g + .12 + .76 * h - f;
                    float d = dot(r, r);
                    if (d < a) { b = a; a = d; id = h; }
                    else if (d < b) b = d;
                }
                return float3(sqrt(b) - sqrt(a), id);
            }
            half4 Frag(Varyings i):SV_Target {
                float t=_Time.y;
                half3 n=normalize(i.normal);
                half key=dot(n,normalize(GetMainLight().direction + half3(-.25,.42,-.18)));
                half lamp=dot(n,normalize(mul(half3(-.35,.45,.85),(half3x3)UNITY_MATRIX_V)))*_HeroLamp;
                half lit=max(smoothstep(.01,.1,key),smoothstep(.42,.5,lamp));
                float3 r=i.rest;
                float2 p=float2(r.x + r.y * .55, r.z + r.y * .3) * _Cells;
                p+=(float2(Noise(p*1.7),Noise(p*1.7+9))-.5)*.5;           // crooked edges
                float3 plate=Plates(p);

                // slow waves of heat run up the body; the cracks open and close with them
                float wave=Noise(float2(p.x*.42,p.y*.42-t*.55))*.65+Noise(p*.9-float2(0,t*.9))*.35;
                float heat=saturate(_Heat+(wave-.5)*1.5);
                float core=_Core.z>0?saturate(1.4-length(float2(r.x-_Core.x,r.z-_Core.y))/_Core.z)*step(r.y,.02):0;
                heat=saturate(heat+core*.8);
                float open=lerp(.045,.24,heat*heat)+core*.18;

                // rock: every plate has its own shade and a light upper edge
                half3 col=lerp(_Rock.rgb,_Lit.rgb,lit)*(.72+.6*plate.y);
                col+=_Lit.rgb*max(smoothstep(.62,.72,key),smoothstep(.72,.79,lamp)*.8)*.55;
                float edge=plate.x;
                col=lerp(col,_Red.rgb*.42,(1-smoothstep(open,open+.2,edge))*(.35+.65*heat));   // glow on the rock beside a crack
                float flow=Noise(p*2.6+float2(t*.35,-t*1.1));
                half3 lava=lerp(_Red.rgb,_Orange.rgb,Cut(.3,heat*.6+flow*.45));
                lava=lerp(lava,_Hot.rgb,Cut(.58,heat*.55+flow*.35+(open-edge)*.9));
                col=lerp(col,lava,1-Cut(open,edge));

                half rim=1-saturate(dot(n,normalize(i.view)));
                col=lerp(col,_Orange.rgb,Cut(.74,rim)*smoothstep(-.6,.2,key)*.85);
                return half4(col*(1+_HeroLight*.5),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
