using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // Warm white is confined to the specular edge. The broad light, glints,
        // cast strip and ash all use the same crimson / iron ramp.
        static readonly Color CCoal=new Color32(24,4,13,255),CBlood=new Color32(103,0,19,255),
            CWine=new Color32(167,0,21,255),CRed=new Color32(245,9,27,255),
            CScar=new Color32(255,38,48,255),CLight=new Color32(255,116,103,255),
            CIce=new Color32(255,225,188,255),CBrass=new Color32(240,137,52,255);
        // An open, broken mantle behind the armor. The gap at the front leaves the
        // gold charge markers exposed. No independent emitter can outlive a stance.
        void DestructionMantle(Vector3 feet,float time,float charge)
        {
            var h=viewAngle*Vector3.right;
            var v=viewAngle*Vector3.up;
            float wave=.5f+.5f*Mathf.Sin(time*3.16f);
            float energy=.78f+.19f*wave+.26f*charge;
            float radius=3.10f+.10f*wave;
            under.Stamp(18,feet,Vector3.right*10.7f,Vector3.forward*8.1f,NScale(CBlood,energy*.94f));
            under.Stamp(18,feet+v*.44f,h*9.74f,v*4.1f,NScale(CRed,energy*.53f));
            for(int k=-1;k<=1;k+=2)
            {
                float angle=k==1?-.88f:Mathf.PI-1.37f;
                under.Arc(feet,radius,.88f,angle,2.25f,NScale(CBlood,energy*.82f),true,true);
                under.Arc(feet,radius,.22f,angle,2.14f,NScale(CRed,energy),false,true);
                under.Arc(feet,radius+.26f,.08f,angle+.18f,.83f,NScale(CScar,energy*.94f),false,true);
                var shoulder=feet+h*k*(2.68f+.11f*wave)+v*1.65f;
                under.Stamp(18,shoulder,h*5.3f,v*6.25f,NScale(CRed,energy*.85f));
                for(int j=0;j<4;j++)
                {
                    float progress=Mathf.Repeat(time*(.49f+.092f*j)+j*.35f+.17f*k,1);
                    float alpha=energy*Mathf.Sin(progress*Mathf.PI);
                    float height=progress*(3.45f+.38f*j+charge*.46f);
                    var s=feet+h*k*(2.82f+.21f*j-.52f*progress+.37f*Mathf.Sin(progress*5+j))+v*height;
                    var d=v*(.66f+j*.16f)+h*k*(.23f+.15f*wave);
                    under.Stamp(18,s,h*1.96f,v*2.58f,NScale(CScar,alpha*.7f));
                    under.Strip(s-d*.78f,s+d,h,.205f,.01f,NScale(CRed,alpha*.89f),EdgeZero(CScar));
                    under.Strip(s-d*.17f,s+d*.52f,h,.087f,0,NScale(CLight,alpha),NScale(CRed,.2f*alpha));
                    if(j==2||j==3)above.Diamond(s+h*k*.27f,d*.19f,h*.071f,NScale(CScar,alpha));
                }
            }
        }
        void NScreen(Vector3 d,out Vector3 axis,out Vector3 side)
        {
            Vector3 right=viewAngle*Vector3.right,up=viewAngle*Vector3.up;
            float dx=Vector3.Dot(d,right),dy=Vector3.Dot(d,up);
            if(dx*dx+dy*dy<.0001f){axis=right;side=up;return;}
            float inv=1/Mathf.Sqrt(dx*dx+dy*dy);
            axis=right*(dx*inv)+up*(dy*inv);side=up*(dx*inv)-right*(dy*inv);
        }
        void NRedStar(Vector3 p,Vector3 x,Vector3 y,float w,float a)
        {
            if(a<=0)return;
            above.Stamp(18,p,x*(w*2.85f),y*(w*2.85f),NScale(CWine,.74f*a));
            above.Stamp(18,p,x*(w*1.75f),y*(w*1.24f),NScale(CRed,a));
            above.Diamond(p,x*(w*1.03f),y*(.09f*w),NScale(CRed,.80f*a));
            above.Diamond(p,y*(w*.59f),x*(.07f*w),NScale(CScar,.82f*a));
            above.Diamond(p,x*(w*.78f),y*(.029f*w),NScale(CIce,a));
            above.Diamond(p,y*(w*.36f),x*(.038f*w),NScale(CIce,a));
            above.Stamp(18,p,x*(w*.55f),y*(w*.5f),NScale(CIce,a));
        }
        void NPrime(Vector3 tip,float f,bool rage,bool strong)
        {
            Vector3 x=viewAngle*Vector3.right,y=viewAngle*Vector3.up;
            float r=(strong?2.8f:1.72f)*f;
            if(rage||strong)NRedStar(tip,x,y,r,.87f*f);
            else NFlare(tip,r,.78f*f,CBrass);
        }
        void NBasic(CombatEvent e,Vector3 p,float age)
        {
            NStroke(NP(e.originX,e.originZ),p,age,e.northRage,e.northStrong,e.id);
        }
        void NStroke(Vector3 origin,Vector3 target,float age,bool rage,bool strong,int id)
        {
            float t=age/(strong?.44f:.36f);if(t>=1)return;
            float f=1-t*t,edge=Mathf.Clamp01(1.34f-t*1.65f);
            var right=viewAngle*Vector3.right;
            var up=viewAngle*Vector3.up;
            float facing=Vector3.Dot(target-origin,right)<0?-1:1;
            var blade=NF(origin,3.17f)+right*(facing*1.1f);
            var hit=NF(target,2.53f);
            if((target-origin).sqrMagnitude<.27f)hit+=right*facing;
            NScreen(hit-blade,out var dir,out var side);
            var tint=rage?CRed:strong?new Color32(255,68,23,255):CBrass;
            float factor=strong?1.25f:1;
            // The marching clip is a straight jab. The second clip winds up
            // above the shoulders and carves down through the point of contact.
            if(!rage)
            {
                Vector3 end=hit+dir*(2.65f+.87f*t);
                Vector3 start=blade-dir*.48f;
                above.Strip(start,end,side,.67f*factor,.04f,EdgeZero(CCoal),NScale(CWine,edge));
                above.Strip(start,hit,side,.08f,.69f*factor,NScale(InkN,.18f*f),NScale(CCoal,.9f*f));
                above.Strip(hit,end,side,.69f*factor,0,NScale(CCoal,.9f*f),NScale(CBlood,edge));
                above.Strip(start,hit,side,.025f,.41f*factor,NScale(HotN,.34f*f),NScale(tint,f));
                above.Strip(hit,end,side,.41f*factor,.01f,NScale(tint,f),NScale(CIce,edge));
                above.Diamond((start+end)*.5f,(end-start)*.53f,side*.125f*factor,NScale(PaleN,edge));
                for(int i=-1;i<=1;i+=2){
                    float r=i*(.75f+t*.75f);
                    above.Strip(start+side*(r*.31f),end+side*r-dir*.74f,side,.018f,.112f,EdgeZero(tint),NScale(tint,f));
                    above.Strip(hit+side*(r*.38f)-dir*1.18f,end+side*r-dir*.74f,side,.065f,.017f,NScale(PaleN,f),NScale(PaleN,edge));
                    var ay=(dir+side*i).normalized;var ax=(dir-side*i).normalized;
                    above.Stamp(19,hit-dir*1.02f-side*i*1.7f,ax*7.7f,ay*6.5f,NScale(tint,.81f*f));
                }
            }
            else
            {
                Vector3 a=NF(origin,8.77f)-right*(1.26f*facing);
                Vector3 pivot=hit+up*5.47f+right*(2.86f*facing);
                Vector3 b=hit-up*1.87f+right*(1.05f*facing);
                // Widen the middle of the sweep while keeping a sharp tip.
                Vector3 old=a,normal=up;
                float fw=0;
                const int n=25;
                for(int i=1;i<=n;i++)
                {
                    float h=(i/(float)n)*Mathf.Lerp(.77f,1,Mathf.Clamp01(t*6));
                    var pt=Vector3.Lerp(Vector3.Lerp(a,pivot,h),Vector3.Lerp(pivot,b,h),h);
                    NScreen(pt-old,out _,out var outgoing);
                    if(i==1)normal=outgoing;
                    float w=Mathf.Sin(h*Mathf.PI)*(.72f+t*.29f)*factor;
                    var oldN=normal*fw;var newN=outgoing*w;
                    above.Band(old,pt,oldN*1.21f,newN*1.21f,NScale(CCoal,.94f*f));
                    above.Band(old,pt,oldN*.85f,newN*.85f,NScale(CRed,f));
                    above.Band(old-oldN*.35f,pt-newN*.35f,oldN*.23f,newN*.23f,NScale(CLight,edge));
                    above.Band(old-oldN*.41f,pt-newN*.41f,oldN*.092f,newN*.092f,NScale(CIce,edge));
                    above.Band(old+oldN*1.52f,pt+newN*1.52f,oldN*.064f,newN*.064f,NScale(CRed,edge));
                    old=pt;normal=outgoing;fw=w;
                }
                above.Stamp(20,hit-right*facing*3.92f+up*.44f,right*(facing*10.5f),up*10.2f,NScale(CScar,.82f*f));
            }
            float size=(strong?6.34f:4.45f)*(1+.29f*t);
            above.Stamp(15,hit,right*size,up*size,NScale(tint,.9f*edge));
            above.Stamp(13,hit,right*size*.69f,up*size*.87f,NScale(Color.white,.94f*edge));
            if(strong){
                under.Arc(target,1.42f+2.63f*t,.72f*(1-t),0,PiN,NScale(tint,.81f*f),true);
                under.Stamp(9,target,Vector3.right*5.14f,Vector3.forward*7.9f,NScale(InkN,.89f*f));
                above.Stamp(21,hit-dir*1.38f-side*1.6f,dir*7.6f,side*7.35f,NScale(CIce,f));
                NRedStar(hit,dir,side,3.7f,edge);
            }
            else if(rage)NRedStar(hit,dir,side,2.54f,edge);
            else NFlare(hit,2.74f,edge,HotN);
            NSparks(hit,id,t,strong?14:8,strong?4.37f:3.06f,tint);
        }

        void NSight(Vector3 p,Vector3 d,float charge,bool enemy,NorthRig rig)
        {
            float half=NorthState.SpearRadius(NorthSpear);
            float len=NorthState.SpearRange(NorthSpear,charge),spin=charge*charge*3.9f+charge*3.39f;
            var end=p+d*len;var x=PerpN(d);
            var up=viewAngle*Vector3.up;var right=viewAngle*Vector3.right;
            float glow=.61f+.38f*charge;
            var color=enemy?CScar:CRed;
            under.Edge(p,end,half*2,NScale(CCoal,.25f));
            under.Span(p,end,half*1.95f,half*1.95f,NScale(CWine,.37f*glow),NScale(CRed,.26f*glow));
            under.Span(p,end,.24f,.08f,NScale(CRed,.88f),NScale(CLight,.72f));
            under.Edge(p,end,.044f,NScale(CIce,.77f));
            for(int s=-1;s<=1;s+=2)
            {
                var shift=x*(half*s);
                under.Edge(p+shift,end+shift,.29f,NScale(CCoal,.88f));
                under.Edge(p+shift,end+shift,.15f,color);
                under.Span(p+shift*.979f,end+shift*.979f,.048f,.085f,CLight,CIce);
                under.Span(p+shift*.86f,end+shift*.86f,.045f,.28f,NScale(CBlood,.48f),CRed);
                under.Span(end+shift,end,.35f,.13f,CRed,CIce);
                for(int i=0;i<5;i++)
                {
                    float f=Mathf.Repeat(i*.2f+charge*1.36f,1);
                    var tip=p+d*(len*f);
                    under.Span(tip+shift*.75f-d*2.22f,tip,.027f,.18f,NScale(CScar,.16f),NScale(CLight,Mathf.Sin(Mathf.PI*f)));
                    var notch=p+d*(len*(i+1)*.1667f)+shift;
                    under.Diamond(notch,d*.48f,x*.18f,CCoal);
                    under.Diamond(notch,d*.34f,x*.091f,CLight);
                }
            }
            NMark(end,d,1.7f,1,CRed);
            under.Arc(p,4.92f,.44f,0,PiN,CCoal);
            under.Arc(p,4.92f,.28f,0,PiN,NScale(CWine,.93f));
            under.Arc(p,4.92f,.15f,Mathf.PI*.5f,PiN*charge,CScar);
            under.Arc(p,4.71f,.067f,Mathf.PI*.5f,PiN*charge,CLight);
            NMark(p+RadialN(Mathf.PI*.5f+PiN*charge)*4.92f,d,.91f,1,CRed);
            var ready=rig!=null&&rig.holding?rig.weaponPoint:NF(p,5.66f);
            var center=NF(p,3.9f);
            float pulse=.85f+.15f*Mathf.Cos(charge*31);
            under.Stamp(18,p,d*14.7f,x*14.7f,NScale(CRed,.71f*glow));
            under.Stamp(8,p,d*10.7f,x*10.7f,NScale(CWine,glow*.58f));
            for(int i=0;i<4;i++)
            {
                float a=spin+PiN*.25f*i;
                under.Arc(p,5.28f,.36f,a,.99f,NScale(CRed,glow),false,true);
                under.Arc(p,5.57f,.11f,a+.19f,.74f,NScale(CLight,glow),false,true);
            }
            // Feed the raised weapon from the flanks, leaving the character
            // silhouette and the edges of the real hit strip visible.
            for(int i=0;i<17;i++){
                float t=Mathf.Repeat(i*.618034f+charge*(1.7f+i*.043f)+charge*charge*.39f,1);
                float a=i*2.4f+spin*.27f;
                Vector3 offset=right*Mathf.Sin(a)+up*Mathf.Cos(a);
                Vector3 tail=Vector3.Lerp(center+offset*(7.6f+(i%3)),ready,t*t);
                Vector3 head=Vector3.Lerp(tail,ready,.16f+.22f*t);
                NScreen(ready-tail,out _,out var normal);
                float width=Mathf.Sin(t*Mathf.PI)*(.16f+.09f*charge);
                above.Strip(tail,head,normal,.005f,width,EdgeZero(CWine),NScale(CRed,glow));
                above.Strip(tail,head,normal,.003f,width*.23f,EdgeZero(CScar),NScale(CIce,glow));
            }
            var turn=right*Mathf.Cos(spin)+up*Mathf.Sin(spin);
            var roll=up*Mathf.Cos(spin)-right*Mathf.Sin(spin);
            float r=(3.73f+3.49f*charge)*pulse;
            above.Stamp(14,ready,turn*r,roll*r,NScale(CRed,.77f*glow));
            above.Stamp(20,ready,turn*r*1.23f,roll*r*1.23f,NScale(CScar,.91f*glow));
            above.Stamp(20,ready,-turn*r*1.15f,-roll*r*1.15f,NScale(CRed,glow));
            NRedStar(ready,right,up,r*.71f,glow);
        }

        // Keep the shaft fully visible at every camera bearing. A tapered wake
        // and two bevelled prongs frame the original spear and its central edge.
        void NPole(Vector3 tip,Vector3 forward,Vector3 cross,float length,float fade,float force)
        {
            Vector3 v=forward*length;
            float shaft=length*.040f;
            Vector3 l=tip-v;
            var neck=tip-v*.295f;
            above.Strip(l,neck,cross,shaft*.85f,shaft*1.62f,NScale(CWine,.54f*fade),NScale(CRed,.75f*fade));
            above.Stamp(16,tip-v*.48f,cross*(length*1.36f),v*1.24f,NScale(CRed,.93f*fade));
            above.Stamp(17,tip-v*.491f,cross*length,v,NScale(Color.white,fade));
            above.Strip(l,neck,cross,shaft*.44f,shaft*.62f,NScale(CCoal,fade),NScale(CCoal,fade));
            above.Strip(l-cross*shaft*.39f,neck-cross*shaft*.55f,cross,.034f,.057f,NScale(CBlood,fade),NScale(CScar,fade));
            above.Strip(l+cross*shaft*.24f,neck+cross*shaft*.49f,cross,.046f,.114f,NScale(CScar,fade),NScale(CLight,fade));
            above.Strip(l,neck,cross,.034f,.067f,NScale(CWine,fade),NScale(CScar,fade));
            above.Diamond(l+v*.034f,v*.064f,cross*shaft*.84f,NScale(CCoal,fade));
            above.Diamond(l+v*.034f,v*.048f,cross*shaft*.49f,NScale(CRed,fade));
            for(int i=0;i<7;i++)
            {
                var m=l+v*(.104f+i*.078f);
                above.Strip(m-cross*shaft*.51f,m+cross*shaft*.51f+v*.035f,forward,.069f,.045f,
                    NScale(CBlood,fade),NScale(i%2==1?CScar:CLight,fade));
            }
            var blade=tip-v*.22f;
            for(int s=-1;s<=1;s+=2)
            {
                var side=cross*s;
                Vector3 wing=blade+side*(length*.082f);
                Vector3 barb=tip-v*.374f+side*(length*(.13f+.019f*force));
                Vector3 cut=tip-v*.307f+side*(length*.045f);
                Vector3 root=tip-v*.356f;
                var shadow=NScale(CCoal,fade);
                var mid=NScale(s==1?CBlood:CWine,fade);
                var border=NScale(CScar,fade);
                above.Facet(tip,wing,root,shadow,shadow,shadow);
                above.Facet(blade+v*.085f,barb,cut,shadow,shadow,shadow);
                above.Facet(tip-v*.04f,wing-side*shaft*.34f,neck,mid,NScale(s==1?CRed:CCoal,fade),mid);
                above.Facet(blade+v*.02f,barb-side*.29f+v*.04f,cut,mid,border,shadow);
                above.Strip(wing,tip,side,.118f,.018f,border,NScale(CIce,fade));
                above.Strip(wing,barb,forward,.106f,.027f,NScale(CLight,fade),border);
                above.Strip(barb,cut,side,.032f,.112f,border,mid);
                above.Facet(tip,blade+side*(length*.032f),neck,NScale(CIce,fade),NScale(s<0?CScar:CLight,fade),border);
            }
            // A dark collar and inlaid red gem visually bind both wings to
            // the shaft even when the tip is already hitting a pale surface.
            above.Diamond(neck,v*.115f,cross*shaft*1.22f,NScale(CCoal,fade));
            above.Diamond(neck,v*.088f,cross*shaft*.96f,NScale(CScar,fade));
            above.Diamond(neck,v*.070f,cross*shaft*.69f,NScale(CBlood,fade));
            above.Diamond(neck,v*.048f,cross*shaft*.31f,NScale(CIce,fade));
            above.Diamond(tip-v*.125f,v*.135f,cross*.078f,NScale(CIce,fade));
        }

        // Dim the outside of each face as well as both ends. This avoids a
        // flat, opaque rectangle across the leading edge at diagonal angles.
        void NFlareFin(Vector3 tail,Vector3 ridge,Vector3 tip,Vector3 halfWidth,Color tint)
        {
            var clear=EdgeZero(tint);
            for(int s=-1;s<=1;s+=2){
                var corner=ridge+halfWidth*s;
                above.Facet(tail,corner,ridge,clear,clear,tint);
                above.Facet(ridge,corner,tip,tint,clear,clear);
            }
        }

        float NorthSpearSpeed=>Mathf.Max(.1f,(float?)NorthSpear?["speed"]??62f);
        void NJavelin(Vector3 origin,Vector3 d,float range,float age,float strength)
        {
            if(range<=0)return;
            float speed=NorthSpearSpeed,half=NorthState.SpearRadius(NorthSpear);
            float flight=range/speed,t=Mathf.Min(age,flight);
            float fade=Mathf.Clamp01(1-(age-flight)*5.4f);
            float full=14.85f+4.55f*strength;
            // Reveal from the release point. Do not grow the pole through the
            // caster's back while the tip is still in the wind-up flash.
            float length=Mathf.Min(full,5.24f+53.5f*t);
            var x=PerpN(d);var ground=origin+d*(t*speed);
            float lift=2.45f+1.24f*Mathf.Sin(Mathf.PI*t/flight);
            // Flat spear and wake share a camera-facing plane. At a steep
            // pitch their rear can dip under the lane and clip halfway through
            // the shaft. Bias towards the orthographic camera without changing
            // the projected tip, apparent size or the ground hit footprint.
            var p=NF(ground,lift)+viewAngle*Vector3.back*25.5f;
            NScreen(d,out var axis,out var side);
            var right=viewAngle*Vector3.right;var up=viewAngle*Vector3.up;
            float stage=Mathf.Clamp01(age/.37f);
            float plume=1-stage;
            if(plume>0){
                var opening=NF(origin,3.13f)+axis*2;
                var width=4.3f+4.75f*stage;
                under.Arc(origin,2.7f+stage*6.39f,1.43f*plume,0,PiN,NScale(CBlood,plume*.74f),true);
                under.Arc(origin,3.28f+stage*6.39f,.19f,0,PiN,NScale(CRed,plume));
                above.Stamp(14,opening,side*width*1.8f,axis*width*1.7f,NScale(CRed,plume*.80f));
                NRedStar(opening,side,axis,6.84f,plume*.83f);
                NSparks(opening,71,stage,18,8.1f,CRed);
            }
            // A pair of outer shock crests marks the full collision width.
            float ash=Mathf.Clamp01(1-(age-flight)*2.54f);
            if(ash>0){
                float ll=t*speed;
                under.Span(origin,ground,.14f,2*half,EdgeZero(CCoal),NScale(CWine,.45f*ash));
                under.Span(origin,ground,.12f,.39f,EdgeZero(CBlood),NScale(CRed,ash));
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3 edge=x*sign*half;
                    var front=ground+edge;
                    under.Span(origin+edge*.3f,front,.048f,.35f,EdgeZero(CWine),NScale(CRed,ash*.8f));
                    under.Span(front-d*2.56f,ground,.033f,.125f,NScale(CLight,ash),NScale(CRed,ash));
                }
                for(int i=0;i<8;i++)
                {
                    float m=ll-(i+1)*4.16f;
                    if(m<=0)break;
                    var scar=origin+d*m;
                    under.Stamp(9,scar,x*(i%2==0?3:-3),d*5.9f,NScale(CCoal,ash*(.88f-.087f*i)));
                    under.Diamond(scar+x*.14f,d*2.54f,x*.15f,NScale(CRed,ash*(.82f-.08f*i)));
                }
            }
            if(fade<=0)return;
            Vector3 wake=p-axis*(length+Mathf.Clamp((t-.205f)*49f,0,11));
            var shoulder=p-axis*(length*.295f);
            NFlareFin(wake,shoulder,p+axis*.66f,side*5.09f,NScale(CWine,fade*.94f));
            NFlareFin(wake+axis*.9f,shoulder,p+axis*.38f,side*3.62f,NScale(CRed,fade*.96f));
            NFlareFin(wake+axis*2,shoulder,p,side*1.89f,NScale(CLight,fade*.86f));
            for(int s=-1;s<=1;s+=2){
                var wing=side*s;
                var neck=p-axis*length*.27f;
                var back=wake+wing*1.8f;
                var flare=neck-axis*(length*.208f)+wing*((3.46f+strength)*Mathf.Clamp01(t*6));
                var keel=neck-axis*3.2f+wing*(.82f+.6f*strength);
                var ember=NScale(CScar,.95f*fade);
                above.Facet(back,flare,keel,EdgeZero(CBlood),NScale(CRed,.19f*fade),ember);
                above.Facet(keel,flare,neck,ember,NScale(CRed,.19f*fade),NScale(CScar,.97f*fade));
                above.Strip(back,flare,wing,.028f,.16f,EdgeZero(CRed),NScale(CLight,.83f*fade));
                above.Strip(flare,neck,axis,.008f,.17f,NScale(CRed,fade),NScale(CLight,fade));
                for(int i=0;i<6;i++)
                {
                    float k=Mathf.Repeat(t*2.45f+i*.1736f+.09f*s,1);
                    Vector3 start=p-axis*(3.29f+length*k)+wing*(1.5f+2.3f*k+Mathf.Sin(i*3.14159f*.5f));
                    above.Strip(start-axis*(2f+6*k)+wing*.51f,start,wing,.017f,.116f*(1-k),EdgeZero(CWine),NScale(i%3==0?CLight:CRed,fade));
                }
            }
            above.Stamp(18,p-axis*4,right*15,up*15,NScale(CRed,.83f*fade));
            NPole(p,axis,side,length,fade,strength);
            NRedStar(p,axis,side,(2.94f+strength*1.37f),.91f*fade);
            NRedStar(p-axis*(length*.295f),axis,side,1.68f,.64f*fade);
        }

        void NPierce(Vector3 p,Vector3 d,float age,int id)
        {
            float t=age/.64f;if(t>=1)return;
            float rise=1-(1-t)*(1-t),a=1-t*t,flash=Mathf.Clamp01(1-t*2.36f);
            var x=PerpN(d);
            NScreen(d,out var axis,out var side);
            var v=NF(p,2.41f);
            under.Arc(p,1.1f+7.09f*rise,1.43f*(1-t),0,PiN,NScale(CBlood,a*.85f),true);
            under.Arc(p,1.33f+7.09f*rise,.27f*(1-t),0,PiN,NScale(CScar,a));
            under.Stamp(9,p,x*9.28f,d*13,NScale(CCoal,.89f*a));
            under.Stamp(10,p,x*9,d*12,NScale(CRed,a));
            for(int i=0;i<8;i++){
                var u=RadialN(i*PiN/8+.18f);
                var o=p+u*(1.47f+rise*(i%2==1?3.2f:4.55f));
                under.Diamond(o,u*(2.2f*(1-t)),PerpN(u)*.31f,NScale(CWine,a));
                under.Diamond(o,u*(1.6f*(1-t)),PerpN(u)*.119f,NScale(CLight,a));
            }
            float width=7.56f+4.21f*rise;
            above.Stamp(15,v,side*width,axis*width,NScale(CRed,.92f*a));
            above.Stamp(13,v,side*(width*.65f),axis*width,NScale(CLight,a));
            above.Diamond(v,axis*(9.81f+rise*4.8f),side*.46f,NScale(CRed,flash));
            NRedStar(v,axis,side,6.17f,flash);
            NSparks(v,id,t,21,8.4f,CScar);
        }
    }
}
