#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
using static AshLan.Ink124;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // View-only particles and strokes. Each packet is a pure function of
        // the original public event, terrain projection and presentation clock.
        int ornament257;
        static float Phase257(int i,float seed)=>Repeat(i*.618033989f+seed,1);
        static float Fall257(float t)=>1-SmoothStep(0,1,Clamp01(t));
        static float Envelope257(float t)=>Clamp01(10*t)*Fall257((t-.28f)/.72f);
        static Ink124 Accent257(Color c)
        {
            if(c.r>c.g*1.18f && c.r>c.b*1.2f)return c.g>.66f?Gold:Ember;
            if(c.g>c.r*1.13f)return c.b>c.g*1.1f?Sky:Aqua;
            if(c.b>c.g*1.08f)return c.r>.9f?Rose:Lilac;
            return c.r>.8f?Sand:Ice;
        }
        void Flecks257(Vector3 p,Vector3 tangent,int seed,float age,Ink124 core,Ink124 tint,
                       float weight,int count,float size,bool upward=false)
        {
            if(age<0 || age>.46f || weight<=.01f)return;
            float speed=upward?1.1f:1;
            float launch=seed*.2137f;
            for(int i=0;i<count;i++)
            {
                float v=Phase257(i,launch);
                float a=launch+i*2.399963f;
                float t=age-(i%3)*.013f;
                float life=.20f+.22f*v;
                if(t<0 || t>=life)continue;
                float bright=weight*Fall257(t/life);
                var spin=right124*Cos(a)+up124*Sin(a);
                var velocity=(spin*(6+v*7)+tangent*3)+(upward?up124*7:up124*2);
                float g=upward?9:18;
                Vector3 at=p+(velocity*(speed*t)-up124*(g*t*t))*size;
                var forward=(velocity-up124*(2*g*t)).normalized;
                var side=Vector3.Cross(camera.transform.forward,forward);
                float length=(.09f+v*.18f)*size*(1.2f-.5f*t/life);
                high124.Gem(at,forward*length,side*(.072f*size),tint,bright);
                if((i&1)==0)high124.Gem(at,forward*length*.68f,side*(.034f*size),core,bright);
            }
        }
        void ContactDetail257(Burst b,Vector3 at,float age,float weight)
        {
            var c=b.cue;
            if(age>.35f || c.evt==null || c.evt.n<=0 && c.evt.absorbed171<=0 ||
                b.style.family=="heal" || c.evt.type!="hit" || c.evt.silent || string.IsNullOrEmpty(c.to))return;
            int quality=FxQuality257D.Level;
            if(quality==0 || (c.from!=viewer && c.to!=viewer && (quality<2||bursts.Count>=12)))return;
            if(ornament257++>=(quality==3?10:quality==2?6:3))return;
            var impact=at+Vector3.up*1.87f;
            var tangent=Billboard(c.direction)*Vector3.right;
            float k=(c.from==viewer || c.to==viewer?.83f:.52f)*weight;
            // Strong native contacts already contain their own light. Never
            // replace them with a second white flash.
            if(b.clip!=null && b.clip.visible>4000)k*=.55f;
            var tint=Accent257(b.style.tint);
            if(c.hero=="texas2")tint=Iris;
            if(c.hero=="gladiia")tint=Cyan;
            if(c.hero=="surtr")tint=Magma;
            if(c.hero=="chen")tint=Ember;
            Flecks257(impact,tangent,c.evt.id,age,Star,tint,k,quality==3?15:quality==2?9:5,
                c.slot==2?1.14f:.90f,tint==Magma);
        }

        void Crosscut257(Vector3 a,Vector3 b,float t,float weight)
        {
            Vector3 axis=b-a;
            if(axis.sqrMagnitude<.04f)return;
            var normal=Vector3.Cross(camera.transform.forward,axis.normalized).normalized;
            float fade=Envelope257(t)*weight;
            var tip=Vector3.LerpUnclamped(a,b,1-Pow(1-Clamp01(t*2.8f),3));
            float reach=1.12f+.62f*Sin(PI*t);
            for(int j=-1;j<=1;j+=2)
            {
                var h=a+normal*(j*reach);
                var q=tip-normal*(j*reach);
                var tail=Vector3.Lerp(h,q,Clamp01((t-.21f)*1.05f));
                high124.Light(tail,q,normal*.66f,Iris,fade*.47f);
                high124.Band(tail,q,normal*.31f,Plum,.22f*fade,fade);
                high124.Band(tail,q,normal*.14f,Lilac,.6f*fade,fade);
                high124.Band(tail,q,normal*.063f,Pearl,.23f*fade,fade);
                high124.Gem(q,(q-tail).normalized*.67f,normal*.107f,Ice,fade);
            }
        }
        void Magma257(Vector3 p,float age,float weight)
        {
            float t=Clamp01(age/.88f),k=Envelope257(t)*weight;
            if(k<.005f)return;
            int n=FxQuality257D.Level==3?12:8;
            for(int i=0;i<n;i++)
            {
                float theta=6.2831853f*i/n-.52f;
                float scale=.6f+.56f*Phase257(i,.13f);
                var d=new Vector3(Cos(theta),0,Sin(theta));
                var side=new Vector3(-d.z,0,d.x);
                float r=scale*(.6f+3.7f*(1-Pow(1-t,5)));
                var end=p+d*r;
                var elbow=p+d*(r*.54f)+side*(.36f*Sin(12.41f*i+.2f));
                low124.Light(elbow,end,side*.62f,Magma,.66f*k);
                low124.Band(p,elbow,side*.37f,Red,k,k*.74f);
                low124.Band(elbow,end,side*.27f,Red,k,k*.38f);
                low124.Band(p,elbow,side*.12f,Gold,k,k*.96f);
                low124.Band(elbow,end,side*.085f,Ochre,k,k*.39f);
                if(i%2==0)
                {
                    var spur=elbow+side*1.2f+up124*(scale*(2.7f+Sin(i+t*9))*Sin(PI*t));
                    var basePoint=elbow+side*.41f;
                    low124.Tri(elbow-side*.54f,basePoint,spur,Red,k,.12f*k);
                    low124.Tri(elbow-side*.26f,basePoint,Vector3.Lerp(elbow,spur,.89f),Magma,k,.45f*k);
                    low124.Tri(elbow-side*.11f,elbow+side*.28f,Vector3.Lerp(elbow,spur,.56f),Gold,k,.76f*k);
                }
                if(FxQuality257D.Level>1 && (i&1)==0)
                    Flecks257(elbow,d,i,age-i*.025f,Gold,Ember,k,6,.98f,true);
            }
        }

        void Undertow257(Vector3 p,float radius,float age,float remaining,bool ally)
        {
            if(!inkSolo124 || !pigment124 || FxQuality257D.Level==0 || remaining<=0)return;
            var sea=ally?Sea:Red;
            var crest=ally?Cyan:Coral;
            float opacity=Clamp01(age*8)*Clamp01(remaining*5);
            int n=FxQuality257D.Level>=2?4:3;
            // Stay wholly within the authoritative six-unit radius. Each
            // crest sweeps clockwise and loses height towards its tail.
            for(int i=0;i<n;i++)
            {
                Vector3 prev=p,prior=p;
                float a=6.2831853f*i/n-age*2.85f;
                for(int j=0;j<=22;j++)
                {
                    float t=j/22f,theta=a+t*2.76f;
                    var u=new Vector2(Cos(theta),Sin(theta));
                    float r=radius*(.21f+.73f*t);
                    float h=.42f+.37f*Sin(age*8-i+.6f);
                    var edge=Ground(new Vector2(p.x+u.x*r,p.z+u.y*r))+Vector3.up*(.37f+h*t*t);
                    var inner=edge-new Vector3(u.x,0,u.y)*(1.15f*Sin(PI*t));
                    if(j>0)
                    {
                        float k=opacity*Sin(PI*t*.98f);
                        low124.Face(prev,edge,inner,prior,sea,.82f*k,.08f*k);
                        low124.Face(prev,edge,Vector3.Lerp(edge,inner,.28f),Vector3.Lerp(prev,prior,.28f),crest,.81f*k,.12f*k);
                        low124.Band(prev,edge,up124*.066f,Ice,.83f*k,k);
                    }
                    prev=edge;prior=inner;
                }
            }
            if(FxQuality257D.Level<2)return;
            for(int i=0;i<(FxQuality257D.Level>2?26:16);i++)
            {
                float phase=Repeat(i*.618034f+age*.89f,1),a=i*2.399963f-age*2.12f;
                float r=radius*(.94f-.66f*phase),v=Sin(phase*PI)*opacity;
                var d=new Vector3(Cos(a),0,Sin(a));
                var point=p+d*r+up124*(.51f+1.28f*v);
                var side=Vector3.Cross(camera.transform.forward,d).normalized;
                high124.Gem(point,side*.23f,up124*.088f,crest,v);
                high124.Gem(point,side*.15f,up124*.035f,Ice,v);
            }
        }
        void DetailCast257(Burst b,float age,float opacity)
        {
            var c=b.cue;
            if(age>=.88f || c.hit || c.evt==null || FxQuality257D.Level==0)return;
            if(c.hero=="texas2" && c.slot<2)
            {
                float t=age/(c.slot==0?.34f:.30f);
                if(t>=1)return;
                var start=Ground(c.origin)+up124*1.9f;
                var end=Ground(c.target)+up124*1.9f;
                if((end-start).sqrMagnitude>25*25)return;
                Crosscut257(start,end,t,opacity);
            }
            if(c.hero=="surtr" && c.slot==2)
                Magma257(Ground(c.origin)+Vector3.up*.32f,age,opacity);
        }
    }
}
#endif
