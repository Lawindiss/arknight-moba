using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // Only prepare atlases for operators that have actually appeared on this field.
    // A presentation can always start on time even when its texture is in flight.
    internal sealed class SkillLibrary
    {
        const string Root="SkillFX/";
        internal const int MaxSkills=4;

        [Serializable] internal sealed class Clip
        {
            public string name,hero,phase;
            public int slot,visible;
            public float span,duration;
            public bool directional;
            [NonSerialized] public Texture2D texture;
            [NonSerialized] public ResourceRequest loading;
            public string AssetPath
            {
                get
                {
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                    if(hero=="ulpian" && (slot==0 || slot==2) && (phase=="hit" || phase=="cast"))
                        return Root+"Focus15/"+name;
#endif
                    return Root+name;
                }
            }
        }

        [Serializable] internal sealed class Style
        {
            public string hero,shape,family;
            public int slot,color;
            public bool self;
            public float angle,width,range,radius,duration;
            [NonSerialized] public Color tint;
            [NonSerialized] public Clip cast,hit,shift;
        }

        [Serializable] sealed class Styles { public Style[] entries; }
        [Serializable] sealed class Clips { public Clip[] entries; }

        readonly Dictionary<string,Style[]> operators=new Dictionary<string,Style[]>();
        readonly Dictionary<string,Clip> weapons=new Dictionary<string,Clip>();
        readonly Dictionary<string,Clip> contacts=new Dictionary<string,Clip>();
        readonly Dictionary<string,Clip> flights=new Dictionary<string,Clip>();
        readonly HashSet<string> prepared=new HashSet<string>();
        readonly Queue<Clip> pending=new Queue<Clip>();
        int issuedFrame=-1;
        bool initialized;

        static Style[] ReadStyles(TextAsset file) => file==null?null:JsonUtility.FromJson<Styles>(file.text).entries;
        static Clip[] ReadClips(TextAsset file) => file==null?null:JsonUtility.FromJson<Clips>(file.text).entries;

        // Owned by one deployment coroutine only. No completion callbacks or
        // static references to Clip (which later holds per-match textures).
        internal sealed class OpeningData
        {
            readonly ResourceRequest[] files={
                Resources.LoadAsync<TextAsset>(Root+"styles"),
                Resources.LoadAsync<TextAsset>(Root+"weapons"),
                Resources.LoadAsync<TextAsset>(Root+"weaponDetails"),
                Resources.LoadAsync<TextAsset>(Root+"index")
            };
            internal Style[] styles;
            internal Clip[] basic,details,atlas;
            internal int Parsed {get;private set;}
            internal double ParseSeconds {get;private set;}

            // Use an existing wait frame, never stall on an incomplete request.
            // Leave any unfinished part to the same lookup path as LAN/replay.
            internal void Advance()
            {
                if(Parsed==files.Length || !files[Parsed].isDone)return;
                double start=Time.realtimeSinceStartupAsDouble;
                var file=files[Parsed].asset as TextAsset;
                switch(Parsed)
                {
                    case 0: styles=ReadStyles(file);break;
                    case 1: basic=ReadClips(file);break;
                    case 2: details=ReadClips(file);break;
                    case 3: atlas=ReadClips(file);break;
                }
                Parsed++;
                ParseSeconds+=Time.realtimeSinceStartupAsDouble-start;
            }
        }

        void Load(OpeningData early=null)
        {
            if(initialized)return;
            initialized=true;
            var styles=early?.styles??ReadStyles(Resources.Load<TextAsset>(Root+"styles"));
            if(styles==null)return;
            foreach(var s in styles)
            {
                if(s.hero=="viviana" || (uint)s.slot>=MaxSkills)continue;
                if(!operators.TryGetValue(s.hero,out var list))operators[s.hero]=list=new Style[MaxSkills];
                s.tint=new Color32((byte)(s.color>>16),(byte)(s.color>>8),(byte)s.color,255);
                list[s.slot]=s;
            }
            var basic=early?.basic??ReadClips(Resources.Load<TextAsset>(Root+"weapons"));
            if(basic!=null)
                foreach(var c in basic)
                    if(c.span>0 && c.duration>0)weapons[c.hero]=c;
            var details=early?.details??ReadClips(Resources.Load<TextAsset>(Root+"weaponDetails"));
            if(details!=null)
                foreach(var c in details)
                {
                    if(c.phase=="contact")contacts[c.hero]=c;
                    if(c.phase=="flight")flights[c.hero]=c;
                }
            var atlas=early?.atlas??ReadClips(Resources.Load<TextAsset>(Root+"index"));
            if(atlas==null)return;
            foreach(var c in atlas)
            {
                if(!operators.TryGetValue(c.hero,out var list) || (uint)c.slot>=MaxSkills ||
                    list[c.slot]==null || c.span<=0 || c.duration<=0)continue;
                if(c.phase=="hit")list[c.slot].hit=c;
                if(c.phase=="cast")list[c.slot].cast=c;
                if(c.phase=="shift")list[c.slot].shift=c;
            }
        }

        public Style Lookup(string hero,int slot)
        {
            if(string.IsNullOrEmpty(hero) || (uint)slot>=MaxSkills)return null;
            Load();
            return operators.TryGetValue(hero,out var list)?list[slot]:null;
        }

        public Clip WeaponClip(string hero)
        {
            Load();
            return hero!=null && weapons.TryGetValue(hero,out var clip)?clip:null;
        }

        public Clip Contact(string hero)
        {
            Load();
            return hero!=null && contacts.TryGetValue(hero,out var clip)?clip:null;
        }

        public Clip Flight(string hero)
        {
            Load();
            return hero!=null && flights.TryGetValue(hero,out var clip)?clip:null;
        }

#if UNITY_STANDALONE_WIN || UNITY_ANDROID
        internal void QueuePresentationClip(Clip clip) => pending.Enqueue(clip);
#endif

        public void Prepare(string hero)
        {
            if(string.IsNullOrEmpty(hero) || !prepared.Add(hero))return;
            Load();
            if(!Application.isPlaying)return;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            // Phase sheets replace both 16-frame generic rows on Windows.
            if(SkillPresentation.FourOperator(hero))return;
#endif
            if(weapons.TryGetValue(hero,out var basic))pending.Enqueue(basic);
            if(contacts.TryGetValue(hero,out var hit))pending.Enqueue(hit);
            if(flights.TryGetValue(hero,out var flight))pending.Enqueue(flight);
            if(operators.TryGetValue(hero,out var list))foreach(var s in list)
            {
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                // Regent casts have native phase-specific sheets on Windows.
                if(hero!="theresis" && s?.cast!=null)pending.Enqueue(s.cast);
#else
                if(s?.cast!=null)pending.Enqueue(s.cast);
#endif
                if(s?.hit!=null)pending.Enqueue(s.hit);
                if(s?.shift!=null)pending.Enqueue(s.shift);
            }
            Stream();
        }

        // Only called on a newly created battlefield, before queuing the roster.
        public void PrepareOpening(string hero,OpeningData early=null)
        {
            if(early!=null && !string.IsNullOrEmpty(hero))Load(early);
            Prepare(hero);
            while(pending.Count>0)Request(pending.Dequeue());
        }

        public void Stream()
        {
            if(pending.Count==0 || issuedFrame==Time.frameCount)return;
            issuedFrame=Time.frameCount;
            Request(pending.Dequeue());
        }

        static void Request(Clip clip)
        {
            if(clip.loading==null && !clip.texture)
                clip.loading=Resources.LoadAsync<Texture2D>(clip.AssetPath);
        }

        public static Texture2D Resolve(Clip clip)
        {
            if(clip==null)return null;
            if(clip.texture)return clip.texture;
#if UNITY_EDITOR
            if(!Application.isPlaying)return clip.texture=Resources.Load<Texture2D>(clip.AssetPath);
#endif
            if(clip.loading==null)
                clip.loading=Resources.LoadAsync<Texture2D>(clip.AssetPath);
            if(!clip.loading.isDone)return null;
            clip.texture=clip.loading.asset as Texture2D;
            return clip.texture;
        }
    }
}
