#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using UnityEngine;
using Cue=AshLan.SkillEventRouter.Cue;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // The packed attack tile contains both an opaque rotated rectangle
        // and a bright arc. Use the arc only for Skadi's first two E casts.
        // Geometry is in the source 192px tile, not in gameplay coordinates.
        // Each row is radius, beginning and ending angle in image space.
        static readonly Vector3[] arcs105={
            new Vector3(41.4f,-97,17),new Vector3(45.8f,-89,27),
            new Vector3(50.1f,-82,35),new Vector3(54.5f,-74,42),
            new Vector3(58.1f,-67,49),new Vector3(61.8f,-61,55),
            new Vector3(64.9f,-55,61),new Vector3(67.9f,-50,66),
            new Vector3(70.7f,-45,70),new Vector3(73.1f,-41,74),
            new Vector3(75.1f,-38,77),new Vector3(76.8f,-35,80),
            new Vector3(78.2f,-32,82),new Vector3(79.1f,-31,84),
            new Vector3(79.8f,-30,85),new Vector3(80.4f,-29,86)
        };
        Mesh[] blade105;

        Mesh Band105(int tile)
        {
            if(blade105?[tile])return blade105[tile];
            const int steps=28;
            var uv=new Vector2[2*(steps+1)];
            var points=new Vector3[uv.Length];
            var triangles=new int[steps*6];
            blade105=new Mesh[arcs105.Length];
            for(int frame=0;frame<arcs105.Length;frame++)
            {
                var arc=arcs105[frame];
                for(int i=0;i<=steps;i++)
                {
                    float a=Mathf.Lerp(arc.y-1,arc.z+1,i/(float)steps)*Mathf.Deg2Rad;
                    var dir=new Vector2(Mathf.Cos(a),-Mathf.Sin(a));
                    int j=2*i;
                    for(int k=0;k<2;k++)
                    {
                        var q=(new Vector2(.9f,.1f)+dir*(arc.x+(k==0?-3.55f:3.55f)))/192f;
                        points[j+k]=new Vector3(q.x,q.y,0);
                        uv[j+k]=q+Vector2.one*.5f;
                    }
                    if(frame==0 && i<steps)
                    {
                        int t=i*6;
                        triangles[t]=j;triangles[t+1]=j+1;triangles[t+2]=j+2;
                        triangles[t+3]=j+1;triangles[t+4]=j+3;triangles[t+5]=j+2;
                    }
                }
                var strip=new Mesh{name="E blade 105",vertices=points,uv=uv,triangles=triangles};
                strip.UploadMeshData(true);
                blade105[frame]=strip;
            }
            return blade105[tile];
        }

        void ClearBands105()
        {
            if(blade105==null)return;
            foreach(var m in blade105)Battlefield.DestroyOwned(m);
            blade105=null;
        }

        bool DrawBand105(Burst b,Texture2D texture,Vector3 ground,float age)
        {
            var c=b.cue;
            if(snapshot.solo102?.enabled!=true || c.hit || c.hero!="skadi" || c.slot!=1 ||
                c.evt?.type!="skadi210" || c.evt.action!="eSlash" ||
                (c.evt.stage!="1" && c.evt.stage!="2") || b.clip?.name!="skadi_basic")return false;
            int frame=Mathf.Clamp((int)(16*age/b.clip.duration),0,15);
            pool.Draw(ground+Vector3.up*1.24f,Billboard(c.direction),Vector2.one*b.clip.span,
                new Vector4(0,frame,.064f,0),Color.white,texture,mesh:Band105(frame));
            return true;
        }

        static bool IsPulse105(Cue c)=>!c.hit && c.hero=="gdglow" && c.slot==1 &&
            c.evt?.type=="gdglow1516" && c.evt.action=="ePulse";

        void Pulse105(Cue c,float age)
        {
            var owner=Visible(c.from);
            if(owner?.alive!=true || owner.hero!=c.hero || !(c.radius>0 && c.radius<=48))return;
            var at=Ground(c.target);
            if(!OnScreen(at,c.radius))return;
            pool.Draw(at,Horizontal,Vector2.one*(c.radius*2.22f),new Vector4(5,age/.32f,0,1.5f),
                new Color(.98f,.63f,.92f,.57f),fixedOrder:-38);
        }

        // The pink field moves with the operator. A pulse uses its own event
        // position and expires independently, including the final damage tick.
        void Glow105(Channel102 f,Unit owner,float now)
        {
            if(owner?.hero!="gdglow" || !owner.alive || owner.kind!="hero" || owner.team!=f.team)return;
            var at=Ground(new Vector2(owner.x,owner.z));
            float elapsed=now-snapshot.time;
            if(inkSolo124){Current257(f,owner,at,now,elapsed);return;}
            if(f.qLeft>elapsed && OnScreen(at,3))
            {
                var tint=new Color(1,.62f,.9f,.81f);
                pool.Draw(at,Horizontal,Vector2.one*5.75f,new Vector4(8,.27f,0,now*4.8f),tint,fixedOrder:-36);
            }
            float radius=f.width;
            if(!(f.eLeft>elapsed && radius>0 && radius<=48) || !OnScreen(at,radius))return;
            var clip=library.Lookup("gdglow",1)?.cast;
            var texture=SkillLibrary.Resolve(clip);
            if(texture)
            {
                // In this baking, the front loop lives in cells 8-15 only.
                float phase=(8.1f+6.95f*Mathf.PingPong(now*2,1))/16f;
                DrawClip(clip,texture,clip.duration*phase,at,Vector2.right,false,.79f);
            }
            var ink=f.team==team?new Color(.94f,.51f,.91f,.66f):new Color(1,.36f,.42f,.67f);
            pool.Draw(at,Horizontal,Vector2.one*(radius*2.27f),
                new Vector4(5,.32f,0,now*5),ink,fixedOrder:-40);
        }
    }
}
#endif
