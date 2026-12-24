Shader "Ash/Battle horizon"
{
    Properties { _Limits ("Battlefield",Vector)=(128,128,0,0) }
    SubShader
    {
        Tags { "Queue"="Geometry+45" "RenderType"="Opaque" }
        Pass
        {
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../CityLandmarks/Horizon.cginc"
            float4 _Limits;
            struct Varying { float4 clip:SV_POSITION; float2 p:TEXCOORD0; };
            Varying vert(float4 vertex:POSITION)
            {
                Varying o;
                o.clip=UnityObjectToClipPos(vertex);
                o.p=mul(unity_ObjectToWorld,vertex).xz;
                return o;
            }
            fixed4 frag(Varying i):SV_Target
            {
                float2 edge=abs(i.p)-_Limits.xy;
                half mist=smoothstep(-4,24,max(edge.x,edge.y));
                return fixed4(lerp(half3(.037,.101,.126),AshHorizon(i.p),mist),1);
            }
            ENDCG
        }
    }
}
