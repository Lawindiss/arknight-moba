#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using UnityEngine;
using static AshLan.Ink124;
namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        void Quarry257(Burst b,Vector3 p,Unit u,float age,float t)
        {
            var c=b.cue;
            if(c.hit)
            {
                if(c.evt.type=="hit")Chip257(p,t,c.slot==1?1f:.78f);
                return;
            }
            if(c.evt.type=="mudrock1512")
            {
                if(c.evt.action=="rise" || c.evt.action=="hammer")
                {
                    bool rise=c.slot==2;
                    float radius=c.radius>0&&c.radius<32?c.radius:(rise?11:10);
                    Fault257(p,t,radius,rise,c.evt.empowered);
                    if(!rise)Swing257(p,Side257(u),age,true);
                    var cloud=rise||c.evt.empowered?new Color(.96f,.36f,.11f,.53f):new Color(.92f,.72f,.47f,.47f);
                    pool.Draw(p,Horizontal,Vector2.one*(radius*2.2f),new Vector4(5,Mathf.Clamp01(t*1.29f),0,1.16f),cloud,fixedOrder:-32);
                    if(b.clip!=null)
                    {
                        var tex=SkillLibrary.Resolve(b.clip);
                        if(tex!=null)DrawClip(b.clip,tex,t*b.clip.duration,p,Vector2.right,false,.51f);
                    }
                }
                return;
            }
            if(c.slot==0)
            {
                var root=Place124(u);
                float k=Out257(t),a=Fade257(t,.25f);
                Ring257(root,1.72f+k*1.88f,.37f,0,Tau124,Sand,a,32,true);
                GuardCrest257(root,t,a);
                for(int i=0;i<7;i++)
                {
                    var q=root+Polar257(i*Tau124/7)*2.52f+up124*(k*(.84f+.49f*(i%3)));
                    Crag257(q,.39f,1.14f-.19f*(i%3),.4f*Mathf.Cos(i),a,false,i%2==0);
                }
            }
        }
        void GuardCrest257(Vector3 p,float t,float opacity)
        {
            var d=high124;
            float growth=Out257(t*1.8f);
            float shunt=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.42f)/.58f));
            var rise=up124*(1.22f+growth*.83f+shunt*.52f);
            for(int side=-1;side<=1;side+=2)
            {
                var wide=right124*side;
                for(int j=0;j<3;j++)
                {
                    float a=opacity*Mathf.Clamp01((t-.044f*j)*11+.21f);
                    var o=p+rise+wide*(1.69f+growth*.42f+shunt*.96f+.26f*j)+up124*(.39f*j-.28f);
                    var blade=o+up124*(growth*(1.14f+.51f*j))+wide*(.68f+.10f*j);
                    var heel=o-up124*(.61f+.39f*j)+wide*.39f;
                    var edge=blade+wide*.46f-up124*.49f;
                    d.Tri(heel,blade,edge,Basalt,a);
                    d.Tri(heel,blade,o-wide*.11f,Slate,a);
                    d.Tri(o,blade,o+wide*.24f,Clay,a);
                    d.Band(heel,blade,wide*.103f,Gold,.3f*a,a);
                    d.Band(blade,edge,up124*.071f,Sand,a);
                    d.Light(heel,blade,wide*.25f,Ochre,.35f*a);
                    var q=blade+wide*.13f+up124*(t*.92f);
                    d.Gem(q,up124*.21f+wide*.095f,wide*.07f,Sand,a);
                    if(j==1)d.Star(blade,wide*.56f,up124*.67f,Star,a);
                }
            }
        }
        // A chipped, asymmetric stone with a lit bevel, a shadow facet and an occluded base.
        void Crag257(Vector3 p,float w,float h,float lean,float a,bool hot,bool high)
        {
            if(h<.035f||a<=.015f)return;
            var d=high?high124:low124;
            var x=right124*w;var y=up124*h;
            var l=p-x*.83f+y*.08f;var r=p+x*.69f;
            var shoulder=l+y*.51f+x*(lean*.41f-.04f);
            var tip=p+x*(lean-.42f)+y;
            var edge=tip-y*.086f+x*.81f;
            var chip=edge-y*.32f+x*.24f;
            var foot=p+x*.02f-y*.06f;
            var spine=tip+x*.29f-y*.25f;
            var pivot=p+x*(lean*.37f+.16f)+y*.31f;
            var hue=hot?Magma:Ochre;
            if(!high)
            {
                low124.Soft(p,x*1.36f,up124*(w*.44f),Basalt,a*.76f,8);
                if(hot)low124.Soft(spine,x*1.49f,y*.91f,Magma,.42f*a,9);
            }
            d.Face(l,shoulder,tip,spine,Slate,a,a);
            d.Tri(l,spine,foot,Slate,a);
            d.Tri(l,shoulder,spine,Basalt,a*.56f);
            d.Tri(tip,spine,edge,hot?Gold:Sand,a);
            d.Tri(spine,edge,chip,hot?Ochre:Clay,a);
            d.Face(spine,chip,r,foot,Basalt,a,a);
            d.Tri(l,foot,pivot,Basalt,a*.68f);
            d.Tri(shoulder,tip,spine,Clay,.95f*a);
            d.Tri(spine,chip,pivot,Slate,a*.95f);
            d.Tri(pivot,chip,r,Clay,.49f*a);
            d.Tri(edge,chip,edge+x*.07f,Sand,.88f*a);
            d.Band(spine,pivot,x*.115f,hue,.94f*a,.49f*a);
            d.Band(pivot,p-x*.25f+y*.11f,x*.086f,hue,.49f*a,.13f*a);
            d.Band(shoulder,tip,x*.097f,hot?Gold:Sand,a*.29f,a);
            if(hot)
            {
                d.Light(pivot,spine,x*.58f,Magma,a*.76f);
                d.Band(edge,spine,y*.051f,Star,a*.93f);
                d.Tri(pivot,shoulder+x*.21f,pivot+y*.09f,Magma,a*.87f);
            }
        }
        // Basalt plates interlock over the flanks; leave the face and weapon clear.
        void Plate257(Vector3 origin,float lift,float open,float a,bool live)
        {
            for(int side=-1;side<=1;side+=2)
            {
                var x=right124*side;
                var y=up124;
                var o=origin+x*(2.26f+.51f*open)+y*lift;
                var d=high124;
                var foot=o+x*.07f-y*1.26f;
                var outside=o+x*.68f-y*.48f;
                var inside=o-x*.44f-y*.23f;
                var rim=o+x*.51f+y*1.27f;
                var edge=rim+x*.37f-y*.46f;
                var notch=o-x*.46f+y*.63f;
                var point=o+x*.21f+y*.49f;
                d.Soft(o,x*1.15f,y*1.68f,live?Magma:Ochre,a*.53f);
                d.Face(foot,inside,notch,rim,Basalt,a,a);
                d.Face(foot,rim,edge,outside,Basalt,a,a);
                d.Tri(foot,outside,point,Slate,a);
                d.Face(point,outside,edge,rim,Clay,.87f*a,.95f*a);
                d.Tri(notch,rim,point,Slate,a);
                d.Tri(inside,notch,point,Clay,.78f*a);
                d.Tri(point,edge,outside,Basalt,.47f*a);
                d.Band(foot,outside,x*.085f,Gold,a*.22f,.96f*a);
                d.Band(outside,edge,x*.074f,live?Magma:Ochre,.94f*a);
                d.Band(inside,notch,x*.049f,Gold,.77f*a);
                d.Band(notch,rim,y*.067f,Sand,.72f*a,a);
                d.Band(point,rim,x*.085f,Gold,a*.38f,.99f*a);
                d.Band(point,foot,x*.054f,Clay,.95f*a,.29f*a);
                d.Gem(o+x*.14f,y*.53f+x*.075f,x*.32f,Basalt,a);
                d.Gem(o+x*.14f,y*.43f+x*.062f,x*.25f,live?Magma:Ochre,a);
                d.Gem(o+x*.14f,y*.28f+x*.039f,x*.14f,Sand,a);
                if(open>.43f)
                {
                    var q=o+x*.06f+y*1.44f;
                    d.Tri(q-x*.34f,q+y*.61f+x*.28f,q+x*.27f,Slate,a);
                    d.Tri(q,q+y*.61f+x*.28f,q+x*.27f,Gold,a);
                }
            }
        }
        void Ward257(Vector3 p,Stance257 s,float now)
        {
            float left=s.guard-now,hot=s.rise-now;
            if((left>0||hot>0) && (!Ready4("mudrock") || !(s.who.mudrock1512?.maxShields>0)))
            {
                bool red=hot>0;
                float a=Mathf.Clamp01(Mathf.Max(left,hot)*3);
                if(left>0&&s.release<=now&&s.hammer<=now)
                {
                    float pulse=.5f+.5f*Mathf.Sin(now*3f);
                    float open=Mathf.Clamp01((left-5.21f)*1.93f);
                    float carry=.3f+.22f*pulse+.47f*open;
                    Plate257(p,1.36f+.19f*pulse+.21f*open,open,carry*a,red);
                }
                for(int j=0;j<3;j++)
                {
                    float phase=Tau124*j/3+now*.48f;
                    Ring257(p,2.39f,.21f,phase,1.56f,Basalt,.86f*a,12);
                    Ring257(p,2.39f,.082f,phase,1.56f,red?Magma:Sand,a,12);
                }
                for(int j=0;j<s.shields&&j<3;j++)
                {
                    float phase=Tau124*j/Mathf.Max(1,s.shields)+now*.93f;
                    var v=Polar257(phase);
                    Crag257(p+v*2.46f+up124*(.3f+.17f*Mathf.Sin(now*3+j)),.47f,1.14f,Mathf.Cos(phase)*.5f,.95f*a,red,Vector3.Dot(v,up124)<0);
                }
            }
            if(s.hammer>now)
            {
                float a=Mathf.Clamp01(1-(s.hammer-now)/.24f);
                float sign=Side257(s.who);
                var c=p+up124*3.5f+right124*sign*.15f;
                high124.Arc(c,right124*sign,up124,3.39f,.34f,.37f,a*1.55f,s.strong?Magma:Clay,.55f,16);
                high124.Arc(c,right124*sign,up124,3.39f,.096f,.37f,a*1.55f,Sand,.94f,16);
            }
            if(s.release<=now||!(s.radius>0&&s.radius<=32))return;
            float t=Mathf.InverseLerp(s.charge,s.release,now);
            float radius=s.radius;
            Ring257(p,radius,.21f,0,Tau124,Basalt,.91f,64);
            Ring257(p,radius,.079f,0,Tau124,Sand,.94f,64);
            Ring257(p,radius-0.05f,.85f,0,Tau124,Magma,.18f+.17f*t,64,true);
            Ring257(p,2.13f+(1-t)*(radius-2.13f),.34f,0,Tau124,Ochre,.78f,48,true);
            for(int i=0;i<12;i++)
            {
                float a=i*Tau124/12;
                var v=Polar257(a);
                var n=new Vector3(v.z,0,-v.x);
                float rise=Mathf.SmoothStep(0,1,(t-.045f*(i%3))/.78f);
                var q=p+v*(radius*(.91f-.45f*rise));
                var m=Ground257(p,v.x*(radius-1.04f)+n.x*.44f,v.z*(radius-1.04f)+n.z*.44f);
                var anchor=p+v*(radius-.06f);
                float pulse=.30f+.63f*rise;
                low124.Tri(anchor+n*.10f,m,anchor-n*.097f,Basalt,.55f,pulse);
                low124.Band(m,q,n*.143f,Basalt,pulse,.08f);
                low124.Band(m,q,n*.047f,Magma,rise*.81f,0);
                Ring257(p,radius-.57f,.067f,a+.067f,.32f,Clay,.8f,6);
                Ring257(p,radius-.57f,.114f,a+.067f,.32f*rise,Sand,.96f,6);
                var ash=q-v*.41f+up124*(rise*(1.36f+.78f*Mathf.Sin(now*4+i*8)));
                low124.Gem(ash,up124*(.14f+.09f*rise)+n*.08f,n*.066f,i%2==1?Magma:Gold,rise);
                Crag257(q+up124*(rise*(.43f+.35f*Mathf.Sin(now*3+i))),.54f+i%3*.19f,
                    (1.01f+i%3*.49f)*rise,.76f*Mathf.Cos(a),.3f+.7f*rise,t>.73f,false);
                low124.Gem(p+v*radius,n*.29f,v*.36f,t>(i/12f)?Gold:Clay,.97f);
            }
        }
        void Swing257(Vector3 p,float facing,float age,bool slam)
        {
            float t=age/(slam?.207f:.155f);if(t>=1)return;
            var x=right124*facing;
            var c=p+up124*3.35f+x*.31f;
            float r=slam?4.03f:3.49f,a=(1-t)*(1-t);
            float start=1.36f-t*1.48f;
            var last=c+(x*Mathf.Cos(start)+up124*Mathf.Sin(start))*r;
            for(int j=1;j<=25;j++)
            {
                float z=j/25f;
                float angle=start-2.29f*z;
                var v=x*Mathf.Cos(angle)+up124*Mathf.Sin(angle);
                var q=c+v*(r+Mathf.Sin(z*3.14f)*.27f);
                float bright=Mathf.Sin(z*2.83f);
                high124.Light(last,q,v*.62f,slam?Magma:Ochre,.35f*bright*a);
                high124.Band(last,q,v*(.18f+.56f*bright),Basalt,.77f*bright*a);
                high124.Band(last-v*.136f,q-v*.136f,v*(.24f*bright+.13f),slam?Magma:Ochre,bright*a);
                high124.Band(last+v*.13f,q+v*.13f,v*.095f,Sand,bright*a);
                if(j>6&&j<18)high124.Band(last+v*.50f,q+v*.50f,v*.055f,Gold,.86f*a);
                last=q;
            }
            var foot=p+x*(slam?3.65f:3.1f)+up124*.27f;
            for(int i=0;i<7;i++)
            {
                var v=x*Mathf.Cos(.14f+.39f*i)+up124*Mathf.Sin(.14f+.39f*i);
                var q=foot+v*Out257(t)*(1.43f+(i%3)*.34f);
                high124.Gem(q,v*.37f,Vector3.Cross(camera.transform.forward,v)*.079f,i%2==0?Gold:Clay,1-t);
            }
        }
        void Fault257(Vector3 p,float t,float radius,bool rise,bool hot)
        {
            float k=Out257(t*1.42f),a=Fade257(t,.22f);
            if(k<.01f)return;
            float leap=Mathf.Sin(t*Mathf.PI);
            for(int j=0;j<8;j++)
            {
                float angle=(j+.37f)*Tau124/8;
                var ray=Polar257(angle);
                var tangent=new Vector3(-ray.z,0,ray.x);
                var mid=p+ray*(radius*(.38f+.47f*k)) + up124*(leap*(.24f+.17f*(j%3)));
                var height=up124*(.48f+leap*(.85f+(j%3)*.38f));
                float opacity=leap*a;
                low124.Soft(mid,tangent*(1.41f+leap),height,Clay,.68f*opacity,11);
                low124.Soft(mid+tangent*.64f,tangent*(1.12f+.55f*leap),height*.86f,Sand,.41f*opacity,11);
                low124.Soft(mid+ray*.57f,tangent*(1.09f+.36f*leap),height*.47f,hot||rise?Magma:Gold,.51f*opacity,11);
                if(rise||hot)
                {
                    var streak=mid+height*(.62f+leap*.37f)+ray*.34f;
                    high124.Gem(streak,up124*.24f+ray*.1f,right124*.074f,Gold,a);
                    low124.Light(mid,streak,ray*.38f,Magma,.47f*opacity);
                }
            }
            // Radius belongs to the event, never infer a delayed hit from the moving crest.
            Ring257(p,radius,.125f,0,Tau124,Sand,a*.66f,56);
            Ring257(p,radius*k,.86f,0,Tau124,Basalt,a*.79f,48,true);
            Ring257(p,radius*k,.23f,0,Tau124,hot||rise?Gold:Sand,a,48,true);
            Ring257(p,radius*k-.14f,1.63f,0,Tau124,hot||rise?Magma:Clay,a*.46f,48,true);
            int count=rise?17:13;
            for(int i=0;i<count;i++)
            {
                var v=Polar257((i+.23f*(i%2))*Tau124/count);
                var n=new Vector3(v.z,0,-v.x);
                float reach=radius*(.74f+.083f*(i%4));
                var end=p+v*(k*reach);
                var mid=p+v*(k*reach*.57f)+n*(i%2==0?.62f:-.55f)*k;
                var near=p+v*(1.05f*k);
                var hue=hot||rise?Magma:Ochre;
                var fork=mid+v*(1.18f*k)+n*((i%2==0?1:-1)*.87f*k);
                var elbow=Vector3.Lerp(mid,end,.61f)-n*(k*.45f);
                var joint=Vector3.Lerp(near,mid,.64f)-n*(k*.66f);
                low124.Light(joint,mid,n*.72f,hue,a*.34f);
                low124.Light(mid,elbow,n*.51f,hue,a*.29f);
                low124.Tri(joint-n*.29f,near,joint+n*.28f,Basalt,a,.17f);
                low124.Face(joint+n*.28f,joint-n*.28f,mid-n*.22f,mid+n*.18f,Basalt,a,a);
                low124.Face(mid+n*.18f,mid-n*.22f,elbow-n*.14f,elbow+n*.13f,Basalt,a,a);
                low124.Tri(elbow-n*.14f,end,elbow+n*.13f,Basalt,a,.21f*a);
                low124.Tri(mid-n*.11f,fork,mid+n*.15f,Basalt,a,.39f*a);
                low124.Band(near,joint,n*.084f,hue,.04f,a);
                low124.Band(joint,mid,n*.097f,hue,a);
                low124.Band(mid,elbow,n*.092f,hue,a,.73f*a);
                low124.Band(elbow,end,n*.053f,hue,.7f*a,0);
                low124.Band(mid,fork,n*.059f,Ochre,.71f*a,0);
                low124.Band(mid+n*.19f,elbow+n*.17f,n*.049f,Sand,.55f*a,.1f*a);
                var dust=end-v*(.5f+1.13f*t);
                low124.Soft(dust,v*(.99f+t),n*(1.03f+.41f*t),Sand,a*.24f,8);
                for(int j=0;j<3;j++)
                {
                    var shard=elbow+v*(.39f+j*.38f)+n*(Mathf.Cos(j+i*9.1f)*.84f*k);
                    shard+=up124*(Mathf.Sin(t*Mathf.PI)*(.78f+(j+1)*.29f));
                    low124.Gem(shard,up124*(.18f+.081f*j)+v*(.1f*j),right124*(.082f+j*.022f),j==1?hue:Basalt,a);
                }
                float lift=Mathf.Sin(t*Mathf.PI);
                float wobble=Mathf.Cos(i*47.22f);
                var q=end+up124*(lift*(.83f+.46f*(i%3)));
                if(leap>.06f)
                {
                    // Split, delayed chip. Its shadow stays on the terrain at the impact.
                    var anchor=end+n*(1.02f*wobble)-v*.55f;
                    var chunk=anchor+up124*(leap*(1.76f+.83f*wobble));
                    low124.Soft(anchor,right124*.61f,up124*.21f,Basalt,a*.81f,8);
                    Crag257(chunk,.39f+.1f*wobble,.55f+.22f*wobble,wobble-t*1.58f,a*(1-t),hot||rise,false);
                    low124.Gem(chunk+up124*.53f-n*.22f,up124*.14f+n*.14f,right124*.073f,Gold,a);
                }
                Crag257(q,(.68f+.26f*(i%3)),(1.15f+.46f*(i%4))*(1-t*.79f),Mathf.Cos(i+t*4),a,hot||rise,false);
                if(i%2==0)high124.Gem(q+n*.6f+up124*.68f,up124*.27f+v*.17f,right124*.099f,Sand,a);
            }
        }
        void Chip257(Vector3 p,float t,float size)
        {
            var c=p+up124*1.83f;
            float a=1-t,k=Out257(t);
            high124.Soft(c,right124*1.68f,up124*1.44f,Magma,.74f*a);
            high124.Star(c,right124*1.15f+up124*1.33f,up124*.95f-right124*1.13f,Sand,a);
            for(int i=0;i<5;i++)
            {
                var v=Ray257(i*2.4f);
                var q=c+v*(k*size*(1.53f+i%3*.37f))-up124*t*t;
                var x=Vector3.Cross(camera.transform.forward,v);
                high124.Gem(q,v*.52f,x*.16f,Basalt,a);
                high124.Tri(q-v*.45f,q+v*.6f,q+x*.16f,Ochre,a);
            }
        }
        void Break257(Vector3 p,float t,bool broken)
        {
            for(int i=0;i<7;i++)
            {
                float k=broken?Out257(t):1-Out257(t);
                var v=Polar257(i*Tau124/7);
                Crag257(p+v*(1.8f+2.2f*k)+up124*(1.1f+Mathf.Sin(t*Mathf.PI)*1.21f),
                         .49f,.85f,Mathf.Cos(i+3*t),1-t,broken,true);
            }
        }
    }
}
#endif
