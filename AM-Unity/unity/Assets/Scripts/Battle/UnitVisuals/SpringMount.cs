using System;
using System.IO;
using UnityEngine;
namespace AshLan
{
    [Serializable] public sealed class SpringState125
    {
        public int phase,rank;
        public float start,end,face,dx,dz;
    }
    public partial class Unit
    {
        public SpringState125 spring125;
        [NonSerialized] internal Vector3 ramDraw125,wandDraw125;
        [NonSerialized] internal bool drawReady125;
        internal bool Rider125=>hero=="eyja" && alive && spring125?.phase==3;
        internal bool Ram125=>kind=="summon" && role=="costLamb" && spring125!=null;
    }
    public sealed partial class Battlefield
    {
        // Frames are sampled from two posed skeletons on one camera. Pivot = projected foot contact.
        // Keep the old actor, selection, sorting, team color, shadow and hit flash.
        const float RideSpan125=12.72f;
        readonly Texture2D[] rides125=new Texture2D[3];
        readonly Sprite[] poses125=new Sprite[96];
        bool attempted125,ready125;
        void PrepareRide125()
        {
            if(attempted125)return;
            attempted125=true;
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                // Android StreamingAssets are ZIP entries, not filesystem paths.
                // Read the three pose sheets once per field and release the archive.
                using var apk=System.IO.Compression.ZipFile.OpenRead(Application.dataPath);
#endif
                int i=0;
                foreach(var label in new[]{"idle","run","mount"})
                {
                    var tex=rides125[i]=new Texture2D(2,2,TextureFormat.RGBA32,false)
                        {name="Spring125 "+label,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
#if UNITY_ANDROID && !UNITY_EDITOR
                    var entry=apk.GetEntry("assets/Spring125/"+label+".png") ?? throw new InvalidDataException(label);
                    using var stream=entry.Open();
                    using var data=new BinaryReader(stream);
                    var bytes=data.ReadBytes(checked((int)entry.Length));
#else
                    var bytes=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Spring125",label+".png"));
#endif
                    if(!ImageConversion.LoadImage(tex,bytes,true)||tex.width!=2304||tex.height!=1152)
                        throw new InvalidDataException(label);
                    for(int j=0;j<32;j++)
                    {
                        var cell=new Rect(288*(j%8),288*(3-j/8),288,288);
                        var art=poses125[i*32+j]=Sprite.Create(tex,cell,new Vector2(.5f,32f/594f),288,0,SpriteMeshType.FullRect);
                        art.name=label+" "+j;
                    }
                    i++;
                }
                ready125=true;
            }
            catch(Exception ex)
            {
                DisposeRide125();
                Debug.LogError("SPRING125_ART "+ex.Message);
            }
        }
        void DisposeRide125()
        {
            ready125=false;
            for(int i=0;i<poses125.Length;i++){if(poses125[i])DestroyOwned(poses125[i]);poses125[i]=null;}
            for(int i=0;i<rides125.Length;i++){if(rides125[i])DestroyOwned(rides125[i]);rides125[i]=null;}
        }
        int RideFrame125(Actor a, float at)
        {
            if(!a.unit.Rider125)return -1;
            PrepareRide125();
            if(!ready125)return -1;
            if(a.motion.Stunned)return Mathf.Clamp((int)(Mathf.Repeat(at-a.motion.StunStart,4f)*8f),0,31);
            float age=Mathf.Max(0,at-a.unit.spring125.start);
            if(age<.31f)return 64+Mathf.Clamp((int)(age*32/.31f),0,31);
            bool moving=a.pose.row==1||a.unit.anim=="move";
            return (moving?32:0)+Mathf.Clamp((int)(Mathf.Repeat(age-.31f,moving?1f:2f)*(moving?32f:16f)),0,31);
        }
        // The lamb uses the existing costLamb unit atlas. Its attack clock is owned by this summon.
        static void PoseRam125(Actor a,Snapshot v)
        {
            var u=a.unit;float age=Mathf.Max(0,v.time-u.spring125.start);
            int row=u.spring125.phase==1?1:0;
            var events=v.events;
            if(row==0 && events!=null)
            {
                for(int k=events.Length-1;k>=0;k--)
                {
                    var e=events[k];if(e==null||e.type!="springBite125"||e.from!=u.id)continue;
                    var dt=v.time-e.time;
                    if(dt>=0&&dt<1f){age=dt;row=2;}
                    break;
                }
            }
            float speed=row==1?1.25f:1f;
            a.pose=new OperatorMotion.Pose(row,Mathf.Repeat(age*speed,1f),speed,1f,row!=2);
        }
    }
}
