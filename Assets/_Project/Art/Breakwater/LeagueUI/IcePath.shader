Shader "HitMaster/Ice Path"
{
    Properties
    {
        _BaseColor("Ice",Color)=(.12,.68,1,.65)
        _Rim("Frost",Color)=(.66,.96,1,.95)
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
            struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1;};
            V vert(float4 p:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p.xyz);
                o.world=TransformObjectToWorld(p.xyz).xz;
                o.uv=2*uv-1;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                i.uv=abs(i.uv);
                float2 facets=abs(frac(mul(float2x2(.84,.52,-.45,.67),i.world))-.5);
                float edge=max(i.uv.x+.14*facets.y, i.uv.y+.12*max(0,i.uv.x-.42));
                float aa=max(fwidth(edge),.003);
                half4 c=lerp(_BaseColor,_Rim,.24*step(facets.x,facets.y)+.16*step(.45,facets.x));
                c=lerp(c,_Rim,smoothstep(.88,.93,edge));
                c.a*=1-smoothstep(.99-aa,.99,edge);
                return c;
            }
            ENDHLSL
        }
    }
}
