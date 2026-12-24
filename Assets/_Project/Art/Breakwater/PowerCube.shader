// The bonus box: a cube of coloured glass with the bonus's sign floating in it. Nothing is really see-through: the glass is painted,
// so it is one opaque thing with an outline like the heroes, and the sign always looks at the camera.
// The mesh is a cube with round edges, its middle in the origin (HitMasterBuilder.Cube.cs). PowerCube.Dress sets the colours, sign and cracks.
Shader "HitMaster/Power Cube" {
    Properties {
        [MainColor] _BaseColor ("Colour of the bonus", Color) = (.35,1,.92,1)
        _Deep ("Its colour in the depth", Color) = (.09,.61,.88,1)
        [NoScaleOffset] _Sign ("All signs side by side, as distances to their edge (HitMasterBuilder.Cube.cs)", 2D) = "black" {}
        _SignRect ("The one to show (x, y, width, height)", Vector) = (0,0,.125,.25)
        _SignSize ("Its size in metres, with the empty room around it", Float) = 1.03
        _Spread ("What the distances in the texture reach, in sizes of the sign", Float) = .25
        _Half ("Half of the cube's side", Float) = .56
        [NoScaleOffset] _Cracks ("Cracks, as distances to their edge (Tools/draw_cube_cracks.py)", 2D) = "black" {}
        _Crack ("Cracks: how much is broken", Range(0,1)) = 0
        _Match ("1 = in a match, whose colour grading makes everything bright darker", Range(0,1)) = 0
        _Flash ("Hit: white", Range(0,1)) = 0
        _Ink ("Outline", Color) = (.066,.05,.16,1)
        _Width ("Outline in metres", Range(0,.08)) = .034
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _Deep, _Ink;
            float4 _SignRect;
            float _SignSize, _Spread, _Half, _Crack, _Flash, _Match, _Width;
        CBUFFER_END
        ENDHLSL
        Pass {
            Name "Ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex InkVert
            #pragma fragment InkFrag
            float4 InkVert(float3 p:POSITION, float3 normal:NORMAL):SV_POSITION {
                float3 n = TransformObjectToWorldNormal(normal);
                float3 view = TransformWorldToView(TransformObjectToWorld(p));
                float height = 2 * max(.05, -view.z) / max(.01, abs(UNITY_MATRIX_P._m11));
                float width = clamp(_Width, height * .0021, height * .0056);
                float2 side = mul((float3x3)UNITY_MATRIX_V, n).xy;
                float len = max(length(side), .0001);
                view.xy += side / len * saturate(len * 3) * width;
                view.z -= width * .9;
                return TransformWViewToHClip(view);
            }
            half4 InkFrag():SV_Target { return _Ink; }
            ENDHLSL
        }
        Pass {
            Name "Glass"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            TEXTURE2D(_Sign);
            TEXTURE2D(_Cracks);     // both read with sampler_LinearClamp, which comes with Core.hlsl
            struct Varyings {
                float4 positionCS:SV_POSITION;
                float3 view:TEXCOORD0;
                float3 object:TEXCOORD1;
                float3 normal:TEXCOORD2;
            };
            Varyings Vert(float3 p:POSITION, float3 normal:NORMAL) {
                Varyings o;
                float3 world = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(world);
                o.view = TransformWorldToView(world);
                o.object = p;
                o.normal = normal;
                return o;
            }
            // how far a place (metres around the middle of the cube) lies inside the sign; negative = outside
            float SignAt(float2 q) {
                float2 uv = clamp(q / _SignSize + .5, .02, .98);
                return (SAMPLE_TEXTURE2D(_Sign, sampler_LinearClamp, _SignRect.xy + uv * _SignRect.zw).r - .5) * _SignSize * _Spread;
            }
            // how far a place lies inside a crack that grows out of 'from'; side: 0 = the left half of the picture, 1 = the right one
            float CrackAt(float2 q, float2 from, float side, float reach) {
                float2 uv = clamp(q / 1.6 + .5, .004, .996);
                uv.x = (uv.x + side) * .5;
                return min((SAMPLE_TEXTURE2D(_Cracks, sampler_LinearClamp, uv).r - .5) * .1, (reach - distance(q, from)) * .25);
            }
            half4 Frag(Varyings i):SV_Target {
                // q: metres around the middle of the cube, on the plane through it that faces the camera; it stretches along with the cube
                float3 c = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                float2 q = (i.view.xy / -i.view.z - c.xy / -c.z) * -c.z;
                q /= float2(length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)), length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21)));
                float r = length(q), a = atan2(q.y, q.x), px = max(fwidth(q.x) + fwidth(q.y), .0008) * .75;
                float t = _Time.y;
                float3 n = normalize(i.normal), m = abs(n);
                float3 eye = TransformWorldToObject(GetCameraPositionWS());

                // ---- the glass: the bonus's colour, deeper towards the edge, a light in the middle and two crescents that turn in it.
                // All mixing happens on the square root of the light, close to how a painter's colours mix
                half3 base = sqrt(_BaseColor.rgb), light = lerp(base, 1, .62);
                half3 col = lerp(base, sqrt(_Deep.rgb), saturate((r - .30) / .45) * .85);
                float2 turn = abs(frac(float2(a - .5 - t * .7, a - 3.5 - t * .7) / 6.2831853 + .5) - .5) * 6.2831853;
                float2 thick = float2(.085, .070) * saturate(1 - turn * turn / 1.32);
                float2 arc = saturate((thick - abs(r - float2(.40, .42))) / px + .5) * step(turn, 1.15);
                col = lerp(col, light, max(arc.x, arc.y) * .40);
                col = lerp(col, light, exp(-r * r / .073) * .75);

                // ---- the far edges shine through: where the view leaves the cube at the back
                float3 way = i.object - eye, wall = (sign(way) * _Half * .90 - eye) / (abs(way) < .0001 ? .0001 : way);
                float3 back = abs(eye + way * min(wall.x, min(wall.y, wall.z))) / (_Half * .90);
                float second = max(min(back.x, back.y), min(max(back.x, back.y), back.z));
                col = lerp(col, light, smoothstep(.905, .935, second) * .42);

                // ---- the front: a bright lid, light on the round edges
                float most = max(m.x, max(m.y, m.z));
                col = lerp(col, 1, smoothstep(.95, .99, n.y) * .26);
                col = lerp(col, light, smoothstep(.985, .94, most) * smoothstep(.60, .70, most) * .55);

                // ---- the sign: white, with ink around it and a foot of ink
                float mark = SignAt(q), foot = SignAt(q + float2(0, .036));
                half white = saturate(mark / px + .5), ink = saturate((max(mark, foot) + .042) / px + .5);
                col = lerp(col, sqrt(_Ink.rgb), ink);
                col = lerp(col, 1, white);

                // ---- hard white gloss on the side that looks at the camera
                float2 to = normalize(eye.xz + .0001);
                float3 face = m.x > m.z ? float3(sign(n.x), 0, 0) : float3(0, 0, sign(n.z));
                float across = dot(i.object, float3(-face.z, 0, face.x)) / _Half * .56, up = i.object.y / _Half * .56;
                float g = up - 1.156 * across, gw = max(fwidth(g), .001);
                float inside = saturate((across + .38) / px + .5) * saturate((.36 - up) / px + .5);
                float gloss = max(saturate((g - .511) / gw + .5), saturate((g - .337) / gw + .5) * saturate((.429 - g) / gw + .5)) * inside;
                gloss *= smoothstep(.95, .985, max(m.x, m.z)) * smoothstep(.62, .84, dot(face.xz, to));
                col = lerp(col, 1, gloss * .80 * (1 - ink * .75));

                // ---- cracks: a few thin white lines that every hit makes longer. Only when the box is almost broken a second crack
                // opens, and a dark side makes all of them deeper (then they show on the sign too)
                if (_Crack > .01) {
                    float2 low = float2(-.12, -.20), high = float2(.31, .25), o = float2(-.013, .017);
                    float reach = .20 + .40 * saturate(_Crack / .62), more = .0035 * _Crack, worn = saturate((_Crack - .45) * 1.6);
                    float crack = CrackAt(q, low, 0, reach), dark = CrackAt(q + o, low, 0, reach);
                    if (_Crack > .62) {
                        reach = (_Crack - .62) * 3.2 + .12;
                        crack = max(crack, CrackAt(q, high, 1, reach));
                        dark = max(dark, CrackAt(q + o, high, 1, reach));
                    }
                    col = lerp(col, sqrt(_Ink.rgb) * .55 + sqrt(_Deep.rgb) * .45, saturate((dark + more + .002) / px + .5) * worn * .5);
                    col = lerp(col, 1, saturate((crack + more) / px + .5));
                }
                col = lerp(col, 1, _Flash * .8);
                col *= col;
                col = lerp(col, col * .84 * (1 + 1.38 * col * col * col), _Match);     // what the colour grading takes away
                return half4(col, 1);
            }
            ENDHLSL
        }
        Pass {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 ShadowVert(float3 p:POSITION, float3 normal:NORMAL):SV_POSITION {
                float3 world = TransformObjectToWorld(p), n = TransformObjectToWorldNormal(normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 sun = normalize(_LightPosition - world);
                #else
                    float3 sun = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world, n, sun)));
            }
            half4 ShadowFrag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            float4 DepthVert(float3 p:POSITION):SV_POSITION { return TransformObjectToHClip(p); }
            half4 DepthFrag():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
