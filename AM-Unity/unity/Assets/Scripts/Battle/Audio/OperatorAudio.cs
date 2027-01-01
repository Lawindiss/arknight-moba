using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public partial class CombatEvent
    {
        public string castId;
        public bool attackLaunched188,recast;
        public string[] targets;
    }

    // HERO_AUDIO194 uses independent voices because an interrupted cast must
    // never silence another actor, another slot or a generic battle sound.
    sealed partial class BattleMedia
    {
        const int VoiceLimit=8,SameClipLimit=3;
        sealed class OperatorVoice
        {
            public AudioSource source;
            public string actor,cast,birthKind91;
            public int attack;
            public bool own;
            public double ends;
            public float level;
        }

        readonly List<OperatorVoice> operatorVoices=new List<OperatorVoice>(VoiceLimit);
        readonly Stack<OperatorVoice> spareVoices=new Stack<OperatorVoice>(VoiceLimit);
        readonly Dictionary<(string,int),string> texasCasts=new Dictionary<(string,int),string>();
        readonly HashSet<(string,string,int,string,int)> operatorSeen=new HashSet<(string,string,int,string,int)>();
        readonly Queue<(string,string,int,string,int)> operatorKeys=new Queue<(string,string,int,string,int)>();
#if UNITY_EDITOR
        internal int OperatorVoiceCount=>operatorVoices.Count;
        internal int CourtVoiceCount=>courtVoices.Count;
#endif

        void StopVoice(int i)
        {
            var voice=operatorVoices[i];
            operatorVoices.RemoveAt(i);
            voice.source.Stop();
            voice.source.clip=null;
            voice.source.enabled=false;
            spareVoices.Push(voice);
        }

        void ResetOperatorAudio()
        {
            while(operatorVoices.Count>0)StopVoice(operatorVoices.Count-1);
            RetireCourt(true);
            texasCasts.Clear();
            operatorKeys.Clear();
            operatorSeen.Clear();
        }

        // The network cursor suppresses duplicate event IDs. A second key
        // merges separate authoritative packets for one swing, slash or tick.
        bool Remember((string,string,int,string,int) key)
        {
            if(!operatorSeen.Add(key))return false;
            operatorKeys.Enqueue(key);
            if(operatorKeys.Count>768)operatorSeen.Remove(operatorKeys.Dequeue());
            return true;
        }

        void BeginOperatorFrame(Snapshot snapshot)
        {
            if(!string.IsNullOrEmpty(snapshot.winner)){ResetOperatorAudio();return;}
            if(courtVoices.Count>0)RetireCourt(false);
            double now=AudioSettings.dspTime;
            for(int i=operatorVoices.Count-1;i>=0;i--)
            {
                var v=operatorVoices[i];
                if(now>=v.ends || !units.TryGetValue(v.actor,out var actor) || !actor.alive)StopVoice(i);
            }
            // Cancellation wins even if the launch and cancellation arrive
            // together in an aggregated frame.
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e.id<=lastEvent || e.type!="attackCancel188" || e.attack188Id<=0 ||
                    !units.TryGetValue(e.from??"",out var actor) || (actor.hero!="jian" && actor.hero!="texas2"))continue;
                Remember((e.from,null,e.attack188Id,"cancel",0));
                for(int i=operatorVoices.Count-1;i>=0;i--)
                    if(operatorVoices[i].actor==e.from && operatorVoices[i].attack==e.attack188Id)StopVoice(i);
            }
        }

        void StopCast(string actor,string cast)
        {
            if(string.IsNullOrEmpty(cast))return;
            Remember((actor,cast,0,"cancel",0));
            for(int i=operatorVoices.Count-1;i>=0;i--)
                if(operatorVoices[i].actor==actor && operatorVoices[i].cast==cast)StopVoice(i);
        }

        void OperatorShot(CombatEvent e,string key,float x,float z,float volume,
            bool basic=false,bool cancellable=false,int index=0)
        {
            string cast=basic?null:e.castId;
            int attack=basic?e.attack188Id:0;
            if((basic || cancellable) && operatorSeen.Contains((e.from,cast,attack,"cancel",0)))return;
            float gain=Gain(x,z);
            // A partial replay window can lose qSweep between hit and attack.
            // Keep a single swing key even when the preferred sample changes.
            string tag=basic?(key=="normalHit" || key=="attackHit"?"hit":"swing"):e.phase;
            if(gain<=0 || !Remember((e.from,cast,attack,tag,index)))return;
            var path=(units[e.from].hero=="jian"?jian:texas2)[key].path;
            PlayOperatorClip(e,path,volume*gain*(tag=="hit"?HitGain(e):1),cancellable?cast:null,attack);
        }

        void PlayOperatorClip(CombatEvent e,string path,float level,string cast=null,int attack=0)
        {
            var clip=Clip(path);
            if(clip==null)return;

            int first=-1,count=0;
            for(int i=0;i<operatorVoices.Count;i++)
            {
                if(operatorVoices[i].source.clip!=clip)continue;
                if(count++==0)first=i;
            }
            if(count>=SameClipLimit)StopVoice(first);
            bool own=listener?.id==e.from;
            if(operatorVoices.Count>=VoiceLimit)
            {
                int oldest=operatorVoices.FindIndex(v=>!v.own);
                if(oldest<0 && !own)return;
                StopVoice(Math.Max(0,oldest));
            }
            var voice=spareVoices.Count>0?spareVoices.Pop():new OperatorVoice{source=source.gameObject.AddComponent<AudioSource>()};
            voice.actor=e.from;
            voice.cast=cast;
            voice.attack=attack;
            voice.own=own;
            voice.ends=AudioSettings.dspTime+clip.length;
            voice.source.playOnAwake=false;
            voice.source.enabled=true;
            voice.source.clip=clip;
            voice.level=level;
            voice.source.volume=level*BattleLevel;
            voice.source.Play();
            operatorVoices.Add(voice);
#if UNITY_EDITOR
            Played++;
            LastClip=path;
#endif
        }

        Unit VisibleContact(string[] ids)
        {
            if(ids!=null)foreach(var id in ids)
                if(id!=null && units.TryGetValue(id,out var target))return target;
            return null;
        }

        static string JianSwing(CombatEvent e,Snapshot snapshot)
        {
            // An empowered hit precedes qSweep in the same snapshot. The
            // compact local view may have already consumed or omitted qUntil.
            foreach(var q in snapshot.events)
                if(q.type=="jian193" && q.phase=="qSweep" && q.from==e.from &&
                    q.attack188Id==e.attack188Id)return "qSwing";
            // ASCII '0' is even. Digit parity matches the browser char-code sum.
            int parity=0;
            for(int n=e.attack188Id;n>0;n/=10)parity^=n%10;
            return (parity&1)!=0?"normal1":"normal2";
        }

        void RouteOperator(CombatEvent e,Unit actor,Snapshot snapshot)
        {
            if(e.type=="attack" || e.type=="hit")
            {
                if(!e.attackLaunched188 || e.attack188Id<=0 ||
                    (actor.attack188?.id==e.attack188Id && actor.attack188.phase=="cancelled"))return;
                bool hit=e.type=="hit";
                if(hit && (e.audioSlot>=0 || (e.n<=0 && e.absorbed171<=0) ||
                    !units.ContainsKey(e.to??"")))return;
                if(actor.hero=="jian")
                {
                    OperatorShot(e,JianSwing(e,snapshot),actor.x,actor.z,.35f,basic:true);
                    if(hit)OperatorShot(e,"normalHit",e.x,e.z,.29f,basic:true);
                }
                else if(hit)OperatorShot(e,"attackHit",e.x,e.z,.30f,basic:true);
                return;
            }
            if(actor.hero=="jian" && e.type=="jian193" && !string.IsNullOrEmpty(e.castId))
            {
                float x=e.fromPoint?.x??e.x,z=e.fromPoint?.z??e.z;
                float tx=e.toPoint?.x??e.x,tz=e.toPoint?.z??e.z;
                switch(e.phase)
                {
                    case "qReady":OperatorShot(e,"qReady",x,z,.35f);break;
                    case "eDash":OperatorShot(e,"eSwing",x,z,.35f);break;
                    case "eSlash":
                        if(VisibleContact(e.targets)!=null)OperatorShot(e,"eHit",tx,tz,.3f);
                        break;
                    case "rBlink":
                        OperatorShot(e,e.recast?"rRecast":"rCharge",x,z,.31f,cancellable:true);
                        break;
                    case "rDetonate":
                        if(e.index==0)
                        {
                            StopCast(e.from,e.castId);
                            OperatorShot(e,"rRelease",tx,tz,.34f);
                        }
                        if(e.index==2 && VisibleContact(e.targets)!=null)
                            OperatorShot(e,"rFinish",tx,tz,.30f,index:2);
                        break;
                }
            }
            if(actor.hero=="texas2" && e.type=="texas193")RouteTexas(e);
        }

        // Reuse pooled AudioSources but keep the court's limits independent from
        // the Jian/Texas channels. Each delayed release belongs to one visible caster.
        readonly List<OperatorVoice> courtVoices=new List<OperatorVoice>(12);
        readonly Dictionary<string,float> courtTimes=new Dictionary<string,float>();

        #if UNITY_STANDALONE_WIN || UNITY_ANDROID
        double lastCourtQDsp=double.NegativeInfinity;
        #endif

        void RetireCourt(bool all)
        {
            if(all) courtTimes.Clear();
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(all)lastCourtQDsp=double.NegativeInfinity;
            #endif
            double now=AudioSettings.dspTime;
            for(int i=courtVoices.Count-1;i>=0;i--)
            {
                var v=courtVoices[i];
                if(!all && v.ends>now && units.TryGetValue(v.actor,out var actor) &&
                    actor.alive && (v.birthKind91==null?actor.hero=="duke234":actor.kind==v.birthKind91))continue;
                courtVoices.RemoveAt(i);
                v.source.Stop();
                v.source.clip=null;
                v.source.enabled=false;
                spareVoices.Push(v);
            }
        }

        void CourtSound(CombatEvent e,Unit actor,Snapshot snapshot,Unit birth91=null)
        {
            if(actor==null || (actor.hero!="duke234" && birth91==null) || actor.kind!="hero" || !actor.alive || e.silent ||
                !string.IsNullOrEmpty(snapshot.winner) || e.time>clock+.1f)return;
            string first,release=null;
            float volume,delay=0,releaseVolume=0;
            switch(e.action)
            {
                case "attack":first="attack";volume=.82f;break;
                case "q":first="windup";volume=.145f;release="fog";releaseVolume=.18f;delay=.26f;break;
                case "e":first="windup";volume=.095f;release="fountain";releaseVolume=.15f;delay=.18f;break;
                case "amber":first="amber";volume=.14f;break;
                case "spawn":first="spawn";volume=.12f;break;
                default:return;
            }
            bool birth=e.action=="amber" || e.action=="spawn";
            if((birth || e.action=="attack") && !string.IsNullOrEmpty(e.to) && !units.ContainsKey(e.to))return;
            float Distance(float x,float z)=>listener==null?0:Vector2.Distance(
                new Vector2(listener.x,listener.z),new Vector2(x,z));
            float range=birth?Distance(e.tx,e.tz):Distance(e.x,e.z);
            if(e.action=="q")range=Mathf.Min(range,Distance(e.tx,e.tz));
            if(range>55 || (courtTimes.TryGetValue(e.action,out float last) && e.time-last<(birth?.15f:.06f)))return;
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            // On catch-up, distinct event times may schedule both Q layers in one audio block.
            // Keep the simulation guard above and also honor the original 60 ms playback gap.
            double now=AudioSettings.dspTime;
            if(e.action=="q" && now>=lastCourtQDsp && now-lastCourtQDsp<.06)return;
            #endif
            if(courtVoices.Count+(release==null?1:2)>(e.action=="q"?12:8))return;
            if(!courtClips.TryGetValue(first,out var start))return;
            var clip=Clip(start.path);
            var tail=release!=null && courtClips.TryGetValue(release,out var end)?Clip(end.path):null;
            if(!clip || release!=null && !tail)return;
            courtTimes[e.action]=e.time;
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(e.action=="q")lastCourtQDsp=now;
            #endif
            void PlayCue(AudioClip cue,float level,float wait)
            {
                var v=spareVoices.Count>0?spareVoices.Pop():new OperatorVoice{source=source.gameObject.AddComponent<AudioSource>()};
                // During possession the visible newborn owns this brief sound, not the borrowed body.
                v.actor=birth91?.id??actor.id;
                v.birthKind91=birth91?.kind;
                v.ends=AudioSettings.dspTime+wait+cue.length;
                v.source.playOnAwake=false;
                v.source.enabled=true;
                v.source.clip=cue;
                v.source.volume=BattleLevel*level*(1-range/65);
                if(wait>0)v.source.PlayDelayed(wait);else v.source.Play();
                courtVoices.Add(v);
#if UNITY_EDITOR
                Played++;
                LastClip=courtClips[wait>0?release:first].path;
#endif
            }
            PlayCue(clip,volume,0);
            if(tail)PlayCue(tail,releaseVolume,delay);
        }

        void RouteTexas(CombatEvent e)
        {
            if(e.phase=="cancel" || e.phase=="rEnd")
            {
                if(!string.IsNullOrEmpty(e.castId))StopCast(e.from,e.castId);
                else for(int slot=0;slot<3;slot++)
                    if(texasCasts.TryGetValue((e.from,slot),out var id))StopCast(e.from,id);
                return;
            }
            if(string.IsNullOrEmpty(e.castId) || operatorSeen.Contains((e.from,e.castId,0,"cancel",0)))return;
            if(e.phase=="qStart" || e.phase=="eDash" || e.phase=="rDash")
            {
                var slot=(e.from,e.slot);
                if(texasCasts.TryGetValue(slot,out var prior) && prior!=e.castId)StopCast(e.from,prior);
                texasCasts[slot]=e.castId;
                bool q=e.phase=="qStart",dash=e.phase=="eDash";
                var point=q?e.fromPoint:e.toPoint;
                OperatorShot(e,q?"qCast":dash?"eCast":"rCast",point?.x??e.x,point?.z??e.z,
                    q?.36f:dash?.4f:.38f,cancellable:true);
                return;
            }
            var target=VisibleContact(e.hitTargets);
            if(target==null)return;
            switch(e.phase)
            {
                case "qSlash":OperatorShot(e,"attackHit",target.x,target.z,.3f,cancellable:true);break;
                case "eHit":
                case "passiveHit":OperatorShot(e,"empoweredHit",target.x,target.z,.28f,cancellable:true);break;
                case "rImpact":
                case "rRainTick":OperatorShot(e,"rainHit",target.x,target.z,.27f,cancellable:true,index:e.index);break;
            }
        }
    }
}
