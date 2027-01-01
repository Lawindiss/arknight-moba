#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using UnityEngine;
using static AshLan.Ink124;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // One authoritative cone, eight visual lanes at the centres of eight equal sectors.
        // All eight tips are visible on the launch frame. Their follow-through is cosmetic.
        const int Salvo257=8;
        // Calibrated to the grip on the forward arm at the release key of the
        // supplied forward and downward tracks. A vertical cast keeps the hand
        // at the flank; the direction controls the missile, not the hand height.
        Vector3 BowHand257(Vector3 p,float facing,bool down)
            =>p+up124*(down?2.31f:3.45f)+right124*(facing*(down?2.01f:2.26f));
        void Arrow124(Vector2 origin,Vector2 aim,float reach,float t,float facing)
        {
            if(!(reach>0&&reach<40)||aim.sqrMagnitude<.1f)return;
            var root=Ground(origin);
            float heading=Mathf.Atan2(aim.y,aim.x),arc=Mathf.PI/3;
            float strength=Fade257(t,.43f);
            // The cone is instantaneous. Each shaft unwraps from the bow in the first 67 ms.
            float travel=.29f+.343f*Out257(t/.148f)+.352f*Out257(t/.74f);
            var prior=root;
            for(int j=0;j<=32;j++)
            {
                var ray=Polar257(heading+arc*(j/32f-.5f));
                var edge=Ground257(root,ray.x*reach,ray.z*reach);
                if(j>0)low124.Tri(prior,root,edge,Iris,.087f*strength,.015f);
                if(j==0||j==32)
                {
                    var side=new Vector3(-ray.z,0,ray.x);
                    low124.Band(root,edge,side*.18f,Plum,.03f,.70f*strength);
                    low124.Band(root,edge,side*.077f,Lilac,.04f,.92f*strength);
                }
                prior=edge;
            }
            Ring257(root,reach,1.22f,heading-arc*.5f,arc,Violet,.28f*strength,32,true);
            Ring257(root,reach,.102f,heading-arc*.5f,arc,Lilac,.72f*strength,32);
            var muzzle=BowHand257(root,facing,OperatorMotion.AimsDown257(aim.x,aim.y));
            var d=high124;
            for(int i=0;i<Salvo257;i++)
            {
                float slot=(i+.5f)/Salvo257-.5f;
                var ray=Polar257(heading+arc*slot);
                float radius=reach*(travel-.017f*Mathf.Abs(slot*2));
                var tip=Ground257(root,ray.x*radius,ray.z*radius)+up124*Mathf.Lerp(2.72f,.84f,travel);
                Vector3 delta=tip-muzzle;
                float a=Vector3.Dot(delta,right124),b=Vector3.Dot(delta,up124);
                float length=Mathf.Sqrt(a*a+b*b);
                if(length<.05f)continue;
                var x=(right124*a+up124*b)/length;
                var y=Vector3.Cross(camera.transform.forward,x);
                float span=Mathf.Min(length*.524f,6.06f)*(1-.43f*Mathf.SmoothStep(0,1,(t-.52f)/.48f));
                var rear=tip-x*span;
                float scale=Mathf.Min(.675f,.045f*length);
                var edge=Ground257(root,ray.x*reach,ray.z*reach);
                var normal=new Vector3(-ray.z,0,ray.x);
                var rune=edge-ray*.25f;
                low124.Gem(rune,ray*.26f,normal*.103f,Star,.72f*strength);
                low124.Band(rune-ray*2.67f,rune,normal*.077f,Iris,.01f,.83f*strength);
                d.Light(muzzle,rear,x*.02f+y*.165f,Iris,.19f*strength);
                d.Band(muzzle,rear+x*.18f,y*.175f,Plum,0,.56f*strength);
                d.Band(muzzle,rear+x*.18f,y*.059f,Rose,0,.84f*strength);
                d.Light(rear-x*Mathf.Min(2,length*.24f),tip,y*.41f,Violet,.44f*strength);
                var prev=muzzle;
                float flow=Mathf.Clamp01(length/8f);
                for(int j=1;j<=7;j++)
                {
                    float v=j/7f;
                    float curvature=Mathf.Sin(v*3.14159f)*(.23f+.14f*Mathf.Sin((i+1)*1.3f+v*4+t*9f));
                    var pt=Vector3.Lerp(muzzle,rear,v)+y*(curvature*flow*(i%2==0?1:-1));
                    d.Band(prev,pt,y*.044f,i%2==0?Lilac:Rose,strength*v*.81f*flow);
                    prev=pt;
                }
                FeatherBolt257(tip,x,y,span,scale,strength,0);
                for(int k=0;k<2;k++)
                {
                    float f=Mathf.Repeat(.236f*(i+1)+k*.64f+t*1.49f,1);
                    var mote=rear+x*(f*span)+y*((k==0?-1:1)*(.25f+.14f*Mathf.Sin(f*3+i)));
                    d.Gem(mote,x*(.13f+.26f*f),y*.046f,k==0?Rose:Ice,.85f*strength*Mathf.Sin(3.14f*f));
                }
                float z=Mathf.Repeat(.39f*i+t*1.8f,1);
                d.Gem(rear-x*(.71f+2.1f*z)+y*((i%2==0?1:-1)*.25f),x*.25f,y*.054f,Pearl,strength*(1-z));
            }
            var rot=Billboard(aim);
            BowFlash257(muzzle,rot*Vector3.right,rot*Vector3.up,t*.46f,1,facing);
        }

        // Silhouette, two coloured bevels, light-catching ridge and separate fletching.
        void FeatherBolt257(Vector3 tip,Vector3 x,Vector3 y,float length,float s,float a,int mode)
        {
            var d=high124;
            bool heavy=mode==2,fast=mode==1;
            Ink124 light=heavy?Gold:fast?Ice:Rose,edge=heavy?Glint:fast?Sky:Lilac;
            var nock=tip-x*length;var neck=tip-x*(s*1.45f);
            var seam=neck-x*(s*.45f);
            d.Light(nock,neck,y*(s*.46f),Violet,a*.48f);
            d.Band(nock,neck,y*(.43f*s),Ink124.Void,a);
            d.Band(nock,neck,y*(.29f*s),heavy?Iris:Plum,a);
            d.Band(nock,neck,y*(.146f*s),fast?Sky:Lilac,a);
            d.Band(nock,neck,y*(.077f*s),Star,a);
            for(int k=-1;k<=1;k+=2)
            {
                var u=y*(k*s);
                var barb=tip-x*(s*2.41f)+u*.84f;
                d.Tri(tip,barb,neck-x*(.54f*s),Ink124.Void,a);
                d.Tri(tip-x*(.08f*s),barb+x*(.27f*s)-u*.14f,neck-x*(.26f*s),k==1?edge:Iris,a);
                d.Tri(tip-x*(.12f*s),barb+x*(.52f*s)-u*.29f,neck,k==1?Violet:Plum,a);
                d.Tri(tip,neck+u*.22f,neck-x*(s*.43f),k==1?Star:light,a);
                d.Band(tip-x*(s*.09f),barb+x*(.19f*s),u*.065f,light,a,.4f*a);
                for(int j=0;j<2;j++)
                {
                    var f=nock+x*(s*.67f*j);
                    var h=f-x*(s*(.83f-j*.17f))+u*(.46f-j*.093f);
                    d.Face(h,f,f+x*(.82f*s),h+x*(.72f*s),Shadow,a,a);
                    d.Face(h+x*(.106f*s),f,f+x*(.61f*s),h+x*(.59f*s),j==0?Iris:Violet,a,a);
                    d.Band(h,h+x*(s*.66f),u*.082f,edge,a,a*.35f);
                    d.Band(h,f+x*(.11f*s),u*.064f,j==0?Pearl:light,a);
                }
                if(!heavy)continue;
                var hook=barb-x*(s*1.73f)+u*.51f;
                var ridge=barb-x*(s*.76f)+u*.26f;
                var notch=seam-x*s*1.48f+u*.26f;
                d.Tri(barb-x*s*.05f,hook,notch,Ink124.Void,a);
                d.Tri(barb,hook+x*s*.32f-u*.15f,notch+u*.12f,Violet,a);
                d.Tri(ridge,hook,notch+u*.33f,Iris,a);
                d.Band(hook,barb-u*.05f,u*.095f,Gold,a*.37f,a);
                d.Band(barb-u*.05f,notch,u*.067f,Glint,a,a*.58f);
                d.Gem(ridge-u*.39f,x*(s*.26f),u*.10f,Gold,a);
                d.Band(seam-x*s*1.1f+u*.32f,hook-x*s*.67f+u*.09f,u*.064f,Rose,a,.02f);
            }
            d.Gem(neck-x*(.47f*s),x*(.69f*s),y*(.31f*s),Plum,a);
            d.Gem(neck-x*(.47f*s),x*(.43f*s),y*(.19f*s),light,a);
        }
        void Bolt257(Vector3 p,Vector3 x,Vector3 y,float d,float now,int slot)
        {
            if(d<2.3f)return;
            int mode=slot==2?2:slot==0?1:0;
            bool heavy=mode==2;
            var tip=p+up124*(heavy?2.81f:2.69f);
            var length=Mathf.Min(d-2.08f,heavy?8.97f:mode==1?6.65f:5.67f);
            float w=Mathf.Min(length*.163f,heavy?1.26f:.85f);
            var tail=tip-x*length;
            high124.Light(tail,tip,y*(heavy?1.33f:.78f),Violet,.66f);
            high124.Band(tail-x*1.33f,tip,y*.092f,Rose,0,.95f);
            FeatherBolt257(tip,x,y,length,w,.99f,mode);
            // A narrow double helix of cold contrails hugs the shaft.
            for(int side=-1;side<=1;side+=2)
            {
                var last=tail+y*(w*side*.32f);
                for(int j=1;j<=13;j++)
                {
                    float z=j/13f,theta=z*5f-now*15.7f;
                    var pt=tail+x*length*z*.78f+y*(side*w*(.41f+.20f*Mathf.Sin(theta))*(1-z*.52f));
                    var cross=y*(.063f*w);
                    high124.Band(last,pt,cross,heavy?Gold:mode==1?Ice:Rose,.32f+.48f*Mathf.Sin(z*Mathf.PI));
                    last=pt;
                }
            }
            float f=Mathf.Repeat(now*3.4f,1);
            var pulse=tail+x*(length*(.13f+.57f*f));
            high124.Star(pulse,x*w*.47f,y*w*.24f,Pearl,Mathf.Sin(f*Mathf.PI));
            if(mode==0)return;
            for(int i=-1;i<=1;i+=2)
            {
                var n=y*(i*w);
                high124.Band(tail-x*.51f+n*.87f,tip-x*(w*2.4f)+n*.43f,n*.093f,heavy?Glint:Ice,.04f,.79f);
                float a=Mathf.Repeat(now*3.2f+i*.17f,1);
                high124.Gem(tail+x*a*length+n*.8f,x*.5f,y*.076f,heavy?Gold:Ice,.98f);
            }
        }
        void BowFlash257(Vector3 p,Vector3 x,Vector3 y,float age,int slot,float facing)
        {
            float t=age/.21f;if(t>=1)return;
            float a=1-t*t;
            var c=p+x*(.43f*t);
            var d=high124;
            d.Soft(c,x*1.14f,y*2.03f,Violet,.82f*a);
            // A sprung double limb, perpendicular to the aim. It folds away before impact.
            float release=Out257(t),height=(slot==1?3.27f:2.11f)*(.34f+.66f*release);
            for(int side=-1;side<=1;side+=2)
            {
                // Shorten only the inward limb on steep shots to keep the face readable.
                var v=y*side;
                float toward=Vector3.Dot(v,right124);
                if(toward*facing<-.53f)v*=.57f;
                var s0=c+x*.19f;
                var s1=c+v*height*.42f+x*(.69f-.54f*release);
                var s2=c+v*height*.73f-x*.37f;
                var s3=c+v*height-x*(.91f+.51f*release);
                d.Tri(s0,s1,s2,Plum,.84f*a);
                d.Tri(s2,s1,s3,Violet,.61f*a);
                d.Light(s1,s2,x*.32f,Iris,.58f*a);
                d.Band(s0,s1,x*.078f,slot==2?Gold:Lilac,a);
                d.Band(s1,s2,x*.094f,Pearl,a);
                d.Band(s2,s3,x*.059f,slot==2?Gold:Lilac,a,.21f*a);
                d.Gem(s2,v*.28f-x*.14f,x*.131f,Star,a);
                d.Gem(s3+v*.36f,v*.21f-x*.11f,x*.088f,Rose,a*.88f);
            }
            for(int i=-1;i<=1;i+=2)
            {
                var u=y*i;
                if(Mathf.Abs(Vector3.Dot(x,right124))<.5f)u*=.66f;
                d.Tri(c-x*.42f,c+x*.09f+u*(.92f+1.65f*t),c+x*.45f,Iris,a,0);
                d.Band(c,c+u*(1.06f+1.26f*t)-x*.54f,x*.077f,slot==2?Gold:Rose,a,0);
            }
            d.Star(c,x*1.24f,y*.74f,Star,a);
        }
        void Feathers257(Vector3 p,float now,float left)
        {
            var c=p+up124*.52f;
            for(int j=-1;j<=1;j+=2)
            for(int i=0;i<3;i++)
            {
                float a=Mathf.Repeat(now*1.42f-.23f*i,1);
                var point=c+right124*(j*(1.68f+i*.26f))+up124*(a*1.92f+.12f);
                float alpha=.8f*Mathf.Sin(Mathf.PI*a)*Mathf.Clamp01(left*3);
                high124.Gem(point,up124*.29f+right124*j*.14f,right124*.096f,i==0?Ice:Lilac,alpha);
            }
        }
        void Quiver257(Vector3 p,float t,bool r)
        {
            float a=Fade257(t,.29f),k=Out257(t);
            // Split crescents close towards the bow on activation.
            for(int layer=0;layer<2;layer++)
            {
                float start=layer*Mathf.PI+.24f+2.33f*k;
                float radius=3.82f-.94f*k;
                var at=p+up124*(2.19f+.83f*k);
                var x=right124*.92f+up124*.27f;
                var y=up124*.53f-right124*.14f;
                var prev=at+(x*Mathf.Cos(start)+y*Mathf.Sin(start))*radius;
                for(int j=1;j<=22;j++)
                {
                    float f=j/22f,phi=start+f*2.66f;
                    var dir=x*Mathf.Cos(phi)+y*Mathf.Sin(phi);
                    var q=at+dir*radius;
                    var n=Vector3.Cross(camera.transform.forward,q-prev).normalized;
                    float b=a*f*(.82f+.18f*Mathf.Sin(phi*3));
                    high124.Light(prev,q,n*.32f,Iris,.56f*b);
                    high124.Band(prev,q,n*(.045f+.11f*f),r?Glint:Sky,b);
                    high124.Band(prev,q,n*.055f,Pearl,b);
                    prev=q;
                }
                high124.Star(prev,x*.53f,y*.93f,r?Gold:Ice,a);
            }
            for(int i=0;i<2;i++)Ring257(p,1.15f+2.2f*k,.099f,i*Mathf.PI+k*1.6f,2.34f,r?Glint:Lilac,a,19);
            for(int j=-1;j<=1;j+=2)
            for(int i=0;i<3;i++)
            {
                var side=right124*j;
                var c=p+side*(1.62f+.46f*i+k*.5f)+up124*(.27f+k*(1.68f+.42f*i));
                var end=c+up124*(1.21f-i*.25f)+side*(1.07f-i*.16f);
                high124.Tri(c,end,c+side*.43f,Violet,a);
                high124.Band(c,end,side*.107f,r?Gold:Ice,a);
                high124.Star(end,right124*.36f,up124*.56f,r?Glint:Rose,a*.86f);
            }
        }
        void Reticle257(Vector3 p,float t)
        {
            float a=Fade257(t,.84f);
            float r=2.64f-1.02f*Out257(t);
            Ring257(p,r+.28f,.064f,0,Tau124,Iris,a*.78f,28);
            Ring257(p,r-.22f,.29f,0,Tau124,Plum,a*.42f,28,true);
            for(int j=0;j<8;j++)
            {
                var ray=Polar257(j*Mathf.PI*.25f+t*.44f);
                var rim=new Vector3(-ray.z,0,ray.x);
                var edge=p+ray*(r+.28f);
                low124.Band(edge-ray*.21f,edge+ray*.14f,rim*.072f,j%2==0?Gold:Lilac,a);
            }
            for(int i=0;i<4;i++)
            {
                float phi=i*1.5707963f+t*.44f;
                Ring257(p,r,.152f,phi+.21f,1.13f,Violet,a,9);
                var v=Polar257(phi);
                var tangent=new Vector3(v.z,0,-v.x);
                var point=p+v*r;
                low124.Gem(point,v*.46f,tangent*.23f,Shadow,a);
                low124.Gem(point,v*.36f,tangent*.169f,Gold,a);
                low124.Gem(point,v*.21f,tangent*.093f,Violet,a);
                for(int k=-1;k<=1;k+=2)
                    low124.Tri(point-v*.58f,point+tangent*(k*.29f),point-v*.14f,Lilac,a);
            }
        }
        void ShardHit257(Vector3 p,Quaternion rot,float t,int slot)
        {
            bool r=slot==2;
            var c=p+up124*2.33f;
            var x=rot*Vector3.right;var y=rot*Vector3.up;
            float grow=Out257(t),a=1-t*t,s=r?1.38f:slot==1?.73f:.94f;
            var d=high124;
            d.Soft(c,x*1.96f*s,y*1.4f*s,Plum,a*.64f);
            d.Soft(c,x*1.22f*s,y*1.15f*s,Iris,a*.82f);
            for(int i=0;i<(r?10:6);i++)
            {
                var v=Ray257(i*2.4f+.6f);var n=Vector3.Cross(camera.transform.forward,v);
                var q=c+v*(.3f+grow*(i%2==0?2.3f:1.67f))*s+x*(.56f*t);
                d.Gem(q,v*(.64f-.34f*t)*s,n*.153f,Shadow,a);
                d.Tri(q-v*.34f,q+v*.49f,q+n*.13f,r?Gold:slot==0?Ice:Rose,a);
            }
            for(int j=0;j<(r?3:2);j++)
            {
                var aim=x+y*((j-1)*.37f+.11f);
                var tail=c+aim*(.71f+grow*(r?3.24f:1.57f))*s;
                d.Light(c,tail,y*(.14f*s),Violet,.63f*a);
                d.Band(c,tail,y*.061f,j==1&&r?Gold:Rose,a,0);
            }
            if(r)
            {
                Ring257(p,3*grow,.27f,0,Tau124,Glint,a*.86f,28,true);
                // Two halves peel back from the puncture, then separate into barb fragments.
                for(int side=-1;side<=1;side+=2)
                {
                    var s0=c-x*(.64f+.86f*grow)+y*side*.47f;
                    var s1=s0-x*(1.32f+.73f*grow)+y*side*(.41f+.57f*grow);
                    var s2=s1-x*(1.3f+grow)+y*side*.48f;
                    d.Tri(s0,s1,s2,Violet,a*.93f,0);
                    d.Band(s0,s1,y*.12f,Gold,a);
                    d.Band(s1,s2,y*.069f,Lilac,a,0);
                    d.Gem(s1+y*side*.31f,x*.36f-y*side*.17f,y*.12f,Star,a);
                }
            }
            d.Star(c,x*(1.9f-t)*s,y*(1.56f-t)*s,Pearl,a);
        }
    }
}
#endif
