using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshLan
{
    // One immutable batch per field. The shader reconstructs each moving particle
    // from the presentation clock, so a seek needs no simulation or warm-up.
    internal sealed class ArenaAtmosphere : IDisposable
    {
        static readonly int Clock=Shader.PropertyToID("_MapTime");
        readonly Material particles,ground;
        readonly Mesh mesh;
        float lastTime=float.NaN;

        internal static ArenaAtmosphere Create(Transform scene,MapData map,ArenaArt art,ArenaRelief relief,Texture2D fog)
        {
            bool deck=map.id=="prts-duel149h";
            bool garden=map.id=="sanctuary-forest-185" || map.id=="summoners-rift-14-1";
            if(!deck && (!garden || !relief || relief.tiles==null || relief.tiles.Length==0))return null;
            if((map.halfX<=0 || map.halfZ<=0) && map.half<=0)return null;
            var shader=Resources.Load<Shader>("ArenaAtmosphere");
            if(!shader || !shader.isSupported)return null;
            return new ArenaAtmosphere(scene,map,art,relief,fog,shader);
        }

        ArenaAtmosphere(Transform scene,MapData map,ArenaArt art,ArenaRelief relief,Texture2D fog,Shader shader)
        {
            float x=map.halfX>0?map.halfX:map.half,z=map.halfZ>0?map.halfZ:map.half;
            particles=new Material(shader){hideFlags=HideFlags.DontSave};
            particles.SetTexture("_Vision",fog);
            particles.SetVector("_MapUV",new Vector4(.5f/x,.5f/z,0,0));
            if(relief)
            {
                // Keep the tile property blocks (including team fog) and don't
                // write the clock into a shared asset or another spectator view.
                var surface=relief.tiles[0].GetComponent<MeshRenderer>().sharedMaterial;
                ground=new Material(surface){hideFlags=HideFlags.DontSave};
                ground.SetFloat("_SkyLight",map.id=="summoners-rift-14-1"?2:1);
                foreach(var tile in relief.tiles)
                    tile.GetComponent<MeshRenderer>().sharedMaterial=ground;
            }
            else
            {
                var runway=Resources.Load<Shader>("RunwayLights");
                if(runway && runway.isSupported)
                {
                    ground=new Material(runway){hideFlags=HideFlags.DontSave};
                    art.ground.sharedMaterial=ground;
                }
            }

            mesh=new Scatter(relief).Build(map,x,z);
            var layer=new GameObject("Map atmosphere");
            layer.transform.SetParent(scene,false);
            layer.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=particles;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.sortingOrder=-28000; // After the flat floor, before targeting, units and skills.
        }

        internal void SetDeckBounds(float side,float along)
        {
            var uv=particles.GetVector("_MapUV");
            uv.z=side;
            uv.w=along;
            particles.SetVector("_MapUV",uv);
        }

        internal void SetTime(float seconds)
        {
            if(seconds==lastTime)return;
            lastTime=seconds;
            particles.SetFloat(Clock,seconds);
            if(ground)ground.SetFloat(Clock,seconds);
        }

        public void Dispose()
        {
            Battlefield.DestroyOwned(mesh);
            Battlefield.DestroyOwned(particles);
            Battlefield.DestroyOwned(ground);
        }

        // Matches the shape numbers in ArenaAtmosphere.shader.
        enum Shape { Halo, Mote, Shard, Petal, Ripple, Glint, Shaft, Pool }

        sealed class Scatter
        {
            const int MaxQuads=2048;
            const float Diagonal=.70710678f;
            static readonly Color Blue=new Color(.14f,.76f,1),Red=new Color(1,.31f,.13f),
                Gold=new Color(1,.66f,.19f),Mint=new Color(.42f,1,.78f),Ice=new Color(.57f,.93f,1);
            readonly System.Random random=new System.Random(9654);
            readonly ArenaRelief relief;
            readonly List<Vector3> centers;
            readonly List<Vector4> corners,animation;
            readonly List<Color32> colors;
            readonly List<int> indices;

            internal Scatter(ArenaRelief relief)
            {
                this.relief=relief;
                int quads=relief?MaxQuads:400;
                centers=new List<Vector3>(quads*4);
                corners=new List<Vector4>(quads*4);
                animation=new List<Vector4>(quads*4);
                colors=new List<Color32>(quads*4);
                indices=new List<int>(quads*6);
            }
            float R(float lo=0,float hi=1)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
            Vector3 At(float x,float z)=>new Vector3(x,relief?relief.Height(x,z):0,z);
            static Vector3 Along(float s,float t)=>new Vector3((s-t)*Diagonal,0,(s+t)*Diagonal);

            void Add(Shape shape,Vector3 point,Color tint,float power,float w,float h,float travel=0)
            {
                if(centers.Count>=MaxQuads*4)return;
                int first=centers.Count;
                var motion=new Vector4((int)shape,R(),R(.75f,1.27f),travel);
                tint.a=power;
                for(int i=0;i<4;i++)
                {
                    centers.Add(point);
                    corners.Add(new Vector4(i==0 || i==3?-1:1,i<2?-1:1,w,h));
                    animation.Add(motion);
                    colors.Add(tint);
                }
                indices.Add(first);indices.Add(first+1);indices.Add(first+2);
                indices.Add(first);indices.Add(first+2);indices.Add(first+3);
            }

            void Motes(Vector3 center,Color color,int count,float width,float rise,bool shards=false)
            {
                for(int i=0;i<count;i++)
                {
                    float angle=R(0,Mathf.PI*2),r=Mathf.Sqrt(R())*width;
                    var p=center+new Vector3(Mathf.Cos(angle)*r,R(.1f,.72f),Mathf.Sin(angle)*r);
                    float size=R(.32f,.87f);
                    Add(shards?Shape.Shard:Shape.Mote,p,Color.Lerp(color,Color.white,R(0,.42f)),
                        R(.58f,1),size,shards?size*R(1.2f,2.9f):size,R(rise*.55f,rise));
                }
            }

            void Core(MapSite site,Color light)
            {
                if(site==null)return;
                var p=At(site.x,site.z);
                Add(Shape.Pool,p+Vector3.up*.36f,light,.33f,14,14);
                Add(Shape.Halo,p+Vector3.up*5.2f,light,.43f,9,8);
                Add(Shape.Shaft,p+Vector3.up*3,light,.53f,4.7f,18);
                Motes(p+Vector3.up*2,light,20,6.3f,16,true);
            }

            void Runway()
            {
                // Lamp sockets and the two square emitters on each launch platform.
                for(int side=-1;side<=1;side+=2)
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var color=side<0?Blue:Red;
                    var post=Along(110*side,19*sign);
                    Add(Shape.Shaft,post,color,.4f,1.18f,7);
                    Add(Shape.Halo,post+Vector3.up*.8f,color,.79f,4,2);
                    Motes(post,color,6,1.6f,7,true);
                    for(int s=7;s<=105;s+=14)
                    {
                        var lamp=Along(s*side,27.5f*sign);
                        Add(Shape.Halo,lamp+Vector3.up*.6f,color,.56f,3.8f,2.5f);
                        Motes(lamp,color,3,1.4f,4,true);
                    }
                    // Slotted vents in the four barriers flanking the centre.
                    var vent=Along(21.4f*side,19.8f*sign);
                    Add(Shape.Pool,vent,Gold,.38f,5,4);
                    Motes(vent,Gold,9,2.2f,6);
                }
                for(int i=0;i<125;i++)
                {
                    float s=R(-110,110);
                    Motes(Along(s,R(-25,25)),s<0?Ice:Gold,1,.45f,6);
                }
            }

            void Lanterns()
            {
                // ArcadeLighting bakes four corners per lamp. Use those exact
                // world anchors, including the widened mid lane and bridge lights.
                foreach(Transform kit in relief.transform)
                {
                    var glow=kit.Find("Lantern haze");
                    if(!glow)continue;
                    var source=glow.GetComponent<MeshFilter>()?.sharedMesh;
                    if(!source || !source.isReadable)continue;
                    var vertices=source.vertices;
                    for(int i=0;i+3<vertices.Length;i+=4)
                    {
                        var point=glow.TransformPoint((vertices[i]+vertices[i+2])*.5f);
                        Add(Shape.Halo,point,Gold,.46f,5.1f,3.6f);
                        Motes(point,Gold,7,.77f,4.8f);
                    }
                }
            }

            void Clerestory()
            {
                // Match the surviving windows in SanctuaryFortifications.CathedralWall.
                // The front-facing bays have different breaks at the two ends.
                for(int side=-1;side<=1;side+=2)
                {
                    var glass=side<0?Blue:Red;
                    for(int i=0;i<7;i++)
                    {
                        if(side<0?i==3:i==1 || i==5)continue;
                        float x=side*(103+8*i);
                        var pane=At(x,side*159.1f)+Vector3.up*(side<0?2.6f:3.58f);
                        Add(Shape.Halo,pane,glass,.58f,4.2f,3.4f);
                        Add(Shape.Pool,At(x,side*156.1f)+Vector3.up*.36f,glass,.27f,3.4f,6.5f);
                    }
                    var terrace=At(side*146,side*151);
                    Add(Shape.Shaft,terrace,Color.Lerp(glass,Color.white,.48f),.38f,7.6f,29,-11);
                    Motes(terrace,glass,16,9,9);
                }
            }

            // Place glints between paired intersections of the actual river banks.
            // The two tournament canals and the single sanctuary river differ.
            void Water(Point[] banks,MapData map)
            {
                if(banks==null || banks.Length<3)return;
                var edges=new float[banks.Length];
                for(float z=-relief.halfZ+2;z<relief.halfZ;z+=5.7f)
                {
                    int n=0;
                    for(int i=0,j=banks.Length-1;i<banks.Length;j=i++)
                    {
                        var a=banks[i];var b=banks[j];
                        if((a.z>z)!=(b.z>z))edges[n++]=a.x+(b.x-a.x)*(z-a.z)/(b.z-a.z);
                    }
                    Array.Sort(edges,0,n);
                    for(int k=1;k<n;k+=2)
                    for(float x=edges[k-1]+R(3.6f,9);x<edges[k]-3.6f;x+=R(4.6f,8.9f))
                    {
                        var p=At(x,z+R(-2.3f,2.3f))+Vector3.up*.14f;
                        if(Mathf.Abs(x-p.z)*Diagonal<(map.GrandSanctuary?12.5f:9))continue;
                        // The city polygons include the two dry objective islands.
                        bool island=false;
                        foreach(var site in map.objectives??Array.Empty<CampSite>())
                            if((x-site.x)*(x-site.x)+(p.z-site.z)*(p.z-site.z)<64)island=true;
                        if(island)continue;
                        if(R()<.2f)
                        {
                            float radius=R(1.58f,2.42f);
                            Add(Shape.Ripple,p,Ice,.31f,radius,radius*.89f);
                        }
                        else Add(Shape.Glint,p,Ice,R(.46f,.89f),R(.8f,2.22f),R(.33f,1.2f));
                    }
                }
            }

            void Gardens(MapData map,float x,float z)
            {
                bool city=map.id=="summoners-rift-14-1";
                if(map.WideMid)Lanterns();
                foreach(var river in map.surfaces28??Array.Empty<PathLine>())
                    if(river.kind=="river")Water(river.points,map);
                // Stagger patches of sunlight instead of filling the screen uniformly.
                for(float u=-x+10;u<x;u+=20)
                for(float v=-z+10;v<z;v+=20)
                {
                    var p=At(u+R(-8,8),v+R(-8,8));
                    if(R()<.24f)
                    {
                        Add(Shape.Shaft,p,Gold,city?.23f:.32f,R(4.8f,8.7f),R(20,32),-13);
                        Add(Shape.Pool,p+Vector3.up*.48f,Gold,city?.09f:.16f,11,8);
                        Motes(p,Gold,9,6,10);
                    }
                    for(int i=0;i<(city?3:1);i++)
                    {
                        float size=R(.29f,.59f);
                        var tint=city?(R()<.55f?new Color(.93f,.28f,.29f):Gold):new Color(1,.66f,.27f);
                        Add(Shape.Petal,p+new Vector3(R(-7,7),0,R(-7,7)),tint,.9f,size,size*.64f,R(5,10));
                    }
                }
            }

            internal Mesh Build(MapData map,float x,float z)
            {
                Core(map.allyBase,Blue);
                Core(map.enemyBase,Red);
                foreach(var bed in map.brushes??Array.Empty<Brush>())
                {
                    var p=At(bed.x,bed.z);
                    var color=relief?Mint:Ice;
                    Add(Shape.Halo,p+Vector3.up*1.4f,color,.21f,5.5f,3.5f);
                    Motes(p,color,10,Mathf.Clamp(bed.rx*.62f,2,6),4.3f);
                }
                if(relief)Gardens(map,x,z);
                else Runway();
                if(map.Tideworks)Clerestory();
                var result=new Mesh{name="Map atmosphere",hideFlags=HideFlags.DontSave};
                result.SetVertices(centers);
                result.SetColors(colors);
                result.SetUVs(0,corners);
                result.SetUVs(1,animation);
                result.SetTriangles(indices,0,false);
                // Billboards, drifting leaves and light shafts expand in the vertex shader.
                result.bounds=new Bounds(Vector3.up*12,new Vector3(2*x+60,64,2*z+60));
                result.UploadMeshData(true);
                return result;
            }
        }
    }
}
