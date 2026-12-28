#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Recorded from the project summer outfit, using the native194 mapping.
        // Each cell stores emitted RGB and 1 - destination factor, like Dawn124.
        enum Stream125 { Start, Splash, Water, Hit, End, Jet, JetShort, JetLong, Small, Tip, Halo, LastTip, Settle }
        static readonly string[] nativeFiles125={"start","range","waves","hit","wash","jet","jetS","jetL","basic","tip","aura","tipend","settle"};
        static readonly int[] nativeSizes125={188,480,264,432,260,224,180,256,196,156,304,196,280};
        static readonly Vector4[] nativeCells125={new Vector4(0f,0f,28f,0.72f),new Vector4(0f,0f,128f,0.68f),new Vector4(0f,6f,23f,1.2f),new Vector4(0f,0f,62f,0.82f),new Vector4(0f,6f,28f,1.36f),new Vector4(6f,0f,19f,0.48f),new Vector4(3f,0f,13f,0.48f),new Vector4(9f,0f,25f,0.48f),new Vector4(0f,0f,27f,0.7f),new Vector4(4.4f,8.4f,14f,1.2f),new Vector4(0f,6f,56f,1.2f),new Vector4(4.4f,8.4f,24f,1.36f),new Vector4(0f,6f,58f,1.36f)};
        readonly Texture2D[] streams125=new Texture2D[nativeFiles125.Length];
        bool ready125,requested125;
        void PrepareStreams125()
        {
            if(requested125)return;
            requested125=true;
            try
            {
                for(int i=0;i<streams125.Length;i++)
                {
                    string file=Path.Combine(Application.streamingAssetsPath,"Spring125","native_"+nativeFiles125[i]+".png");
                    var t=streams125[i]=new Texture2D(2,2,TextureFormat.RGBA32,false)
                    {name="Spring | "+nativeFiles125[i],filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    if(!ImageConversion.LoadImage(t,File.ReadAllBytes(file),true)||t.width!=6*nativeSizes125[i]||t.height!=4*nativeSizes125[i])
                        throw new InvalidDataException(file);
                }
                ready125=true;
            }
            catch(Exception ex)
            {
                ReleaseStreams125();
                Debug.LogWarning("Spring125 summer art load failed. "+ex.Message);
            }
        }
        void ReleaseStreams125()
        {
            for(int i=0;i<streams125.Length;i++){if(streams125[i])Battlefield.DestroyOwned(streams125[i]);streams125[i]=null;}
            ready125=false;
        }
        void Mist125(Stream125 phase,Vector3 p,float age,float size,float intensity,int order=8100)
        {
            Blit125(phase,p,camera.transform.rotation,age,size,size,intensity,order);
        }
        void Blit125(Stream125 phase,Vector3 p,Quaternion facing,float age,float sx,float sy,float intensity,int order)
        {
            if(!ready125||age<0||intensity<=0)return;
            int n=(int)phase;
            var f=nativeCells125[n];
            float time=age/f.w;
            if(time>=1)return;
            if(phase!=Stream125.Water&&phase!=Stream125.Tip&&phase!=Stream125.Halo)intensity*=Mathf.Clamp01((1-time)*4);
            var mid=phase==Stream125.Tip||phase==Stream125.LastTip?p+facing*new Vector3(.75f*sx,.22f*sy,0):
                      p+facing*new Vector3(f.x*sx,f.y*sy,0);
            pool.Draw(mid,facing,new Vector2(f.z*sx,f.z*sy),new Vector4(-2,Mathf.Min(23,(int)(24*time)),6,4),
                      new Color(1,1,1,intensity),streams125[n],fixedOrder:order);
        }
        void Jet125(Vector3 from,Vector3 to,float age,float intensity)
        {
            if(age<0||age>=.48f)return;
            var d=to-from;
            float x=Vector3.Dot(d,right124),y=Vector3.Dot(d,up124),span=Mathf.Sqrt(x*x+y*y);
            if(span<.2f)return;
            var phase=span<=6?Stream125.JetShort:span<=12?Stream125.Jet:Stream125.JetLong;
            var basis=camera.transform.rotation*Quaternion.AngleAxis(Mathf.Atan2(y,x)*Mathf.Rad2Deg,Vector3.forward);
            var f=nativeCells125[(int)phase];
            Blit125(phase,from,basis,age,span/(f.x*2),.84f,intensity*Mathf.Clamp01((.31f-age)/.16f),8097);
        }
    }
}
#endif
