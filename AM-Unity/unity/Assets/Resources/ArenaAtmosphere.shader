Shader "Ash/Map atmosphere"
{
    Properties
    {
        _Vision ("Team visibility", 2D) = "black" {}
        _MapUV ("World to vision scale", Vector) = (.004,.004,0,0)
        _MapTime ("Match clock", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _MapTime;
            float4 _MapUV;
            sampler2D _Vision;

            struct Input
            {
                float4 center:POSITION;
                half4 tint:COLOR;
                float4 corner:TEXCOORD0; // Unit corners and world dimensions
                float4 motion:TEXCOORD1; // Shape, initial phase, clock rate, displacement
            };
            struct Output
            {
                float4 pos:SV_POSITION;
                float2 fog:TEXCOORD0;
                half4 uv:TEXCOORD1;
                half4 tint:COLOR;
            };

            Output vert(Input v)
            {
                Output o;
                float3 p=mul(unity_ObjectToWorld,v.center).xyz;
                float2 uv=v.corner.xy, size=v.corner.zw;
                float kind=v.motion.x, seed=v.motion.y, travel=v.motion.w;
                float time=_MapTime*v.motion.z;
                float phase=frac(time*.19+seed), a=phase*6.2831853;
                float2 offset=uv*size;
                half intensity=.82+.18*cos(a);
                if(kind<.5) // Soft lamp bloom
                {
                    p+=UNITY_MATRIX_V[2].xyz*size.y*.68;
                }
                else if(kind<2.5) // Swaying fireflies and rising crystal facets
                {
                    float breeze=kind<1.5?1.12:.26;
                    p.y+=travel*phase;
                    p.xz+=float2(sin(a+seed*19),cos(a*.67+seed*35))*breeze;
                    intensity=smoothstep(0,.21,phase)*(1-smoothstep(.56,1,phase));
                    intensity*=.71+.29*cos(a*2.0+seed*9);
                    if(kind>1.5)offset.x*=.45+.55*abs(sin(a));
                }
                else if(kind<3.5) // Tumbling petals catch a flash of sun on the fold
                {
                    phase=frac(time*.124+seed);
                    a=phase*6.2831853;
                    p.y+=travel*(1-phase)+.6;
                    p.x+=11*(phase-.5)+1.35*sin(a*1.6+seed*14);
                    p.z+=1.45*cos(a+seed*17);
                    float turn=seed*17+a*.86;
                    float2 axis=float2(cos(turn),sin(turn));
                    float fold=cos(a*2.0+seed*11);
                    offset=axis*offset.x+float2(-axis.y,axis.x)*offset.y*fold;
                    intensity=smoothstep(0,.15,phase)*(1-smoothstep(.76,1,phase));
                    v.tint.rgb=lerp(v.tint.rgb,half3(1,.93,.64),saturate(-fold)*.63);
                }
                else if(kind<4.5) // A water ring lies flat in the terrain plane
                {
                    p.xz+=offset*(.21+.79*phase);
                    offset=0;
                    intensity=smoothstep(0,.13,phase)*(1-smoothstep(.16,1,phase));
                }
                else if(kind<5.5) // Intermittent sun glint
                {
                    phase=frac(time*.36+seed);
                    p.x+=1.15*phase;
                    p.z-=.47*phase;
                    intensity=smoothstep(0,.17,phase)*(1-smoothstep(.17,.63,phase));
                    offset*=.4+.6*intensity;
                    offset.y*=.38+.62*seed;
                    p+=UNITY_MATRIX_V[2].xyz*.65;
                }
                else if(kind<6.5) // The base of a shaft remains rooted as the top sways
                {
                    float y=uv.y*.5+.5;
                    offset.y=y*size.y;
                    offset.x=offset.x*(1-.43*y)+y*travel*(1+.068*sin(a));
                    intensity=.77+.23*sin(a);
                }
                else
                {
                    p.xz+=offset;
                    offset=0;
                }
                p+=UNITY_MATRIX_V[0].xyz*offset.x+UNITY_MATRIX_V[1].xyz*offset.y;
                o.pos=UnityWorldToClipPos(p);
                o.uv=half4(uv,kind,phase);
                half detail=1-smoothstep(75,210,unity_OrthoParams.y);
                if(kind>.5 && kind<5.5)intensity*=detail;
                o.tint=half4(v.tint.rgb,v.tint.a*intensity);
                // On the floating deck, billboards can overhang the exposed
                // sky. Read visibility at the nearest point on the deck.
                float2 sampleXZ=p.xz;
                if(_MapUV.z>0)
                {
                    float2 deck=float2(p.z-p.x,p.z+p.x)*.70710678;
                    deck=clamp(deck,-_MapUV.zw,_MapUV.zw);
                    sampleXZ=float2(deck.y-deck.x,deck.y+deck.x)*.70710678;
                }
                o.fog=.5+sampleXZ*_MapUV.xy;
                return o;
            }

            half4 frag(Output i):SV_Target
            {
                half2 p=i.uv.xy, d=abs(p);
                half kind=i.uv.z, phase=i.uv.w;
                half r2=dot(p,p), lobe=saturate(1-r2);
                half glow=lobe*lobe/(1+6*r2);
                half3 tint=i.tint.rgb;
                half opacity=0;
                if(kind<.5)
                {
                    opacity=glow*.34;
                }
                else if(kind<1.5)
                {
                    half core=1-smoothstep(.002,.067,r2);
                    glow=glow*.32+core;
                    tint+=.34*core;
                    opacity=glow*.16;
                }
                else if(kind<2.5)
                {
                    half chip=1-smoothstep(.35,.58,d.x+d.y*.71);
                    glow=.38*glow+chip;
                    tint+=.35*step(0,p.x)*chip;
                }
                else if(kind<3.5)
                {
                    half leaf=d.x*d.x+abs(p.y+.19*p.x*p.x)*1.18;
                    opacity=glow=1-smoothstep(.65,.97,leaf);
                    tint*=p.y>-.08?1:.65;
                }
                else if(kind<4.5)
                {
                    half r=length(p)+.024*sin(9*p.x+phase*6);
                    half wave=min(abs(r-.88),abs(r-.60)+.044);
                    half crest=saturate(1.62*abs(p.y+.28*p.x)-.23);
                    glow=(1-smoothstep(.012,.095,wave))*crest;
                }
                else if(kind<5.5)
                {
                    half ray=min(d.x*13+d.y,d.y*6+d.x);
                    glow=glow*.5+1-smoothstep(.07,.91,ray);
                }
                else if(kind<6.5)
                {
                    half y=p.y*.5+.5;
                    half edge=saturate(1-p.x*p.x);
                    half bands=.5+.5*cos(15*p.x+sin(phase*6.283));
                    half fine=.5+.5*sin(39*p.x);
                    fine*=fine;
                    half rays=bands*bands+.32*fine*fine;
                    glow=edge*edge*(.32+.68*rays)*(1-y)*(1-.57*y)*smoothstep(0,.17,y);
                }
                else
                {
                    glow=lobe*lobe;
                    opacity=glow*.38;
                }

                // Full fog is a translucent navy overlay (at least 164/255). Let the
                // decorative layer disappear completely in that part of the map.
                half seen=1-smoothstep(.025,.64,tex2D(_Vision,i.fog).a);
                // The fog texture clamps at the shore. Fade the last few metres
                // so drifting leaves cannot cross onto the distant backdrop.
                float2 edge=abs(i.fog-.5);
                seen*=saturate((.5-max(edge.x,edge.y))*90);
                return half4(tint*glow,opacity)*(i.tint.a*seen);
            }
            ENDCG
        }
    }
}
