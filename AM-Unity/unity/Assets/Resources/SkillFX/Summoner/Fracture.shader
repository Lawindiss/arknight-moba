Shader "AshLan/Blink Impression"
{
    Properties
    {
        [PerRendererData] _MainTex ("Actor frame", 2D)="black"{}
        _Phase ("Contraction",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Flip;
            float _Phase;
            struct Out
            {
                float4 pos:SV_POSITION;
                float4 uv:TEXCOORD0;
            };
            Out vert(float4 v:POSITION,float2 uv:TEXCOORD0)
            {
                Out o;
                v.x*=_Flip.x<0?-1:1;
                v.x*=1-.52*smoothstep(0,.64,_Phase);
                v.y*=1-.23*_Phase;
                o.pos=UnityObjectToClipPos(v);
                o.uv.xy=uv;
                o.uv.zw=mul((float3x3)UNITY_MATRIX_MV,v.xyz).xy;
                return o;
            }
            half4 frag(Out i):SV_Target
            {
                float2 q=i.uv.zw;
                float h=q.y-q.x*.47;
                float s=frac(sin(floor(h*2.7)*43.72)*38.81);
                float scan=frac(h*2.7);
                half4 actor=tex2D(_MainTex,i.uv.xy);
                half inside=tex2D(_MainTex,i.uv.xy+_MainTex_TexelSize.xy*float2(2,1)).a;
                half edge=max(actor.a-inside,0);
                half cuts=1-smoothstep(.014,.072,scan);
                half intact=smoothstep(_Phase-.16,_Phase+.02,s*.65+.35)*(1-smoothstep(.54,1,_Phase));
                half value=dot(actor.rgb,half3(.30,.61,.09));
                half3 ink=lerp(half3(.78,.29,.049),half3(1,.87,.43),value);
                half coverage=actor.a*intact;
                return half4((ink*(.61+cuts*.72)+edge*half3(.84,.72,.39))*coverage,.51*coverage);
            }
            ENDCG
        }
    }
    Fallback Off
}