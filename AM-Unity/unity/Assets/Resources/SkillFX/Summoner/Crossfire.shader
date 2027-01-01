Shader "AshLan/Summoner Crossfire"
{
    Properties
    {
        _MainTex ("Premultiplied paint atlas", 2D) = "black" {}
        _Flow ("Seamless flow and erosion", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        // Both the painted shadow and the additive edge travel in a single pass.
        // All geometry is clipped to the observer's visible event stream in C#.
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Flow;
            struct Vertex
            {
                float4 pos : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                // tile index, signed advection, erosion, edge mobility
                float4 stage : TEXCOORD1;
                // A zero normal selects flat ink. Armor vertices have a world normal.
                float3 n : NORMAL;
            };
            struct Fragment
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                float4 stage : TEXCOORD1;
                half2 armor : TEXCOORD2;
            };
            Fragment vert(Vertex i)
            {
                Fragment o;
                o.pos=UnityObjectToClipPos(i.pos);
                o.color=i.color;
                float row=floor(i.stage.x*.125);
                o.uv=float4(i.uv,i.stage.x-row*8,7-row);
                o.stage=i.stage;
                // In the orthographic arena the view ray is constant across the screen.
                float3 n=mul((float3x3)UNITY_MATRIX_V,i.n);
                half shell=saturate(dot(n,n));
                o.armor=half2(shell,shell*pow(saturate(1-abs(n.z)),2.55));
                return o;
            }
            fixed4 frag(Fragment i) : SV_Target
            {
                float2 p=i.uv.xy;
                float phase=i.stage.y;
                half wear=i.stage.z;
                half warp=i.stage.w;
                half4 flow=tex2D(_Flow,p*float2(.78,.66)+float2(.19,-.82)*phase);
                float2 bend=(flow.rg-.5)*warp;
                // The atlas gutters are never crossed, including at ribbon tips.
                float2 tc=(i.uv.zw+clamp(p+bend,.0196,.9804))*.125;
                half4 brush=tex2D(_MainTex,tc);
                half edge=(flow.b*.7+flow.a*.30)-(wear*1.16-.08);
                half aa=clamp(fwidth(edge)*.5,.038,.135);
                half visible=wear>0 ? smoothstep(-aa,aa,edge) : 1;
                half flare=wear>0 ? 1-smoothstep(.0,.085,abs(edge)) : 0;
                half4 outColor=brush;
                half stripe=smoothstep(.68,.90,flow.a);
                half drift=saturate(abs(warp)*12);
                outColor.rgb*=1+drift*(stripe*.63-.065)+flare*.68;
                half face=i.armor.x;
                half rim=i.armor.y;
                half wave=smoothstep(.78,.98,sin((p.y-phase*.76+flow.r*.14)*7.3)*.5+.5);
                half join=1-smoothstep(.026,.074,min(min(p.x,1-p.x),min(p.y,1-p.y)));
                half a=brush.a;
                outColor.rgb+=a*half3(.32,.74,1)*(rim*(.75+.32*stripe)+face*(.48*wave+.18*join));
                outColor.a=saturate(a*(1+rim*.48));
                outColor.rgb*=i.color.rgb;
                return outColor*(visible*i.color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
