Shader "Ash/Faith guardian"
{
    Properties
    {
        _Vision ("Vision", 2D) = "black" {}
        _Extent ("World half size", Vector) = (128,128,0,0)
        _DefenceHover ("Target highlight", Float) = 0
        _Blue ("Blue armour", Float) = 0
        _Joint ("Arm and rotor cos/sin", Vector) = (1,0,1,0)
        _Fire ("Flash and kick", Vector) = (0,0,0,0)
        _Left ("First muzzle", Vector) = (0,0,0,0)
        _Right ("Second muzzle", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Vision;
            float4 _Extent,_Joint,_Left,_Right,_Fire;
            half _DefenceHover,_Blue;
            struct Vertex { float4 pos:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; float2 kind:TEXCOORD0; };
            struct Pixel { float4 pos:SV_POSITION; float2 fog:TEXCOORD0; half3 n:TEXCOORD1; half2 kind:TEXCOORD2; half3 tint:COLOR; };
            float2 turn(float2 v,float2 cs) { return v*cs.x+float2(-v.y,v.x)*cs.y; }
            Pixel vert(Vertex v)
            {
                Pixel o;
                float3 p=v.pos.xyz,n=v.normal;
                float part=v.kind.x;
                if(part>.5)
                {
                    bool left=part==1 || part==3 || part==5;
                    float3 end=left?_Left.xyz:_Right.xyz;
                    if(part>4.5)p=end+p*(left?_Fire.x:_Fire.y);
                    if(part>2.5)
                    {
                        p.xz=end.xz+turn(p.xz-end.xz,_Joint.zw);
                        n.xz=turn(n.xz,_Joint.zw);
                    }
                    float2 pivot=float2(5.48,-.09);
                    p.y+=left?_Fire.z:_Fire.w;
                    p.yz=pivot+turn(p.yz-pivot,_Joint.xy);
                    n.yz=turn(n.yz,_Joint.xy);
                }
                float3 w=mul(unity_ObjectToWorld,float4(p,1)).xyz;
                o.pos=UnityWorldToClipPos(w);
                o.fog=.5+.5*w.xz/_Extent.xy;
                o.n=UnityObjectToWorldNormal(n);
                o.kind=v.kind;
                o.tint=v.color.rgb;
                return o;
            }
            fixed4 frag(Pixel i):SV_Target
            {
                half3 eye=half3(0,.829,-.559);
                half3 n=normalize(i.n);
                n=dot(n,eye)<0?-n:n;
                half3 sun=normalize(half3(-.56,.76,-.52));
                half l=saturate(dot(n,sun));
                half edge=pow(1-saturate(dot(n,eye)),3);
                half gloss=pow(saturate(dot(n,normalize(sun+eye))),20);
                half m=i.kind.y;
                half3 team=lerp(half3(1,.11,.16),half3(.055,.61,1),_Blue);
                half3 a=i.tint;
                if(m>.5 && m<1.5)a=team*a.r*1.18;
                half3 c=a*(half3(.39,.44,.53)+.07*n.y+half3(.56,.52,.42)*l);
                c+=half3(1,.89,.66)*gloss*(m>2.5?.36:.16)+edge*half3(.045,.065,.095);
                if(m>1.5 && m<2.5)c=lerp(half3(1,.94,.67),team,.43)+.15;
                if(m>3.5 && m<4.5)c=lerp(c,team,.41);
                if(m>4.5)c=a*1.38;
                if(_DefenceHover>.5)c=lerp(c,half3(1,.33,.12),.39)+.14+edge*.27;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                half4 fog=tex2D(_Vision,i.fog);
                return fixed4(lerp(c,fog.rgb,fog.a),1);
            }
            ENDCG
        }
    }
}
