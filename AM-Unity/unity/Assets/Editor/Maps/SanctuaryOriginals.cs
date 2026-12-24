using System;
using System.IO;
using UnityEngine;

// Import the project's original mobile sentinel and full-detail core at bake
// time. The atlas is sampled here, so a live structure still uses one mesh,
// one palette material and the battlefield's fog and targeting passes.
public sealed partial class SundialAuthoring
{
    [Serializable] sealed class RelicNode
    {
        public string name,parent;
        public float[] translation,rotation,scale;
    }

    [Serializable] sealed class RelicPart
    {
        public string node,name;
        public float[] positions,normals,uvs,colors;
        public int[] indices;
    }

    [Serializable] sealed class DetailLevel { public RelicPart[] geometries; }
    [Serializable] sealed class DetailLevels { public DetailLevel high,low; }
    [Serializable] sealed class RelicSource { public RelicNode[] nodes; public DetailLevels lods; }

    sealed class Originals : IDisposable
    {
        readonly RelicSource knight,heart;
        readonly Texture2D atlas;
        static string Source(string asset)=>Path.GetFullPath("../art-source/"+asset);
        static RelicSource Read(string name)=>JsonUtility.FromJson<RelicSource>(
            File.ReadAllText(Source(name+"/"+name+".json")));

        public Originals()
        {
            knight=Read("sentinel-tower");
            heart=Read("sanctum-core");
            var bytes=File.ReadAllBytes(Source("sentinel-tower/sentinel-basecolor-1024.png"));
            atlas=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            if(!atlas.LoadImage(bytes)){Dispose();throw new InvalidDataException("Missing sentinel atlas");}
        }

        public void Dispose()=>UnityEngine.Object.DestroyImmediate(atlas);

        static Vector3 V(float[] a,int i=0)=>new Vector3(a[i],a[i+1],a[i+2]);

        static Matrix4x4 Pose(RelicSource model,string name)
        {
            var pose=Matrix4x4.identity;
            for(int i=0;name!=null && name.Length!=0;i++){
                if(i>=model.nodes.Length)throw new InvalidDataException("Cyclic sentinel skeleton");
                var node=Array.Find(model.nodes,n=>n.name==name);
                if(node==null)throw new InvalidDataException("Unknown sentinel node "+name);
                var q=node.rotation;
                pose=Matrix4x4.TRS(V(node.translation),new Quaternion(q[0],q[1],q[2],q[3]),V(node.scale))*pose;
                name=node.parent;
            }
            return pose;
        }

        Color Pigment(RelicPart g,int i,bool west,bool core,Color light)
        {
            Color Mark(Color color,float channel){color.a=channel;return color;}
            if(!core){
                if(g.name.EndsWith("/1",StringComparison.Ordinal) || g.node=="Energy_Core")
                    return Mark(light,.5f);
                var tex=atlas.GetPixelBilinear(g.uvs[i*2],1-g.uvs[i*2+1]);
                if(tex.r>tex.g*1.48f && tex.r>tex.b*1.31f && tex.r>.12f)
                    tex=Color.Lerp(west?C(0x072d69):C(0x6d101a),west?C(0x19caff):C(0xff4734),Mathf.Clamp01(tex.r*1.32f));
                else if(g.node=="Ceremonial_Carbine"){
                    // Enamel on the barrel shrouds. Keep the bores and feed belts dark.
                    var enamel=west?C(0x178ee1):C(0xd42a20);
                    tex=Color.Lerp(tex,enamel*tex.maxColorComponent,Mathf.SmoothStep(0,.86f,
                        Mathf.InverseLerp(.29f,.71f,tex.b)));
                }
                return Mark(tex,.25f);
            }
            float value=g.colors[i*3];
            var material=g.name.Substring(g.name.IndexOf(':')+1);
            switch(material){
                case "ivoryStone":return Mark(C(0xe4dfcf)*value,0);
                case "graphite":return Mark(C(0x364151)*value,.25f);
                case "gold":return Mark(Gilt*value,.25f);
                case "whiteArmor":return Mark(C(0xf1f2ed)*value,.25f);
                case "energy":return Mark(light*value,.5f);
                case "crystal":
                    var height=Mathf.InverseLerp(-3.55f,4.42f,g.positions[i*3+1]);
                    var baseColor=west?C(0x082989):C(0x8b0623);
                    var tint=Color.Lerp(baseColor,light,(value-.52f)*1.72f+height*.74f-.34f);
                    tint=Color.Lerp(tint,west?C(0xddffff):C(0xffdf9c),Mathf.SmoothStep(0,.92f,
                        Mathf.InverseLerp(.76f,1f,height)));
                    return Mark(tint,.75f);
                default:throw new InvalidDataException(material);
            }
        }

        public void Add(CityPropMesh target,bool west,bool core,Color light)
        {
            var source=core?heart:knight;
            var level=core?source.lods.high:source.lods.low;
            foreach(var g in level.geometries){
                if(g.node=="Attack_Flash")continue;
                bool fixedPart=core || g.node=="Sanctum_Pedestal";
                var rotation=fixedPart?Quaternion.identity:Quaternion.Euler(0,west?45:225,0);
                var scale=core?1f:1.54f;
                var matrix=Matrix4x4.TRS(Up*(core?.21f:.34f),rotation,new Vector3(-scale,scale,scale))*Pose(source,g.node);
                if(g.name=="Sanctum_Halo/1"){
                    target.Illuminated=true;
                    target.Ring(matrix.MultiplyPoint3x4(Up*.058f),Up,.93f,.089f,light);
                    target.Illuminated=false;
                }
                if(g.node=="crys")matrix*=Matrix4x4.Scale(new Vector3(1,1.13f,1));
                var count=g.positions.Length/3;
                var normalMatrix=matrix.inverse.transpose;
                var points=new Vector3[count];
                var normals=new Vector3[count];
                var colors=new Color32[count];
                for(int i=0;i<count;i++){
                    points[i]=matrix.MultiplyPoint3x4(V(g.positions,i*3));
                    normals[i]=normalMatrix.MultiplyVector(V(g.normals,i*3)).normalized;
                    colors[i]=Pigment(g,i,west,core,light);
                }
                target.AddMirrored(points,normals,colors,g.indices);
            }
        }
    }
}
