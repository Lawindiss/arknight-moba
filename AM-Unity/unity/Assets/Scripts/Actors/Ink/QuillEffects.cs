#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using UnityEngine;
using static AshLan.Ink124;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {

        // A cut-out nib, glint on the bevel and split barbs. All sizes are in
        // camera-plane units so the spine keeps the same weight across bearings.
        void Quill124(Vector3 p,Vector3 v,Vector3 w,Ink124 accent,float a,bool plume)
        {
            var d=high124;
            var tip=p+v*1.58f;
            d.Light(p-v*1.32f,tip,w*.66f,accent,a*.47f);
            d.Gem(p+v*.11f,v*1.55f,w*.43f,Ink,a);
            d.Tri(p-v*.58f+w*.34f,tip,p-v*.23f,Ice,a);
            d.Tri(p-v*.58f-w*.34f,tip,p-v*.23f,accent,a);
            d.Tri(p-v*.61f-w*.16f,tip-v*.38f,p-v*.18f,Sea,a);
            d.Gem(p+v*.035f,v*.22f,w*.118f,Ink,a);
            d.Gem(p+v*.035f,v*.12f,w*.064f,Star,a);
            d.Band(p-v*1.45f,p-v*.34f,w*.127f,accent,a);
            if(!plume)return;
            for(int s=-1;s<=1;s+=2)
                for(int j=0;j<3;j++)
                {
                    var start=p-v*(.52f+.26f*j);
                    var tail=start-v*(.56f+.13f*j)+w*(s*(.59f-.11f*j));
                    d.Tri(start,tail,start-v*.51f,Ink,a);
                    d.Tri(start,tail,start-v*.18f,j==0?Ice:accent,a);
                }
        }

        bool QuillFlight124(Vector2 point,Vector2 axis,WorldEffect shot)
        {
            if(!scripts124.TryGetValue(shot.owner,out var k) || k.caster==null || axis.sqrMagnitude<.0001f)return true;
            var rot=Billboard(axis);
            var x=rot*Vector3.right;
            var y=rot*Vector3.up;
            var tip=Ground(point)+up124*2.6f;
            float size=Mathf.Min(k.qBright?1.15f:.94f,axis.magnitude*.37f);
            var p=tip-x*(1.5f*size);
            var accent=k.qBright?Gold:Sky;
            var d=high124;
            var flight=library.Flight("logos");
            var img=SkillLibrary.Resolve(flight);
            if(img)
            {
                float phase=Mathf.Repeat((snapshot.time-shot.start)/flight.duration,1);
                pool.Draw(tip-x*size,rot,flight.span*size,new Vector4(0,(int)(phase*16),.065f,0),
                    new Color(1,1,1,.96f),img);
                d.Band(p-x*(2.7f*size),tip,y*.098f,accent,0,.89f);
                d.Star(tip,x*.48f,y*.52f,Ice,.92f);
                return true;
            }
            d.Light(p-x*(3*size),p,y*.45f,Sea,.5f);
            d.Band(p-x*(3.4f*size),p,y*.13f,accent,0,.85f);
            Quill124(p,x*size,y*size,accent,1,true);
            if(Evolved124(k.caster,0))
                d.Star(p-x*(.59f*size),x*.72f,y*.84f,Ice,.91f);
            return true;
        }
        void Mantle124(Script124 k,Vector3 feet,float now)
        {
            var d=high124;
            var x=right124;
            var y=up124;
            float t=now-k.qStart;
            float lift=Mathf.SmoothStep(0,1,t/.34f);
            var accent=k.qBright?Gold:Aqua;
            for(int sign=-1;sign<=1;sign+=2)
            {
                var side=sign*x;
                var a=feet+side*1.55f+y*(2.46f+.26f*Mathf.Sin(t*4.21f+sign));
                var v=side*(.72f+.26f*lift)+y*(.43f+.31f*lift);
                var w=y*.85f-side*.73f;
                if(!haveScripts)Quill124(a+v*.94f,v*.84f,w*.7f,accent,lift,true);
                else d.Star(a+v*.86f,v*.31f,w*.43f,k.qBright?Gold:Ice,lift);
                if(k.qBright || Evolved124(k.caster,0))
                {
                    d.Gem(a+side*.98f-y*.74f,side*.71f+y*.24f,y*.11f,accent,lift*.86f);
                    d.Gem(a+side*.37f-y*.99f,side*.43f+y*.16f,y*.074f,Ice,lift*.78f);
                }
                float phase=Mathf.Repeat(t*.61f+sign*.27f,1);
                d.Gem(a+side*(1.36f+.35f*phase)+y*(2.65f*phase-1),y*.28f,x*.083f,Ice,lift*Mathf.Sin(Mathf.PI*phase));
            }
        }

        void Chain124(Script124 k,Vector3 source,Vector3 destination,float now)
        {
            Vector3 a=source+up124*2.55f, b=destination+up124*2.14f;
            var delta=b-a;
            float t=Mathf.Max(0,now-k.eStart);
            var rot=Billboard(new Vector2(delta.x,delta.z));
            var v=rot*Vector3.right;
            var w=rot*Vector3.up;
            float span=Vector3.Dot(delta,v);
            bool evolved=Evolved124(k.caster,1);
            var d=high124;
            var accent=evolved?Sky:Aqua;
            float charge=Mathf.Repeat(t*2,1);
            float flash=1-Mathf.SmoothStep(0,1,charge*2.82f);
            float wide=Mathf.Clamp01(span/6f);
            if(span>1.25f && (!haveScripts || !linkTrail))
            {
                a+=v*Mathf.Min(1.6f,.27f*span);
                delta=b-a;
                d.Light(a,b,w*(.54f+flash*.32f),Sea,.6f);
                d.Band(a,b,w*.27f,Ink,.95f);
                d.Band(a,b,w*.145f,accent,.95f);
                d.Band(a,b,w*.061f,Ice,.99f);
                // Two asymmetrical filaments and a pulse travelling from target
                // to caster only for the enhanced drain.
                for(int s=-1;s<=1;s+=2)
                {
                    var prev=a;
                    var hue=s<0 && k.eBright?Gold:accent;
                    for(int j=1;j<=24;j++)
                    {
                        float f=j/24f;
                        float bend=wide*Mathf.Sin(f*Mathf.PI)*(.48f+.32f*Mathf.Sin(Tau124*(f*2-s*charge)));
                        var p=a+delta*f+w*(s*bend);
                        d.Band(prev,p,w*.155f,Ink,.63f);
                        d.Band(prev,p,w*.079f,hue,.94f);
                        if(j%6==0 && j!=24)
                            d.Gem(p,v*.19f,w*.12f,Ice,.88f);
                        prev=p;
                    }
                    if(s<0 && !k.eBright)continue;
                    float f2=s>0?charge:1-charge;
                    var bead=a+delta*f2+w*(s*wide*Mathf.Sin(f2*Mathf.PI)*.54f);
                    d.Light(bead-v*s*1.4f,bead,w*.45f,hue,.47f);
                    d.Gem(bead,v*.7f,w*.209f,hue,1);
                    d.Star(bead,v*.45f,w*.53f,Star,1);
                }
            }
            var x=right124;
            var y=up124;
            if(haveScripts && linkTrail)
            {
                float r=Mathf.SmoothStep(0,1,t/2.5f);
                // Drive the native trail and the lock pulse from the exact same
                // projected endpoints, including a change in terrain height.
                var normal=Vector3.Cross(camera.transform.forward,delta);
                if(normal.sqrMagnitude>.00001f)
                {
                    var face=Quaternion.LookRotation(Vector3.Cross(delta,normal),normal);
                    var tint=k.caster.team==team?new Color(.69f,.77f,1):new Color(1,.49f,.54f);
                    pool.Draw((a+b)*.5f,face,new Vector2(delta.magnitude,1.38f+.37f*r),
                        new Vector4(11,Mathf.Repeat(t*2,1),0,0),tint,linkTrail);
                    d.Light(a,b,w*(.25f+r*.23f),Sky,.21f+flash*.26f);
                    d.Band(a,b,w*(.048f+.044f*r),Ice,.81f);
                }
                var dot=Vector3.Lerp(a,b,k.eBright?1-charge:charge);
                d.Star(dot,v*.59f,w*.37f,k.eBright?Gold:Ice,.94f);
            }
            float radius=1.35f+flash*.19f;
            for(int j=0;j<4;j++)
            {
                float angle=Tau124*j/4+t*1.31f;
                d.Arc(b,x,y,radius,.21f,angle,1.1f,Ink,.8f,8);
                d.Arc(b,x,y,radius-.026f,.092f,angle,1.04f,accent,1,8);
                var q=x*Mathf.Cos(angle)+y*Mathf.Sin(angle);
                var tangent=y*Mathf.Cos(angle)-x*Mathf.Sin(angle);
                d.Gem(b+q*radius,q*.44f,tangent*.16f,j%2==0?Ice:accent,.95f);
            }
            if(k.eBright)
            {
                var heart=source+y*1.94f;
                d.Arc(heart,x,y,1.98f,.117f,Mathf.PI*1.08f,Mathf.PI*.84f,Gold,.91f,16);
                d.Star(heart-y*1.97f,x*.68f,y*(.88f+flash*.34f),Gold,.93f);
            }
        }

        void Opening124(Vector3 p,int slot,float t,Script124 k)
        {
            var d=low124;
            float s=Mathf.SmoothStep(0,1,t*1.47f);
            float a=1-t*t;
            float r=(slot==2?4.98f:3.31f)*(.55f+.45f*s);
            var accent=slot==1 && k.eBright?Gold:Aqua;
            d.Arc(p,Vector3.right,Vector3.forward,r,.33f,t*2,Tau124,Ink,a*.84f,42);
            d.Arc(p,Vector3.right,Vector3.forward,r,.111f,t*2,Tau124,accent,a,42);
            for(int j=0;j<6;j++)
            {
                float h=j*Tau124/6+t;
                var v=new Vector3(Mathf.Cos(h),0,Mathf.Sin(h));
                d.Gem(p+v*r,v*(.52f+.19f*s),new Vector3(-v.z,0,v.x)*.16f,Ice,a);
                if(slot==2 || j%2==0)
                {
                    var q=p+v*r;
                    high124.Band(q,q+up124*(1.08f+3.29f*s),right124*.079f,accent,a,0);
                }
            }
        }
        void InkHit124(Vector3 p,int slot,float t,Script124 k)
        {
            var d=high124;
            float strength=1-t*t;
            float step=1-(1-t)*(1-t);
            var x=right124;
            var y=up124;
            var q=p+y*1.83f;
            var hue=slot==0 && k.qBright || slot==1 && k.eBright?Gold:Aqua;
            float size=slot==2?1.24f:slot==1?.72f:.85f;
            d.Soft(q,x*(2.18f*size),y*(1.76f*size),Ink,.61f*strength);
            d.Soft(q,x*(1.36f*size),y*(1.42f*size),Sea,.72f*strength);
            if(slot==2)
            {
                // The blade is aligned vertically through the actual hit footpoint.
                var top=p+y*(8.15f-2.28f*step)+x*(1.64f-.97f*step);
                var foot=p+y*.13f;
                d.Light(foot,top,x*.76f,Cyan,strength*.55f);
                d.Tri(foot-x*.53f,top,foot+x*.42f,Ink,strength*.9f,.04f);
                d.Tri(foot-x*.21f,top,foot+x*.23f,Aqua,strength,0);
                d.Band(foot,top,x*.118f,Star,strength,.11f*strength);
                var feather=Vector3.Lerp(foot,top,.82f);
                var unit=(top-foot).normalized;
                var side=x*.955f-y*.19f;
                for(int s=-1;s<=1;s+=2)
                {
                    var a=feather+unit*.53f+side*(.56f*s);
                    var b=feather-unit*.89f;
                    d.Tri(feather,a,b,Ink,strength*.92f);
                    d.Tri(feather-unit*.24f,a,b,s>0?Ice:Aqua,strength);
                }
                low124.Arc(p,Vector3.right,Vector3.forward,.63f+1.92f*step,.145f,t*2,Tau124,Sky,strength*.92f,22);
            }
            for(int j=0;j<6;j++)
            {
                float h=j*Tau124/6+.34f;
                var v=(x*Mathf.Cos(h)+y*Mathf.Sin(h))*size;
                var w=(x*Mathf.Sin(h)-y*Mathf.Cos(h))*size;
                var a=q+v*(.36f+step*(1.04f+(j%3)*.51f));
                d.Tri(a-v*.74f+w*.15f,a+v*.58f,a-v*.29f-w*.155f,Ink,strength);
                d.Tri(a-v*.32f+w*.077f,a+v*.66f,a-v*.47f-w*.061f,j%2==0?hue:Ice,strength);
            }
            d.Star(q,x*(2.14f*size),y*(2.68f*size),hue,strength*.84f);
            d.Star(q,x*(1.37f*size),y*(1.83f*size),Star,1-t);
        }
        void Decay124(Vector3 p,int stacks)
        {
            // Keep stacks on the apron below the feet, never on top of the HP label.
            for(int i=0;i<stacks;i++)
            {
                float a=(i-2)*.45f;
                var q=p+right124*(Mathf.Sin(a)*1.66f)-up124*(Mathf.Cos(a)*1.03f);
                high124.Gem(q,up124*.31f,right124*.209f,Ink,1);
                high124.Gem(q,up124*.193f,right124*.109f,i==4?Gold:Ice,1);
            }
        }
        void Seal124(CombatEvent e,float t)
        {
            if(e.type=="logos195projectileClear")
            {
                var mark=Ground(new Vector2(e.x,e.z))+up124*2.45f;
                if(!OnScreen(mark,3))return;
                for(int i=0;i<4;i++)
                {
                    float angle=i*Tau124/4+.41f+t;
                    var v=right124*Mathf.Cos(angle)+up124*Mathf.Sin(angle);
                    var w=up124*Mathf.Cos(angle)-right124*Mathf.Sin(angle);
                    high124.Gem(mark+v*(1.29f*(1-t)),v*.52f,w*.112f,Ice,1-t*t);
                }
                high124.Star(mark,right124*.76f,up124*.53f,Aqua,1-t);
                return;
            }
            var u=e.burst?Visible(e.to):scripts124[e.from].caster;
            if(u==null)return;
            var p=Place124(u);
            if(!OnScreen(p,7))return;
            var d=high124;
            float a=1-t*t;
            var x=right124;
            var y=up124;
            if(e.burst || e.type=="logos195evolve")
            {
                float direction=e.burst?1:-1;
                float h=e.burst?0:(e.slot-1)*2.16f;
                float r=e.burst?(.61f+t*2.61f):(1.94f-.87f*t);
                var center=p+y*(e.burst?1.82f:1.32f+t*1.06f)+x*h;
                int count=e.burst?5:3;
                for(int i=0;i<count;i++)
                {
                    float angle=(i+.25f)*Tau124/count+direction*t;
                    var v=x*Mathf.Cos(angle)+y*Mathf.Sin(angle);
                    var w=y*Mathf.Cos(angle)-x*Mathf.Sin(angle);
                    d.Gem(center+v*r,v*.81f,w*.228f,Ink,a);
                    d.Gem(center+v*r,v*.56f,w*.117f,i%2==0?Gold:Ice,a);
                }
                d.Star(center,x*1.27f,y*1.87f,Gold,a);
                d.Gem(center,y*.78f,x*.29f,Star,a);
                return;
            }
            // End state is cosmetic. No lingering sector, tracer or lock on a lost target.
            for(int i=0;i<6;i++)
            {
                float theta=i*Tau124/6+t*.41f;
                var v=x*Mathf.Cos(theta)+y*Mathf.Sin(theta);
                var q=p+y*(1.91f+1.3f*t)+v*(3.04f-.7f*t);
                d.Gem(q,y*.33f+x*.112f,x*.056f,i%2==0?Ice:Sea,a*.84f);
            }
        }
    }
}
#endif
