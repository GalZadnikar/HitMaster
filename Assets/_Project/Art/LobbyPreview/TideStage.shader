Shader "HitMaster/Lobby/TideStage" {
Properties {
 _Tide ("Water detail",2D)="white"{}
 _Kind ("0 scenery, 1 sky, 2 water", Float)=0
 _Day ("Daytime (0 sunset, 1 bright day like the arena)", Range(0,1))=0
}
SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Tide); SAMPLER(sampler_Tide);
 CBUFFER_START(UnityPerMaterial)
 float _Kind;
 float _Day;
 CBUFFER_END
 struct V {float4 pos:SV_POSITION; float3 wp:TEXCOORD0; half3 col:TEXCOORD1;};
 V vert(float3 p:POSITION,float3 n:NORMAL,half4 color:COLOR){
 V o;
 o.wp=TransformObjectToWorld(p);
 o.pos=TransformWorldToHClip(o.wp);
 o.col=color.rgb * (0.72+0.28*dot(TransformObjectToWorldNormal(n),normalize(float3(-.6,1,-.38))));
 return o;
 }
 float4 frag(V i):SV_Target {
 float3 p=i.wp;
 float t=_Time.y;
 float3 view=normalize(p-GetCameraPositionWS());
 float3 c=i.col;
 if(_Kind==1){
 float h=view.y+.113;
 float light=exp(-abs(h)*8);
 c=lerp(float3(.024,.022,.23),float3(.025,.16,.85),saturate(1.2-h*4.8));
 c+=light*lerp(float3(.12,.95,.94),float3(.99,.33,.74),smoothstep(.0,.24,view.x));
 float u=view.x+view.y*.63+sin(t*.26)*.012;
 c+=.055*smoothstep(.72,.74,frac(u*4.4))*light;
 float3 sky=lerp(float3(.16,.55,.97),float3(.62,.90,1),saturate(1.2-h*4.8))+light*float3(.22,.2,.12);
 return float4(lerp(c,sky,_Day),1);
 }
 if(_Kind==2){
 float2 uv=p.xz*float2(.21,.36);
 float3 a=SAMPLE_TEXTURE2D(_Tide,sampler_Tide,uv+t*.018).rgb;
 float3 b=SAMPLE_TEXTURE2D(_Tide,sampler_Tide,uv.yx*1.29-t*.015).rgb;
 float d=length(p.xz);
 float wave=d+.045*sin(t*2+atan2(p.x,p.z)*7)+a.b*.04;
 float foam=1-smoothstep(.012,.036,abs(wave-1.42-.058*sin(t*1.7)));
 c=lerp(float3(.005,.04,.235),float3(.025,.68,.94),saturate((p.z+2.45)*.26));
 c+=float3(.055,.32,.43)*exp(-abs(d-1.2)*2.6);
 c+=(a.g+b.g)*float3(.012,.059,.096)+smoothstep(.78,.93,a.b*b.r)*.65+foam*float3(.35,.8,.93);
 c=lerp(c,float3(.08,.38,.84),smoothstep(3,10,p.z));
 c*=1-.76*smoothstep(1.35,3.8,-p.z);
 float3 w=lerp(float3(.02,.38,.68),float3(.1,.8,.84),saturate((p.z+2.45)*.26));
 w+=float3(.1,.2,.16)*exp(-abs(d-1.2)*2.6);
 w+=(a.g+b.g)*float3(.03,.07,.06)+smoothstep(.78,.93,a.b*b.r)*.5+foam*float3(.7,.95,1);
 w=lerp(w,float3(.4,.78,.96),smoothstep(3,10,p.z));
 w*=1-.4*smoothstep(1.35,3.8,-p.z);
 c=lerp(c,w,_Day);
 }else{
 float g=dot(c,float3(.3,.59,.11));
 float3 s=saturate(lerp(float3(g,g,g),c,1.35)*1.55+.04);
 s=lerp(s,float3(.5,.8,.97),smoothstep(1.7,9,p.z)*.72);
 c=lerp(c,float3(.084,.26,.78),smoothstep(1.7,9,p.z)*.84);
 c=lerp(c,s,_Day);
 }
 return float4(c,1);
 }
 ENDHLSL
 }
}
}
