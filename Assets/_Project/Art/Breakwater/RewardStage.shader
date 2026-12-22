Shader "HitMaster/Reward Stage"
{
 Properties {
    [HideInInspector] _MainTex("UI",2D)="white" {}
    _Tint("Accent",Color)=(1,1,1,1)
    _Kind("Surface",Float)=0
    _Charge("Charge",Float)=0
    _Royal("Legendary",Float)=0
    _Wave("Shockwave",Float)=0
    _Peak("Crescendo",Float)=0
    _Flood("Hero colour over the whole screen",Float)=0
    _Clock("Animation",Float)=0
 }
 SubShader {
 Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint;
 float _Kind, _Clock, _Charge, _Royal, _Wave, _Peak, _Flood;
 CBUFFER_END
 struct Input {float4 pos:POSITION; float2 uv:TEXCOORD0;};
 struct Output {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
 Output vert(Input i) {
    Output o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; return o;
 }
 float4 frag(Output i):SV_Target {
    float2 p=i.uv*2-1;
    float x=abs(p.x), y=abs(p.y);
    float t=_Clock;
    float3 accent=sqrt(_Tint.rgb);
    if(_Kind<.5) {
        float r=length(p);
        float angle=atan2(p.y,p.x+.00001)+t*.085;
        float rays=smoothstep(.15,.23,sin(13*angle+sin(5*angle)));
        float3 c=lerp(float3(.025,.027,.14),float3(.12,.19,.53),exp(-r*r*5));
        c+=accent*(.55+.12*rays)*exp(-r*r*12);
        float beam=pow(saturate(.5+.5*cos(angle*19-t*4)),5);
        c+=_Charge*exp(-r*r*6)*(.35+beam*.78)*lerp(accent,float3(1,.86,.54),.65);
        if(_Royal>.5) {
            float3 gold=float3(1,.61,.09);
            float orbit=.251+.006*sin(3*t);
            float arc=abs(r-orbit);
            float ring=exp(-arc*380)+.32*exp(-arc*55);
            float stars=pow(saturate(.5+.5*cos(12*(angle+.16*t))),20)*exp(-arc*120);
            float wave=exp(-abs(r-.67*_Wave)*95)*sin(_Wave*3.14159);
            float shafts=pow(saturate(cos(8*angle-t)),10)*exp(-r*r*5);
            c*=float3(1.45,.65,.81);
            c+=gold*(ring+shafts*(.28+_Peak*.88)+wave*1.6)+stars;
            c+=float3(.45,.065,.09)*exp(-r*r*4);
        }
        if(_Flood>.001) {
            // the revealed hero's colour: wide flat rays, bright in the middle, deep at the edges
            float wide=smoothstep(-.10,.10,sin(9*(atan2(p.y,p.x+.00001)-t*.06)));
            float3 deep=accent*float3(.56,.33,.46)+float3(.015,.01,.09);
            float3 full=lerp(deep,accent*.66+float3(.02,.02,.07),wide);
            full=lerp(full,saturate(accent*.95+.16),exp(-r*r*9));
            full*=1-.42*smoothstep(.22,.66,r);
            c=lerp(c,full,_Flood);
        }
        if(_Royal<.5) c+=(accent*.5+.5)*exp(-abs(r-.75*_Wave)*38)*sin(_Wave*3.14159)*.75;
        float2 dots=frac(float2(p.x+p.y,p.x-p.y)*42)-.5;
        c+=.047*step(length(dots),.22)*smoothstep(.29,.64,r);
        return float4(c*c,1);
    }
    // The wrapper and its strip use the same print coordinates and complementary edges.
    float edge=.68+.026*abs(frac(p.x*11)*2-1)+.012*sin(p.x*23);
    clip((_Kind<1.5 ? edge-p.y : p.y-edge));
    clip(1-y-.018*abs(frac(p.x*16)*2-1));
    float d=p.x+.63*p.y;
    float3 ink=lerp(float3(.19,.035,.56),float3(.03,.78,1),saturate(.5+.51*d));
    ink*=.8+.2*step(.5,frac(d*4));
    float diamond=x+.97*abs(p.y-.04);
    if(diamond<.91) ink=float3(.16,.06,.47);
    if(abs(diamond-.86)<.028 || abs(y-.81)<.018 || abs(p.y-edge)<.012) ink=float3(1,.83,.31);
    if(y>.84) ink=float3(.58,.78,1)*(.78+.22*cos(p.x*109));
    ink*=1-.38*smoothstep(.85,1,x);
    float fold=cos(p.x*43+2*sin(6*p.y+p.x*8));
    ink+=.14*fold*(x*x+y*y*.36);
    ink+=.46*pow(saturate(1-abs(d-2*sin(t*1.35))*.94),5);
    float seam=abs(p.y-edge);
    ink+=float3(1,.84,.38)*_Charge*exp(-seam*15)*(1.2+.65*cos(7*p.x-18*t));
    return float4(ink*ink,1);
 }
 ENDHLSL
 }
 }
}
