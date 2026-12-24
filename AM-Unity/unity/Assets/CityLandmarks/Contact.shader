Shader "Ash/City contact shadow"
{
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct output { float4 pos: SV_POSITION; float2 uv:TEXCOORD0; };
            output vert(appdata_base v)
            {
                output o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy*2-1; return o;
            }
            fixed4 frag(output i):SV_Target
            {
                float2 edge=max(abs(i.uv)-float2(.30,.24),0);
                float coverage=1-smoothstep(.06,.73,length(edge));
                return fixed4(.23,.23,.29,.23*coverage);
            }
            ENDCG
        }
    }
}
