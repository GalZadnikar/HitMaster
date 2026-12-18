Shader "HitMaster/Element Field"
{
    Properties
    {
        _BaseColor("Field",Color)=(1,1,1,1)
        _Rim("Edge",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Rim;
            CBUFFER_END
            struct Input { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.uv=v.uv*2-1;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float r=dot(i.uv,i.uv);
                float aa=max(fwidth(r),.001);
                half4 c=lerp(_BaseColor,_Rim,smoothstep(.82,.82+aa,r));
                c.a*=1-smoothstep(1-aa,1,r);
                return c;
            }
            ENDHLSL
        }
    }
}
