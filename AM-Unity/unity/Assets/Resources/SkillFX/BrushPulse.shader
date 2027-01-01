Shader "AshLan/Brush Pulse"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // x: age in seconds, y: slash/heavy/shot/arts/fire/arc/ice,
            // z: radial, w: spatial scale. The pivot comes from the public cast.
            float4 _Pulse;
            float4 _Axis;
            struct V { float4 p:POSITION; half4 c:COLOR; float4 uv:TEXCOORD0; float4 leaf:TEXCOORD1; };
            struct O { float4 p:SV_POSITION; half4 c:COLOR; float4 uv:TEXCOORD0; };
            O vert(V i)
            {
                O o;
                o.c=i.c;
                o.uv=i.uv;
                if(i.uv.z>4.5 && i.uv.z<5.5)
                {
                    float age=_Pulse.x;
                    float2 a=_Axis.xy,side=float2(-a.y,a.x);
                    float2 pos=i.leaf.xy;
                    float along=dot(pos,a), crossDist=dot(pos,side);
                    float scale=_Pulse.w;
                    float dist=length(pos);
                    float2 radial=pos/max(dist,.05);
                    float seed=i.leaf.w;
                    float slam=step(.5,_Pulse.y)*step(_Pulse.y,1.5);
                    float piercing=step(1.5,_Pulse.y)*step(_Pulse.y,2.5);
                    float split=step(_Pulse.y,.5);
                    float spread=max(_Pulse.z,slam);
                    float waveDist=lerp(abs(crossDist)*1.15+abs(along)*.57,dist,spread);
                    float reach=lerp(3.35,4.4,spread)*scale;
                    float fall=1-smoothstep(.18,1,waveDist/reach);
                    float delay=(.025*waveDist+.011*(1+sin(seed*12.9))+.013*along*(1-spread))/scale;
                    float t=max(0,age-max(.001,delay));
                    float weight=i.leaf.z*i.leaf.z;
                    // Fast leading compression then a small negative lobe and two
                    // independently phased, damped harmonics. Root weight is zero.
                    float g=smoothstep(0,.042,t);
                    float spring=sin(t*(24+2.2*cos(seed))+.53)*exp(-7.8*t)*1.54;
                    float flutter=.13*sin(t*53+seed*3)*exp(-5*t)+.076*sin(t*91+seed*5.5)*exp(-8*t);
                    float wind=(spring+flutter)*g*fall*weight;
                    float2 dir=lerp(a*(1-.54*split)+side*(.54+.64*split+.31*piercing)*sign(crossDist),radial*1.55+a*.19,spread);
                    float push=lerp(1,smoothstep(.019,.091,t),slam);
                    i.p.xz+=wind*push*(dir+float2(cos(seed),sin(seed))*.26)*(.79+.29*sin(seed*7));
                    i.p.y-=weight*fall*(.59*abs(spring)*g+slam*1.01*g*exp(-21*t));
                    i.p.y+=flutter*.23*fall*weight;
                    o.c.a*=saturate(fall*1.65)*smoothstep(0,.032,t)*(1-smoothstep(.36,.635,age));
                    o.c.rgb+=half3(.39,.32,.09)*saturate((spring+flutter)*g*fall)*i.leaf.z;
                }
                o.p=UnityObjectToClipPos(i.p);
                return o;
            }
            float hash(float2 p)
            {
                float3 p3=frac(p.xyx*float3(.1031,.1030,.0973));
                p3+=dot(p3,p3.yzx+33.33);
                return frac((p3.x+p3.y)*p3.z);
            }
            float noise(float2 p)
            {
                float2 ip=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(ip),hash(ip+float2(1,0)),f.x),
                            lerp(hash(ip+float2(0,1)),hash(ip+1),f.x),f.y);
            }
            half4 frag(O i):SV_Target
            {
                float2 p=i.uv.xy;
                float mode=i.uv.z,k=i.uv.w;
                half4 c=i.c;
                if(mode>4.5)
                {
                    // Lit folds, torn edges and a pale centre vein on bent reeds.
                    float x=p.x+.08*sin(p.y*8+k);
                    c.rgb*=.77+.25*smoothstep(-.09,.05,x)+.1*cos(x*14+p.y*3);
                    c.rgb+=half3(.16,.18,.085)*(1-smoothstep(.01,.15,abs(x)));
                    c.a*=1-smoothstep(.81,1,abs(p.x));
                }
                else if(mode>3.5)
                {
                    // Chisel-cut energy shards. The apex and dark facet stay sharp.
                    float facet=step(.09+.71*p.y,p.x);
                    c.rgb*=.69+.51*facet;
                    c.rgb+=.37*(1-smoothstep(.018,.075,abs(p.x-.09-.71*p.y)));
                }
                else if(mode>2.5)
                {
                    float d=dot(p,p);
                    float n=noise(p*3.2+k)+.46*noise(p*7-k);
                    c.a*=smoothstep(0,.52,1-d+.55*(n-.86))*saturate((1-d)*1.5);
                    c.rgb*=.74+.42*n;
                }
                else if(mode>1.5)
                {
                    float d=saturate(1-dot(p,p));
                    return half4(c.rgb*c.a*d*d*d,0);
                }
                else if(mode>.5)
                {
                    // Ink breakup in stroke coordinates, not a uniformly fading quad.
                    float n=noise(p*float2(6,16)+float2(k*2,0))*.67+hash(floor(p*float2(22,57)))*.33;
                    float cut=1-abs(p.y)-n*(.23+.67*k)-k*k*(.4+n);
                    c.a*=smoothstep(-.05,.06,cut);
                    c.rgb+=.12*saturate((.25-abs(p.y)) * 4);
                }
                return half4(c.rgb*c.a,c.a);
            }
            ENDCG
        }
    }
}
