Shader "Ash/Native19"
{
 Properties {
    _MainTex ("Source",2D)="white"{}
    _Kind ("Pass",Float)=0
    _Style ("Palette",Float)=1
    _Phase ("Age",Float)=0
    _Fade ("Coverage",Float)=1
    _Tint ("Source tint",Color)=(1,1,1,1)
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off ZTest Always
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma target 3.0
    #pragma multi_compile_particles
    #include "UnityCG.cginc"
    struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 col:COLOR; };
    struct Data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 col:COLOR; };
    sampler2D _MainTex;
    float _Style,_Kind,_Phase,_Fade;
    float4 _Tint;
    Data vert(Input i) {
        Data o;
        o.pos=UnityObjectToClipPos(i.pos);
        o.uv=i.uv;o.col=i.col;
        return o;
    }
    float cut(float d,float width) {
        float aa=max(.0005,fwidth(d)*.68);
        return 1-smoothstep(width-aa,width+aa,d);
    }
    fixed4 frag(Data i):SV_Target {
        float2 uv=saturate(i.uv),p=uv*2-1;
        float k=_Kind,t=_Phase,r=length(p);
        float3 ink=_Style==3?float3(.115,.012,.039):float3(.093,.067,.060);
        float3 tone=_Style==1?float3(1,.75,.28):_Style==2?float3(.84,.471,.126):float3(.96,.092,.044);
        float3 gleam=_Style==1?float3(1,.99,.89):_Style==2?float3(1,.924,.665):float3(1,.695,.246);
        float3 col=gleam;
        float alpha=0;
        if(k==8 || k==9 || k==10 || k==12) {
            // Sweep along the original mesh UVs. Keep a dark cutting edge
            // against pale ground without a full-screen additive pass.
            float x=uv.x;
            float brush=sin(17*x+6*t)*.018+sin(x*39-12*t)*.007;
            float taper=pow(saturate(4*x*(1-x)),.59);
            float offset=uv.y-.48-brush;
            float gate=smoothstep(t*1.12-.36,t*1.12-.17,1-x)*smoothstep(.0,.17,x+.22-t*.18);
            if(_Style==1 && k!=10) {
                float sweep=.585-.34*t;
                float span=saturate(1-abs(x-sweep)*3.18);
                taper=pow(span,.77);
                gate=smoothstep(.01,.24,span);
            }
            float w=(_Style==1?.115:_Style==2?.168:.142)*taper;
            float blade=cut(abs(offset),w);
            float ridge=cut(abs(offset+w*.47),.034*taper);
            float silk=cut(abs(offset-.335),.022*taper)*smoothstep(.14,.65,taper);
            col=lerp(ink,tone,blade);
            col=lerp(col,gleam,saturate(ridge+silk+.32*blade));
            alpha=saturate(cut(abs(offset),w+.022)+silk)*gate*taper;
            if(k==9) {col=ink;alpha=.88*cut(abs(offset-.05),w+.053)*gate*taper;}
            if(k==10) {
                float y=uv.y+brush;
                alpha=(cut(abs(y-.45),.125)+cut(abs(y-.24),.023))*.7*saturate(.68+.46*sin(15*x-t*5));
                col=lerp(ink,gleam,cut(abs(y-.48),.048));
            }
            if(k==12) {
                float4 sample0=tex2D(_MainTex,uv);
                col=lerp(tone,gleam,sample0.g*.72+ridge*.3);
                alpha=gate*taper*saturate(sample0.a*1.28+.52*alpha);
            }
        } else if(k==16 || k==17) {
            // Ripple strips and the vertical wall of the landing plume have
            // different UV domains. Taper at the actual edge of each mesh.
            float u=uv.x;
            float v=k==16?(uv.y-.31867)*2.006:uv.y;
            float s=saturate(4*u*(1-u))*saturate(4*v*(1-v));
            float b=v-(k==16?.57:.5)-.13*sin(5*u-t*6);
            float fine=cut(abs(b),.021*s);
            alpha=(fine*.54+.15*cut(abs(b-.147),.045*s)+.14*pow(s,2))*s;
            col=lerp(tone,gleam,fine);
            if(k==17)alpha*=.65;
        } else if(k==18) {
            float sliver=abs(p.x-.09*p.y)*3.3+abs(p.y);
            col=lerp(tone,gleam,.62);
            alpha=cut(sliver,.91)*.71;
        } else if(k==1) {
            alpha=cut(abs(p.x+.18*p.y)*2.5+abs(p.y),.91)*smoothstep(.0,.2,1-abs(p.y));
            col=lerp(tone,gleam,i.col.g*.88);
        } else if(k==2 || k==5) {
            float spike=min(abs(p.x)+abs(p.y)*12,abs(p.x)*8+abs(p.y)*2.7);
            alpha=saturate(cut(spike,.96)+pow(saturate(1-r),5)*.58);
            col=lerp(tone,gleam,cut(spike,.64));
            if(k==5) {
                float z=abs(p.y+.24*p.x)+.054*abs(p.x);
                alpha=saturate(.5*alpha+cut(z,.067));col=gleam;
            }
        } else if(k==3) {
            float d=abs(r-.82);
            float a=atan2(p.y,p.x)+t*3;
            alpha=saturate(.6+.6*sin(a*3))*cut(d,.038)+.74*cut(abs(r-.92),.013);
            col=lerp(tone,gleam,cut(d,.017));
        } else if(k==4 || k==6) {
            float wisps=.12*sin(10*p.x+19*p.y+t*2)+.09*sin(25*p.x-6*p.y-t*5);
            alpha=k==4?.55*pow(saturate(1-r),1.9):.64*saturate(1.02-r*1.5+wisps);
            col=k==4?ink:lerp(ink,tone,.18+.18*wisps);
        } else {
            float2 coord=uv;
            if(k==13)coord.y=.51+.49*uv.y;
            if(k==14)coord.y=.49*uv.y;
            float4 src=tex2D(_MainTex,coord);
            alpha=src.a;
            col=src.rgb;
            if(k==13 || k==14) {
                alpha*=k==13?1:.54;
                alpha*=smoothstep(.0,.25,1-abs(p.x));
                alpha*=smoothstep(0,.11,1-abs(p.y));
            } else if(k==15)col=lerp(src.rgb,gleam,.31);
            else if(_Style==1)col=lerp(src.rgb,gleam,.22);
            else if(_Style==2)col=lerp(src.rgb,tone,.15);
        }
        return float4(col,saturate(alpha*_Fade*i.col.a));
    }
    ENDCG
  }
 }
}
