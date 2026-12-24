using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AshLan
{
    [Serializable] class MediaRow { public string id,icon; public string[] audio; }
    [Serializable] class MediaTable { public MediaRow[] heroes,items,summons; }
    [Serializable] class SoundProfile
    {
        public string id,loop,field,pulse,bomb,burst,chain;
        public string[] cast,attack,hit;
    }
    [Serializable] class NamedClip { public string id,path; }
    [Serializable] class BattleAudioTable { public SoundProfile[] heroes; public NamedClip[] mlynar,jian,texas2; public string shieldPulse,medicalHeal,minionReward,monsterReward; }
    [Serializable] public class TimedAudioBuff { public float t; }
    [Serializable] public class AudioBuffs { public TimedAudioBuff eyja0,eyja2,saria2,red,blue; }
    [Serializable] public sealed class StatusBuff
    {
        public string key;
        public float t;
        public int stacks,slot;
        public float value;
    }
    public partial class Unit { public AudioBuffs buffs; public StatusBuff[] statusBuffs; }
    public partial class CombatEvent { public string mon3trMode194,killedId,key; public int pulse1511; public bool restore1515; }

    sealed partial class BattleMedia
    {
        // A short, non-vocal contact sound for heroes without a dedicated hit clip.
        string contactClip;
        readonly Dictionary<string,MediaRow> assets=new Dictionary<string,MediaRow>();
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        readonly Dictionary<string,Texture2D> icons=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,Unit> units=new Dictionary<string,Unit>();
        readonly Dictionary<string,AudioSource> loops=new Dictionary<string,AudioSource>();
        readonly Stack<AudioSource> spareLoops=new Stack<AudioSource>();
        readonly HashSet<string> wantedLoops=new HashSet<string>();
        readonly List<string> stoppedLoops=new List<string>();
        readonly Dictionary<(string,string,string),float> throttles=new Dictionary<(string,string,string),float>();
        readonly Dictionary<(string,string,int,float),int> pairs=new Dictionary<(string,string,int,float),int>();
        readonly Queue<(string,string,int,float)> pairTimes=new Queue<(string,string,int,float)>();
        readonly Dictionary<string,SoundProfile> profiles;
        readonly Dictionary<string,NamedClip> mlynar,jian,texas2;
        readonly BattleAudioTable audio;
        readonly AudioSource source;
        Unit listener;
        int lastEvent;
        float clock=-1;
        bool suspended;
        readonly Dictionary<string,float> rewardTimes=new Dictionary<string,float>();
        float lastMinionReward=-1,lastMonsterReward=-1;
#if UNITY_EDITOR
        internal int Played {get; private set;}
        internal string LastClip {get; private set;}
        internal int LoopCount=>loops.Count;
#endif

        public BattleMedia(GameObject root)
        {
            source=root.AddComponent<AudioSource>();
            source.playOnAwake=false;
            var table=JsonUtility.FromJson<MediaTable>(Resources.Load<TextAsset>("BattleMedia").text);
            foreach(var row in table.heroes.Concat(table.items).Concat(table.summons))assets[row.id]=row;
            audio=JsonUtility.FromJson<BattleAudioTable>(Resources.Load<TextAsset>("BattleAudio").text);
            profiles=audio.heroes.ToDictionary(row=>row.id);
            if(profiles.TryGetValue("wisdel",out var shortHit))contactClip=ClipAt(shortHit.hit,0);
            mlynar=audio.mlynar.ToDictionary(row=>row.id);
            jian=audio.jian.ToDictionary(row=>row.id);
            texas2=audio.texas2.ToDictionary(row=>row.id);
        }

        struct LoadingIcon { public string path; public ResourceRequest request; }
        readonly List<LoadingIcon> loadingIcons=new List<LoadingIcon>(10);
        int lastIconRequestFrame=-1;

        string IconPath(string key)
        {
            return !string.IsNullOrEmpty(key) && assets.TryGetValue(key,out var row)?row.icon:null;
        }

        public Texture2D Icon(string key)
        {
            var path=IconPath(key);
            if(string.IsNullOrEmpty(path))return null;
            if(!icons.TryGetValue(path,out var icon))icons[path]=icon=Resources.Load<Texture2D>(path);
            return icon;
        }

        // The deployment coroutine can wait for a small, known set. Reuse any
        // request already issued by the UI and keep the scroll budget separate.
        public void QueueDockIcons(List<ResourceRequest> requests,string hero,string[] summons)
        {
            if(string.IsNullOrEmpty(hero))return;
            void Queue(string path)
            {
                if(string.IsNullOrEmpty(path) || icons.ContainsKey(path))return;
                foreach(var pending in loadingIcons)
                    if(pending.path==path)
                    {
                        if(!requests.Contains(pending.request))requests.Add(pending.request);
                        return;
                    }
                var request=Resources.LoadAsync<Texture2D>(path);
                loadingIcons.Add(new LoadingIcon{path=path,request=request});
                requests.Add(request);
            }
            Queue(IconPath(hero));
            for(int i=0;i<3;i++)Queue("SkillIcons/"+hero+"_"+i);
            if(summons!=null)
                for(int i=0;i<2 && i<summons.Length;i++)
                    if(!string.IsNullOrEmpty(summons[i]))Queue("FrontEnd/"+summons[i]);
            Queue("SkillIcons/recall");
            Queue(hero=="silence2"?"SkillIcons/drone":"SkillIcons/restore");
        }

        // Windowed lists can request many new icons after a large scroll. Queue
        // visible rows only, with at most one new request per rendered frame.
        public Texture2D VisibleIcon(string key) => VisibleTexture(IconPath(key));

        public Texture2D VisibleTexture(string path)
        {
            if(string.IsNullOrEmpty(path))return null;
            for(int i=loadingIcons.Count-1;i>=0;i--)
            {
                var job=loadingIcons[i];
                if(!job.request.isDone)continue;
                icons[job.path]=job.request.asset as Texture2D;
                loadingIcons.RemoveAt(i);
            }
            if(icons.TryGetValue(path,out var icon))return icon;
            if(loadingIcons.Count>=2 || lastIconRequestFrame==Time.frameCount)return null;
            for(int i=0;i<loadingIcons.Count;i++)if(loadingIcons[i].path==path)return null;
            lastIconRequestFrame=Time.frameCount;
            loadingIcons.Add(new LoadingIcon{path=path,request=Resources.LoadAsync<Texture2D>(path)});
            return null;
        }

        public void Reset()
        {
            lastEvent=0;
            clock=-1;
            source.Stop();
            lastEliminationTone=float.NegativeInfinity;eliminations.Clear();
            ResetOperatorAudio();
            foreach(var voice in loops.Values)StopLoop(voice);
            loops.Clear();
            throttles.Clear();
            pairs.Clear();
            pairTimes.Clear();
            rewardTimes.Clear();
            lastMinionReward=lastMonsterReward=-1;
        }

        public void Prime(Snapshot snapshot,string self)
        {
            Reset();
            if(snapshot==null)return;
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())lastEvent=Math.Max(lastEvent,e.id);
            Play(snapshot,self);
        }

        public void Suspend(bool inactive,Snapshot snapshot,string self)
        {
            suspended=inactive;
            if(inactive)Reset();
            else Prime(snapshot,self);
        }

        public void Play(Snapshot snapshot,string self)
        {
            if(suspended || snapshot==null)return;
            if(clock>=0 && snapshot.time<clock){Prime(snapshot,self);return;}
            clock=snapshot.time;
            units.Clear();
            foreach(var u in snapshot.units??Array.Empty<Unit>())
                if(u!=null&&!string.IsNullOrEmpty(u.id))units[u.id]=u;
            units.TryGetValue(self??"",out listener);
            BeginOperatorFrame(snapshot);
            while(pairTimes.Count>0 && clock-pairTimes.Peek().Item4>1.5f)pairs.Remove(pairTimes.Dequeue());
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e.id<=lastEvent)continue;
                lastEvent=e.id;
                if(e.type=="heroKill36"){RecordElimination(e,self,snapshot);continue;}
                if(clock-e.time>.7f)continue;
                units.TryGetValue(e.from??"",out var actor);
                Route(e,actor,snapshot);
            }
            ExpireEliminations();
            UpdateLoops(snapshot);
        }

        static string ClipAt(string[] paths,int index)
        {
            return paths!=null && index>=0 && index<paths.Length?paths[index]:null;
        }

        // Prepare only the current line-up. Reading these profiles never
        // instantiates an enemy, plays a cue or reveals a hidden position.
        internal IEnumerable<string> MatchClips(Unit[] roster)
        {
            var paths=new HashSet<string>();
            paths.Add(audio.minionReward);paths.Add(audio.monsterReward);paths.Add(contactClip);
            paths.Add(audio.shieldPulse);paths.Add(audio.medicalHeal);
            foreach(var u in roster??Array.Empty<Unit>())
            {
                if(string.IsNullOrEmpty(u?.hero))continue;
                if(u.hero=="mlynar")foreach(var cue in mlynar.Values)paths.Add(cue.path);
                if(u.hero=="jian" || u.hero=="texas2")
                {
                    foreach(var cue in (u.hero=="jian"?jian:texas2).Values)paths.Add(cue.path);
                    continue;
                }
                if(profiles.TryGetValue(u.hero,out var p))
                {
                    if(p.cast!=null)paths.UnionWith(p.cast);
                    if(p.attack!=null)paths.UnionWith(p.attack);
                    if(p.hit!=null)paths.UnionWith(p.hit);
                    paths.Add(p.loop);paths.Add(p.field);paths.Add(p.pulse);
                    paths.Add(p.bomb);paths.Add(p.burst);paths.Add(p.chain);
                }
                else if(assets.TryGetValue(u.hero,out var row) && row.audio!=null)paths.UnionWith(row.audio);
            }
            foreach(string path in paths)
                if(!string.IsNullOrEmpty(path) && !clips.ContainsKey(path))yield return path;
        }

        internal void PrepareClip(string path,AudioClip clip)
        {
            if(clip==null)return;
            clips[path]=clip;
            if(clip.loadInBackground && clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
        }

        AudioClip Clip(string path)
        {
            if(string.IsNullOrEmpty(path))return null;
            if(!clips.TryGetValue(path,out var clip))clips[path]=clip=Resources.Load<AudioClip>(path);
            return clip;
        }

        float Gain(float x,float z,bool summon=false)
        {
            // An omniscient replay has no controlled unit to anchor the listener.
            if(listener==null)return 1;
            float distance=Vector2.Distance(new Vector2(listener.x,listener.z),new Vector2(x,z));
            return distance>(summon?50:55)?0:Mathf.Max(summon?.18f:.12f,1-distance/60f);
        }

        float HitGain(CombatEvent e)
        {
            if(listener==null || e.from!=listener.id)return 1;
            return e.critical1517 || e.critical160?1.65f:e.audioSlot<0?1.4f:1.15f;
        }

        void Shot(string path,CombatEvent e,string phase,float x,float z,float volume=.43f)
        {
            if(string.IsNullOrEmpty(path))return;
            var gain=Gain(x,z,phase=="summon");
            if(gain<=0)return;
            float gap=phase=="hit"?.07f:phase=="pulse"?.06f:0;
            if(gap>0)
            {
                var key=(e.from,path,phase);
                if(throttles.TryGetValue(key,out var last) && e.time-last<gap)return;
                throttles[key]=e.time;
            }
            var clip=Clip(path);
            if(clip==null)return;
            if(phase=="hit")volume*=HitGain(e);
            source.PlayOneShot(clip,volume*gain);
#if UNITY_EDITOR
            Played++;
            LastClip=path;
#endif
        }

        // Legacy and reworked casts share a timestamp. Match them one to one
        // even if two casts land in a tick or their events span two snapshots.
        bool Paired(CombatEvent e,string hero,int slot,bool custom)
        {
            var key=(e.from,hero,slot,e.time);
            if(!pairs.TryGetValue(key,out var count))pairTimes.Enqueue(key);
            pairs[key]=count+(custom?-1:1);
            return custom?count>0:count<0;
        }

        static int ReworkedSlot(CombatEvent e,string hero)
        {
            if(hero=="wisdel" && e.type=="ew195")
            {
                switch(e.action){case "shadowSpawn":return 0;case "eStart":return 1;case "rStart":return 2;}
            }
            if(hero=="logos")
            {
                switch(e.type){case "logos195qCast":return 0;case "logos195eCast":return 1;case "logos195rCast":return 2;}
            }
            return -1;
        }

        void Route(CombatEvent e,Unit actor,Snapshot snapshot)
        {
            float x=actor?.x??e.x,z=actor?.z??e.z;
            if(e.type=="summon")
            {
                if(!string.IsNullOrEmpty(e.kind) && assets.TryGetValue(e.kind,out var summon))
                    Shot(ClipAt(summon.audio,0),e,"summon",e.x,e.z,.9f);
                return;
            }
            if(e.type=="heal" && e.restore1515 && e.to==listener?.id && listener!=null)
            {
                Shot(ClipAt(assets["heal"].audio,0),e,"heal",listener.x,listener.z,1f);
                return;
            }
            if(e.type=="combatReward1517")
            {
                if(listener==null || listener.id!=e.to || string.IsNullOrEmpty(e.killedId))return;
                bool minion=e.kind=="minion";
                if(!minion && e.kind!="camp" && e.kind!="crab")return;
                if(rewardTimes.TryGetValue(e.killedId,out float previous) && clock-previous<.2f)return;
                if(clock-(minion?lastMinionReward:lastMonsterReward)<(minion?.1f:.15f))return;
                if(minion)lastMinionReward=clock;else lastMonsterReward=clock;
                if(rewardTimes.Count>=256)rewardTimes.Remove(rewardTimes.First().Key);
                rewardTimes[e.killedId]=clock;
                Shot(minion?audio.minionReward:audio.monsterReward,e,"reward",e.x,e.z,minion?.32f:.42f);
                return;
            }
            var hero=string.IsNullOrEmpty(e.hero)?actor?.hero:e.hero;
            if(string.IsNullOrEmpty(hero))return;
            if(hero=="jian" || hero=="texas2")
            {
                if(actor?.hero==hero && actor.alive && actor.kind=="hero" &&
                    string.IsNullOrEmpty(snapshot.winner) && e.time-clock<=.1f)
                    RouteOperator(e,actor,snapshot);
                return;
            }
            if(e.type=="hit" && e.audioSlot<0 && listener!=null && actor==listener && !profiles.ContainsKey(hero) &&
                (e.n>0 || e.absorbed171>0) && units.ContainsKey(e.to??""))
                Shot(contactClip,e,"hit",e.x,e.z,.26f);
            if(hero=="mlynar")
            {
                string cue=e.type=="skill"?"m36Cast":e.type=="mlynarSound36"?e.key:null;
                if(cue!=null && mlynar.TryGetValue(cue,out var clip))
                    Shot(clip.path,e,"mlynar",e.x,e.z,cue=="m36Cast"?.36f:.5f);
                return;
            }
            int slot=e.audioSlot;
            if(!profiles.TryGetValue(hero,out var p))
            {
                if(actor==null || !assets.TryGetValue(hero,out var row))return;
                if(e.type=="attack" && !e.silent)Shot(ClipAt(row.audio,0),e,"attack",x,z);
                if(e.type=="skill" && slot>=0)Shot(ClipAt(row.audio,slot+1),e,"cast",x,z);
                return;
            }
            int custom=ReworkedSlot(e,hero);
            if(custom>=0)
            {
                if(actor!=null && actor.alive && actor.kind=="hero" && actor.hero==hero &&
                    clock-e.time<=.6f && !Paired(e,hero,custom,true))
                    Shot(ClipAt(p.cast,custom),e,"cast",x,z);
                return;
            }
            if(hero=="mon3tr" && (e.type=="attack" || e.type=="hit" && slot<0))
            {
                if(e.mon3trMode194=="meltdown")slot=2;
                if(e.mon3trMode194=="medical")slot=-1;
            }
            switch(e.type)
            {
                case "skill":
                    if(hero=="mon3tr" && (e.m3FxStage149i=="arrive" || e.m3FxStage149i=="return"))break;
                    if((hero=="wisdel" || hero=="logos") && Paired(e,hero,slot,false))break;
                    Shot(ClipAt(p.cast,slot),e,"cast",x,z);
                    if(hero=="dionysus" && slot==2)Shot(p.field,e,"field",x,z);
                    break;
                case "attack":
                    if(!e.silent)Shot(ClipAt(p.attack,slot+1),e,"attack",x,z);
                    break;
                case "hit":
                    if((e.n<=0 && (e.absorbed171<=0 || actor!=listener)) || slot>=3)break;
                    Shot(ClipAt(p.hit,slot+1),e,"hit",e.x,e.z,.28f);
                    if(hero=="hsguma" && slot==2)Shot(audio.shieldPulse,e,"pulse",x,z);
                    break;
                case "skillPulse":
                    if(!string.IsNullOrEmpty(p.pulse))Shot(e.index==6?ClipAt(p.attack,3):p.pulse,e,"pulse",x,z);
                    break;
                case "v23heal":
                    if(hero=="mon3tr")Shot(audio.medicalHeal,e,"heal",e.x,e.z);
                    break;
                case "v23bomb": Shot(p.bomb,e,"impact",e.x,e.z); break;
                case "v23burst": if(hero=="wang" && slot==0)Shot(p.burst,e,"burst",e.x,e.z); break;
                case "v30detonate": if(hero=="wang")Shot(p.chain,e,"chain",e.x,e.z); break;
                case "v23wave": if(hero=="dionysus" && e.pulse1511==2)Shot(ClipAt(p.cast,0),e,"wave",x,z); break;
            }
        }

        static bool LoopActive(Unit u)
        {
            switch(u.hero)
            {
                case "eyja": return u.buffs?.eyja2?.t>0;
                case "saria": return u.buffs?.saria2?.t>0;
                case "logos": return u.logos195?.Ractive==true && u.logos195.Rremaining>0;
                default:return false;
            }
        }

        AudioSource StartLoop()
        {
            if(spareLoops.Count>0)
            {
                var cached=spareLoops.Pop();
                cached.enabled=true;
                return cached;
            }
            var voice=source.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            voice.loop=true;
            return voice;
        }

        void StopLoop(AudioSource voice)
        {
            voice.Stop();
            voice.clip=null;
            voice.enabled=false;
            // Keep at most a 5v5 line-up of inactive voices on the client.
            if(spareLoops.Count<10){spareLoops.Push(voice);return;}
            if(Application.isPlaying)UnityEngine.Object.Destroy(voice);
            else UnityEngine.Object.DestroyImmediate(voice);
        }

        void UpdateLoops(Snapshot snapshot)
        {
            wantedLoops.Clear();
            foreach(var u in units.Values)
            {
                if(!u.alive || !string.IsNullOrEmpty(snapshot.winner) || !LoopActive(u))continue;
                float gain=.15f*Gain(u.x,u.z);
                if(gain<=0)continue;
                var clip=Clip(profiles[u.hero].loop);
                if(clip==null)continue;
                wantedLoops.Add(u.id);
                if(!loops.TryGetValue(u.id,out var voice))
                {
                    voice=StartLoop();
                    loops[u.id]=voice;
                }
                voice.volume=gain;
                if(voice.clip!=clip){voice.clip=clip;voice.Play();}
            }
            stoppedLoops.Clear();
            foreach(var id in loops.Keys)if(!wantedLoops.Contains(id))stoppedLoops.Add(id);
            foreach(var id in stoppedLoops){StopLoop(loops[id]);loops.Remove(id);}
        }
    }
}
