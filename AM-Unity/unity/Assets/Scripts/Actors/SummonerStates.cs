using UnityEngine;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        void Suppress(Vector3 p,float t,float exit)
        {
            float squeeze=Snap(t-.025f,.235f);
            float open=Rise(exit,.216f);
            float entered=Rise(t+.012f,.083f);
            float pulse=.5f+.5f*Mathf.Cos(t*5.18f);
            float visible=entered*Fade(exit,0,.258f);
            float slam=Ramp(t,.042f,.126f)*Fade(t,.149f,.364f);
            float sink=2.96f-1.81f*squeeze;
            Print(39,p,7.2f,6.3f,.85f*visible,0,t);
            float strap=6.9f-1.14f*squeeze+open*1.6f;
            Print(34,p,strap,strap*.81f,(.79f+.16f*pulse)*visible,.32f+.18f*Mathf.Sin(t*2.14f),
                t*.35f,Ramp(exit,0,.25f),.017f);
            for(int side=-1;side<=1;side+=2)
            {
                float excursion=4.055f-1.35f*squeeze+1.65f*open;
                var clip=p+horizontal*(side*excursion)+vertical*(sink+1.66f+.05f*pulse+.48f*open);
                float w=3.28f-.12f*squeeze;
                float yaw=side*(.13f+.25f*open-.21f*(1-squeeze));
                float decay=Ramp(exit,.016f,.243f);
                Sign(38,clip,4.1f,6.5f,(.54f+.34f*slam)*visible,0,t,decay,.08f);
                Sign(32,clip,-side*w,3.96f,.995f*visible,yaw,-t*.62f,decay);
                Sign(33,clip,-side*w,3.96f,(.22f+.16f*pulse+.39f*slam)*visible,yaw,-t*.92f,decay,.037f);
                var shoe=p+horizontal*side*(2.56f+open*.73f)+vertical*(.61f+.27f*open);
                Sign(36,shoe,-side*2.12f,1.62f,visible*.79f,side*.14f,-t,decay);
                for(int j=0;j<2;j++)
                {
                    float u=Mathf.Repeat(t*1.165f+j*.5f,1);
                    var pos=clip+vertical*(1.98f-3.85f*u)+horizontal*(side*(-.09f+.78f*Mathf.Sin(u*3.14f)));
                    Sign(35,pos,-side*1.63f,2.26f,visible*Mathf.Sin(u*Mathf.PI),yaw,-t*1.92f,decay,.018f);
                }
                Sign(37,shoe+horizontal*side*(.6f+1.34f*Rise(t-.094f,.25f)),side*2.19f,1.43f,
                    slam*.84f,-side*.2f,t,Ramp(t,.175f,.35f));
                if(exit>=0)
                {
                    float depart=Rise(exit,.285f);
                    var chips=clip+horizontal*side*depart*.83f-vertical*(depart*depart);
                    Sign(37,chips,2.6f*side,3.45f,Ramp(exit,0,.049f)*Fade(exit,.091f,.29f),
                        side*depart,exit,Ramp(exit,.096f,.282f));
                }
            }
        }

        // Use visible snapshots only. Aim and predicted input never set the trail.
        // Bound sample count and discard discontinuities (blink, seek, visibility).
        static void TrackWind(SpellTrace row,Vector3 p,float now)
        {
            if(row.samples==0 || (row.points[0]-p).sqrMagnitude>10.24f ||
                now<row.dates[0] || now-row.dates[0]>.18f)
            {
                row.samples=1;row.points[0]=p;row.dates[0]=now;
                row.velocity=Vector3.zero;row.lastAdvance=-100;
                return;
            }
            float dt=now-row.dates[0];
            var delta=p-row.points[0];delta.y=0;
            if(dt<.001f || dt<.029f && delta.sqrMagnitude<.069f)return;
            if(delta.sqrMagnitude>.0008f)
            {
                row.lastAdvance=now;
                var newV=delta/dt;
                row.velocity=Vector3.Lerp(row.velocity,newV,1-Mathf.Exp(-22*dt));
            }
            else row.velocity*=Mathf.Exp(-18*dt);
            row.samples=Mathf.Min(HistorySize,row.samples+1);
            for(int i=row.samples-1;i>0;i--)
            {
                row.points[i]=row.points[i-1];row.dates[i]=row.dates[i-1];
            }
            row.points[0]=p;row.dates[0]=now;
        }

        // Fit the current (interpolated) ankle to the confirmed path. A five-tap
        // kernel rounds turns without accumulating error on long, straight runs.
        readonly Vector3[] jetCenters=new Vector3[HistorySize+1];
        readonly Vector3[] jetLane=new Vector3[HistorySize+1];
        readonly float[] jetArc=new float[HistorySize+1];
        static Vector3 FilterWind(Vector3[] pts,int i,int n)
        {
            var left=i>0?pts[i-1]:pts[i];
            var right=i+1<n?pts[i+1]:pts[i];
            var a=i>1?pts[i-2]:left;
            var b=i+2<n?pts[i+2]:right;
            return (pts[i]*6+(left+right)*4+a+b)*.0625f;
        }

        void WindTail(SpellTrace row,Vector3 feet,Vector3 dir,float w,float amount,float t,float now)
        {
            if(amount<.02f || row.samples<2)return;
            var path=row.points;
            int n=row.samples,head=0;
            float best=(path[0]-feet).sqrMagnitude;
            for(int j=1;j<Mathf.Min(n,5);j++)
            {
                float e=(path[j]-feet).sqrMagnitude;
                if(e<best){best=e;head=j;}
            }
            jetCenters[0]=feet;jetArc[0]=0;
            int k=0;
            for(int i=head;i<n && now-row.dates[i]<.77f;i++)
            {
                var q=FilterWind(path,i,n);
                if(i>1 && i+2<n)
                    q=.5f*q+.25f*(FilterWind(path,i-1,n)+FilterWind(path,i+1,n));
                // Delay the first sample until it trails the rendered root.
                var v=q-jetCenters[k];
                if(k==0 && Vector3.Dot(dir,v)>0)continue;
                v-=eye*Vector3.Dot(v,eye);
                float dist=v.magnitude;
                if(dist<.22f)continue;
                float l=jetArc[k]+dist;
                k++;
                jetCenters[k]=q;jetArc[k]=l;
                if(l>=10.8f)break;
            }
            if(k<2)return;
            float length=jetArc[k],span=1/length;
            amount*=Ramp(length,.3f,2.5f);
            // Round off both sides of the turn before tessellating. A bevel
            // per segment would split the narrow painted vein at each joint.
            for(int side=-1;side<=1;side+=2)
            {
                var across=Vector3.Cross(jetCenters[0]-jetCenters[1],eye).normalized;
                var start=across;
                for(int i=0;i<=k;i++)
                {
                    float along=jetArc[i]*span;
                    var v=jetCenters[Mathf.Max(0,i-2)]-jetCenters[Mathf.Min(k,i+2)];
                    var desired=Vector3.Cross(v,eye).normalized;
                    if(Vector3.Dot(across,desired)<0)desired=-desired;
                    across=Vector3.Lerp(across,desired,.43f).normalized;
                    // The inner wake narrows when the tangent reverses.
                    float bow=side*(.65f+.89f*along+.32f*Mathf.Sin(6.8f*along-3.4f*t)*along);
                    jetLane[i]=jetCenters[i]+(.57f*across+.43f*start)*bow+
                        vertical*(.55f+.46f*along*along+.17f*side*Mathf.Sin(6*along));
                }
                var prev=jetLane[0];var radial=start*w;
                float before=0,vis=amount;
                for(int i=1;i<=k;i++)
                {
                    var a=jetLane[i-1];var b=jetLane[i];
                    var m=i==1?a:(a+jetLane[i-2])*.5f;
                    var nextMid=i==k?b:(a+b)*.5f;
                    float a0=i==1?0:(jetArc[i-2]+jetArc[i-1])*.5f*span;
                    float a1=i==k?1:(jetArc[i-1]+jetArc[i])*.5f*span;
                    var v0=i==1?b-a:a-m;var v1=nextMid-a;
                    var d0=Vector3.Cross(v0,eye).normalized;var d1=Vector3.Cross(v1,eye).normalized;
                    float bend=Vector3.Dot(d0,d1);
                    int steps=bend<.72f?5:bend<.978f?3:1;
                    for(int j=1;j<=steps;j++)
                    {
                        float q=(float)j/steps;
                        var v=Vector3.Lerp(m,a,q);var u=Vector3.Lerp(a,nextMid,q);
                        var end=Vector3.Lerp(v,u,q);
                        float along=Mathf.Lerp(a0,a1,q);
                        var tangent=Vector3.Cross(v-u,eye).normalized;
                        float c=Vector3.Dot(radial,tangent);
                        // At a true 180-degree pivot, cross the centerline with a
                        // pinched translucent tip instead of a self-intersecting fan.
                        if(c<0)tangent=-tangent;
                        float turn=.50f+.50f*Ramp(bend,.28f,.93f);
                        float fade=amount*Fade(along,.34f,1)*(.42f+.58f*turn);
                        var normal=tangent*(w*turn);
                        if((prev-end).sqrMagnitude>.0001f)
                            groundPaint.Section(side>0?49:54,prev,end,radial,normal,1-before,1-along,vis,fade,-1.12f*t,.007f);
                        before=along;prev=end;radial=normal;vis=fade;
                    }
                }
            }
        }

        void Slipstream(SpellTrace row,Vector3 p,float t,float exit,float now)
        {
            float v=row.velocity.magnitude;
            var dir=v>.01f?row.velocity/v:default;
            float power=Ramp(v,.74f,7)*Fade(now-row.lastAdvance,.036f,.17f)*Fade(exit,0,.14f);
            float flare=Fade(t,.083f,.36f);
            float live=Fade(exit,0,.198f);
            float spread=Snap(t+.02f,.135f);
            // The wake bends with the path and has a much shorter lifetime on braking.
            WindTail(row,p,dir,2.06f,power,t,now);
            if(power>.02f)
            {
                var force=Vector3.Cross(dir,eye).normalized;
                for(int j=0;j<7;j++)
                {
                    float z=Mathf.Repeat(t*1.85f+.173f*j,1);
                    var q=p-dir*(.4f+z*(4.1f+j%3*1.6f))+force*((j%2>0?1:-1)*(1.3f+.47f*(j%3)))+vertical*.71f;
                    groundPaint.Paint(52,q,dir*(1.63f+2.38f*z),force*(.89f-.44f*z),
                        power*.78f*Mathf.Sin(z*3.14159f),t,z*z,.011f);
                }
                groundPaint.Paint(51,p-dir*1.13f,Vector3.Cross(dir,Vector3.up)*5.8f,dir*7.2f,
                    power*.63f,-t*2,.15f,.088f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                float wave=Mathf.Repeat(t*2.64f+(side>0?.5f:0),1);
                float width=1.54f+1.36f*spread*flare+.4f*power;
                var foot=p+horizontal*(side*width)+vertical*(1.13f+flare*.51f);
                float drive=(.41f+.26f*power+.42f*flare)*live;
                float extent=2.46f+2.19f*flare+power*.56f;
                Sign(53,foot,3.65f,3.48f,.79f*drive,0,t);
                Sign(48,foot-dir*(.67f*power),-side*extent,2.32f+flare*2.15f+power*.39f,
                    drive,side*(-.11f+.28f*power+.08f*wave),-1.34f*t,Ramp(exit,0,.19f),.022f);
                var whorl=foot-horizontal*side*.39f-vertical*.63f-dir*(.27f+wave*1.26f);
                Sign(51,whorl,side*(3.4f+wave*1.19f),2.53f,.22f*live+power*.74f*Mathf.Sin(wave*Mathf.PI),
                    side*(.3f+.46f*wave),t,Ramp(exit,.018f,.2f),.027f);
                var wake=p+horizontal*side*(1.42f+1.62f*spread)-vertical*.2f-dir*2.3f;
                Sign(50,wake,-side*(6.9f-2.6f*flare),4.1f,flare*actionScale,side*.27f,-t*3,Ramp(t,.106f,.34f),.04f);
            }
        }

        void Deploy(SpellTrace row,Vector3 p,float t,float exit,float now)
        {
            // Ten articulated plates with an open top. The far panels are behind the
            // operator, the near panels have a deliberately low-opacity center.
            const int panels=10;
            bool shattered=row.broken;
            float h=now-row.hit;
            float contact=h>=0?Fade(h,.026f,.27f):0;
            var front=new Vector3(row.fromHit.x,0,row.fromHit.y).normalized;
            float release=Rise(exit,shattered?.42f:.348f);
            float live=Fade(exit,0,shattered?.16f:.32f);
            float slam=Fade(t,.074f,.353f);
            if(exit>=0 && !shattered)
            {
                float q=Ramp(exit,0,.32f);
                Print(62,p,7.3f*(1-q),7.3f*(1-q),.77f*Fade(exit,.13f,.31f),.34f,t,Ramp(q,.41f,1));
            }
            float snap=Snap(t,.224f);
            var center=p+vertical*2.07f;
            float size=6+3.21f*Rise(t,.241f);
            Print(62,p,size,size,live*(slam*.68f+.22f),snap*.71f,t,Ramp(exit,.03f,.26f));
            for(int i=0;i<panels;i++)
            {
                float offset=.019f*((i*3)%5);
                float lockIn=Snap(t-offset+.015f,.228f);
                float ascend=Rise(t-offset+.036f,.225f);
                float angle=Spin*i/panels+.073f*Mathf.Sin(t*1.78f)+.088f;
                float spread=(Spin*.49f/panels)*(.48f+.52f*lockIn);
                float height=2.81f+.73f*lockIn;
                float rad=(4.41f-lockIn*.94f)*(1-(shattered?-.32f:.47f)*release);
                var ray=PlaneDirection(angle);
                var left=PlaneDirection(angle-spread);
                var right=PlaneDirection(angle+spread);
                float forward=Vector3.Dot(eye,ray);
                float wing=Mathf.Pow(Mathf.Abs(Vector3.Dot(ray,horizontal)),2.3f);
                float response=contact*(front==Vector3.zero?.195f:Mathf.Pow(Mathf.Max(0,Vector3.Dot(ray,front)),7));
                float vis=(.18f+.62f*wing+slam*.15f+response*.73f)*live*Ramp(t-offset+.026f,0,.103f);
                var baseAt=center-vertical*(1.8f*(1-ascend)+.88f*release);
                float rise=height*(.32f+.68f*ascend);
                var low=baseAt-vertical*(rise*.35f);var high=baseAt+vertical*(rise*.65f);
                var layer=forward>0?groundPaint:airPaint;
                layer.Facet(low+left*(rad*.88f),low+right*(rad*.88f),high+right*rad,high+left*rad,
                    left,right,vis,t*.61f+angle*.12f,Ramp(exit,0,shattered?.139f:.325f));
                if(response>.05f)
                {
                    float shieldWave=Rise(h,.24f);
                    var point=center+ray*rad;
                    layer.Paint(57,point,horizontal*(2.65f+3.66f*shieldWave),vertical*(2.65f+3.92f*shieldWave),
                        response*live,t,Ramp(h,.087f,.27f),.019f);
                    Sign(60,point,5.66f*shieldWave,5.66f*shieldWave,.9f*response,0,h,Ramp(h,.13f,.27f));
                }
                if(exit>=0 && shattered)
                {
                    float flight=Rise(exit-.007f*(i%3),.43f);
                    var shard=baseAt+ray*(rad+flight*(.91f+.92f*(i%3)))+
                        vertical*(Mathf.Sin(flight*3.14f)*(.32f+.41f*(i%4))-flight*flight);
                    float cant=.48f+.52f*Mathf.Abs(Mathf.Cos(angle+flight*3.2f));
                    float f=(1-.38f*flight)*(.78f+.13f*(i%3));
                    Sign(i%2==0?61:58,shard,1.96f*f*cant,2.65f*f,(.67f+.33f*wing)*Fade(exit,.108f,.333f),
                        angle+flight*(i%2==0?-2:2),exit,Ramp(exit,.107f,.317f));
                    if(i%2==0)Sign(63,shard+ray*(flight*1.5f),1.16f,2.6f,
                        .91f*Fade(exit,.054f,.28f),angle*.52f+flight*1.1f,t,Ramp(exit,.087f,.26f));
                }
            }
            for(int j=-1;j<=1;j+=2)
            {
                var hinge=center+horizontal*j*(3.67f-.75f*snap-.94f*release)+vertical*.18f;
                Sign(59,hinge,-j*2.86f,5.38f*snap,(.81f+.12f*Mathf.Sin(4.1f*t))*live,0,t,
                    Ramp(exit,0,.25f),.023f);
                if(slam>.01f)Sign(60,hinge,4.1f,6.2f,slam*.82f,0,t,Ramp(t,.12f,.35f),.045f);
            }
        }
    }
}
