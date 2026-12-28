Shader "Ash/Review/Laterano 254"
{
    Properties
    {
        _MainTex ("Object",2D)="white" {}
        _Ink ("Desktop inlay",2D)="white" {}
        _WaterField ("Depth, silt, movement, paint",2D)="black" {}
        _Keep ("City base mask",2D)="white" {}
        _Cloud ("Sunlit mist",2D)="gray" {}
        _Vision ("Team vision",2D)="black" {}
        _Extent ("World half extents",Vector)=(147.2,147.2,1,0)
        _FogEnabled ("Team fog",Float)=0
        _Kind ("Layer",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex,_Ink,_WaterField,_Vision,_Keep,_Cloud;
            float4 _Extent;
            float _Kind,_FogEnabled;
            struct Input92
            {
                float4 vertex:POSITION;
                float3 normal:NORMAL;
                float4 color:COLOR;
                float2 uv:TEXCOORD0;
            };
            struct Varying92
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float3 world:TEXCOORD1;
                half3 color:TEXCOORD2;
                half3 normal:TEXCOORD3;
                float4 projected:TEXCOORD4;
            };
            Varying92 vert(Input92 a)
            {
                Varying92 v;
                v.pos=UnityObjectToClipPos(a.vertex);
                v.projected=ComputeScreenPos(v.pos);
                v.world=mul(unity_ObjectToWorld,a.vertex).xyz;
                v.normal=mul((float3x3)unity_ObjectToWorld,a.normal);
                v.color=a.color.rgb*a.color.rgb*4;
                v.uv=a.uv;
                return v;
            }
            float3 linearRGB92(float3 c)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                return GammaToLinearSpace(c);
                #else
                return c;
                #endif
            }
            // The 2.5.4 PC river uses a 12-unit depth falloff and one shared, wrapping noise field.
            float3 river92(float2 p,float2 uv,float4 water)
            {
                float d=water.r*12;
                float broad=.5+.5*cos(p.x*.062-p.y*.045);
                float depth=smoothstep(.35,7.8,d);
                float3 foam=GammaToLinearSpace(float3(195,230,215)/255.0);
                float3 c=lerp(GammaToLinearSpace(float3(104,194,182)/255.0),
                    GammaToLinearSpace(float3(36,137,155)/255.0),smoothstep(.04,1.55,d));
                c=lerp(c,GammaToLinearSpace(float3(19,73,102)/255.0),depth*(.24+.32*broad));
                c*=.955+.05*saturate((water.a*255-128)/127);
                c=lerp(c,GammaToLinearSpace(float3(133,186,171)/255.0),water.g*.67);
                float2 drift=float2(.00025,-.00018)*_Time.y;
                float2 noiseUV=mul(float2x2(.75471,.65606,-.65606,.75471),uv)*1.31-drift*.71+float2(.27,.43);
                float shore=tex2D(_WaterField,frac(noiseUV)).b;
                float a=tex2D(_WaterField,frac((uv*1.7+drift)*2.75)).b;
                float b=tex2D(_WaterField,frac(noiseUV*2.75)).b;
                float ca=1-smoothstep(.012,.052,abs(a-.49)),cb=1-smoothstep(.014,.048,abs(b-.54));
                float refract92=ca*smoothstep(.44,.67,b)*.026+cb*smoothstep(.51,.73,a)*.012;
                c*=.9825+.035*a;
                c=lerp(c,foam,refract92*(1-water.g)*(.68+.32*(1-depth)));
                c=lerp(c,foam,(1-smoothstep(.04,.36,d))*smoothstep(.51,.68,shore)*.24);
                float seam=(1-smoothstep(.03,.26,abs(d-(.87+.51*b))))*smoothstep(.43,.69,a);
                return lerp(c,foam,(seam*.13+ca*smoothstep(.48,.63,b)*.079)*(1-water.g));
            }
            fixed4 frag(Varying92 i):SV_Target
            {
                float2 uv=saturate(.5+.5*i.world.xz/_Extent.xy);
                float2 screenUV=i.projected.xy/i.projected.w;
                UNITY_BRANCH if(_Kind>8.5) return fixed4(tex2D(_Cloud,screenUV).rgb,1);
                // 2.5.4 Board188 uses a 152 WU mask for the full 2.65 WU outer foundation.
                float cover=tex2D(_Keep,.5+i.world.xz/304.0).r;
                if(_Kind>5.5)clip(cover-.5);
                float3 c;
                UNITY_BRANCH if(_Kind>7.5)
                {
                    float4 floorArt=tex2D(_Ink,uv);
                    c=linearRGB92(floorArt.rgb);
                    float4 water=tex2D(_WaterField,uv);
                    UNITY_BRANCH if(water.a>.02)c=lerp(c,river92(i.world.xz,uv,water),smoothstep(.02,.5,water.a));
                }
                else
                {
                    float4 tex=tex2D(_MainTex,i.uv);
                    c=linearRGB92(tex.rgb);
                    if(_Kind>1.5 && _Kind<4.5)
                    {
                        // Inlays, ground reeds and foliage are unlit in the original scene.
                        if(_Kind>3.5)clip(tex.a-.16);
                        else if(_Kind<2.5)clip(tex.a-.42);
                        c*=i.color;
                    }
                    else
                    {
                        if(_Kind>5.5)
                        {
                            float4 ink=tex2D(_Ink,uv);
                            c=lerp(c,linearRGB92(ink.rgb)*.76,ink.a);
                        }
                        float3 n=i.normal*rsqrt(max(dot(i.normal,i.normal),.0001));
                        float sunlight=saturate(dot(n,float3(-.417,.823,.384)));
                        float3 key=float3(.61,.665,.755)+sunlight*float3(.72,.648,.515);
                        c*=i.color*key;
                        if(_Kind>4.5 && _Kind<5.5)c/=1+c*.56;
                        UNITY_BRANCH if(_Kind<.5 && i.world.y<1.6)
                        {
                            float3 cloud=linearRGB92(tex2D(_Cloud,screenUV).rgb);
                            float drift=sin(dot(i.world.xz,float2(.21,.23)))*1.12+cos(dot(i.world.xz,float2(-.35,.52)))*.43;
                            float depth=max(0,-i.world.y+drift);
                            float veil=smoothstep(2.1,26.5,depth+(cloud.g-.54)*3.6);
                            c=lerp(lerp(c,float3(.36,.56,.56),.12*smoothstep(1,10,depth)),cloud,pow(veil,1.04));
                        }
                    }
                }
                #if defined(UNITY_COLORSPACE_GAMMA)
                c=LinearToGammaSpace(c);
                #endif
                fixed4 fog=tex2D(_Vision,uv);
                return fixed4(lerp(c,fog.rgb,fog.a*_FogEnabled*step(.5,cover)),1);
            }
            ENDCG
        }
    }
}
