Shader "Ash/Fog20"
{
 Properties {
  _MainTex ("Layer",2D)="white"{}
  _Noise ("Local smoke",2D)="gray"{}
  _Tint ("Source color",Color)=(1,1,1,1)
  _Curve ("Source interval and endpoints",Vector)=(0,1,0,1)
  _Flow ("Source pan and scale",Vector)=(0,0,0,1)
  _Kind ("Layer index",Float)=20
  _Phase ("Public field age in seconds",Float)=0
  _Fade ("Visibility",Float)=1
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
   struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   struct Data { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   sampler2D _MainTex, _Noise;
   float _Kind,_Phase,_Fade;
   float4 _Tint,_Curve,_Flow;
   Data vert(Input i) {
    Data o; o.pos=UnityObjectToClipPos(i.pos);o.color=i.color;o.uv=i.uv;return o;
   }
   float2 spin(float2 p,float a) {
    float s,c;sincos(a,s,c);return float2(c*p.x-s*p.y,s*p.x+c*p.y);
   }
   float smoke(float2 uv) {
    // Mirror instead of wrapping a non-seamless texture.
    return tex2D(_Noise,abs(frac(.5*uv+.5)*2-1)).r;
   }
   float4 frag(Data i):SV_Target {
    float t=_Phase,k=_Kind;
    // A few source systems select one tile of a missing 2x2 atlas.
    // Each tile needs a complete alpha falloff on our single-tile substitutes.
    float2 uv=(k==27 || k==28 || k==31 || k==32)?frac(i.uv*2):i.uv;
    float2 p=uv*2-1;
    float r=length(p);
    float chan=lerp(_Curve.z,_Curve.w,smoothstep(_Curve.x,max(_Curve.y,_Curve.x+.0001),t));
    float3 ink=float3(.054,.018,.043);
    float3 scarlet=float3(.93,.077,.098);
    float a=0;float3 rgb=ink;
    if(k==20) {
     float2 d=spin(p,.31*t-.59*r);
     float mist=smoke(.5+.86*d+float2(.09*t,-.033*t));
     float grain=smoke(.5+.75*d+float2(.09*t,-.033*t)+mist*.26);
     float flow=smoke(.5+.83*spin(p,-.24*t+1.6*r)+.15*grain);
     float4 base=tex2D(_MainTex,.5+.414*spin(p,-.17*t+.24*grain));
     float edge=smoothstep(.40,.87,r);
     float wave=saturate(.77*grain+.69*flow);
     float fringe=smoothstep(.6,.92,r)*smoothstep(.08,.65,wave);
     rgb=lerp(ink,base.rgb+.027,edge*.78);
     float curl=smoke(1.47*d+float2(.23*t,flow*.35));
     rgb+=float3(.25,.18,.19)*wave*wave+scarlet*fringe*.29;
     rgb+=scarlet*.32*smoothstep(.34,.88,curl+grain*.27)*edge;
     rgb=lerp(rgb,ink,.4*smoothstep(.36,.8,flow)*edge);
     a=(.21+.25*base.a+.22*wave+edge*(.14+.26*wave))*(1-smoothstep(.95,1,r));
     a*=.77+.23*smoothstep(0,.25,t);
    } else if(k<=23) {
     float2 coord=float2(uv.x*_Flow.w+t*_Flow.x,uv.y);
     float n=smoke(coord+t*_Flow.yz);
     float stripe=sin(uv.y*3.14159);
     if(k==21) {
      float pulse=smoothstep(chan-.25,chan+.05,n);
      float lip=1-smoothstep(.025,.17,uv.y);
      rgb=lerp(_Tint.rgb,scarlet,.55*pulse+.31*lip);
      a=saturate(lip*.89+stripe*(_Tint.a*.52+pulse*.35));
     } else {
      rgb=lerp(_Tint.rgb,ink,n*.71);
      a=stripe*chan*(.27+n*.78);
     }
    } else if(k<=25) {
     float2 f=uv+t*float2(_Flow.x,0);
     float strands=smoke(f*float2(1.35,1.05)+.21*smoke(uv+_Flow.yz*t));
     float taper=saturate(1-p.x*p.x)*saturate(1-p.y*p.y);
     rgb=lerp(_Tint.rgb,scarlet,strands*.41);
     a=chan*taper*smoothstep(.02,.5,strands)*1.18;
    } else if(k==26 || k==27 || k==30 || k==31) {
     float n=smoke(uv+_Flow.yz*t);
     rgb=lerp(ink,float3(.46,.064,.079),n*.73);
     float plume=(1-smoothstep(.14,.99,r))*(.23+n);
     a=plume*i.color.a*(k==26?.54:k==30?.56:.76);
    } else if(k==28 || k==32) {
     float flicker=tex2D(_MainTex,uv).r;
     rgb=lerp(scarlet,float3(1,.68,.58),flicker);
     a=(1-smoothstep(.03,.98,abs(p.x)*1.45+abs(p.y)))*i.color.a;
    } else if(k==33 || k==34) {
     float n=tex2D(_MainTex,uv).r;
     rgb=lerp(scarlet,float3(1,.72,.53),n);
     float cut=min(abs(p.x)+abs(p.y)*12,abs(p.y)+abs(p.x)*6);
     a=(1-smoothstep(.09,.98,k==33?cut:abs(p.x)*1.7+abs(p.y)))*i.color.a;
    } else if(k==35) {
     float4 c=tex2D(_MainTex,uv);
     rgb=lerp(c.rgb,scarlet,.18);
     a=c.a*_Tint.a*1.7*(1-smoothstep(.47,.83,t));
    } else {
     // The jj sheets are the exact localized texture references. The dissolve
     // mask is missing, so use the operator's supplied noise with alpha gating.
     float4 c=tex2D(_MainTex,uv);
     float dissolve=smoke(uv*float2(1,3)+float2(.34*t,0));
     rgb=lerp(c.rgb*_Tint.rgb*1.84,scarlet,.32);
     a=c.a*_Tint.a*i.color.a*smoothstep(t-.5,t+.06,dissolve)*1.72;
    }
    return float4(rgb,saturate(a*_Fade));
   }
   ENDCG
  }
 }
}