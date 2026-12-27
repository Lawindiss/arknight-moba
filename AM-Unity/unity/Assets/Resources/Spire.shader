Shader "Ash/Cut glass and gilt"
{
    Properties
    {
        _Vision ("Vision", 2D) = "black" {}
        _Extent ("World half size", Vector) = (128,128,0,0)
        _DefenceHover ("Target highlight", Float) = 0
        _BattleClock ("Snapshot seconds", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Vision;
            float4 _Extent;
            float _BattleClock;
            half _DefenceHover;
            struct Input { float4 pos:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; float2 surface:TEXCOORD0; };
            struct Output { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float2 fog:TEXCOORD1;
                half3 n:TEXCOORD2; half2 surface:TEXCOORD3; half3 tint:COLOR; };
            Output vert(Input v)
            {
                Output o;
                float3 w=mul(unity_ObjectToWorld,v.pos).xyz;
                if(v.surface.x>4.5)w.y+=.13*sin(_BattleClock*2.3);
                o.pos=UnityWorldToClipPos(w);
                o.fog=.5+.5*w.xz/_Extent.xy;
                o.local=v.pos.xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.surface=v.surface;
                o.tint=v.color.rgb;
                return o;
            }

            fixed4 frag(Output v):SV_Target
            {
                half3 eye=half3(0,.82904,-.55919);
                half3 n=normalize(v.n);
                n=dot(n,eye)<0?-n:n;
                half3 sun=normalize(half3(-.65,.85,-.43));
                half l=saturate(dot(n,sun)), sky=saturate(.48+.52*n.y);
                half3 h=normalize(sun+eye);
                half spec=pow(saturate(dot(n,h)),30);
                half rim=pow(1-saturate(dot(n,eye)),3);
                half m=v.surface.x;
                half3 c=v.tint*v.surface.y;
                if(m<1.5)
                {
                    half3 base=c*(half3(.36,.41,.51)+.19*sky+half3(.68,.57,.42)*l);
                    half warm=saturate((c.r-c.b)*2);
                    c=base+half3(1,.91,.68)*spec*(m<.5?.08:.29)+rim*(.04+.12*warm);
                    c*=.72+.28*saturate(v.local.y*.49);
                    c*=.965+.035*sin(1.8*v.local.y-.6*v.local.x+v.local.z);
                    if(m<.5)
                    {
                        float f=dot(v.local,float3(6,15,9));
                        c*=1+.018*sin(f+sin(.4*f+3*v.local.z));
                    }
                }
                else if(m>3.5 && m<4.5)
                {
                    float2 p=v.local.xz;
                    float r=length(p);
                    half wave=sin(13*r+sin(p.x*3)*.8+3*p.y+_BattleClock*2);
                    c=lerp(half3(.16,.005,.06),half3(.59,.015,.08),.44+.29*wave+.21*sin(5*r-4*_BattleClock));
                    c+=half3(.30,.016,.054)*smoothstep(1.7,2.53,r);
                }
                else
                {
                    half beat=.5+.5*sin(_BattleClock*2.3);
                    c*=.69+.36*l+.12*beat;
                    c+=v.tint*rim*.21+spec*.31;
                    if(m>2.5)c+=v.tint*.22+half3(.17,.14,.12)*saturate(v.surface.y-1)*beat;
                }
                if(_DefenceHover>.5)c=lerp(c,half3(1,.33,.12),.39)+.14+rim*.3;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                half4 fog=tex2D(_Vision,v.fog);
                return fixed4(lerp(c,fog.rgb,fog.a),1);
            }
            ENDCG
        }
    }
}
