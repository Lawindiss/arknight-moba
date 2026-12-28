Shader "AshLan/Court254"
{
 Properties { _MainTex ("Surface",2D) = "white" {} }
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry"} Cull Off ZWrite On
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct output_t {float4 p:SV_POSITION; half4 c:COLOR;float2 uv:TEXCOORD0;};
 output_t vert(appdata_full i){
 output_t o;o.p=UnityObjectToClipPos(i.vertex);o.c=i.color;o.uv=i.texcoord.xy;
 #ifndef UNITY_COLORSPACE_GAMMA
 o.c.rgb=GammaToLinearSpace(o.c.rgb);
 #endif
 return o;
 }
 half4 frag(output_t i):SV_Target {
 half4 sampleColor=tex2D(_MainTex,i.uv)*i.c;clip(sampleColor.a-.42h);return sampleColor;
 }
 ENDCG
 }
 }
}