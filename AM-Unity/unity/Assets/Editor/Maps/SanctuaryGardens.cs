using System.IO;
using AshLan;
using UnityEngine;
using Random = System.Random;

// The painted masks are the source of truth for the brush and the two streams.
// Meshes are batched by district, not by blade or flower. Only baked assets ship.
public static partial class SanctuaryGardens
{
    static readonly Color Shade = new Color32(46,77,63,255);
    static readonly Color Laurel = new Color32(108,140,73,255);
    static readonly Color Sage = new Color32(175,186,111,255);
    static readonly Color Myrtle = new Color32(70,119,94,255);
    static readonly Color Honey = new Color32(243,191,89,255);
    static readonly Color Pine = new Color32(14,58,49,255);
    static readonly Color Milk = new Color32(255,245,216,255);

    static Vector3 Up(float h) => Vector3.up*h;
    static Vector3 Radial(float a,float r) => new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
    static float Range(Random r,float lo=0,float hi=1) => Mathf.Lerp(lo,hi,(float)r.NextDouble());

    // Unity's first pixel in a decoded mask is the south-west corner.
    internal sealed class Mask
    {
        readonly int width,height;
        readonly Color32[] data;
        readonly bool alpha;
        internal Mask(Color32[] pixels,int size,bool alpha=false)
        {
            width=height=size;
            data=pixels;
            this.alpha=alpha;
        }
        public Mask(string path)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try
            {
                if(!texture.LoadImage(File.ReadAllBytes(path))) throw new InvalidDataException(path);
                width=texture.width;
                height=texture.height;
                data=texture.GetPixels32();
            }
            finally {Object.DestroyImmediate(texture);}
        }
        public float At(float u,float v)
        {
            int i=Mathf.Clamp(Mathf.RoundToInt(u*(width-1)),0,width-1);
            int j=Mathf.Clamp(Mathf.RoundToInt(v*(height-1)),0,height-1);
            var pixel=data[i+width*j];
            return (alpha?pixel.a:pixel.r)/255f;
        }
    }

    static void Blossom(CityPropMesh m,Vector3 p,float size,Color tint)
    {
        for(int n=0;n<5;n++)
        {
            float a=n*Mathf.PI*.4f;
            var edge=p+Radial(a,size*.77f)+Up(.32f*size);
            var side=Radial(a+Mathf.PI*.5f,size*.48f);
            m.Quad(p,edge+side,p+Radial(a,size)+Up(size*.6f),edge-side,Color.Lerp(tint,Milk,n*.08f));
        }
        m.Tri(p+Radial(0,size*.41f)+Up(size*.14f),p+Radial(2.1f,size*.41f)+Up(size*.16f),
            p+Radial(4.2f,size*.41f)+Up(size*.15f),Honey);
    }

    internal static void Rosette(CityPropMesh m,Random rng,Vector3 p,float size,bool brush)
    {
        int count=brush?8:11;
        float angle=Range(rng,0,6);
        for(int i=0;i<count;i++)
        {
            float a=angle+i*2.4f;
            var foot=p+Radial(a,size*.12f)-Up(.045f);
            var bend=foot+Radial(a,size*Range(rng,.22f,.48f))+Up((brush?.65f:.37f)*size);
            var tip=bend+Radial(a+.23f,size*.46f)+Up((brush?Range(rng,.16f,.76f):Range(rng,-.15f,.33f))*size);
            var side=Radial(a+Mathf.PI*.5f,size*(brush?.14f:.23f));
            Color top=Color.Lerp(brush?Myrtle:Laurel,Sage,Range(rng,0,.85f));
            m.Tri(foot,bend+side,bend-side,Color.Lerp(Shade,top,.38f));
            m.Tri(bend-side,bend+side,tip,top);
        }
    }

    // Two irregular rings give the shrubs a broken outline and the stone
    // an angled, weathered top. No colliders, transparent quads or extra draws.
    internal static void Clump(CityPropMesh m,Random rng,Vector3 p,float r,bool rock,bool flowers=false)
    {
        float phase=Range(rng,0,6);
        float h=r*Range(rng,rock?.42f:.69f,rock?1.12f:1.22f);
        var light=rock?Color.Lerp(new Color32(158,148,121,255),Milk,Range(rng,.16f,.64f)):
            Color.Lerp(new Color32(65,112,42,255),new Color32(151,176,52,255),Range(rng));
        var dark=rock?new Color32(102,102,88,255):new Color32(28,71,37,255);
        var lean=Radial(phase+.6f,.22f*r);
        var apex=p+lean+Up(h);
        int n=rock?5:7;
        Vector3 Edge(int i,bool top)
        {
            float a=phase+(i%n)*Mathf.PI*2/n;
            float wobble=.93f+.13f*Mathf.Sin(3*a);
            if(!top)return p+Radial(a,r*wobble)-Up(.18f);
            float fraction=rock?.79f:.72f;
            return p+lean+Radial(a+.13f,r*wobble*fraction)+Up(h*(fraction+.13f*Mathf.Cos(2*a)));
        }
        for(int i=0;i<n;i++)
        {
            var u=Edge(i,true);var v=Edge(i+1,true);
            m.Quad(Edge(i,false),Edge(i+1,false),v,u,Color.Lerp(dark,light,Range(rng,.12f,.56f)));
            m.Tri(u,v,apex,Color.Lerp(light,Milk,Range(rng,0,.14f)));
            if(rock || !flowers || i%2!=0) continue;
            var flower=Vector3.Lerp(u,apex,.33f)+Up(.07f);
            var x=Radial(phase+i,.22f*r);
            var y=Vector3.Cross(x,Vector3.up);
            var crown=flower+Up(.13f*r);
            m.Tri(flower+x,flower+y,crown,Milk);
            m.Tri(flower+y,flower-x,crown,Color.white);
            m.Tri(flower-x,flower-y,crown,i==2?Honey:Milk);
            m.Tri(flower-y,flower+x,crown,Color.white);
        }
    }

    internal static void Cypress(CityPropMesh m,Random rng,Vector3 p,float h)
    {
        // Stagger the spine and light the tips of alternate sprays. A leaning,
        // tapered crown stays readable even in the orthographic overview.
        float phase=Range(rng,0,6.28f);
        float r=Mathf.Min(1.35f,h*.20f);
        var lean=Radial(phase+.8f,r*.47f);
        var tip=p+lean+Up(h);
        Vector3 Twig(int i,float rise,float radius)
        {
            float a=phase+(i%7)*2*Mathf.PI/7;
            return p+rise*lean+Radial(a+.16f*rise,r*radius*(1+.14f*Mathf.Sin(3*a)))+
                   Up(h*(rise+.04f*Mathf.Sin(2*a+rise))-.07f);
        }
        for(int i=0;i<7;i++)
        {
            var a=Twig(i,.25f,1); var b=Twig(i+1,.25f,1);
            var c=Twig(i,.66f,.61f); var d=Twig(i+1,.66f,.61f);
            var green=Color.Lerp(Pine,new Color32(68,122,51,255),Range(rng,.15f,.79f));
            m.Quad(Twig(i,0,.47f),Twig(i+1,0,.47f),b,a,Pine);
            m.Quad(a,b,d,c,green);
            m.Tri(c,d,tip,Color.Lerp(green,Laurel,Range(rng,.10f,.42f)));
            if(i%2==0)
                m.Tri(a,Vector3.Lerp(a,b,.68f),Twig(i,.56f,.97f),Color.Lerp(green,Laurel,.23f));
        }
    }

    static void Lily(CityPropMesh m,Random r,Vector3 p,float size,bool flowering)
    {
        var green=Color.Lerp(new Color32(48,112,86,255),new Color32(145,166,83,255),Range(r));
        float a=Range(r,0,6);
        for(int i=0;i<8;i++)
        {
            var u=p+Radial(a+i*.73f,size)+Up(.026f);
            var v=p+Radial(a+(i+1)*.73f,size)+Up(.026f);
            m.Tri(p,v,u,Color.Lerp(green,Milk,i*.013f));
        }
        if(flowering)Blossom(m,p+Up(.055f),size*.65f,Milk);
    }

    static CityPropMesh[] Clusters() => new[] {new CityPropMesh(false),new CityPropMesh(false),
                                              new CityPropMesh(false),new CityPropMesh(false)};
    static CityPropMesh Patch(CityPropMesh[] array,Vector3 p) => array[(p.x>0?1:0)+(p.z>0?2:0)];

    // A staggered border on the seaward side of the two outer lanes.
    // Mirror the planted islands across the map, keeping a long open gap
    // beside each gate. Only the low flowering edge faces the road.
    internal static void OuterGardens(ArenaRelief relief,CityPropMesh[] plots,Mask ridge)
    {
        var art=relief.GetComponentInParent<ArenaArt>(true);
        var towers=new System.Collections.Generic.List<Vector2>();
        foreach(Transform t in art.structures)
        {
            var p=relief.transform.InverseTransformPoint(t.position);
            towers.Add(new Vector2(p.x,p.z));
        }
        bool Open(Vector2 p)
        {
            foreach(var tower in towers)if((p-tower).sqrMagnitude<9.3f*9.3f)return false;
            // The two outer corners now have routes behind the lane.
            // Root all border planting on the solid side of the boundary.
            return ridge.At(.5f+.5f*p.x/relief.halfX,.5f+.5f*p.y/relief.halfZ)>.95f;
        }
        foreach(int sign in new[]{-1,1})
        foreach(bool north in new[]{false,true})
        {
            var rng=new Random(north?817:1033);
            Vector2 Site(float along,float across) =>
                sign*(north?new Vector2(-along,across):new Vector2(-across,along));
            Vector3 Ground(Vector2 p) => new Vector3(p.x,relief.Height(p.x,p.y),p.y);
            void Island(float u,float depth,bool spires)
            {
                var center=Site(u,depth);
                if(!Open(center))return;
                var plot=Patch(plots,Ground(center));
                if(spires)
                {
                    float height=Range(rng,5.3f,7.6f);
                    for(int k=-1;k<=1;k++)
                    {
                        var p=Site(u+1.94f*k,depth+Range(rng,-.27f,.53f));
                        if(Open(p))Cypress(plot,rng,Ground(p),k==0?height:height*Range(rng,.56f,.83f));
                    }
                }
                for(int i=-4;i<=4;i++)
                {
                    float along=u+i*1.26f+Range(rng,-.46f,.46f);
                    float across=depth-Range(rng,.48f,2.82f);
                    var p=Site(along,across);
                    if(!Open(p))continue;
                    float size=Range(rng,.88f,1.9f)*(1-.07f*Mathf.Abs(i));
                    Clump(plot,rng,Ground(p),size,rng.Next(5)==0,true);
                }
            }
            for(int i=0;i<10;i++)
            {
                float u=-49+i*15.5f+Range(rng,-2.3f,2.3f);
                Island(u,136.20f,i%3!=1);
            }
            // Low planting under the lantern courts preserves visibility
            // through the passage when looking north from the follow camera.
            Island(106,136.4f,false);
            Island(120,135.7f,false);
            Island(129,130.2f,false);
        }
    }

    internal static void Bake(ArenaRelief relief,string folder,Material material,string masks,Mask brush,
                              (Vector2 center,float radius) dragon)
    {
        var water=new Mask(Path.Combine(masks,"channel.png"));
        var path=new Mask(Path.Combine(masks,"lane.png"));
        var bank=new[]{new CityPropMesh(false),new CityPropMesh(false)};
        var orchards=Clusters();
        var reeds=Clusters();
        var r=new Random(185);
        Vector3 Ground(float x,float z) => new Vector3(x,relief.Height(x,z),z);
        float Sample(Mask mask,Vector3 pos) => mask.At(.5f+.5f*pos.x/relief.halfX,.5f+.5f*pos.z/relief.halfZ);
        bool OnSill(Vector3 pos)
        {
            var p=new Vector2(pos.x,pos.z);
            float r=dragon.radius+.8f;
            return Mathf.Min((p-dragon.center).sqrMagnitude,(p+dragon.center).sqrMagnitude)<r*r;
        }
        int grass=0,stones=0;
        for(float x=-relief.halfX;x<relief.halfX;x+=.86f)
        for(float z=-relief.halfZ;z<relief.halfZ;z+=.86f)
        {
            var p=Ground(x+Range(r,-.34f,.34f),z+Range(r,-.34f,.34f));
            if(Sample(path,p)>.1f || OnSill(p))continue;
            if(Sample(brush,p)>.60f)
            {
                // Use taller reeds where the continuous beds cross the water.
                bool river=Sample(water,p)>.50f;
                var patch=Patch(reeds,p);
                Rosette(patch,r,p,river?Range(r,.94f,1.48f):Range(r,.70f,1.19f),true);
                if(Range(r)<.08f)Blossom(patch,p+Up(.72f),.19f,Milk);
                grass++;
                continue;
            }
            float wet=Sample(water,p);
            if(wet<.03f || wet>.95f || Sample(brush,p)>.07f)continue;
            var side=bank[z>0?0:1];
            if(wet<.66f)
            {
                // Broken shelves of pale stone alternate with grassy shallows.
                // Keep the ford and every game brush free of bank silhouettes.
                float shelf=Mathf.PerlinNoise(12+p.x*.135f,18+p.z*.125f);
                if(Range(r)<.23f+shelf*.47f)
                {
                    float size=Range(r,.28f,.68f)+Mathf.Max(0,shelf-.39f)*2.5f;
                    Clump(side,r,p,size,true);
                    stones++;
                    var q=p+Radial(Range(r,0,6.28f),size*.97f);
                    if(Sample(water,q)<.35f && Sample(path,q)<.05f && Sample(brush,q)<.06f && !OnSill(q))
                    {
                        var root=Ground(q.x,q.z);
                        Clump(side,r,root,Range(r,.41f,.95f),shelf>.61f,true);
                        Rosette(side,r,root,Range(r,.61f,1.34f),false);
                    }
                }
            }
            else if(Range(r)<.075f)
            {
                for(int k=0;k<5;k++)
                {
                    var q=p+Radial(Range(r,0,6.28f),Range(r,.7f,2.7f));
                    if(Sample(water,q)<.97f || Sample(brush,q)>.1f || Sample(path,q)>.1f || OnSill(q))continue;
                    Lily(side,r,Ground(q.x,q.z)+Up(.053f+.01f*k),Range(r,.25f,.65f),k==1);
                }
            }
        }
        foreach(Transform tree in relief.transform.Find("Olives"))
        {
            var center=tree.localPosition;
            var patch=Patch(orchards,center);
            // Uneven fans of lower leaves, white blossoms and limestone
            // break up the circular silhouettes at the foot of the olives.
            float start=Range(r,0,6);
            for(int i=0;i<7;i++)
            {
                float angle=start+i*.53f;
                var pos=center+Radial(angle,Range(r,1.53f,3.09f));
                if(Sample(brush,pos)>.1f || Sample(path,pos)>.1f || OnSill(pos))continue;
                var foot=Ground(pos.x,pos.z);
                float size=Range(r,.73f,1.48f);
                Clump(patch,r,foot,size,i==3,i%3!=1);
                if(i%3==1)Rosette(patch,r,foot+Up(.14f),size*1.25f,false);
            }
        }
        void Save(string name,CityPropMesh[] geometry)
        {
            var group=SanctuaryDistricts.Group(relief.transform,name);
            for(int i=0;i<geometry.Length;i++)
            {
                string id=name+"-"+i;
                var obj=SanctuaryDistricts.Group(group,id);
                SanctuaryDistricts.Write(obj.gameObject,geometry[i],folder+"/"+id+".asset",material);
            }
        }
        OuterGardens(relief,orchards,new Mask(Path.Combine(masks,"ridge.png")));
        Save("Brush",reeds);
        Save("Orchards",orchards);
        Save("Riverbanks",bank);
        Debug.Log("SANCTUARY_GARDEN brush="+grass+" stones="+stones);
    }
}
