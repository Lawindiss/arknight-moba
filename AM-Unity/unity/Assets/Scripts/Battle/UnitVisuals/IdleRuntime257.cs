#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace AshLan
{
    public sealed partial class Battlefield
    {
        // Pose samples from the authored tracks. No secondary clock,
        // image crossfade or change to the sprite used for interaction / shadows.
        internal bool offlinePresentation257;
        readonly Dictionary<string,IdleClip257> idles257=new Dictionary<string,IdleClip257>(24);
        readonly List<Vector3> positions257=new List<Vector3>(1900);
        readonly List<Vector2> uv257=new List<Vector2>(1900);
        readonly List<Color32> tint257=new List<Color32>(1900);
        readonly List<int> index257=new List<int>(5700);
        static readonly int TintKey257=Shader.PropertyToID("_Color");
        static int Short257(byte[] b,int i)=>b[i]|(b[i+1]<<8);
        sealed class IdleClip257
        {
            public byte[] bytes;
            public int[] poses,layout;
            public int frames;
            public float unit;
            public Texture2D tex;
            public Material material;
            public void Release(){if(tex!=null){DestroyOwned(material);DestroyOwned(tex);}}
            static void Require(bool valid){if(!valid)throw new InvalidDataException("idle pose data");}
            public void Read(string file,float duration,Material basis,IdleClip257 shared=null)
            {
                var info=new FileInfo(file);
                Require(info.Length>32&&info.Length<=16*1024*1024);
                using var reader=new BinaryReader(File.OpenRead(file));
                Require(reader.ReadInt32()==0x33425349);
                frames=reader.ReadInt32();int count=reader.ReadInt32();
                int png=reader.ReadInt32();float length=reader.ReadSingle();
                Require(frames>=24&&frames<=1200 && count>0&&count<=frames);
                bool action=shared!=null;
                int precision=reader.ReadInt32();
                Require(length>0&&length<=20&&Mathf.Abs(length-duration)<.002f);
                Require(action?(png==0&&precision==12000):(png>20&&png<info.Length-24&&precision==24000));
                unit=1f/precision;
                bytes=reader.ReadBytes((int)info.Length-24-png);
                poses=new int[frames];layout=new int[count];
                int offset=0;
                for(int i=0;i<count;++i)
                {
                    Require(offset<=bytes.Length-4);
                    layout[i]=offset;
                    int nv=Short257(bytes,offset),ni=Short257(bytes,offset+2);
                    Require(nv>=3&&nv<=4096&&ni>0&&ni<=16000&&ni%3==0);
                    int end=offset+4+nv*8+ni*2;
                    Require(end<=bytes.Length);
                    for(int j=end-ni*2;j<end;j+=2)Require(Short257(bytes,j)<nv);
                    offset=end;
                }
                for(int i=0;i<frames;++i)
                {
                    poses[i]=offset;
                    Require(offset<=bytes.Length-2);
                    int key=Short257(bytes,offset);Require(key<count);
                    offset+=2+Short257(bytes,layout[key])*4;
                }
                Require(offset==bytes.Length);
                if(action){material=shared.material;return;}
                var data=reader.ReadBytes(png);
                Require(data.Length==png&&data.Length>=24 && BitConverter.ToUInt32(data,0)==0x474e5089
                    && (data[16]|data[17]|data[20]|data[21])==0 && data[18]<9&&data[22]<9);
                tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
                Require(tex.LoadImage(data,true));
                tex.name="Idle/"+Path.GetFileNameWithoutExtension(file);
                tex.wrapMode=TextureWrapMode.Clamp;
                tex.filterMode=FilterMode.Trilinear;
                tex.mipMapBias=-.45f;
                material=new Material(basis){name=tex.name,mainTexture=tex};
            }
        }
        IdleClip257 LoadIdle257(string id,Sheet sheet)
        {
            if(sheet==null||sheet.clips==null||sheet.clips[0].name!="Idle"||string.IsNullOrEmpty(id)||id.Length>32)return null;
            if(idles257.TryGetValue(id,out var found))return found;
            foreach(char c in id)if(!(c>='a'&&c<='z'||c>='0'&&c<='9'))return null;
            var file=Path.Combine(Application.streamingAssetsPath,"Idle257",id+".bin");
            if(File.Exists(file))
            {
                var clip=new IdleClip257();
                try
                {
                    if(hexSummonMaterial==null)
                    {
                        var shader=Resources.Load<Shader>("Units/HexSummonSprite");
                        if(shader!=null&&shader.isSupported)hexSummonMaterial=new Material(shader);
                    }
                    if(hexSummonMaterial!=null)
                    {
                        clip.Read(file,sheet.sourceDurations[0],hexSummonMaterial);
                        found=clip;
                    }
                }
                catch(Exception ex)
                {
                    clip.Release();
                    Debug.LogWarning("Idle fallback "+id+": "+ex.Message);
                }
            }
            idles257.Add(id,found);
            if(found!=null)PreloadActions257(id,found);
            return found;
        }
        // Attached meshes share the owner's atlas and use the same pivot as Idle.
        void PreloadActions257(string id,IdleClip257 shared)
        {
            void Attach(string key,float seconds)
            {
                var file=Path.Combine(Application.streamingAssetsPath,"Idle257",key+".bin");
                if(!File.Exists(file))return;
                var track=new IdleClip257();
                try
                {
                    track.Read(file,seconds,null,shared);
                    idles257.Add(key,track);
                }
                catch(Exception ex){Debug.LogWarning("Action fallback "+key+": "+ex.Message);}
            }
            switch(id)
            {
                case "nearl2":
                    Attach("nearl2-s1-idle",1f);Attach("nearl2-s1-loop",1.5f);
                    Attach("nearl2-s1-move",1f);Attach("nearl2-s1-cast",1.5f);
                    Attach("nearl2-s1-sun",1.5f);break;
                case "typhon":
                    Attach("typhon-aa",2.4f);Attach("typhon-q",.666667f);
                    Attach("typhon-e",2.4f);Attach("typhon-r",4.8f);
                    Attach("typhon-aa-down",2.4f);Attach("typhon-e-down",2.4f);break;
                case "mudrock":
                    Attach("mudrock-aa",1.6f);Attach("mudrock-e",1.6f);
                    Attach("mudrock-begin",1.833333f);Attach("mudrock-sleep",1.5f);
                    Attach("mudrock-awake",1f);break;
                case "gdglow":
                    Attach("gdglow-aa",1.3f);Attach("gdglow-q",1.3f);
                    Attach("gdglow-e",1.3f);Attach("gdglow-r",4f);break;
            }
        }
        static string ActionKey257(Actor a)
        {
            int row=a.pose.row;
            if(a.unit.nearlLight258 && a.art=="nearl2")
            {
                if(row==0)return "nearl2-s1-idle";
                if(row==1)return "nearl2-s1-move";
                if(row==2||row==3)return "nearl2-s1-loop";
                if(row==4)return "nearl2-s1-sun";
                if(row==5)return "nearl2-s1-cast";
            }
            if(row<2||row>5)return null;
            switch(a.art)
            {
                case "typhon":
                    if(row==2)return a.motion.lowBasic257?"typhon-aa-down":"typhon-aa";
                    if(row==4)return a.motion.lowAim257?"typhon-e-down":"typhon-e";
                    return row==3?"typhon-q":"typhon-r";
                case "mudrock":return row==2?"mudrock-aa":row==4?"mudrock-e":row==5?a.motion.stance257:null;
                case "gdglow":return row==2?"gdglow-aa":row==3?"gdglow-q":row==4?"gdglow-e":"gdglow-r";
                default:return null;
            }
        }
        sealed class IdleBody257
        {
            public readonly IdleClip257 home;
            public IdleClip257 clip;
            float ratio=1;
            public readonly Mesh mesh;
            public readonly MeshRenderer draw;
            public readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
            public Color tint=Color.white;
            public int last=-1,shape=-1,order=int.MinValue;
            public bool carrying258;
            bool flip;
            public IdleBody257(Actor a,IdleClip257 asset)
            {
                home=clip=asset;
                var node=new GameObject("Idle motion"){layer=a.image.gameObject.layer};
                node.transform.SetParent(a.image.transform,false);
                mesh=new Mesh{name="Idle motion mesh"};mesh.MarkDynamic();
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                draw=node.AddComponent<MeshRenderer>();
                draw.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                draw.receiveShadows=false;
                draw.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
                draw.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
                draw.sortingLayerID=a.image.sortingLayerID;
                draw.sharedMaterial=asset.material;
                draw.enabled=false;
            }
            public void Switch(IdleClip257 asset,float scale)
            {
                if(clip!=asset){clip=asset;last=shape=-1;}
                if(scale==ratio)return;
                ratio=scale;
                draw.transform.localScale=new Vector3(flip?-ratio:ratio,ratio,ratio);
            }
            public void Face(bool left)
            {
                if(left==flip)return;
                flip=left;
                draw.transform.localScale=new Vector3(left?-ratio:ratio,ratio,ratio);
            }
            public void Release(){DestroyOwned(mesh);}
        }
        // A shared set of scratch buffers, also used when clipping changes topology.
        // Common case: just the packed positions change. UVs and indices stay resident.
        void SampleIdle257(IdleBody257 body,int frame,int next=-1,float mix=0,int[] group=null)
        {
            if(next<0 && body.last==frame)return;
            var clip=body.clip;var b=clip.bytes;
            int p=clip.poses[frame],shape=Short257(b,p),off=clip.layout[shape];
            int n=Short257(b,off),indices=Short257(b,off+2);p+=2;off+=4;
            var pos=positions257;
            pos.Clear();
            // An authored attachment swap must never interpolate unrelated vertices.
            int q=next<0?-1:clip.poses[next];
            if(q>=0 && group[Short257(b,q)]==group[shape])
            {
                q+=2;
                for(int i=0;i<n;++i,p+=4,q+=4)
                {
                    int x=unchecked((short)Short257(b,p)),y=unchecked((short)Short257(b,p+2));
                    float dx=unchecked((short)Short257(b,q))-x,dy=unchecked((short)Short257(b,q+2))-y;
                    pos.Add(new Vector3((x+dx*mix)*clip.unit,(y+dy*mix)*clip.unit,0));
                }
            }
            else
            {
                // Changed attachment or color. Stay within one source frame.
                for(int i=0;i<n;++i,p+=4)
                    pos.Add(new Vector3(unchecked((short)(b[p]|b[p+1]<<8))*clip.unit,unchecked((short)(b[p+2]|b[p+3]<<8))*clip.unit,0));
            }
            var mesh=body.mesh;
            if(shape==body.shape)mesh.SetVertices(pos,0,n,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            else if(group!=null && body.shape>=0 && group[shape]==group[body.shape])
            {
                mesh.SetVertices(pos,0,n,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
                tint257.Clear();
                for(int i=0;i<n;++i,off+=8)
                    tint257.Add(new Color32(b[off+4],b[off+5],b[off+6],b[off+7]));
                mesh.SetColors(tint257);
                body.shape=shape;
            }
            else
            {
                uv257.Clear();tint257.Clear();index257.Clear();
                for(int i=0;i<n;++i,off+=8)
                {
                    uv257.Add(new Vector2(Short257(b,off)/65535f,Short257(b,off+2)/65535f));
                    tint257.Add(new Color32(b[off+4],b[off+5],b[off+6],b[off+7]));
                }
                for(int i=0;i<indices;++i,off+=2)index257.Add(Short257(b,off));
                mesh.Clear();
                mesh.SetVertices(pos);mesh.SetUVs(0,uv257);mesh.SetColors(tint257);
                mesh.SetTriangles(index257,0,false);
                mesh.bounds=new Bounds(Vector3.zero,new Vector3(5.5f,5.5f,.2f));
                body.shape=shape;
            }
            body.last=frame;
        }
        void ShowIdle257(Actor a,int row,float phase,Color tint)
        {
            var body=a.idle257;
            string action=ActionKey257(a);
            if(!offlinePresentation257 || (action==null && (row!=0 || a.pose.row!=0)) || !a.unit.alive || a.unit.kind!="hero" ||
                !a.image.enabled || a.unit.hero!=a.art || a.unit.hexMirror206 || !a.root.activeSelf)
            {
                if(body!=null&&body.draw.enabled){body.draw.enabled=false;a.image.forceRenderingOff=false;}
                return;
            }
            if(body==null)
            {
                if(a.idleSkip257)return;
                var clip=LoadIdle257(a.art,a.sheet);
                if(clip==null){a.idleSkip257=true;return;}
                body=a.idle257=new IdleBody257(a,clip);
            }
            var selected=body.home;
            if(action!=null && !idles257.TryGetValue(action,out selected))
            {
                if(body.draw.enabled){body.draw.enabled=false;a.image.forceRenderingOff=false;}
                return;
            }
            // All samples are calibrated in the local space of the actor's Idle.
            // Preserve each author's body adjustment on Idle. Only undo the
            // relative extra span on attack rows, e.g. large swinging weapons.
            float reference=a.sheet.clips[0].scale;
            body.Switch(selected,action==null?1f:(reference>0?reference:1f)/a.drawnScale);
            int frame=Mathf.Clamp(Mathf.FloorToInt(phase*body.clip.frames),0,body.clip.frames-1);
            SampleIdle257(body,frame);
            bool carry=action=="nearl2-s1-move";
            int order=carry?a.sortOrder-1:a.sortOrder;
            if(body.order!=order)body.draw.sortingOrder=body.order=order;
            body.Face(a.image.flipX);
            if(!body.tint.Equals(tint))
            {
                body.tint=tint;body.properties.SetColor(TintKey257,tint);
                body.draw.SetPropertyBlock(body.properties);
            }
            if(!body.draw.enabled || body.carrying258!=carry)
            {
                // Move keeps its original sprite. The accompanying mesh is only a weapon.
                body.carrying258=carry;a.image.forceRenderingOff=!carry;body.draw.enabled=true;
            }
        }
        void DisposeIdle257()
        {
            foreach(var a in actors.Values)a.idle257?.Release();
            foreach(var clip in idles257.Values)clip?.Release();
            idles257.Clear();
        }
    }
}
#endif
