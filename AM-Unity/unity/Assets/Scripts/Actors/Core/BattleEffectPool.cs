using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // Sample the same surface as click targeting. A flat disk floating at its
    // centre height shifts on sloping terrain under the angled camera.
    internal sealed class SkillBoundary : IDisposable
    {
        // At radius 18 a chord deviates from the circle by less than .01.
        const int Segments=96;
        readonly Vector3[] vertices=new Vector3[Segments*2];
        readonly Vector2[] uv=new Vector2[Segments*2];
        readonly Mesh mesh=new Mesh();
        readonly bool charge;
        Vector3 center;
        float radius,heading;

        public SkillBoundary(bool charge=false,bool aura=false,bool anchor=false,bool ring=false)
        {
            this.charge=charge;
            bool dashed=charge || anchor;
            mesh.name=anchor?"Skill return boundary":charge?"Skill charge boundary":aura?"Skill aura boundary":"Skill field boundary";
            if(charge || aura)mesh.MarkDynamic();
            // A potential impact uses 16 dashes, distinct from an active area.
            var triangles=new int[(dashed?Segments*4/6:Segments)*6];
            int t=0;
            for(int i=0;i<Segments;i++)
            {
                float a=i*(2*Mathf.PI/Segments);
                var offset=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                int j=i*2,k=(j+2)%vertices.Length;
                uv[j]=(Vector2.one+offset)*.5f;
                uv[j+1]=(Vector2.one+offset*(ring?.85f:charge?.90f:.95f))*.5f;
                if(dashed && i%6>=4)continue;
                triangles[t++]=j;triangles[t++]=k;triangles[t++]=j+1;
                triangles[t++]=j+1;triangles[t++]=k;triangles[t++]=k+1;
            }
            mesh.vertices=vertices;
            mesh.uv=uv;
            mesh.triangles=triangles;
        }

        internal void DrawRing(BattleEffectPool pool,Vector3 position,float r,float angle,Vector4 shape,
            Color color,Func<float,float,float> sample)
        {
            Fit(position,r,sample,angle);
            pool.Draw(position+Vector3.up*.24f,Quaternion.identity,Vector2.one,shape,color,mesh:mesh);
        }

        void Fit(Vector3 position,float r,Func<float,float,float> sample,float angle=0)
        {
            if(center.Equals(position) && radius==r && heading==angle)return;
            heading=angle;
            float cos=Mathf.Cos(angle),sin=Mathf.Sin(angle);
            center=position;
            radius=r;
            for(int i=0;i<vertices.Length;i++)
            {
                var d=(uv[i]*2-Vector2.one)*r;
                if(angle!=0)d=new Vector2(d.x*cos-d.y*sin,d.x*sin+d.y*cos);
                vertices[i]=new Vector3(d.x,sample(center.x+d.x,center.z+d.y)-center.y,d.y);
            }
            mesh.vertices=vertices;
            mesh.RecalculateBounds();
        }

        public void Draw(BattleEffectPool pool,Vector3 position,float r,Func<float,float,float> sample,string owner,string team,
            bool impact=false)
        {
            Fit(position,r,sample);
            Submit(pool,mesh,position,r,owner,team,charge,impact);
        }

        internal void DrawLeash(BattleEffectPool pool,Vector3 position,float r,Func<float,float,float> sample,Color color,float pulse)
        {
            Fit(position,r,sample);
            pool.Draw(position,Quaternion.identity,Vector2.one,new Vector4(17,r,pulse,0),color,
                mesh:mesh,fixedOrder:-18000);
        }

        internal static void Submit(BattleEffectPool pool,Mesh mesh,Vector3 position,float r,string owner,string team,
            bool charge=false,bool impact=false)
        {
            bool known=owner=="A" || owner=="E";
            bool enemy=known && owner!=team;
            var color=!known?Color.white:enemy?new Color(1,.37f,.31f):new Color(.22f,.91f,1);
            color.a=charge?.97f:.86f;
            float width=charge?.31f/r:enemy?.026f:.018f;
            // The small instant impact would otherwise shrink to a one-pixel
            // line behind the source particles. Grow inward from the same edge.
            if(impact)width=(enemy?.24f:.20f)/r;
            // Viviana particles use depth testing. Lift their outline just
            // enough to avoid flicker against the triangles underneath.
            if(charge)position.y+=.04f;
            pool.Draw(position,Quaternion.identity,Vector2.one,new Vector4(1,width,0,0),color,
                mesh:mesh,fixedOrder:impact?BattleEffectPool.ImpactOrder:0);
        }

        public void Dispose()=>Battlefield.DestroyOwned(mesh);
    }

    // Logos R is a moving 240-degree sector. Sample both straight sides too,
    // so a ridge in the terrain cannot displace the edge under the camera.
    internal sealed class SkillSector : IDisposable
    {
        const int Arc=96,Side=24,Pairs=Arc+1+2*(Side+1);
        readonly Vector2[] offsets=new Vector2[2*Pairs];
        readonly Vector3[] vertices=new Vector3[2*Pairs];
        readonly Mesh mesh=new Mesh { name="Skill sector boundary" };
        Vector3 center;
        float dir,arc,radius;

        internal SkillSector()
        {
            var uv=new Vector2[vertices.Length];
            var indices=new int[(Arc+2*Side)*6];
            int t=0;
            for(int i=0;i<Pairs;i++)
            {
                int j=i*2;
                // The same ring shader measures distance across each strip.
                uv[j]=new Vector2(1,.5f);
                uv[j+1]=new Vector2(.975f,.5f);
                if(i==Arc || i==Arc+1+Side || i==Pairs-1)continue;
                indices[t++]=j;indices[t++]=j+2;indices[t++]=j+1;
                indices[t++]=j+1;indices[t++]=j+2;indices[t++]=j+3;
            }
            mesh.MarkDynamic();
            mesh.vertices=vertices;
            mesh.uv=uv;
            mesh.triangles=indices;
        }

        void Orient(LogosField field)
        {
            dir=field.dir;
            arc=field.arc;
            radius=field.rad;
            float angle=arc*Mathf.Deg2Rad;
            for(int i=0;i<=Arc;i++)
            {
                float a=dir+angle*((float)i/Arc-.5f);
                var outer=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                offsets[i*2]=outer;
                offsets[i*2+1]=outer*.95f;
            }
            for(int side=0;side<2;side++)
            {
                var edge=offsets[side*2*Arc];
                var inward=new Vector2(-edge.y,edge.x)*(side==0?.05f:-.05f);
                for(int i=0;i<=Side;i++)
                {
                    int j=2*(Arc+1+side*(Side+1)+i);
                    offsets[j]=edge*((float)i/Side);
                    offsets[j+1]=offsets[j]+inward;
                }
            }
        }

        internal void Draw(BattleEffectPool pool,Vector3 position,LogosField field,Func<float,float,float> sample,string team)
        {
            bool changed=dir!=field.dir || radius!=field.rad || arc!=field.arc;
            if(changed)Orient(field);
            if(changed || !center.Equals(position))
            {
                center=position;
                for(int i=0;i<vertices.Length;i++)
                {
                    var d=offsets[i];
                    vertices[i]=new Vector3(d.x,sample(center.x+d.x,center.z+d.y)-center.y,d.y);
                }
                mesh.vertices=vertices;
                mesh.RecalculateBounds();
            }
            SkillBoundary.Submit(pool,mesh,position,radius,field.team,team);
        }

        public void Dispose()=>Battlefield.DestroyOwned(mesh);
    }

    internal sealed class BattleEffectPool : IDisposable
    {
        // Keep time-sensitive indicators above the depth-sorted sprites.
        // Battle HUD controls and health bars are drawn separately in OnGUI.
        internal const int ImpactOrder=8100,BadgeOrder=8200;
        // Slots belong to one battlefield. Reusing a slot for a different kind
        // of effect also replaces its texture, even when both use the same quad.
        sealed class EffectSlot
        {
            public MeshRenderer renderer;
            public MeshFilter filter;
            public Mesh mesh;
            public Transform transform;
            public Vector3 position;
            public Quaternion rotation;
            public Vector2 size;
            public int order;
            public Color color;
            public Vector4 shape,bladeFocus;
            public Texture2D texture;
            public bool initialized;
        }
        readonly List<EffectSlot> pool = new List<EffectSlot>();
        readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
        readonly Transform parent;
        Material material;
        Mesh quad;
        int used;
        static readonly int BladeFocus=Shader.PropertyToID("_BladeFocus");
        static readonly int MainTex = Shader.PropertyToID("_MainTex"), Shape = Shader.PropertyToID("_Shape"), Tint = Shader.PropertyToID("_Tint");
        readonly string label,shaderPath;
        readonly bool overlay;
        int previous;

        public BattleEffectPool(Transform parent,string label,bool overlay=false,string shaderPath=ShaderPath)
        {
            this.parent=parent;
            this.label=label;
            this.shaderPath=shaderPath;
            this.overlay=overlay;
        }
        public void Begin() { previous=used; used=0; }
        public void End() { for(int i=used;i<previous;i++) pool[i].renderer.enabled=false; }
        public void Reset()
        {
            // During player shutdown Unity may destroy the battlefield hierarchy
            // before LanClient.OnDestroy releases its presentation.
            while(used>0)
            {
                var renderer=pool[--used].renderer;
                if(renderer)renderer.enabled=false;
            }
            previous=0;
        }

        internal const string ShaderPath="VivianaFX/VivianaEffect";

        void Load()
        {
            if (material != null) return;
            material=new Material(Resources.Load<Shader>(shaderPath));
            // A full camera-facing particle can extend below the terrain plane.
            // The skill router has already discarded cues outside the team's vision.
            if(overlay)material.SetInt("_DepthTest",(int)UnityEngine.Rendering.CompareFunction.Always);
            quad=new Mesh { name="Skill effect quad" };
            quad.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
            quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            quad.triangles=new[]{0,2,1,0,3,2};
            quad.RecalculateBounds();
        }

#if UNITY_STANDALONE_WIN || UNITY_ANDROID
        // Reserve disabled slots only. Never count these as live cues.
        public void Reserve(int count)
        {
            while(pool.Count<count)AddSlot();
        }
#endif
        void AddSlot()
        {
            Load();
            var go=new GameObject(label);
            go.transform.SetParent(parent,false);
            var filter=go.AddComponent<MeshFilter>();
            filter.sharedMesh=quad;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.enabled=false;
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            pool.Add(new EffectSlot {renderer=renderer, filter=filter, mesh=quad, transform=go.transform});
        }

        public void Draw(Vector3 position,Quaternion rotation,float size,Vector4 shape,Color color,Texture2D texture=null)
            => Draw(position,rotation,new Vector2(size,size),shape,color,texture);

        public void Draw(Vector3 position,Quaternion rotation,Vector2 size,Vector4 shape,Color color,Texture2D texture=null,
            Mesh mesh=null,int fixedOrder=0,Vector4 bladeFocus=default)
        {
            if (used == pool.Count) AddSlot();
            var next=pool[used++];
            // A terrain boundary can occupy a slot used for a sprite last frame.
            mesh=mesh??quad;
            if(next.mesh!=mesh)next.filter.sharedMesh=next.mesh=mesh;
            bool first=!next.initialized;
            if(first || !position.Equals(next.position) || !rotation.Equals(next.rotation))
            {
                next.transform.SetPositionAndRotation(position,rotation);
                next.position=position; next.rotation=rotation;
            }
            if(first || size!=next.size)
            {
                next.transform.localScale=new Vector3(size.x,size.y,1);
                next.size=size;
            }
            int order=fixedOrder!=0?fixedOrder:5001-Mathf.RoundToInt(position.z*10);
            if(first || order!=next.order) next.renderer.sortingOrder=next.order=order;
            if(!next.renderer.enabled) next.renderer.enabled=true;
            if(!first && next.shape.Equals(shape) && next.color.Equals(color) && next.texture==texture && next.bladeFocus.Equals(bladeFocus))return;
            next.shape=shape;next.color=color;next.texture=texture;next.initialized=true;
            props.Clear();
            next.bladeFocus=bladeFocus;
            if(bladeFocus.w>0)props.SetVector(BladeFocus,bladeFocus);
            props.SetVector(Shape,shape); props.SetColor(Tint,color);
            if (texture!=null) props.SetTexture(MainTex,texture);
            next.renderer.SetPropertyBlock(props);
        }

        public void Dispose()
        {
            Reset();
            Battlefield.DestroyOwned(quad);
            Battlefield.DestroyOwned(material);
        }
    }
}
