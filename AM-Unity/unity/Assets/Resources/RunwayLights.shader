Shader "Ash/Runway lights"
{
    Properties
    {
        [PerRendererData] _MainTex ("Runway", 2D) = "white" {}
        _MapTime ("Match clock", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _MapTime;
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 lane:TEXCOORD1; };

            Output vert(float4 vertex:POSITION,float2 uv:TEXCOORD0)
            {
                Output o;
                o.pos=UnityObjectToClipPos(vertex);
                float2 p=mul(unity_ObjectToWorld,vertex).xz;
                o.lane=float2(p.x+p.y,p.y-p.x)*.70710678;
                o.uv=uv;
                return o;
            }

            // A narrow luminous filament inside a soft coloured spill.
            half strip(float d,float width,float aa)
            {
                float edge=1-smoothstep(width-aa*.5,width+aa*.5,abs(d));
                return edge*min(1,2*width/aa)+.37/(1+d*d*2.4);
            }

            half4 frag(Output i):SV_Target
            {
                half4 art=tex2D(_MainTex,i.uv);
                float s=abs(i.lane.x),t=abs(i.lane.y);
                float aa=max(.045,fwidth(i.lane.y));
                half3 side=lerp(half3(.04,.73,1),half3(1,.22,.075),smoothstep(-8,8,i.lane.x));
                half3 ice=lerp(side,half3(.66,.97,1),.25);
                float time=_MapTime;
                // Leave the centre light enough to read movement, with cool shadow
                // under the outer tracks and a raking key light across the tiles.
                half shade=.5+.5*cos(i.lane.x*.113+i.lane.y*.082+.36*sin(time*.41));
                float margin=max(s-116,t-25);
                half3 c=art.rgb*lerp(half3(.61,.73,.84),half3(.90,.95,1),shade);
                c*=1-.35*smoothstep(-8,3,margin);
                c+=side*.048*smoothstep(29,100,s)*(1-smoothstep(23,35,t));
                half fade=1-smoothstep(112,116,s);
                // The original sleeper centres repeat every 14 units. A pair of
                // chasers run from each terminus towards mid, inside the rails.
                float socket=abs(frac(s/14)-.5)*14;
                float pulse=frac((s+time*7)/42);
                half chase=(1-smoothstep(.03,.38,pulse))*smoothstep(0,.026,pulse);
                half rail=strip(t-27.48,.121,aa)*(.45+.53*chase);
                half lamp=(1-smoothstep(.55,.74+aa,socket))*strip(t-27.48,1,aa);
                half groove=smoothstep(.87,1.13,socket);
                half dash=strip(t-30.28,.11,aa)*groove;
                c+=(ice*(dash*.42+rail)+lamp*(side+.29)*(.49+.23*chase))*fade;
                c+=side*(.13+.18*chase)*fade/(1+.19*(t-27.5)*(t-27.5));

                half wash=1-smoothstep(70,78,s);
                half accent=.13+.34*chase+.15*step(.44,frac(s/5.8));
                c+=lerp(side,half3(.86,.98,1),.28)*strip(t-11.3,.08,aa)*accent*wash;
                // Moving reflections follow the two concentric metal collars
                // printed on the deck. They never depend on a tower's life state.
                UNITY_BRANCH if(t<14 && s<92)
                {
                    float2 belt=float2(s<57?s-40:s-78,i.lane.y);
                    float r=length(belt);
                    float rim=s<57?6.71:9.13;
                    float2 axis=abs(belt);
                    half mask=smoothstep(.35,.51,min(axis.x,axis.y))*
                        smoothstep(.68,.94,abs(axis.x-axis.y))*(1-smoothstep(81,84,s));
                    float2 sweep=float2(cos(time*.64),sin(time*.64));
                    half glint=saturate(dot(belt,sweep)/rim);
                    glint*=glint;
                    c+=ice*mask*strip(r-rim,.091,aa)*(.26+.31*glint*glint);
                    c+=side*.067*mask*strip(r-rim-.55,.18,aa);
                }
                UNITY_BRANCH if(s+t<10)
                {
                    // Four illuminated corners on the existing central diamond.
                    float2 axes=abs(float2(s+t,s-t))*.70710678;
                    half corners=smoothstep(3.5,4.6,axes.y);
                    c+=half3(.99,.79,.42)*strip(axes.x-5.62,.086,aa)*corners*
                        (.42+.11*sin(time*1.37))*(1-smoothstep(5.69,5.86,axes.x));
                }
                // Edge lights in the four vent grilles and the launch pad sockets.
                float2 vent=abs(float2(s-21.5,t-19.86));
                half grid=1-smoothstep(.55,.64+aa,abs(frac(i.lane.y*1.56)-.5)*2);
                c+=half3(1,.55,.12)*strip(vent.x-2.36,.12,aa)*grid*(1-smoothstep(1.34,1.62,vent.y))*.72;
                float2 panel=abs(float2(s-110,t-19));
                float socketEdge=max(panel.x,panel.y);
                c+=side*(strip(socketEdge-2.12,.13,aa)*.45+.43/(1+dot(panel,panel)*.16));
                c+=ice*strip(s-113.25,.14,aa)*(.26+.2*chase)*(1-smoothstep(15,20,t));
                return half4(c*art.a,art.a);
            }
            ENDCG
        }
    }
}
