Shader "AshLan/SkyCourt220"
{
 Properties
 {
     _MainTex ("Stone",2D)="white" {}
     _Clouds ("Cloud bank",2D)="white" {}
     _Part ("Material group",Float)=0
 }
 SubShader
 {
   Tags {"RenderType"="Opaque" "Queue"="Geometry"}
   Cull Off ZWrite On
   Pass
   {
     CGPROGRAM
     #pragma target 3.0
     #pragma vertex vert
     #pragma fragment frag
     #include "UnityCG.cginc"
     #include "../../CityLandmarks/HeroClearance.cginc"
     sampler2D _MainTex,_Clouds;
     float _Part;
     struct SkyVertex
     {
         float4 vertex:POSITION;
         half4 color:COLOR;
         half4 normal:TEXCOORD0;
         float2 uv:TEXCOORD1;
     };
     struct Varyings
     {
         float4 pos:SV_POSITION;
         float2 uv:TEXCOORD0;
         half3 diffuse:TEXCOORD1;
         float4 projected:TEXCOORD2;
         float3 world:TEXCOORD3;
     };
     Varyings vert(SkyVertex v)
     {
         Varyings o;
         if(_Part>.5 && _Part<1.5)
             v.vertex.x+=sin(_Time.y*.9+dot(v.vertex.xz,float2(.47,.31)))*v.uv.y*v.uv.y*.052;
         o.pos=UnityObjectToClipPos(v.vertex);
         o.projected=ComputeScreenPos(o.pos);
         o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
         o.uv=v.uv;
         // The original scene uses a double-sided baked palette, a warm sun
         // from (60,120,40) and a cool rim from (-50,40,-60). Evaluate it per
         // vertex, outside Unity's realtime shadow passes.
         half3 n=v.normal.xyz;
         n=dot(n,UNITY_MATRIX_V[2].xyz)<0?-n:n;
         half3 light=half3(.8392,.8784,.9412)*.85;
         light+=half3(1,.9412,.8471)*(.58*saturate(dot(n,half3(.42857,.85714,.28571))));
         light+=half3(.5333,.6667,1)*(.42*saturate(dot(n,half3(-.5698,.4558,-.6838))));
         o.diffuse=v.color.rgb*v.color.rgb*lerp(half3(1,1,1),light,v.color.a);
         return o;
     }
     half3 unpackSky(half3 c)
     {
         #if defined(UNITY_COLORSPACE_GAMMA)
             return GammaToLinearSpace(c);
         #else
             return c;
         #endif
     }
     half4 frag(Varyings i):SV_Target
     {
         float2 uv=i.projected.xy/i.projected.w;
         if(_Part>5.5)return tex2D(_Clouds,uv);
         if(_Part>.5 && _Part<5.5)FadeHeroCover(i.world,i.pos.xy);
         half3 rgb=i.diffuse;
         if(_Part<3.5)
         {
             half4 t=tex2D(_MainTex,i.uv);
             if(_Part<.5)return half4(t.rgb,1);
             if(_Part<1.5)clip(t.a-.18h);
             rgb*=unpackSky(t.rgb);
         }
         else if(_Part>4.5)
         {
             // Source cloudSea216 uses projected cloud coordinates on the
             // distant city. The playable paving and brush are never veiled.
             half3 cloud=unpackSky(tex2D(_Clouds,uv).rgb);
             float drift=sin(dot(i.world.xz,float2(.21,.23)))*1.12+cos(dot(i.world.xz,float2(-.35,.52)))*.43;
             float depth=max(0,-i.world.y+drift);
             float veil=smoothstep(2.1,26.5,depth+(cloud.g-.54)*3.6);
             rgb=lerp(rgb,half3(.36,.56,.56),.12*smoothstep(1,10,depth));
             rgb=lerp(rgb,cloud,pow(veil,1.04));
         }
         #if defined(UNITY_COLORSPACE_GAMMA)
             rgb=LinearToGammaSpace(rgb);
         #endif
         return half4(rgb,1);
     }
     ENDCG
   }
 }
}
