Shader "AshLan/Viviana Effect"
{
    Properties
    {
        _MainTex ("Particle frames", 2D) = "black" {}
        [HideInInspector] _BladeFocus("Crossing blade focus",Vector) = (0,0,0,0)
        [HideInInspector] _DepthTest("Depth test",Float) = 4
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
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0;
                #if defined(SHADER_API_D3D11)
                float2 delta : TEXCOORD1;
                #endif
            };
            sampler2D _MainTex;
            float4 _Shape, _Tint, _MainTex_TexelSize;
            float4 _BladeFocus;
            Output vert(Input v) {
                Output o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
                #if defined(SHADER_API_D3D11)
                float3 relative=mul(unity_ObjectToWorld,v.vertex).xyz-_BladeFocus.xyz;
                o.delta=mul((float3x3)UNITY_MATRIX_V,relative).xy/float2(3.75,4.5);
                #endif
                return o;
            }
            // Cue timing comes from the match clock, including pause and seek.
            // x selects a silhouette. y is normalized age, z is its parameter.
            float band(float d,float width) {
                return 1-smoothstep(width*.35,width,abs(d));
            }
            half4 skillTrace(float2 p) {
                float t=saturate(_Shape.y);
                float r=length(p), edge=1-smoothstep(.93,1,r);
                float a=atan2(p.y,p.x+.00001);
                float flash=0, glow=0, pigment=0;
                float fade=1-smoothstep(.4,1,t);
                if(_Shape.x<3.5) {
                    // A front travels down the line with two tapered wakes.
                    float u=.5+.5*p.x;
                    float d=u-min(1,t*1.82);
                    float envelope=smoothstep(0,.14,u)*(1-smoothstep(.83,1,u));
                    float y=p.y-.065*sin(9*u+_Shape.w)*sin(3.14159*u);
                    float tip=exp2(-75*d*d);
                    flash=(band(y,.084)+band(abs(y)-.22,.027)*.68)*envelope*(.5+tip);
                    glow=exp2(-7*y*y)*(tip+.58)*envelope;
                    pigment=band(y,.34)*envelope;
                    fade*=1-smoothstep(.1,.33,d);
                } else if(_Shape.x<4.5) {
                    // A tapered cutting arc uses the actual half-angle in radians.
                    float k=a/max(.10,_Shape.z);
                    float sweep=1-smoothstep(.20,.56,k+.57-2.1*t);
                    float blade=.64+.21*t-.14*k*k+.04*k;
                    float w=saturate(1-k*k);
                    float d=r-blade;
                    flash=band(d,.023+.051*w)+band(d+.15,.018)*.52;
                    glow=exp2(-46*d*d)*1.1;
                    pigment=smoothstep(.06,blade,r)*(1-smoothstep(blade,blade+.07,r));
                    fade*=sweep*smoothstep(0,.29,w)*edge;
                } else if(_Shape.x<5.5 || _Shape.x>8.5 && _Shape.x<9.5) {
                    // Field circles and the square board have a travelling inner line.
                    float d=_Shape.x>8.5 ? max(abs(p.x),abs(p.y)) : r;
                    float ring=.82+.07*sin(3.14*t);
                    float ridge=sin(12*a+_Shape.w+2*t);
                    flash=band(d-ring,.017)+band(d-ring+.086,.014)*smoothstep(-.4,.4,ridge);
                    glow=exp2(-140*(d-ring)*(d-ring))*.75+band(d-.15-t*.94,.16)*.5;
                    pigment=(1-smoothstep(.76,.88,d))*(.29+.14*ridge);
                    fade*=1-smoothstep(.93,.996,d);
                } else if(_Shape.x<6.5) {
                    // A short asymmetric impact, independent of the caster pose.
                    float arms=pow(abs(cos(a*3+_Shape.w)),20);
                    flash=(1-smoothstep(.02,.19,r))+.83*arms*(1-smoothstep(.05,.86,r));
                    glow=exp2(-11*r*r)+band(r-.18-.62*t,.048)*.46;
                    pigment=exp2(-6*r*r);
                    fade*=edge*(1-t);
                } else if(_Shape.x<7.5) {
                    float2 q=abs(p);
                    float d=min(max(q.x-.085,q.y-.33),max(q.x-.33,q.y-.085));
                    flash=1-smoothstep(-.02,.014,d);
                    glow=exp2(-12*r*r)+band(r-.3-.45*t,.037)*.43;
                    pigment=band(d,.11);
                    fade*=edge;
                } else if(_Shape.x<8.5) {
                    float s=cos(a*6-_Shape.w-3*t);
                    flash=band(r-.68,.019)*smoothstep(-.6,.06,s)+band(r-.78,.015)*.58;
                    glow=band(r-.66,.22)*.6;
                    pigment=band(r-.72,.11);
                    fade*=edge;
                } else {
                    float dx=p.x-.51;
                    float w=.09+.24*saturate(p.x+.93);
                    float d=dx*dx*2.1+p.y*p.y;
                    flash=band(p.y,.072)*smoothstep(-.72,.46,p.x)+exp2(-32*d);
                    glow=exp2(-6*d)+band(p.y,w)*.54;
                    pigment=band(p.y,w)*.74;
                    fade*=edge;
                }
                half strength=_Tint.a*fade;
                half alpha=saturate((pigment*.53+flash*.69+glow*.21)*strength);
                half3 rgb=(_Tint.rgb*(pigment*.60+glow*.56)+lerp(_Tint.rgb,1,.62)*flash)*strength;
                return half4(rgb,alpha);
            }
            // x=19. Melee uses normalized age and a handedness sign. For
            // projectiles x=.51 is the last confirmed head position.
            half4 weaponTrace(float2 p)
            {
                float t=saturate(_Shape.y), style=_Shape.z;
                p.y*=_Shape.w;
                float u=.5+.5*p.x;
                float core=0, plume=0, rim=0;
                float fade=1-smoothstep(.35,1,t);
                if(style<5.5)
                {
                    float weight=saturate(1-p.x*p.x);
                    float bulge=weight*(.24+.37*t);
                    float sweep=smoothstep(-.04,.24,u)*(1-smoothstep(.84,.99,u));
                    if(style<1.5) // Ch'en, a narrow hot edge over a red crescent
                    {
                        float d=p.y+bulge-.25;
                        core=band(d,.026+.10*weight);
                        plume=band(d-.14*weight,.38*weight+.01);
                        rim=band(d-.26*weight,.03);
                    }
                    else if(style<2.5) // spear point and a foaming wake
                    {
                        core=band(p.y,.10)+band(abs(p.y)-(.73-p.x)*.63,.073)*step(.12,p.x)*step(p.x,.73);
                        plume=band(p.y,.46-.18*p.x);
                        rim=band(abs(p.y)-.31*weight,.046);
                    }
                    else if(style<3.5) // a braced hexagonal shield edge
                    {
                        float d=p.x-.49+.58*abs(p.y)+.15*(1-t);
                        core=band(d,.085)+band(d+.21,.035);
                        plume=band(d+.20,.44);
                        rim=band(p.y,.11)*step(p.x,.23);
                    }
                    else if(style<4.5) // broad anchor sweep
                    {
                        float d=p.y-bulge+.31;
                        core=band(d,.14*weight+.05)+band(d+.32,.05)*weight;
                        plume=band(d+.15,.47);
                        rim=band(d+.48*weight,.052);
                    }
                    else // crossed blades
                    {
                        float d=abs(p.y)-abs(.56*p.x-.14+.14*t);
                        core=band(d,.09);
                        plume=band(d,.32);
                        rim=band(d+.19,.035);
                    }
                    fade*=sweep*(1-smoothstep(.64,.98,abs(p.y)));
                }
                else
                {
                    float2 q=p-float2(.51,0);
                    float r=length(q);
                    float trail=smoothstep(-.99,.45,p.x)*(1-smoothstep(.51,.74,p.x));
                    if(style<6.5) // cinder
                    {
                        core=band(r,.29)+band(p.y,.11)*trail;
                        plume=band(r,.50)+band(p.y,.42)*trail;
                        rim=band(abs(p.y)-.27,.078)*trail;
                    }
                    else if(style<7.5) // tracer
                    {
                        core=band(p.y,.16)*trail+band(r,.2);
                        rim=band(abs(p.y)-.37,.06)*trail;
                        plume=band(p.y,.63)*trail;
                    }
                    else if(style<8.5) // diamond and split ribbons
                    {
                        float d=abs(q.x)*1.65+abs(q.y);
                        core=band(d-.46,.12)+band(r,.14);
                        rim=band(abs(p.y)-.24+.15*p.x,.088)*trail;
                        plume=band(d,.85)+band(p.y,.35)*trail;
                    }
                    else if(style<9.5) // crossbow bolt
                    {
                        core=band(p.y,.104)*trail;
                        rim=band(abs(p.y)+q.x*1.8-.16,.15)*step(.26,p.x)*step(p.x,.61);
                        plume=band(p.y,.47)*trail;
                    }
                    else // bubble
                    {
                        core=band(r-.36,.071)+band(length(q-float2(.1,.15)),.10);
                        rim=band(length(p+float2(.1,.24))-.14,.056);
                        plume=band(r,.49)+band(p.y,.28)*trail;
                    }
                    fade*=1-smoothstep(.89,1,abs(p.x));
                }
                float light=saturate(core+.68*rim);
                half3 rgb=lerp(_Tint.rgb,1,.72)*light+_Tint.rgb*(.71*plume+.36*rim);
                return half4(rgb,saturate(light+.54*plume+rim*.38))*(fade*_Tint.a);
            }
            half4 windup(float2 p)
            {
                float t=saturate(_Shape.y);
                float r=length(p), a=abs(atan2(p.x,p.y+.00001));
                float ring=band(r-.76,.071);
                float fill=1-smoothstep(3.14*t,3.14*t+.08,a);
                float teeth=band(r-.85+.10*t,.115)*smoothstep(.81,.99,cos(4*a));
                float light=saturate(ring*(.24+.76*fill)+teeth);
                return half4(lerp(_Tint.rgb,1,.42*fill)*light,saturate(light+.46*band(r-.76,.12)));
            }
            // Shape 22 packs the half extent in world units, field age and the
            // warning flag. Premultiply for this pass's existing blend state.
            float boardInk88(float d, float lineWidth, float aa)
            {
                return 1-smoothstep(lineWidth,lineWidth+aa,d);
            }
            half4 board88(float2 uv)
            {
                float size=max(.01,_Shape.y);
                float age=_Shape.z;
                float casting=_Shape.w;
                float2 p=(uv*2-1)*size;
                float aa=clamp(length(fwidth(p)),.018,.12);
                float edge=size-max(abs(p.x),abs(p.y));
                float spacing=size/6;
                float2 gap=abs(frac(p/spacing+.5)-.5)*spacing;
                float d=min(gap.x,gap.y);
                float dash=step(.36,frac((p.x+p.y)*.42+age*.24));
                float frame=boardInk88(edge,.075,aa)*lerp(1,.35+.65*dash,casting);
                float lines=boardInk88(d,.023,aa);
                float stride=spacing*4;
                float2 q=p-clamp(floor(p/stride+.5),-1,1)*stride;
                float radius=length(q);
                float inner=min(abs(q.x),abs(q.y)),outer=max(abs(q.x),abs(q.y));
                float star=boardInk88(inner,.018,aa)*boardInk88(outer,.56,aa);
                float dots=max(boardInk88(abs(radius-.28),.025,aa),boardInk88(radius,.085,aa));
                float nodes=max(star,dots)*(.88+.12*sin(age*2.4));
                float shadow=max(.72*boardInk88(edge,.16,aa),boardInk88(d,.065,aa)*lerp(.27,.14,casting));
                float gold=max(.95*frame,max(lines*lerp(.55,.15,casting),nodes*lerp(.9,.45,casting)));
                float opacity=max(lerp(.055,.015,casting),max(shadow,max(gold,.13*exp(-radius*radius/.28))));
                half3 col=lerp(half3(.12,.085,.025),_Tint.rgb,saturate(gold/max(.001,max(shadow,gold))));
                return half4(col,1)*(opacity*_Tint.a);
            }
            half4 frag(Output i) : SV_Target
            {
                // PC single-sample atlases. Preserve sub-pixel antialiasing
                // on the moving edge without blurring the underlying sprite.
                if (_Shape.x < -1.5)
                {
                    float2 grid=_Shape.zw;
                    float f=floor(_Shape.y);
                    float2 cell=float2(fmod(f,grid.x),grid.y-1-floor(f/grid.x));
                    float2 inset=.5*_MainTex_TexelSize.xy*grid;
                    float2 uv=(cell+clamp(i.uv,inset,1-inset))/grid;
                    half4 c=tex2D(_MainTex,uv);
                    if(_Shape.x < -4.5)
                    {
                        // Expose the victim inside the bubble. Keep the outer
                        // wave, spray and the edges of the hook at full weight.
                        float d=length((i.uv-float2(.5,.585))*float2(1,.96));
                        c*=.50+.50*smoothstep(.085,.206,d);
                        c.rgb*=half3(.68,.94,1);
                    }
                    else if(_Shape.x < -3.5)
                    {
                        // Native 384x384 shield. A narrow moving glint follows
                        // the glass, leaving the hair and armour legible.
                        float2 p=(float2(i.uv.x,1-i.uv.y)*384-float2(191.5,221.5))/60.5;
                        float radius=length(p);
                        float fw=max(fwidth(radius),.008);
                        float rim=1-smoothstep(.006,.009+fw,abs(radius-.996));
                        float light=saturate(dot(p,float2(-.71,-.70)));
                        float phase=6.2831853*f/40;
                        float spin=saturate(dot(p,float2(cos(phase),sin(phase))));
                        float glint=spin*spin;glint*=glint;glint*=glint;
                        float flash=rim*(.22+.52*light*light+.32*glint)*saturate(10*c.r+6*c.a);
                        c.rgb+=half3(1,.66,.34)*flash;
                        c.a=saturate(c.a+.5*flash);
                    }
                    else if(_Shape.x < -2.5)
                    {
                        if(frac(_Shape.y)>.001)
                        {
                            float2 n=float2(fmod(f+1,grid.x),grid.y-1-floor((f+1)/grid.x));
                            c=lerp(c,tex2D(_MainTex,uv+(n-cell)/grid),frac(_Shape.y));
                        }
                        // The source blade is a circular cut over independently
                        // animated streaks. Follow only the existing lit edge.
                        float2 p=float2(i.uv.x,1-i.uv.y)*float2(512,320)-float2(310,215);
                        float d=length(p)-120.75;
                        float fw=max(.23,fwidth(d));
                        float arc=smoothstep(-22,7,p.x)*(1-smoothstep(37,52,p.y));
                        // Replace only the outer two source pixels. Using the
                        // texture alpha as an edge mask would preserve the
                        // staircase after magnifying the native raster.
                        float rim=1-smoothstep(-.35-fw,.16+fw,d);
                        float blend=arc*smoothstep(-3.1,-1.1,d)*(1-smoothstep(3,6,d));
                        float flare=smoothstep(-106,-8,p.y);
                        half3 steel=lerp(half3(.99,.16,.32),half3(1,.94,.97),flare);
                        c=lerp(c,half4(steel,.99)*rim,blend);
                        float blade=arc*(1-smoothstep(.15,.5+fw,abs(d+.92)));
                        float inner=arc*(1-smoothstep(.13,.42+fw,abs(d+4.0)));
                        c.rgb+=half3(.76,.54,.43)*blade+half3(.23,.065,.092)*inner;
                        c.a=saturate(c.a+blade*.55);
                    }
                    #if defined(SHADER_API_D3D11)
                    // Attenuate premultiplied colour and coverage together.
                    if(_BladeFocus.w>0)
                        c*=1-.88*_BladeFocus.w*(1-smoothstep(.09,1,dot(i.delta,i.delta)));
                    #endif
                    return c*_Tint.a;
                }
                // Native PC clips use variable tile counts and non-square wave
                // frames. RGB and coverage share a texture, hence one sample
                // per channel, in the same colour space as the existing clips.
                if (_Shape.x < -0.5)
                {
                    float2 grid=_Shape.zw;
                    float f=floor(_Shape.y);
                    float2 cell=float2(fmod(f,grid.x),grid.y-1-floor(f/grid.x));
                    float2 scale=float2(2*grid.x,grid.y);
                    float2 inset=.5*_MainTex_TexelSize.xy*scale;
                    float2 uv=(cell+clamp(i.uv,inset,1-inset))/scale;
                    half4 c=half4(tex2D(_MainTex,uv).rgb,tex2D(_MainTex,uv+float2(.5,0)).r);
                    if(frac(_Shape.y)>.001)
                    {
                        float2 n=float2(fmod(f+1,grid.x),grid.y-1-floor((f+1)/grid.x));
                        float2 v=uv+(n-cell)/scale;
                        c=lerp(c,half4(tex2D(_MainTex,v).rgb,tex2D(_MainTex,v+float2(.5,0)).r),frac(_Shape.y));
                    }
                    return c*_Tint.a;
                }
                if (_Shape.x > 21.5) return board88(i.uv);
                if (_Shape.x > 20.5 && _Shape.x < 21.5)
                {
                    half4 tex=tex2D(_MainTex,i.uv);
                    return half4(tex.rgb*_Tint.rgb,1)*(tex.a*_Tint.a);
                }
                if (_Shape.x < 0.5)
                {
                    float2 cell = float2(fmod(_Shape.y,4),3-floor(_Shape.y/4));
                    float2 inset = 0.5*_MainTex_TexelSize.xy*float2(8,4);
                    float2 uv = (cell+clamp(i.uv,inset,1-inset))/float2(8,4);
                    half3 color = tex2D(_MainTex,uv).rgb;
                    half coverage = tex2D(_MainTex,uv+float2(0.5,0)).r;
                    // Fade the last few pixels of tightly cropped particle tiles.
                    float2 border=min(i.uv,1-i.uv);
                    half feather=smoothstep(0,max(.0001,_Shape.z),min(border.x,border.y));
                    return half4(color,coverage)*(_Tint.a*feather);
                }
                if (_Shape.x > 19.5) return windup(i.uv*2-1);
                if (_Shape.x > 18.5) return weaponTrace(i.uv*2-1);
                if (_Shape.x > 17.5)
                {
                    // Two opposing orbits keep both buffs readable on the same
                    // champion. Angular distance fades each trail behind its gem.
                    float2 p=2*i.uv-1;
                    float t=_Shape.y, fire=_Shape.z;
                    float pickup=1-smoothstep(0,.85,max(0,90-_Shape.w));
                    float phase=t*2.55+fire*UNITY_PI;
                    float2 orbit=float2(.73,.285);
                    float2 q=p/orbit;
                    float a=atan2(q.y,q.x+.00001);
                    float trail=frac((phase-a)/(2*UNITY_PI))*2*UNITY_PI;
                    float along=1-smoothstep(.04,2.82,trail);
                    float r=length(q);
                    float wave=sin(a*9-t*6)*.024+sin(a*5+t*4)*.024;
                    float arc=band(r-1+wave,.035+.068*along)*along;
                    float curl=band(r-.81-wave,.047)*along*along;
                    float haze=exp2(-17*(r-1)*(r-1))*along;
                    float2 head=orbit*float2(cos(phase),sin(phase));
                    float2 d=p-head;
                    float size=1+.11*sin(6*t)+.34*pickup;
                    float facet=(abs(d.x)+abs(d.y)*.73)/size;
                    float gem=1-smoothstep(.072,.10,facet);
                    float core=1-smoothstep(.02,.065,facet);
                    float flare=exp2(-67*dot(d,d));
                    float sparks=0;
                    [unroll] for(int j=0;j<5;j++)
                    {
                        float age=frac(t*1.4+j*.217);
                        float angle=phase-.36*j-age*1.6;
                        float2 loc=orbit*float2(cos(angle),sin(angle));
                        loc.y+=age*(.21+.18*fire+.28*pickup);
                        float2 v=abs(p-loc);
                        float fleck=v.x+v.y*(.9-.55*fire);
                        sparks+=band(fleck,.037-.022*age)*(1-age);
                    }
                    float pulse=band(r-.66-.59*(1-pickup),.065)*pickup;
                    float3 tip=lerp(float3(.42,.98,1),float3(1,.69,.10),fire);
                    float3 light=_Tint.rgb*(1.22*arc+.68*haze+.84*flare+.75*pulse+gem)+
                        tip*(.78*curl+sparks+.68*gem)+core;
                    float alpha=saturate(arc+.64*haze+.6*flare+gem+sparks+curl+pulse);
                    return half4(light,alpha)*_Tint.a;
                }
                if (_Shape.x > 16.5)
                {
                    // The outside edge follows the exact combat radius. A thin
                    // continuous rim connects 48 dashes across the ground.
                    float2 p=2*i.uv-1;
                    float distanceIn=(1-length(p))*_Shape.y/(1+1.25*_Shape.z);
                    float tick=frac(atan2(p.y,p.x)*7.639437);
                    float dash=1-smoothstep(.32,.37,abs(tick-.5));
                    float rimLight=band(distanceIn-.112,.104);
                    float glow=exp2(-distanceIn*6);
                    float alpha=(.78*band(distanceIn-.138,.186)+.28*glow)*lerp(.4+.6*dash,1,_Shape.z);
                    float3 rgb=_Tint.rgb*(rimLight*(.33+.67*dash)+.36*glow)+.15*rimLight*dash;
                    return half4(rgb,saturate(alpha))*_Tint.a;
                }
                if (_Shape.x > 15.5)
                {
                    // A fractured shell opens into twelve independently receding facets.
                    float2 p=2*i.uv-1;
                    float r=length(p), t=saturate(_Shape.y);
                    float travel=1-(1-t)*(1-t);
                    float sector=atan2(p.y,p.x+.00001)*1.9098593+_Shape.z;
                    float seed=frac(sin(floor(sector)*42.17+1.3)*1347.81);
                    float local=frac(sector)-.5;
                    float q=(r-.405-travel*(.235+.215*seed))/(.13-.075*t);
                    float facet=abs(local+(.23-.44*seed)*q)+abs(q)*.38;
                    float edge=.53-.4*t;
                    float shard=1-smoothstep(edge-.045,edge,facet);
                    float glint=band(facet-edge+.07,.067)*shard;
                    float halo=band(r-.41-.5*travel,.028-.016*t)*(1-smoothstep(.06,.56,t));
                    float spark=band(local+.24,.045)*band(r-.49-travel*(.29+.13*seed),.045);
                    float glow=exp2(-64*(r-.42)*(r-.42))*(1-smoothstep(0,.48,t));
                    float fade=(1-smoothstep(.38,1,t))*(1-smoothstep(.91,1,r))*_Tint.a;
                    float3 light=_Tint.rgb*(shard*.86+glow*.66+halo)+glint+spark+halo*.72;
                    return half4(light,saturate(shard*.85+glint+halo+spark+glow*.35))*fade;
                }
                if (_Shape.x > 14.5)
                {
                    // One camera-facing quad per confirmed contact. The core snaps
                    // on immediately, then tapered strokes break up into moving sparks.
                    float2 p=2*i.uv-1;
                    float t=saturate(_Shape.y), crit=_Shape.w;
                    float sn=sin(_Shape.z), cs=cos(_Shape.z);
                    float2 q=float2(dot(p,float2(cs,sn)),dot(p,float2(-sn,cs)));
                    float r=length(q);
                    float fade=1-smoothstep(.34,1,t);
                    float energy=1-smoothstep(.05,.72,t);
                    float reach=.54+.38*smoothstep(0,.46,t);
                    float u=saturate(1-abs(q.x)/reach);
                    float v=saturate(1-abs(q.y)/(.50+.19*crit));
                    float slash=band(q.y,.002+.096*u*u)*step(abs(q.x),reach);
                    float across=band(q.x+.24*q.y,.002+.058*v*v)*step(abs(q.y),.50+.19*crit);
                    float flash=(slash+across+exp2(-68*r*r))*energy;
                    float glow=exp2(-16*r*r)*energy;
                    float sector=atan2(q.y,q.x+.00001)*(crit>.5?2.228169:1.591549)+.33;
                    float seed=frac(sin(floor(sector)*34.279+6.51)*132.72);
                    float ray=abs(frac(sector)-.5+(.5-seed)*.48);
                    float travel=(.20+.71*(1-(1-t)*(1-t)))*(.62+.38*seed);
                    float shape=ray*1.12+abs(r-travel)*(.75+.4*seed);
                    float spark=band(shape,.115*(1-.67*t))*smoothstep(.07,.20,r);
                    float edge=band(shape,.145*(1-.67*t))*smoothstep(.07,.20,r);
                    float ridge=band(r-(.18+.56*t),.022)*(.25+crit*.6)*energy;
                    float light=saturate(flash+spark*.66+ridge);
                    half3 rgb=lerp(_Tint.rgb,half3(1,1,.94),light)*light+_Tint.rgb*(glow*.85+spark*.46);
                    float shade=energy*band(q.y,.013+.116*u*u)*smoothstep(0,.32,u);
                    rgb+=_Tint.rgb*(edge*.24+shade*.32);
                    return half4(rgb,saturate(light+glow*.5+edge*.73+shade*.86))*(_Tint.a*fade);
                }
                if (_Shape.x > 12.5)
                {
                    float2 p=2*i.uv-1;
                    float t=saturate(_Shape.y), age=_Shape.z, mode=_Shape.w;
                    if(mode>1.5)
                    {
                        // Feathered glint. Its world trajectory and lifetime
                        // come from the same snapshot as the ground seal.
                        float d=abs(p.x)*1.35+abs(p.y);
                        float core=band(d,.62);
                        float halo=exp2(-5*dot(p,p))*(1-smoothstep(.72,1,length(p)));
                        return half4(_Tint.rgb*(.58*halo+core),saturate(.49*halo+core))*_Tint.a;
                    }
                    float lift=smoothstep(.84,1,t);
                    if (_Shape.x < 13.5)
                    {
                        float r=length(p);
                        float a=atan2(p.x,p.y+.00001);
                        float turn=frac(a/6.283185+1);
                        float sweep=1-smoothstep(t-.004,t+.004,turn);
                        float head=length(p-.80*float2(sin(6.283185*t),cos(6.283185*t)));
                        float glow=exp2(-44*(r-.69)*(r-.69))*(1-smoothstep(.84,1,r));
                        float track=band(r-.80,.035);
                        float inner=band(r-(.59-.22*lift),.016);
                        float petals=smoothstep(.12,.9,cos(a*6-age*1.7));
                        float guide=band(r-.68,.019)*petals;
                        float lead=exp2(-115*head*head);
                        float sealLine=track*(.18+.82*sweep)+.53*guide+inner*(.28+.36*lift);
                        float light=glow*(.3+.08*sin(4*age)+.18*lift)+.63*lead;
                        if(abs(mode)>.5)
                        {
                            // Arrival spreads into a soft ripple. Interruption
                            // releases only the residual ring at the old feet.
                            sealLine=track*.75+.44*band(r-.66-.1*t,.026);
                            light=glow*(mode>0?.6:.23);
                            lead=0;
                        }
                        float shadow=band(r-.8,.071)*.47+glow*.28;
                        half3 rgb=half3(.01,.09,.15)*shadow+_Tint.rgb*(.85*sealLine+light)+
                            half3(.77,.98,1)*(.75*lead+.24*sealLine);
                        return half4(rgb,saturate(shadow+sealLine*.77+light*.55))*_Tint.a;
                    }
                    // A soft, drifting curtain sits behind the operator.
                    float y=i.uv.y;
                    float x=p.x+.052*sin(5*y-2*age);
                    float falloff=smoothstep(.02,.2,y)*(1-smoothstep(.29,1,y));
                    float feather=1-smoothstep(.63,1,abs(x));
                    float flow=.5+.5*cos(14*x+2.5*y-2*age);
                    float ribbon=abs(x)-(.62-.17*y+.04*cos(5*y+age*2));
                    float haze=exp2(-13*ribbon*ribbon);
                    float shaft=exp2(-4*x*x);
                    float energy=mode>.5?.88:lift;
                    float mist=(haze*(.24+.19*flow)+shaft*(.15+.53*energy))*falloff*feather;
                    float streak=exp2(-180*ribbon*ribbon)*falloff*(.25+.35*energy);
                    half3 rgb=_Tint.rgb*mist+half3(.61,.97,1)*streak;
                    return half4(rgb,saturate(.64*mist+streak))*_Tint.a;
                }
                if (_Shape.x > 11.5)
                {
                    // Compact skill badge. Its team-colored rim counts down
                    // clockwise and never pretends to be a ground hit radius.
                    float2 d=2*i.uv-1;
                    float r=length(d);
                    float turn=frac(atan2(d.x,d.y+.00001)/6.283185+1);
                    half4 icon=tex2D(_MainTex,saturate(.5+.62*d));
                    half3 rim=_Tint.rgb*lerp(.28,1,step(turn,_Shape.y));
                    half3 badge=lerp(icon.rgb*icon.a,rim,smoothstep(.68,.78,r));
                    half opacity=1-smoothstep(.90,1,r);
                    return half4(badge,1)*opacity;
                }
                if (_Shape.x > 10.5)
                {
                    // Logos E uses the original scrolling trail. With the shared
                    // One / OneMinusSrcAlpha blend, zero output alpha is additive.
                    half4 trail=tex2D(_MainTex,i.uv-float2(_Shape.y,0));
                    return half4(trail.rgb*_Tint.rgb*(trail.a*_Tint.a),0);
                }
                float2 p=2*i.uv-1;
                if (_Shape.x>2.5) return skillTrace(p);
                float radius=length(p), aa=max(0.0001,fwidth(radius));
                float mask=saturate((1-radius)/aa+0.5);
                if (_Shape.x < 1.5)
                {
                    mask *= saturate((radius-1+_Shape.y)/aa+0.5);
                    if (_Shape.z > 0) mask *= step(0.5*radius,p.x);
                    return half4(_Tint.rgb,1)*(_Tint.a*mask);
                }
                return half4(_Tint.rgb*(_Tint.a*mask),0);
            }
            ENDCG
        }
    }
}
