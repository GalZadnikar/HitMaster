Shader "HitMaster/Team Court"
{
    Properties { _Team("Rail",Color)=(.1,.55,1,1) _Stage("Stage",Float)=0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Team;
                float _Stage;
            CBUFFER_END
            struct V {float4 pos:SV_POSITION; float2 p:TEXCOORD0;};
            V vert(float4 p:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p.xyz);
                o.p=(uv-.5)*float2(15.6,12);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 p=i.p, a=abs(p);
                float edge=min(7.8-a.x,6-a.y);
                edge=min(edge,(13.15-a.x-a.y)*.707);
                if (_Stage > .5)
                {
                    float2 corner = a - float2(6.25,4.45);
                    edge = 1.55-length(max(corner,0))-min(max(corner.x,corner.y),0);
                }
                clip(edge);
                float aa=max(fwidth(p.x),fwidth(p.y));
                half3 sand=half3(.59,.39,.18);
                if(_Stage==1) sand=half3(.25,.48,.62);
                if(_Stage==2) sand=half3(.29,.21,.34);
                if (_Stage == 3)
                {
                    // the forest: summer on the blue side, autumn on the red, with patches of bare earth
                    float patches = sin(p.x*.83+1.7*sin(p.y*.61+1))+sin(p.y*.97+1.5*sin(p.x*.53+2))+.7*sin(p.x*1.9-p.y*1.3+1.2*sin(p.y*1.7));
                    float warm = step(_Team.b,_Team.r);
                    sand = lerp(lerp(half3(.045,.14,.07),half3(.10,.255,.08),smoothstep(-.12,.12,patches)),
                                lerp(half3(.165,.11,.04),half3(.30,.195,.05),smoothstep(-.1,.1,patches)),warm);
                    float2 q = p + 9*warm;
                    float worn = sin(q.x*.71+2.1*sin(q.y*.47+.6)+1.3)+sin(q.y*.83+1.9*sin(q.x*.41+4)+.4)+.4*sin(q.x*2.3+q.y*1.7+1.5*sin(q.x*1.1))+.16*sin(q.x*6.1+2*sin(q.y*4.7));
                    sand = lerp(sand, lerp(half3(.2,.27,.07),half3(.38,.225,.058),warm), .62*smoothstep(.72,.78,worn));
                    half3 earth = lerp(lerp(half3(.423,.279,.122),half3(.402,.195,.076),warm), lerp(half3(.347,.220,.093),half3(.323,.147,.060),warm), smoothstep(1.42,1.48,worn));
                    earth *= lerp(.72,1,smoothstep(.92,1.06,worn));
                    sand = lerp(sand, earth, smoothstep(.88,.94,worn));
                }
                if (_Stage > .5)
                {
                    half3 rim = _Stage==3 ? half3(.42,.52,.55) : _Stage==1 ? half3(.27,.58,.9) : half3(.43,.29,.49);
                    sand *= lerp(rim,1,smoothstep(.65,4.3,edge));
                }
                float2 tile=floor(p*1.35);
                float grain=frac(dot(tile,float2(.341,.637)));
                sand*=.97+.06*grain;
                float r=length(p);
                float stripe=_Stage==3 ? abs(edge-.94) : min(abs(edge-.94),abs(r-2.03));
                if (frac(a.x*1.4)<.58) stripe=min(stripe,abs(a.y-3.85));
                sand=lerp(sand,half3(1,.94,.77),.32*(1-smoothstep(.03,.03+aa,stripe)));
                float chevron=abs(p.y-.52+.55*a.x);
                if(a.x<1.24 && (chevron<.22 || abs(p.y+.21+.55*a.x)<.22))sand*=.77;
                if(edge<.68)
                {
                    float seam=abs(frac((a.x>a.y+1.8?p.y:p.x)*.68)-.5);
                    sand=_Team.rgb*(.65+.35*step(.23,edge))*(1-.45*step(.46,seam));
                    if(edge<.10 || edge>.59)sand*=.48;
                    if(abs(edge-.49)<.05)sand=lerp(sand,1,.42);
                }
                return half4(sand,1);
            }
            ENDHLSL
        }
    }
}
