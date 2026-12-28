Shader "Ash/Qiubai Autumn"
{
 Properties {
    _MainTex ("Source",2D)="white"{}
    _Kind ("Layer",Float)=0
    _Phase ("Progress",Float)=0
    _Fade ("Opacity",Float)=1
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
    struct In { float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 col:COLOR; };
    struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 col:COLOR; };
    sampler2D _MainTex;
    float _Kind,_Phase,_Fade;
    float4 _Tint;
    V vert(In i){
        V o;
        o.pos=UnityObjectToClipPos(i.pos);
        o.uv=i.uv;
        o.col=i.col;
        return o;
    }
    float cut(float d,float r){
        float a=max(.0007,fwidth(d)*.64);
        return 1-smoothstep(r-a,r+a,d);
    }
    fixed4 frag(V i):SV_Target{
        float2 uv=saturate(i.uv),p=uv*2-1;
        float k=_Kind,t=_Phase;
        float4 tex=tex2D(_MainTex,frac(float2(uv.x*1.65+.42*t,uv.y+.12*t)));
        float4 native=tex2D(_MainTex,uv);
        float noise=tex.r-.48;
        float3 ink=float3(.048,.062,.093),ice=float3(.75,.848,.89),white=float3(.99,.995,1),red=float3(.97,.17,.125);
        float3 col=ice;
        float alpha=0;
        if(k==1 || k==2 || k==6 || k==14){
            // The original circular meshes have an unwrapped strip UV.
            float x=frac(uv.x - t*(k==14?.36:k==6?.32:.39)+(k==2?.06:0));
            float arc=saturate(sin(x*3.14159265));
            if(k==14)arc=pow(abs(sin((x+.08)*9.42478)),.62);
            float taper=saturate((arc-(k<3?.46:.22))*(k<3?1.83:1.24));
            float brush=tex2D(_MainTex,frac(float2(x*2.1+t,uv.y*2.1-.1*t))).r;
            float y=uv.y;
            if(k<3)taper*=smoothstep(.02,.23,1-x)*saturate(1.17-t*.41);
            float w=(.245+.19*noise+.095*brush)*taper;
            float v=y-(k==2?.59:.45)-.086*noise;
            float edge=cut(abs(v),w);
            float ridge=cut(abs(v+.46*w),.29*w);
            float whisker=cut(abs(y-.102-.10*noise),.031*taper);
            col=lerp(ink,ice,edge*(.75+.25*brush));
            col=lerp(col,white,ridge);
            if(k==2) col=lerp(ink,float3(.16,.25,.35),ridge);
            if(k==14)col=lerp(col,red,whisker*.85);
            alpha=saturate(cut(abs(v),w+.095)*.76+edge*.85+whisker)*smoothstep(.01,.33,taper);
            alpha*=saturate(.80+brush-.25*abs(v));
            float fleck=cut(abs(y-.825+.10*noise),.017*taper)*smoothstep(.13,.62,brush);
            col=lerp(col,white,fleck);
            alpha=saturate(alpha+fleck*.76*taper);
            if(k==6)alpha*=.68;
            if(k==14)alpha*=.84;
        } else if(k==3 || k==4){
            float d=abs(p.x)+abs(p.y)*6.5;
            if(k==3)d=abs(p.x+.39*p.y)+abs(p.y)*1.62;
            col=k==3?lerp(red,white,step(.55,i.col.g)):white;
            alpha=cut(d,.84)*(1-saturate(d*.66));
        } else if(k==5 || k==9){
            float d=length(p);
            alpha=k==5?cut(abs(d-.78),.025)*saturate(1-p.y*.8+noise):.53*pow(saturate(1-d),2);
            col=k==5?white:ink;
        } else if(k==7){
            col=lerp(ice,white,.75);
            // External flare material uses the gradient along the cross.
            // Retain its centre while feathering away both edges.
            alpha=pow(native.a,1.8)*pow(saturate(1-abs(p.y)),7)*.54;
        } else if(k==8){
            col=native.rgb;alpha=native.a;
        } else if(k==10 || k==12){
            float d=abs(p.x+.16*p.y*p.y);
            float w=.053*(1-abs(p.y));
            alpha=cut(d,w+.012)*saturate((1-abs(p.y))*4)*(k==12?.68:1);
            col=lerp(k==12?red:ink,white,cut(d,w));
        } else if(k==11){
            col=lerp(ink,white,native.r);
            alpha=native.a*smoothstep(.0,.19,1-abs(p.y))*smoothstep(.0,.19,1-abs(p.x))*.8;
        } else if(k==13){
            // Pointed brush cut with an asymmetric ink edge, separate fine
            // reflection and a hairline following the actual trajectory.
            float x=1-uv.x, y=p.y;
            float trail=tex2D(_MainTex,frac(float2(x*1.1-.7*t,uv.y*1.65))).r;
            float w=saturate(min(x*3.1,(1-x)*1.45));
            float belly=pow(w,.76);
            float d=abs(y+.065*belly+.035*noise);
            float nick=smoothstep(.02,.26,x)*smoothstep(.06,.28,1-x);
            float inkBand=cut(d,(.445+.16*noise)*belly);
            float silver=cut(d,(.268+.055*noise)*belly);
            float ridge=cut(abs(y+.15*belly),.067*belly+.016);
            float hair=cut(abs(y-.46*belly-.028*noise),.019)*smoothstep(.2,.74,x);
            float glint=cut(abs(y+.52*belly),.019)*saturate(2-3*x);
            float sweep=cut(abs(y+.68*belly+.077*noise),.027*belly)*nick;
            float tail=cut(abs(y-.61*belly-.04*noise),.06)*saturate(.82-x)*trail;
            col=lerp(ink,lerp(ice,white,saturate(.3+noise)),silver);
            col=lerp(col,white,saturate(ridge+glint));
            col=lerp(col,red,hair);col=lerp(col,white,sweep);
            alpha=saturate(.89*inkBand+silver+ridge+hair+glint+sweep+tail)*smoothstep(0,.08,w);
            alpha*=1-smoothstep(.56,1,t)*smoothstep(x-.12,x+.05,t*1.7-.73+.2*noise);
        }
        alpha*=k>=13?1:i.col.a;
        alpha*=k<3?saturate(_Tint.a*2):1;
        return fixed4(col,saturate(alpha*_Fade));
    }
    ENDCG
  }
 }
}
