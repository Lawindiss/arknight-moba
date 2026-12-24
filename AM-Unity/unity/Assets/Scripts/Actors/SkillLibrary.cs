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

        [Serializable] internal sealed class Clip
        {
            public string name,hero,phase;
            public int slot,visible;
            public float span,duration;
            public bool directional;
            [NonSerialized] public Texture2D texture;
            [NonSerialized] public ResourceRequest loading;
        }

        [Serializable] internal sealed class Style
        {
            public string hero,shape,family;
            public int slot,color;
            public bool self;
            public float angle,width,range,radius,duration;
            [NonSerialized] public Color tint;
            [NonSerialized] public Clip cast,hit;
        }

        [Serializable] sealed class Styles { public Style[] entries; }
        [Serializable] sealed class Clips { public Clip[] entries; }

        readonly Dictionary<string,Style[]> operators=new Dictionary<string,Style[]>();
        readonly HashSet<string> prepared=new HashSet<string>();
        readonly Queue<Clip> pending=new Queue<Clip>();
        int issuedFrame=-1;
        bool initialized;

        void Load()
        {
            if(initialized)return;
            initialized=true;
            var styles=Resources.Load<TextAsset>(Root+"styles");
            if(styles==null)return;
            foreach(var s in JsonUtility.FromJson<Styles>(styles.text).entries)
            {
                if(s.hero=="viviana" || (uint)s.slot>=3)continue;
                if(!operators.TryGetValue(s.hero,out var list))operators[s.hero]=list=new Style[3];
                s.tint=new Color32((byte)(s.color>>16),(byte)(s.color>>8),(byte)s.color,255);
                list[s.slot]=s;
            }
            var atlas=Resources.Load<TextAsset>(Root+"index");
            if(atlas==null)return;
            foreach(var c in JsonUtility.FromJson<Clips>(atlas.text).entries)
            {
                if(!operators.TryGetValue(c.hero,out var list) || (uint)c.slot>=3 ||
                    list[c.slot]==null || c.span<=0 || c.duration<=0)continue;
                if(c.phase=="hit")list[c.slot].hit=c;
                if(c.phase=="cast")list[c.slot].cast=c;
            }
        }

        public Style Lookup(string hero,int slot)
        {
            if(string.IsNullOrEmpty(hero) || (uint)slot>=3)return null;
            Load();
            return operators.TryGetValue(hero,out var list)?list[slot]:null;
        }

        public void Prepare(string hero)
        {
            if(string.IsNullOrEmpty(hero) || hero=="viviana" || !prepared.Add(hero))return;
            Load();
            if(!Application.isPlaying || !operators.TryGetValue(hero,out var list))return;
            foreach(var s in list)
            {
                if(s?.cast!=null)pending.Enqueue(s.cast);
                if(s?.hit!=null)pending.Enqueue(s.hit);
            }
            Stream();
        }

        public void Stream()
        {
            if(pending.Count==0 || issuedFrame==Time.frameCount)return;
            issuedFrame=Time.frameCount;
            var clip=pending.Dequeue();
            if(clip.loading==null && !clip.texture)
                clip.loading=Resources.LoadAsync<Texture2D>(Root+clip.name);
        }

        public static Texture2D Resolve(Clip clip)
        {
            if(clip==null)return null;
            if(clip.texture)return clip.texture;
#if UNITY_EDITOR
            if(!Application.isPlaying)return clip.texture=Resources.Load<Texture2D>(Root+clip.name);
#endif
            if(clip.loading==null)
                clip.loading=Resources.LoadAsync<Texture2D>(Root+clip.name);
            if(!clip.loading.isDone)return null;
            clip.texture=clip.loading.asset as Texture2D;
            return clip.texture;
        }
    }
}
