Shader "HitMaster/Toon Flame"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float phase:TEXCOORD1; };
            Output vert(Input v)
            {
                Output o;
                float3 world=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(world);
                o.uv=v.uv;
                o.phase=_Time.y*8+dot(world.xz,float2(2.1,1.3));
                return o;
            }
            // Round base and tapered, swaying tip. Overlap three tongues in one billboard.
            float tongue(float2 p, float height, float width)
            {
                float y=p.y/height;
                return min(min(y,1-y),width*min(sqrt(saturate(y*5)),1.16*(1-y*y)*(1-.5*y))-abs(p.x));
            }
            half4 frag(Output i):SV_Target
            {
                float2 p=i.uv-float2(.5,.04);
                p.x+=.19*p.y*sin(i.phase-7*p.y);
                float d=tongue(p,.85+.09*sin(i.phase),.31);
                d=max(d,tongue(p-float2(.23+.25*p.y,.075),.49+.10*sin(i.phase+2),.15));
                d=max(d,tongue(p-float2(-.22-.21*p.y,.04),.49+.12*sin(i.phase+4),.16));
                half3 col=lerp(half3(.88,.045,.009),half3(1,.32,.012),step(.045,d));
                col=lerp(col,half3(1,.85,.14),step(.01,tongue(p-float2(0,.07),.5,.18)));
                return half4(col,smoothstep(0,max(fwidth(d),.001),d));
            }
            ENDHLSL
        }
    }
}
