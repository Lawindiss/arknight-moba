Shader "AshLan/Operator Trace"
{
    Properties
    {
        [HideInInspector] _DepthTest ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off ZTest [_DepthTest] Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            float4 _Shape, _Tint;
            Output vert(Input v)
            {
                Output o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                return o;
            }
            float edge(float d, float w)
            {
                float aa=max(.001,fwidth(d)*.65);
                return 1-smoothstep(w-aa,w+aa,abs(d));
            }
            float spot(float2 p)
            {
                float k=saturate(1-dot(p,p));
                return k*k;
            }
            // Premultiplied ink keeps the silhouette on bright floors while
            // the narrow hot edge stays readable on the darker river.
            half4 paint(float core,float glow,float ink)
            {
                float a=saturate(core+.58*glow+.85*ink);
                float3 color=_Tint.rgb*(core+.76*glow)+core*core*.63+float3(.023,.028,.055)*ink;
                return half4(min(color,1.5),a)*_Tint.a;
            }

            // The three time values are supplied by the current snapshot.
            // No system clock or particle simulation survives replay seeks.
            half4 frag(Output i) : SV_Target
            {
                float2 p=i.uv*2-1;
                float kind=_Shape.x, t=_Shape.y, clock=_Shape.z, seed=_Shape.w;
                if(kind<.5)
                {
                    // Guard, rescue and sentry rings. A stationary outer
                    // edge fixes the radius while the inner ticks count down.
                    float r=length(p), theta=atan2(p.y,p.x+.000001);
                    float turns=frac(theta*.15915494+.25);
                    float sweep=1-step(saturate(t),turns);
                    float dash=step(.18,frac(turns*32));
                    float blades=pow(saturate(.5+.5*cos(6*theta+clock*2)),10);
                    float thin=edge(r-.944,.010);
                    float ticks=edge(r-.859,.036)*dash;
                    float ring=edge(r-(.72+.05*sin(clock*4)),.008);
                    return paint(.48*thin+ticks*(.13+.56*sweep)+.26*ring,
                        (.18+blades*.34)*spot(float2((r-.86)*4,0)),.64*edge(r-.916,.024)+.42*ticks);
                }
                if(kind<1.5)
                {
                    // A warm, low-contrast warning rectangle. Seven chevrons
                    // identify the actual lanes before the wave is released.
                    float progress=saturate(t), x=i.uv.x;
                    float y=abs(p.y);
                    float lane=abs(frac(p.y*3.25+.5)-.5);
                    float border=edge(max(abs(p.x),y)-.991,.005);
                    float stripe=edge(lane,.014)*(.15+.35*progress);
                    float arrow=abs(frac(x*6-clock*.75+lane*.58)-.5);
                    float march=edge(arrow,.037)*saturate(1-lane*3.6);
                    float mask=.5+.5*saturate(progress*4);
                    return paint(mask*(.64*border+stripe*.48+march*.78),
                        (.065+.075*progress+.08*edge(y-.96,.03))*mask, .35*border+.06*mask+.32*march);
                }
                if(kind<2.5)
                {
                    // One head per live column. The tail narrows into a
                    // flickering orange ribbon and moving sparks stay behind.
                    float2 q=p*float2(2.2,1.05);
                    float tail=saturate(-q.x*.48);
                    float phase=seed+clock*11;
                    float ripple=.18*sin(8*q.x+phase)+.09*sin(13*q.x-clock*17+seed);
                    q.y+=ripple*saturate(1.5*tail);
                    float flare=spot(q*1.02);
                    float center=spot(q*2.7);
                    float wake=(1-smoothstep(-.32,.23,q.x))*(1-smoothstep(.5,1.,tail));
                    float tongue=1-smoothstep(.03,.35,abs(q.y)+.22*tail);
                    float streak=edge(q.y-.3*sin(5*q.x+phase)*tail,.038);
                    float tips=edge(abs(q.y)-.37+.28*tail+sin(10*q.x+phase)*.08,.042);
                    float sparks=spot(float2(frac(.8*q.x+1.74*clock+seed)*2-1,
                        (abs(q.y)-.45-.11*sin(6*q.x+seed))*12));
                    float spark=flare*.56+center+(.35*tongue+.5*streak+.33*tips+sparks)*wake;
                    float glow=.79*flare+wake*(.34*spot(q*float2(.44,1.4))+.56*tongue);
                    return paint(spark,glow,.19*edge(length(q)-.63,.05)+.28*wake*edge(abs(q.y)-.27,.15));
                }
                if(kind<3.5)
                {
                    // A bright laser, a thin aim thread, or a rescue tether.
                    float x=i.uv.x,y=p.y;
                    float w=.024+.12*seed;
                    float phase=frac(x*4-clock*2);
                    float guide=seed<.1?step(.38,phase):1;
                    float pulse=spot(float2((phase-.5)*4.2,y*1.7));
                    float core=edge(y,w)*guide;
                    float filaments=edge(abs(y)-.28-(.1*sin(x*25-clock*9)),.017);
                    float falloff=1-smoothstep(.03,.85,abs(y));
                    float cap=smoothstep(0,.025,x)*(1-smoothstep(.94,1,x));
                    return paint(core*.82+(.34*filaments+.33*pulse)*seed,(.16+.58*seed)*falloff*guide,
                        .65*edge(y,w+.10)*guide)*cap;
                }
                if(kind<4.5)
                {
                    // The smoke swirls inside the fixed damage radius.
                    float r=length(p), angle=atan2(p.y,p.x+.000001);
                    float swirl=sin(angle*4-clock*2+r*13)*.046+sin(7*angle+clock*1.6-r*6)*.028;
                    float front=r+swirl*smoothstep(.08,.5,r);
                    float rim=edge(r-.978,.009);
                    float wave=1-smoothstep(.015,.115,abs(front-frac(clock*1.1)));
                    float haze=1-smoothstep(.46,1,front);
                    float fence=step(.4,frac(angle*3.8197186+.5));
                    float curl=edge(front-.86,.018);
                    float edgeInk=.58*edge(r-.963,.023);
                    float low=seed<.5?.22:.51;
                    return paint(.54*rim+.22*curl+.34*fence*edge(r-.92,.026),
                        .2*haze+.24*curl+.24*wave*haze,edgeInk+low*haze+.25*curl);
                }
                if(kind<5.5)
                {
                    // Crescent follows the cast facing. Negative seed mirrors
                    // the sweep for the second swing of a combo.
                    float a=atan2(p.y,p.x+.000001)*(seed<0?-1:1);
                    float life=saturate(t), swing=1-(1-life)*(1-life);
                    float n=a/max(.14,abs(seed));
                    float path=saturate(.5+.5*n);
                    float envelope=smoothstep(-1,-.72,n)*(1-smoothstep(.82,1,n));
                    float d=length(p)-(.64+.28*swing-.10*n*n);
                    float trail=smoothstep(-.04,.06,swing*1.26-path)*saturate(1.25-1.4*(swing-path));
                    float cutting=edge(d,.031)+.26*edge(d+.105,.012);
                    float wisp=.26*edge(d+.18+.09*n,.005)*saturate(.3-n*3);
                    float mist=1-smoothstep(0,.24,abs(d+.085));
                    float tip=spot(float2(d*7,(path-swing*1.2)*10));
                    return paint(((cutting+wisp)*trail+tip*.9)*envelope,.55*mist*trail*envelope,
                        .42*edge(d+.02,.064)*trail*envelope);
                }
                if(kind<6.5)
                {
                    // Closing brackets, centre point and countdown arc.
                    float r=length(p);
                    float2 q=abs(p);
                    float d=max(q.x,q.y), m=min(q.x,q.y);
                    float aperture=.42+.39*saturate(t);
                    float corner=edge(d-aperture,.026)*step(aperture*.57,m);
                    float tick=edge(m,.028)*step(.28,d)*(1-step(.55,d));
                    float a=frac(atan2(p.y,p.x+.00001)*.15915494+.25);
                    float arc=edge(r-.77,.016)*(1-step(t,a));
                    float centre=spot(p*12);
                    return paint(.91*corner+.66*arc+.67*tick+centre,
                        .27*edge(r-.76,.085),.9*(edge(d-aperture,.056)*step(aperture*.54,m)+.68*tick));
                }
                if(kind<7.5)
                {
                    // Directional splinters anchor a confirmed impact to its victim.
                    float age=saturate(t);
                    float r=length(p),a=atan2(p.y,p.x+.00001)+seed;
                    float wedge=abs(frac(a*1.27323954+.5)-.5);
                    float burst=1-(1-age)*(1-age);
                    float radius=(.27+.6*burst)*(.82+.16*cos(3*a));
                    float chip=edge(wedge,.024*(1.3-age))*edge(r-radius,.138*(1-age)+.042);
                    float flare=spot(p*(2.7+4*age));
                    float ring=edge(r-.62*burst,.021);
                    return paint(chip+.8*flare+.24*ring,.65*flare+.25*ring,
                        edge(wedge,.058)*edge(r-radius,.17*(1-age)+.06)*.68);
                }
                if(kind<8.5)
                {
                    // Shield shell and six moving facets. Keep the centre clear
                    // so that a shielded operator's silhouette remains readable.
                    float r=length(p),angle=atan2(p.y,p.x+.00001);
                    float rim=edge(r-.83,.02);
                    float facet=frac(angle*.95492966+clock*.12);
                    float band=edge(r-.74,.044)*step(.12,facet);
                    float shine=pow(saturate(.5+.5*cos(angle*3-clock*3)),7);
                    float reflect=smoothstep(.55,.94,r)*(1-smoothstep(.89,.98,r));
                    return paint(.53*rim+(.30+.6*shine)*band,reflect*(.28+.35*shine),
                        .38*edge(r-.82,.048)+.4*band);
                }
                if(kind<9.5)
                {
                    // The three paper charms follow separate trajectories.
                    float2 q=abs(p*float2(1.54,2.1));
                    float paper=1-smoothstep(.70,.82,max(q.x,q.y));
                    float glyph=edge(q.x+q.y-.41,.066)+edge(q.y-.58,.038);
                    return paint(paper*(.6+.40*glyph),.42*spot(p),.85*edge(max(q.x,q.y)-.79,.12));
                }
                if(kind>13.5)
                {
                    // A beveled coin with a square hole. Rotation is tied to
                    // simulation time, including pauses and replay scrubbing.
                    float2 q=p*float2(1,1.12+.6*abs(sin(clock*20)));
                    float r=length(q);
                    float hole=step(.16,max(abs(q.x),abs(q.y)));
                    float face=(1-smoothstep(.55,.68,r))*hole;
                    return paint(.48*face+.74*edge(r-.59,.063)+.58*spot((q-float2(-.34,.32))*6),
                        .44*spot(q),.89*edge(r-.62,.14)+.89*edge(max(abs(q.x),abs(q.y))-.17,.08));
                }
                if(kind>12.5)
                {
                    // Compact bottle silhouette with a trigger radius. Four
                    // marks rotate only while the trap is arming.
                    float r=length(p);
                    float band=edge(r-.92,.025);
                    float phase=atan2(p.y,p.x+.00001)*4+clock*(1-seed)*6;
                    float ticks=smoothstep(.68,.85,cos(phase));
                    float body=max(abs(p.x)-.14,abs(p.y+.12)-.24);
                    float neck=max(abs(p.x)-.066,abs(p.y-.24)-.158);
                    float bottle=min(body,neck);
                    float label=edge(p.y+.114,.056)*(1-smoothstep(.112,.16,abs(p.x)));
                    float shell=1-smoothstep(-.022,.034,bottle);
                    return paint(.48*shell+.65*label+band*(.11+.74*ticks),
                        .23*spot(p*2)+band*.18,.88*edge(bottle,.072)+band*.52);
                }
                if(kind>11.5)
                {
                    // A small grenade with a live fuse, visible even when
                    // several large explosion indicators overlap.
                    float r=length(p);
                    float shell=edge(r-.43,.052);
                    float fuse=edge(p.x-p.y+.04,.085)*step(.3,p.y)*step(p.y,.65);
                    float spark=spot((p-.59)*5)*(.76+.24*sin(clock*27));
                    float pin=edge(abs(p.x)+abs(p.y)-.19,.044);
                    return paint(.84*shell+fuse+spark+pin,.35*spot(p*1.2)+spark,
                        .85*(1-smoothstep(.48,.60,r))+.68*fuse);
                }
                if(kind>10.5)
                {
                    // Marks sit at the feet of a confirmed target. Diamonds
                    // show stacks while the ring counts down to expiry.
                    float r=length(p);
                    float turns=frac(atan2(p.y,p.x+.00001)*.15915494+.75);
                    float left=1-step(saturate(t),turns);
                    float ring=edge(r-.69,.027);
                    float x=p.x/.28+.5*(1-fmod(seed,2)), cell=round(x);
                    float pip=abs((x-cell)*.29)+abs(p.y+.79);
                    float pipOn=1-step(seed*.5,abs(cell-.5*(1-fmod(seed,2))));
                    float diamond=(1-smoothstep(.084,.13,pip))*pipOn;
                    return paint(.65*ring*left+diamond,.28*ring+.32*diamond,
                        .68*edge(r-.69,.054)+.88*(1-smoothstep(.13,.18,pip))*pipOn);
                }
                // Fist, travel and slash paths. A travelling crest follows
                // the real endpoint instead of the nominal maximum reach.
                float y=abs(p.y),x=i.uv.x;
                float crest=1-smoothstep(.04,.38,abs(x-saturate(t)));
                float streak=edge(y-.32-.13*sin(x*7+seed),.023);
                float mid=edge(y,.061)*(.48+.52*crest);
                float endMask=smoothstep(.00,.12,x)*(1-smoothstep(.92,1.,x));
                return paint((mid+streak*crest)*endMask,(1-smoothstep(0,.86,y))*endMask*(.20+.62*crest),
                    .48*edge(y,.18)*endMask);
            }
            ENDCG
        }
    }
}
