Shader "Ash/Arcade glow"
{
    Properties
    {
        _Vision ("Visibility", 2D) = "black" {}
        _Extent ("Half extents", Vector) = (128,128,0,0)
        _FogEnabled ("Team vision", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-80" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Vision;
            float4 _Extent;
            half _FogEnabled;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 fog:TEXCOORD1; };
            Out vert(float4 p:POSITION,float2 uv:TEXCOORD0)
            {
                Out o;
                o.pos=UnityObjectToClipPos(p);
                o.uv=uv;
                o.fog=.5+.5*mul(unity_ObjectToWorld,p).xz/_Extent.xy;
                return o;
            }
            half4 frag(Out i):SV_Target
            {
                half r=dot(i.uv,i.uv);
                half glow=saturate(1-r);
                glow=glow*glow/(1+12*r);
                half visible=1-tex2D(_Vision,i.fog).a*_FogEnabled;
                return half4(half3(.47,.24,.066)*glow*visible*visible,0);
            }
            ENDCG
        }
    }
}
