#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static AshLan.Ink124;
using Cue=AshLan.SkillEventRouter.Cue;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Each roster gets a shared material library, then one private texture bank per kit.
        // Only decompress on the worker. No Unity object escapes the render thread.
        sealed class Bank4
        {
            internal readonly string key;
            internal float at=float.PositiveInfinity;
            internal bool ready;
            internal Bank4(string name){key=name;}
        }
        readonly Dictionary<string,Bank4> banks4=new Dictionary<string,Bank4>(16,StringComparer.Ordinal);
        readonly Texture2D[] tex4=new Texture2D[416];
        readonly Queue<Bank4> queue4=new Queue<Bank4>(16);
        ResourceRequest fetch257E;
        Task<byte[]> pending4;
        Bank4 unpack4;
        int offset4,count4;
        float time4=float.NegativeInfinity;
        static bool Study4(string k)
        {
            switch(k){
                case "ascln":case "mudrock":case "typhon":case "jian":case "dusk":case "gdglow":
                case "dionysus":case "wang":case "chen":case "nearl2":case "bagpipe":case "ceobe":
                case "schwarz":case "swire2":return true;
                default:return false;
            }
        }
        void Ask4(string hero)
        {
            if(!Study4(hero)||banks4.ContainsKey(hero))return;
            if(banks4.Count==0){
                var hub=new Bank4("shared");banks4.Add(hub.key,hub);queue4.Enqueue(hub);
            }
            var bank=new Bank4(hero);banks4.Add(hero,bank);queue4.Enqueue(bank);
        }
        static byte[] Decompress4(string key,byte[] packed)
        {
            using(var stream=new MemoryStream(packed??throw new InvalidDataException("Missing "+key),false))
            using(var zip=new DeflateStream(stream??throw new InvalidDataException(key),CompressionMode.Decompress))
            {
                // Fixed output lengths generated together with the roster.
                int size=0;
                switch(key){
                    case "ascln":size=20623540;break;
                    case "mudrock":size=6103124;break;
                    case "typhon":size=5935172;break;
                    case "jian":size=16195716;break;
                    case "dusk":size=23892164;break;
                    case "gdglow":size=10297492;break;
                    case "dionysus":size=13066404;break;
                    case "wang":size=5738548;break;
                    case "chen":size=21455140;break;
                    case "nearl2":size=12447892;break;
                    case "bagpipe":size=18469044;break;
                    case "ceobe":size=12468372;break;
                    case "schwarz":size=7151716;break;
                    case "swire2":size=9437332;break;
                    case "shared":size=11732292;break;
                }
                if(size<4||size>33554432)throw new InvalidDataException(key);
                byte[] output=new byte[size];
                int at=0;
                while(at<size){
                    int n=zip.Read(output,at,size-at);
                    if(n<=0)throw new EndOfStreamException(key);
                    at+=n;
                }
                if(zip.ReadByte()!=-1)throw new InvalidDataException(key);
                return output;
            }
        }
        void Pump4()
        {
            if(pending4==null && fetch257E==null && queue4.Count!=0){
                unpack4=queue4.Dequeue();offset4=0;
                fetch257E=Resources.LoadAsync<TextAsset>("Formation257E/"+unpack4.key);
            }
            if(fetch257E!=null && fetch257E.isDone){
                string name=unpack4.key;
                var packed=(fetch257E.asset as TextAsset)?.bytes;
                fetch257E=null;
                pending4=Task.Run(()=>Decompress4(name,packed));
            }
            if(pending4==null||!pending4.IsCompleted)return;
            try{
                var bytes=pending4.GetAwaiter().GetResult();
                if(offset4==0){
                    count4=BitConverter.ToInt32(bytes,0);offset4=4;
                    if(count4<1||count4>200)throw new InvalidDataException("bank header");
                }
                int budget=0,uploaded=0;
                while(count4>0 && budget<2752512 && uploaded<25){
                    if(offset4>bytes.Length-16)throw new InvalidDataException("material header");
                    int id=BitConverter.ToInt32(bytes,offset4),w=BitConverter.ToInt32(bytes,offset4+4),h=BitConverter.ToInt32(bytes,offset4+8);
                    offset4+=16;
                    if((uint)id>=tex4.Length || tex4[id]!=null || w<1 || w>1024 || h<1 || h>1024)
                        throw new InvalidDataException("material table");
                    int size=checked(w*h*4);
                    if(size>bytes.Length-offset4)throw new InvalidDataException("material payload");
                    var tex=tex4[id]=new Texture2D(w,h,TextureFormat.RGBA32,false,false)
                        {name="Formation / "+id,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    // Reuse the decoded bank as upload buffer. No second full CPU copy.
                    var pinned=System.Runtime.InteropServices.GCHandle.Alloc(bytes,System.Runtime.InteropServices.GCHandleType.Pinned);
                    try{tex.LoadRawTextureData(IntPtr.Add(pinned.AddrOfPinnedObject(),offset4),size);}
                    finally{pinned.Free();}
                    tex.Apply(false,true);
                    offset4+=size;budget+=size;count4--;uploaded++;
                }
                if(count4!=0)return;
                if(offset4!=bytes.Length)throw new InvalidDataException("material length");
                unpack4.ready=true;
                unpack4.at=snapshot.time;
            }catch(Exception e){Debug.LogWarning("Formation4 fallback "+unpack4.key+" "+e.Message);}
            pending4=null;unpack4=null;
        }
        void Reset4(){
            defer4.Clear();flight4.Clear();
            oldCoins4=currentCoins4=null;coinAt4=float.NegativeInfinity;
            running4=false;contactCount4=0;stories4.Clear();time4=float.NegativeInfinity;last4=0;
            foreach(var bank in banks4.Values)if(bank.ready)bank.at=float.NegativeInfinity;
        }
        void Release4()
        {
            fetch257E=null;pending4=null;unpack4=null;queue4.Clear();banks4.Clear();Reset4();
            for(int i=0;i<tex4.Length;i++)if(tex4[i]){Battlefield.DestroyOwned(tex4[i]);tex4[i]=null;}
            foreach(var m in cloth4)Battlefield.DestroyOwned(m);cloth4.Clear();
        }
        bool Ready4(string id,float stamp=float.PositiveInfinity)
            => inkSolo124 && FxQuality257D.Level>0 && id!=null && banks4.TryGetValue(id,out var b) &&
               b.ready && b.at<stamp && banks4["shared"].ready;
        const int Floor4=-32, Veil4=-12, Air4=BattleEffectPool.ImpactOrder-12;
        const float Tau4=6.28318530718f;
        static float Ease4(float x)=>1-Pow(1-Clamp01(x),3);
        static float Fade4(float t,float peak=.175f,float hold=.46f)=>t<0||t>=1?0:EnvE(t,peak,hold);
        static float Rad4(float angle)=>angle*Deg2Rad;
        static float Noise4(int n,int salt)=>SeedE(n,salt*.743f);
        static Color Hue4(int value,float alpha=1f)=>new Color(((value>>16)&255)/255f,((value>>8)&255)/255f,(value&255)/255f,alpha);
        static Vector3 Compass4(float a)=>new Vector3(Cos(a),0,Sin(a));
        Vector3 Screen4(float angle)=>right124*Cos(angle)+up124*Sin(angle);
        Vector3 Perp4(Vector3 v)=>Vector3.Cross(camera.transform.forward,v).normalized;
        Vector3 Aim4(Vector3 diff)=>Planar3(diff);
        Vector3 To4(float x,float z)=>new Vector3(x,height(x,z)+.045f,z);
        static Vector3 Forward4(Vector3 a,Vector3 b,float side=1){
            Vector3 v=b-a;v.y=0;return v.sqrMagnitude<.0001f?Vector3.right*side:v.normalized;
        }
        static float Deg4(Vector3 v)=>Atan2(v.z,v.x)*Rad2Deg;
        int cards4,stitches4,budget4;
        bool room4=>cards4<budget4;
        bool rich4=>cards4<budget4*2/3 && FxQuality257D.Level>=2;
        bool ledger4(int order)=>cards4<budget4 && !(order==Veil4 && cards4+6>=budget4);
        void Place4(int map,Vector3 p,float w,float h,float angle,Color tint,int order=Air4,bool ground=false)
        {
            if(tint.a<.008f||w*h<.0001f||!ledger4(order))return;
            var t=tex4[map+200];if(!t)return;
            var rot=ground?Quaternion.AngleAxis(-angle,Vector3.up)*Horizontal:
                camera.transform.rotation*Quaternion.AngleAxis(angle,Vector3.forward);
            pool.Draw(p,rot,new Vector2(w,h),new Vector4(21,0,0,0),tint,t,fixedOrder:order);
            cards4++;
        }
        void Film4(int index,Vector3 p,float w,float h,float t,float gain,int order=Air4,float angle=0,bool ground=false)
        {
            if(t<0 || t>=1 || gain<=.006f || !room4 || !tex4[index])return;
            var rot=ground?Quaternion.AngleAxis(-angle,Vector3.up)*Horizontal:
                camera.transform.rotation*Quaternion.AngleAxis(angle,Vector3.forward);
            pool.Draw(p,rot,new Vector2(w,h),new Vector4(-2,Min(Floor(t*16),15f),4,4),
                new Color(1,1,1,gain),tex4[index],fixedOrder:order);
            cards4++;
        }
        // Re-use a transient mesh instead of issuing one draw per fragment.
        readonly List<Mesh> cloth4=new List<Mesh>(16);
        void Finish4(int map,Color tint,int order=Air4)
        {
            if(tint.a>.007f && room4 && stitches4<52 && rims.Count>0 && faces.Count>0 && tex4[map+200]){
                if(stitches4==cloth4.Count){var m=new Mesh{name="Formation / sweep"};m.MarkDynamic();cloth4.Add(m);}
                var fabric=cloth4[stitches4++];
                fabric.Clear();fabric.SetVertices(rims);fabric.SetUVs(0,coords);fabric.SetTriangles(faces,0,true);
                pool.Draw(Vector3.zero,Quaternion.identity,Vector2.one,new Vector4(21,0,0,0),tint,tex4[map+200],fabric,order);
                cards4++;
            }
            rims.Clear();coords.Clear();faces.Clear();
        }
        void Cell4(Vector3 p,Vector3 axis,Vector3 normal,float width,float height,float u=0,float v=0,float sx=1,float sy=1)
        {
            var dx=.5f*width*axis;var dy=.5f*height*normal;
            NodeE(p-dx-dy,u,v,2,false);NodeE(p-dx+dy,u,v+sy,2,false);
            NodeE(p+dx-dy,u+sx,v,2,false);NodeE(p+dx+dy,u+sx,v+sy,2,true);
        }
        void Tile4(int map,Vector3 p,float w,float h,float angle,int cell,int columns,int rows,Color c,int order=Air4)
        {
            float du=1f/columns,dv=1f/rows;
            var a=Screen4(angle);
            Cell4(p,a,Perp4(a),w,h,du*(cell%columns)+.002f,1-dv*(1+cell/columns)+.002f,du-.004f,dv-.004f);
            Finish4(map,c,order);
        }
        void Beam4(int map,Vector3 from,Vector3 to,float width,int tint,float alpha,int order=Air4,float bend=0,float roll=0)
        {
            if(alpha<.009f||!room4)return;
            Vector3 v=to-from,axis=Aim4(v),normal=Perp4(axis);
            if(v.sqrMagnitude<.001f)return;
            for(int i=0;i<=16;i++){
                float u=i/16f,s=Sin(PI*u);
                var c=from+v*u+normal*(s*(bend+roll*Cos(u*PI*2)));
                var edge=normal*(width*(.18f+.82f*Pow(Max(0,s),.44f))*.5f);
                NodeE(c-edge,u,0,2,false);NodeE(c+edge,u,1,2,i>0);
            }
            Finish4(map,Hue4(tint,alpha),order);
        }
        // A tilted, tapered trail in the attack plane. Pitch and rise are in world units.
        void Sweep4(int map,Vector3 p,float yaw,float arc,float radius,float width,float rise,float pitch,int hue,float a,int order=Air4,float drift=0)
        {
            if(a<.008f || !room4 || radius<.02f)return;
            int steps=Clamp(CeilToInt(Abs(arc)*9),16,64);
            for(int i=0;i<=steps;i++){
                float u=(float)i/steps,amp=Max(0,Sin(PI*u)),q=yaw+arc*(u-.5f);
                Vector3 radial=Compass4(q),plane=radial*.72f+Vector3.up*.57f;
                float thick=.5f*width*Pow(amp,.49f);
                Vector3 center=p+radial*(radius+drift*(u-.5f))+Vector3.up*(rise+pitch*(u-.5f));
                NodeE(center-plane*thick,u,0,2,false);NodeE(center+plane*thick,u,1,2,i>0);
            }
            Finish4(map,Hue4(hue,a),order);
        }
        void Scatter4(int map,Vector3 p,float bearing,float fan,float speed,float size,float t,int hue,float a,
            int count=11,int order=Air4,float gravity=1,float stretch=1.8f,int offset=1)
        {
            if(a<.01f || t<0 || t>=1 || !room4)return;
            if(!rich4)count=Max(3,count*2/3);
            for(int n=0;n<count;n++){
                float k=Noise4(n,offset+3),m=Noise4(n,offset+9),q=bearing+(k-.5f)*fan;
                float u=Clamp01((t-.078f*m)*(.98f+k*.3f));
                if(u<=0||u>=1)continue;
                float travel=speed*(.38f+.73f*m)*(1-Pow(1-u,1.8f));
                var axis=Screen4(q);
                var at=p+axis*travel+up124*(gravity*u*(.86f-u*1.36f));
                float w=size*(.46f+.71f*Noise4(n,offset+1))*Sqrt(1-u)*Clamp01(u*22);
                Vector3 dir=Screen4(q+u*2.7f*(m-.5f));
                Cell4(at,dir,Perp4(dir),w*stretch,w);
            }
            Finish4(map,Hue4(hue,a*Fade4(t,.095f,.53f)),order);
        }
        void Shine4(Vector3 p,float size,int hue,float a,int order=Air4)
        {
            if(a<.02f || !room4)return;
            Place4(2,p,size,size,0,Hue4(hue,a*.77f),order);
            if(rich4)Place4(32,p,size*.79f,size*.53f,15,Hue4(0xfff9eb,a),order+1);
        }
    }
}
#endif
