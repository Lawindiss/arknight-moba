#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;

namespace AshLan
{
    // One reader per match. The graphics thread never waits for disk or decompresses
    // a frame. Only the active roster is eligible. A missing file leaves the built-in
    // sheet in place. In-flight read results are plain bytes, never engine objects.
    internal sealed class Detail257D : IDisposable
    {
        readonly Dictionary<string,Texture2D> ready=new Dictionary<string,Texture2D>();
        readonly HashSet<string> seen=new HashSet<string>();
        readonly Queue<string> pending=new Queue<string>();
        Task<byte[]> reader;
        string key;
        int last=-1,limit;
        internal bool started;
        readonly string folder=FxAssets.PathFor("Facet257D","");
        public void Register(SkillLibrary lib,string hero,int level)
        {
            if(level<2 || string.IsNullOrEmpty(hero) || !seen.Add(hero) ||
               hero=="viviana" || hero=="duke234" || SkillPresentation.FourOperator(hero))return;
            if(limit==0)
            {
                int vram=SystemInfo.graphicsMemorySize;
                limit=Application.isMobilePlatform?8:(vram>0 && vram<3000)?10:level==2?20:32;
            }
            // Prioritize casts ahead of contacts; the original clip remains available.
            for(int h=0;h<2;h++)
            for(int slot=0;slot<4;slot++)
            {
                var style=lib.Lookup(hero,slot);
                var clip=h==0?style?.cast:style?.hit;
                if(clip!=null && DetailList257D.Has(clip.name))pending.Enqueue(clip.name);
            }
        }
        public bool Get(string name,out Texture2D t)=>ready.TryGetValue(name,out t);
        public void Tick()
        {
            if(last==Time.frameCount || limit==0)return;
            last=Time.frameCount;
            if(reader!=null)
            {
                if(!reader.IsCompleted)return;
                var bytes=reader.Status==TaskStatus.RanToCompletion?reader.Result:null;
                if(reader.IsFaulted)Debug.LogWarning("FX: "+reader.Exception.GetBaseException().Message);
                reader=null;
                if(bytes!=null)
                {
                    int n=bytes.Length==2048*1024*3?256:192;
                    Texture2D t=null;
                    try
                    {
                        t=new Texture2D(n*8,n*4,TextureFormat.RGB24,false,false)
                            {filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,name=key+"_detail"};
                        t.LoadRawTextureData(bytes);
                        t.Apply(false,true);
                        ready.Add(key,t);
                    }
                    catch(Exception ex)
                    {
                        if(t)Battlefield.DestroyOwned(t);
                        Debug.LogWarning("FX fallback "+key+": "+ex.Message);
                    }
                }
            }
            if(ready.Count>=limit || pending.Count==0)return;
            key=pending.Dequeue();
            var path=Path.Combine(folder,key+".bin");
            reader=Task.Run(()=>Read(path));
        }
        internal static byte[] Read(string path)
        {
            try
            {
                using(var f=FxAssets.Open(path))
                {
                    int n=f.ReadByte();
                    if(n!=3 && n!=4)return null;
                    var buffer=new byte[8*4*3*(64*n)*(64*n)];
                    using(var r=new DeflateStream(f,CompressionMode.Decompress))
                    {
                        for(int i=0;i<buffer.Length;)
                        {
                            int got=r.Read(buffer,i,buffer.Length-i);
                            if(got<=0)return null;
                            i+=got;
                        }
                        if(r.ReadByte()!=-1)return null;
                    }
                    return buffer;
                }
            }
            catch(IOException){return null;}
            catch(InvalidDataException){return null;}
            catch(UnauthorizedAccessException){return null;}
        }
        public void Dispose()
        {
            foreach(var image in ready.Values)if(image)Battlefield.DestroyOwned(image);
            ready.Clear();seen.Clear();pending.Clear();reader=null;limit=0;
        }
    }
    internal sealed partial class SkillPresentation
    {
        readonly Detail257D detail257=new Detail257D();
        // A packed source is sampled at the centre of its original exposure.
        // Soft transitions interpolate; a directional blade retains its sharp edge.
        static Vector4 Cell257(float progress,bool fast)
        {
            float phase=Mathf.Clamp(16*progress-.5f,0,15);
            float floor=Mathf.Floor(phase);
            float x=phase-floor;
            if(fast)x=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.78f,x));
            return new Vector4(-1,floor+x,4,4);
        }

        int Capacity257()
        {
            if(!inkSolo124)return MaxBursts;
            switch(FxQuality257D.Level){case 3:return 64;case 2:return 52;default:return MaxBursts;}
        }
        float Contact257(float opacity)
        {
            if(!inkSolo124 || opacity>=1)return opacity;
            int level=FxQuality257D.Level;
            float k=level==3?.38f:level==2?.25f:level==1?.08f:0;
            return Mathf.Lerp(opacity,1,k);
        }
    }
}
#endif
