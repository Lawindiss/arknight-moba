Shader "AshLan/RedColumnEdge"
{
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off Cull Off Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Stroke { float4 pos:SV_POSITION; float4 color:COLOR; float side:TEXCOORD0; };
            Stroke vert(float4 position:POSITION, float4 color:COLOR, float3 uv:TEXCOORD0)
            {
                Stroke o;
                o.pos=UnityObjectToClipPos(position);
                o.color=color;
                o.side=uv.y;
                return o;
            }
            half4 frag(Stroke i):SV_Target
            {
                // CourtLines encodes opposite ribbon edges as -1 and +1.
                // Soften the broad color transitions by about one pixel while
                // preserving the cores of the narrow threads and sparks.
                float dx=fwidth(i.side);
                float width=clamp(1.15*dx,.035,.86);
                float coverage=smoothstep(0.0,width,saturate(1.0-abs(i.side)));
                half alpha=i.color.a*coverage;
                return half4(i.color.rgb*alpha,alpha);
            }
            ENDCG
        }
    }
}
