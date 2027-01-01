using UnityEngine;
using System;
using System.IO;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;

namespace AshLan
{
    [Serializable] public sealed class NorthState
    {
        public bool destroy;
        public int charges,stacks,guards;
        public float throwLimit,fullPower;
        public float ready,plate,plateEnd,reduction,orderEnd,aura,begin,last,until,dx,dz;
        public string channel,action;
        [NonSerialized] internal float? PreviewTime;
        public float Power(float now)=>Power(now,null);
        internal float Power(float now,JToken spear)
        {
            float seconds=(float?)spear?["chargeDuration"]??(fullPower>0?fullPower:2f);
            return seconds>0?Mathf.Clamp01((now-begin)/seconds):1;
        }
        public float Remaining(float now)=>Remaining(now,null);
        internal float Remaining(float now,JToken spear)
        {
            float limit=(float?)spear?["autoRelease"]??(throwLimit>0?throwLimit:2f);
            return Mathf.Max(0,begin+limit-now);
        }
        internal static float SpearRange(JToken spear,float power) =>
            Mathf.Lerp((float?)spear?["minRange"]??23f,(float?)spear?["maxRange"]??48f,power);
        internal static float SpearRadius(JToken spear) =>
            (float?)spear?["width"]*.5f??NorthAssets.SpearHalfWidth;
    }
    public partial class Unit
    {
        public NorthState north;
        // Unity instantiates an empty serialized class for fields omitted by JSON.
        public NorthState PatriotState=>kind=="hero"&&hero=="patriot"?north:null;
        public bool northGuard;
        public float northFracture,guardEnd,guardAttack,guardX,guardZ;
    }
    static class NorthAssets
    {
        internal static byte[] ReadAsset(string path)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // StreamingAssets are entries inside the APK on Android.
            using var apk=System.IO.Compression.ZipFile.OpenRead(Application.dataPath);
            var entry=apk.GetEntry("assets/"+path) ?? throw new FileNotFoundException(path);
            using var input=entry.Open();
            using var buffer=new MemoryStream((int)entry.Length);
            input.CopyTo(buffer);
            return buffer.ToArray();
#else
            return File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,path));
#endif
        }
        static readonly Dictionary<string,Texture2D> images=new Dictionary<string,Texture2D>();
        static readonly Dictionary<string,AudioClip> cues=new Dictionary<string,AudioClip>();
        static readonly Texture2D[] icons=new Texture2D[6];
        public static Texture2D Pic(string key)
        {
            if(images.TryGetValue(key,out var image))return image;
            image=new Texture2D(2,2,TextureFormat.RGBA32,true,false){name="North/"+key,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            if(!ImageConversion.LoadImage(image,ReadAsset("North/"+key+".png"),true))throw new IOException("Invalid demo graphic "+key);
            return images[key]=image;
        }
        internal const float SpearHalfWidth=3.6f;
        public static AudioClip Cue(string key)
        {
            if(cues.TryGetValue(key,out var known))return known;
            byte[] raw=ReadAsset("North/"+key+".pcm");
            var data=new float[raw.Length/2];
            for(int i=0;i<data.Length;i++)data[i]=(short)(raw[i*2]|raw[i*2+1]<<8)/32768f;
            AudioClip sound=AudioClip.Create("Patriot/"+key,data.Length,1,44100,false);
            sound.SetData(data,0);
            return cues[key]=sound;
        }
        internal static void Warm()
        {
            foreach(string id in new[]{"step","cut","iron","steel","bash","sweep","spear","plate","ring","call","shift","charge","break"})Cue(id);
            for(int i=0;i<6;i++)Skill(i%3,i>2);
            Pic("avatar");Pic("portrait");NorthRig.Warm();
        }
        // Unity texture coordinates start in the bottom left. The upper three
        // tiles form the marching stance, the lower three the destructive stance.
        // Split before building mip chains, so red never leaks into a gold icon.
        static void SkillSheet()
        {
            const int size=512;
            var sheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!ImageConversion.LoadImage(sheet,ReadAsset("North/skills.png"),false)
                    ||sheet.width!=size*3||sheet.height!=size*2)
                    throw new IOException("技能图集不完整，请重新解压试玩包。");
                var src=sheet.GetPixels32();
                var tile=new Color32[size*size];
                for(int i=0;i<6;i++)
                {
                    int start=(1-i/3)*size*sheet.width+(i%3)*size;
                    for(int row=0;row<size;row++)
                        Array.Copy(src,start+row*sheet.width,tile,row*size,size);
                    var texture=new Texture2D(size,size,TextureFormat.RGBA32,true)
                    {
                        name="North/skill"+i,wrapMode=TextureWrapMode.Clamp,
                        filterMode=FilterMode.Trilinear,mipMapBias=-.25f
                    };
                    texture.SetPixels32(tile);texture.Apply(true,true);icons[i]=texture;
                }
            }
            finally{UnityEngine.Object.Destroy(sheet);}
        }
        internal static Texture2D Skill(int index,bool destroy)
        {
            int i=Mathf.Clamp(index,0,2)+(destroy?3:0);
            if(!icons[i])SkillSheet();
            return icons[i];
        }
    }

    sealed partial class BattleMedia
    {
        readonly Dictionary<string,float> lastNorthCue=new Dictionary<string,float>();
        float lastNorthClock=-10;
        AudioSource northCharge;
        bool NorthCue(CombatEvent e,Unit actor)
        {
            if(e.type!="north" && e.hero!="patriot" && actor?.PatriotState==null)return false;
            if(e.time<lastNorthClock-.5f)lastNorthCue.Clear();
            lastNorthClock=e.time;
            string clip=null;float volume=.60f;
            bool offense=actor?.PatriotState?.destroy==true;
            if(e.type=="north")
            {
                switch(e.phase)
                {
                    case "aura":clip="ring";break;
                    case "thrust":clip="sweep";break;
                    case "point":case "haft":clip="steel";break;
                    case "rush":clip="cut";volume=.66f;break;
                    case "crash":clip="iron";break;
                    case "defense":clip="plate";break;
                    case "offense":clip="shift";break;
                    case "order":clip="call";volume=.71f;break;
                    case "guards":clip="plate";volume=.37f;break;
                    case "bash":clip="bash";volume=.22f;break;
                    case "guerrilla":clip="steel";volume=.25f;break;
                    case "charge":
                        if(!northCharge){northCharge=source.gameObject.AddComponent<AudioSource>();northCharge.playOnAwake=false;}
                        northCharge.clip=NorthAssets.Cue("charge");northCharge.volume=Gain(e.x,e.z)*BattleLevel*.59f;
                        northCharge.Play();return true;
                    case "cancel":case "throw":
                        if(northCharge)northCharge.Stop();
                        clip=e.phase=="cancel"?"iron":"sweep";volume=e.phase=="cancel"?.27f:.92f;break;
                    case "pierce":clip="spear";volume=.77f;break;
                    case "stack":clip="break";volume=.41f;break;
                }
            }
            else if(e.type=="attack" && !e.silent){clip=offense?"cut":"step";volume=.43f;}
            else if(e.type=="hit"&&e.slot<0){clip=offense?"steel":"iron";volume=.36f;}
            else return false;
            if(clip==null || lastNorthCue.TryGetValue(clip,out var at)&&Mathf.Abs(e.time-at)<.125f)return true;
            lastNorthCue[clip]=e.time;
            float gain=Gain(e.x,e.z);
            if(gain>0)source.PlayOneShot(NorthAssets.Cue(clip),volume*gain);
            return true;
        }
    }
}
