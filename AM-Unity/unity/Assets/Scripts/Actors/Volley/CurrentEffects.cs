#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using UnityEngine;
using static AshLan.Ink124;
namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Deterministic forks: the same combat frame uses the same points on every display.
        void ArcWire257(Vector3 start,Vector3 end,float shift,float width,float a,bool cool,bool fork=false)
        {
            var d=high124;var axis=end-start;
            var cross=Vector3.Cross(camera.transform.forward,axis);
            float len=cross.magnitude;
            if(len<.09f||len>21)return;
            cross/=len;
            int n=Mathf.Clamp(Mathf.CeilToInt(len*1.61f),6,17);
            var v=start;
            float jitter=Mathf.Min(.47f,len*.127f);
            float phase=shift*.66f;
            for(int j=1;j<=n;j++)
            {
                float k=(float)j/n;
                var next=start+axis*k;
                if(j<n)
                {
                    // Two different spatial frequencies prevent the even saw-tooth silhouette.
                    float envelope=.36f+.64f*Mathf.Sin(Mathf.PI*k);
                    float noise=.48f*Mathf.Sin(j*4.17f+phase)+.38f*Mathf.Sin(j*1.819f-phase*.57f);
                    float edge=j%2==0?.34f:-.34f;
                    next+=cross*(envelope*jitter*(noise+edge))+axis*(.28f*Mathf.Cos(phase+j*2.34f)/n);
                }
                var normal=Vector3.Cross(camera.transform.forward,next-v).normalized*width;
                float pulse=.71f+.23f*Mathf.Sin(j*1.81f+phase);
                var ink=cool?Bolt:Azalea;
                var tip=cool?Ice:Pearl;
                var flare=cool?Sky:Glint;
                var nrm=normal*pulse;
                // Keep the fine perimeter continuous across sharp corners.
                var tangent=(next-v).normalized;
                var join0=v-tangent*(width*.48f);
                var join1=next+tangent*(width*.32f);
                d.Light(v,next,nrm*3.25f,flare,a*.54f);
                d.Band(join0,join1,nrm*1.61f,ink,a*.82f);
                d.Band(join0,join1,nrm*.76f,tip,a);
                d.Gem(next,normal*.66f,cross*.061f,tip,a*.85f);
                if((fork&&j==n/2)||(len>2.35f&&j==n-3))
                {
                    float side=j==n/2?1:-1;
                    var kink=next+cross*(side*(.31f+.26f*pulse))+axis*.12f;
                    var second=kink+cross*side*.19f-axis*.051f;
                    var spark=second+axis*.197f+cross*side*.33f;
                    d.Band(next,kink,cross*width*.82f,flare,a,.85f*a);
                    d.Band(kink,second,nrm*.72f,tip,a,.62f*a);
                    d.Light(second,spark,normal*1.15f,ink,a*.55f);
                    d.Band(second,spark,cross*width*.53f,tip,.75f*a,0);
                    d.Star(kink,right124*.13f,up124*.17f,Ice,.61f*a);
                }
                v=next;
            }
        }
        void Wisp257(Vector3 p,float phase,float scale,float a,bool cold)
        {
            var d=high124;var x=right124*scale;var y=up124*scale;
            var color=cold?Bolt:Azalea;var edge=cold?Ice:Petal;
            d.Soft(p,x*1.03f,y*.96f,color,a*.64f);
            d.Gem(p,x*.46f,y*.61f,Shadow,a);
            d.Gem(p,x*.36f,y*.44f,color,a);
            d.Gem(p,x*.19f,y*.31f,Pearl,a);
            var point=p-y*.69f;
            d.Gem(point,y*.158f,x*.066f,edge,a);
            d.Gem(p+y*.16f,y*.104f,x*.087f,Star,a);
            for(int j=-1;j<=1;j+=2)
            {
                var r=x*j;
                var basePt=p+r*.28f+y*.12f;
                var tip=p+r*.79f+y*(.57f+.17f*Mathf.Sin(phase));
                var upper=p+r*(.99f+.04f*Mathf.Cos(phase))+y*(.81f+.25f*Mathf.Sin(phase));
                d.Tri(basePt,upper,p+r*.57f-y*.14f,PlumPink,a);
                d.Tri(p+r*.42f+y*.14f,upper,tip,edge,a);
                d.Band(upper,basePt,x*.055f,edge,a,.22f*a);
                d.Tri(basePt,tip,p+r*.43f+y*.07f,color,a);
                d.Band(p+r*.45f-y*.03f,tip,y*.064f,color,a);
                var wing=p+r*.67f-y*.19f;
                d.Tri(p+r*.19f-y*.23f,wing,p+r*.39f-y*.09f,color,a*.94f);
                d.Band(wing,p+r*.44f-y*.29f,y*.071f,edge,a);
                d.Band(p+r*.36f,p-y*.44f,r*.056f,Pearl,a*.93f);
                d.Band(basePt,tip,y*.145f,edge,a);
                d.Gem(p+r*.44f-y*.29f,y*.19f-r*.083f,r*.093f,edge,a);
            }
        }
        void Spark257(Vector3 p,float facing,Vector3 x,float age,bool ready)
        {
            float t=age/.185f;if(t>=1)return;
            var hand=p+up124*3.45f+right124*facing*1.79f;
            float a=1-t*t;
            high124.Soft(hand,right124*1.02f,up124*.89f,Glint,a*.7f);
            high124.Star(hand,right124*.75f,up124*.93f,Ice,a);
            if(ready)ArcWire257(hand,hand+x*(1.36f+t*1.86f),t*13,.13f,a,true);
        }
        void SparkFlight257(Vector3 p,Vector3 x,Vector3 y,float dist,float now,bool q)
        {
            if(dist<1.61f)return;
            var c=p+up124*3.01f;
            var tail=c-x*Mathf.Min(dist-1.53f,q?5.88f:3.8f);
            ArcWire257(tail,c,now*28,.157f,.98f,false,q);
            if(q)ArcWire257(tail+y*.58f,c,now*32+1,.106f,.91f,true);
            for(int i=0;i<4;i++)
            {
                float f=Mathf.Repeat(now*3.66f+i*.25f,1);
                var spark=Vector3.Lerp(tail,c,f)+y*((i%2==0?-1:1)*(.63f-.21f*f));
                high124.Gem(spark,x*.18f,y*.076f,i%2==1?Petal:Sky,Mathf.Sin(f*Mathf.PI));
            }
            Wisp257(c,now*17,q?1.18f:.91f,1,q);
        }
        void Current257(Channel102 f,Unit owner,Vector3 p,float now,float dt)
        {
            if(f.qLeft>dt&&OnScreen(p,6))
            {
                float a=Mathf.Min(1,(f.qLeft-dt)*5);
                for(int i=0;i<3;i++)
                {
                    var q=p+up124*(5.72f+.19f*Mathf.Sin(now*6+i)-.36f*Mathf.Abs(i-1))+right124*((i-1)*1.54f);
                    Wisp257(q,now*9+i,.65f,a,i==1);
                    float blink=Mathf.Repeat(now*1.43f+.323f*i,1f);
                    var tip=q+right124*((i-1)*blink*.62f)+up124*(.48f+.93f*blink);
                    high124.Gem(tip,up124*.16f,right124*.052f,i==1?Ice:Petal,a*(1-blink));
                }
            }
            float radius=f.width;
            if(!(f.eLeft>dt&&radius>0&&radius<=48&&OnScreen(p,radius+2)))return;
            float alpha=Mathf.Clamp01((f.eLeft-dt)*5);
            bool ally=f.team==team;
            var glow=ally?new Color(.94f,.49f,.87f,.52f*alpha):new Color(1,.27f,.39f,.57f*alpha);
            pool.Draw(p,Horizontal,Vector2.one*(radius*2.27f),new Vector4(5,.32f,0,now*5),glow,fixedOrder:-40);
            Ring257(p,radius,.085f,0,Tau124,ally?Petal:Coral,.87f*alpha,48);
            Ring257(p,radius-.09f,.9f,0,Tau124,Azalea,.28f*alpha,48,true);
            var clip=library.Lookup("gdglow",1)?.cast;
            var tex=SkillLibrary.Resolve(clip);
            if(tex)
            {
                float phase=(8.12f+6.83f*Mathf.PingPong(now*2,1))/16f;
                DrawClip(clip,tex,clip.duration*phase,p,Vector2.right,false,.62f*alpha);
            }
            for(int i=0;i<3;i++)
            {
                float angle=now*1.84f+Tau124*i/3;
                var v=Polar257(angle);
                float lift=.98f+.45f*Mathf.Sin(3*now+i*2.31f);
                var mote=Ground257(p,v.x*radius*.84f,v.z*radius*.84f)+up124*lift;
                var edge=Ground257(p,v.x*radius,v.z*radius);
                bool cold=i==1;
                Ring257(p,radius-.21f,.16f,angle-.79f,.79f,cold?Sky:Glint,.90f*alpha,12);
                Ring257(p,radius-.43f,.076f,angle-.56f,.46f,Pearl,.85f*alpha,9);
                // Taper the wake behind each spark and keep it just inside the effect.
                var prev=mote;
                for(int j=1;j<=10;j++)
                {
                    float k=j*.1f;
                    var dir=Polar257(angle-k*.73f);
                    var towards=p+dir*(radius*(.84f-.085f*k))+
                        up124*(lift*(1-.53f*k)+.13f*Mathf.Sin(6.28f*k+now*4)*k);
                    float fade=(1-k)*alpha;
                    var norm=Vector3.Cross(camera.transform.forward,towards-prev).normalized;
                    low124.Light(prev,towards,norm*(.23f-.13f*k),cold?Bolt:Azalea,.79f*fade);
                    low124.Band(prev,towards,norm*.085f,cold?Ice:Petal,fade);
                    if(j==5||j==8)low124.Gem(towards+up124*.17f,up124*.14f,right124*.08f,Ice,fade);
                    prev=towards;
                }
                Wisp257(mote,now*9+i,1.02f,alpha,cold);
                ArcWire257(edge,mote,angle,.078f,.8f*alpha,cold);
            }
        }
        void Mark257(GlowMark1516 mark,Vector3 at,float now,float dt)
        {
            PrepareInk124("gdglow");
            float phase=1-Mathf.Clamp01((mark.delayRemaining-dt)/.65f);
            float r=mark.radius;
            if(!(r>0&&r<=32))return;
            var color=mark.team==team?new Color(.95f,.43f,.93f,.41f):new Color(1,.29f,.42f,.41f);
            pool.Draw(at,Horizontal,r*2,new Vector4(5,phase,0,0),color);
            Ring257(at,r,.116f,0,Tau124,mark.team==team?Petal:Coral,.96f,36);
            Ring257(at,r-.14f,.75f,0,Tau124,Azalea,.26f,32,true);
            for(int i=0;i<3;i++)
            {
                float angle=i*Tau124/3+now*.59f;
                Ring257(at,r*.89f,.147f,angle,1.78f*phase,Glint,.87f,11);
                var v=Polar257(angle);
                low124.Gem(at+v*(r*.93f),v*.37f,new Vector3(v.z,0,-v.x)*.176f,Ice,.97f);
            }
            for(int j=0;j<6;j++)
            {
                float phi=j*Tau124/6+now*.59f;
                var v=Polar257(phi);
                var tangent=new Vector3(v.z,0,-v.x);
                var d=at+v*(r*.975f);
                low124.Band(d,d-v*(j%2==1?.18f:.31f),tangent*.069f,Star,.85f);
                if(phase<.56f||j%2==0)continue;
                var flank=at+v*(r*.72f);
                low124.Tri(flank+tangent*.27f,d,flank-tangent*.23f,Azalea,(phase-.56f)*1.37f);
                low124.Gem(flank,up124*.12f,tangent*.086f,Ice,phase);
            }
            var orb=at+up124*(6.34f-.37f*phase)+right124*(1.89f+.16f*Mathf.Sin(now*4.5f));
            var ringRadius=.83f+.29f*(1-phase);
            for(int i=0;i<2;i++)
            {
                var x=right124*.95f+up124*.31f;
                var y=up124*.52f-right124*.19f;
                high124.Arc(orb,x,y,ringRadius,.071f,i*Mathf.PI+now*3,2.15f,Petal,.72f,10);
                var particle=orb+Ray257(now*3+i*Mathf.PI)*ringRadius;
                high124.Gem(particle,up124*.16f,right124*.086f,i==0?Ice:Glint,.72f);
            }
            Wisp257(orb,now*11,.7f+phase*.36f,.93f,true);
            if(phase>.81f)
            {
                var v=orb-up124*(phase*1.29f)-right124*.55f;
                ArcWire257(orb,v,now*35,.115f,.94f,false);
            }
        }
        void Storm257(Burst b,Vector3 p,Unit u,float age,float t)
        {
            var c=b.cue;
            float a=Fade257(t,.13f);
            if(IsPulse105(c))
            {
                if(c.radius>0&&c.radius<32)
                {
                    Ring257(p,c.radius*(.19f+.81f*Out257(t)),.56f,0,Tau124,Glint,.66f*a,40,true);
                    var tint=u.team==team?new Color(.98f,.63f,.92f,.37f):new Color(1f,.28f,.46f,.41f);
                    pool.Draw(p,Horizontal,Vector2.one*(c.radius*2.22f),new Vector4(5,t,0,1.5f),tint,fixedOrder:-38);
                }
                return;
            }
            if(!c.hit)
            {
                if(c.slot==0||c.slot==2)
                {
                    var clip=b.clip;
                    if(clip!=null)DrawClip(clip,SkillLibrary.Resolve(clip),age,Place124(u),c.direction,false,.56f*a);
                    var centre=Place124(u)+up124*3.28f;
                    for(int i=0;i<3;i++)
                    {
                        float angle=i*Tau124/3+1.73f*t;
                        var end=centre+Ray257(angle)*(1.73f+2.61f*Out257(t));
                        high124.Star(end,right124*.49f,up124*.71f,Petal,a);
                    }
                }
                return;
            }
            var hit=p+up124*2.51f;
            bool ult=c.slot==2,zone=c.slot==1;
            if(ult)
            {
                var start=p+up124*5.97f+right124*1.88f;
                float shock=Out257(t);
                for(int side=0;side<3;side++)
                {
                    var phi=side*Tau124/3+c.time*1.18f;
                    Ring257(p,(.36f+.64f*shock)*b.style.radius,.117f,phi,.98f,side==0?Ice:Petal,.72f*a,7);
                }
                high124.Light(start,hit,right124*.66f,Bolt,.40f*a);
                ArcWire257(start,hit,c.time*29+t*10,.23f,a,false,true);
                ArcWire257(start+right124*.34f,hit,c.time*11-t*17,.124f,a,true);
                high124.Star(start,right124*.81f,up124*1.12f,Ice,a);
                for(int wing=-1;wing<=1;wing+=2)
                {
                    var x=right124*wing;
                    var basePt=hit+x*(.27f+shock*.53f)+up124*.04f;
                    var tip=basePt+x*(1.04f+.51f*shock)+up124*(1.38f+.52f*shock);
                    var notch=basePt+x*1.17f+up124*.62f;
                    high124.Tri(basePt,tip,notch,Bolt,a*.61f,.07f*a);
                    high124.Band(basePt,tip,x*.089f,Petal,a,.17f*a);
                    high124.Gem(notch,x*.17f+up124*.33f,x*.09f,Ice,a);
                }
            }
            else if(zone)
            {
                // The impact is a fixed endpoint. Do not link to units that leave vision.
                var center=Place124(u);
                var dir=hit-center;
                var start=center+up124*2.91f+right124*(Vector3.Dot(dir,right124)<0?-1.51f:1.51f);
                if((start-hit).sqrMagnitude<81)
                {
                    ArcWire257(start,hit,c.time*31+t*11,.128f,a,false);
                    high124.Star(start,right124*.35f,up124*.48f,Ice,.85f*a);
                }
            }
            else if(c.evt.audioSlot==0)
            {
                var v=Ray257(c.time*21);
                ArcWire257(hit+v*2.26f,hit,t*9,.18f,a,false,true);
                ArcWire257(hit-v*2.14f,hit,t*10,.103f,a,true);
            }
            if(c.slot==3)return; // The actual passive event owns its bloom.
            int count=zone?3:ult?6:4;
            float scale=zone?.68f:ult?1.16f:1f;
            high124.Soft(hit,right124*1.46f*scale,up124*1.67f*scale,Glint,.66f*a);
            high124.Star(hit,(right124*1.05f+up124*.31f)*scale,(up124*1.27f-right124*.31f)*scale,Pearl,a);
            high124.Gem(hit,right124*.27f*scale,up124*.37f*scale,Ice,.89f*a);
            for(int j=0;j<count;j++)
            {
                var v=Ray257(j*Tau124/count+c.time*7.7f);
                var d=Vector3.Cross(camera.transform.forward,v);
                var q=hit+v*scale*(.46f+Out257(t)*1.76f);
                high124.Gem(q,v*.42f*scale,d*.12f,j%2==1?Glint:Ice,a);
            }
        }
        void Corona257(Vector3 p,float t)
        {
            float a=1-t*t;
            var c=p+up124*2.14f;
            for(int j=0;j<5;j++)
            {
                float angle=Tau124*j/5+t;
                high124.Arc(c,right124,up124,.7f+1.95f*Out257(t),.132f,angle,.77f,Petal,a,7);
                var q=c+Ray257(angle)*(1.94f+Out257(t));
                high124.Gem(q,up124*.35f,right124*.13f,Glint,a);
            }
        }
    }
}
#endif
