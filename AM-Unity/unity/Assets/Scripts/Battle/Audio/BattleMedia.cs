using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using GroundSight=System.Func<float,float,AshLan.WorldEffect[],bool>;

namespace AshLan
{
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
    public partial class CombatEvent { public bool equip212; }
#endif
    [Serializable] class MediaRow { public string id,icon,voice; public string[] audio; }
    [Serializable] class MediaTable { public MediaRow[] heroes,items,summons; }
    [Serializable] class SoundProfile
    {
        public string id,loop,field,pulse,bomb,burst,chain;
        public string[] cast,attack,hit;
    }
    [Serializable] class NamedClip { public string id,path; }
    [Serializable] class BattleAudioTable { public SoundProfile[] heroes; public NamedClip[] mlynar,jian,texas2,duke234,viviana,theresis,amiya; public string shieldPulse,medicalHeal,minionReward,monsterReward; }
    [Serializable] public class TimedAudioBuff { public float t; }
    [Serializable] public partial class AudioBuffs { public TimedAudioBuff eyja0,eyja2,saria2,red,blue,ines1; }
    [Serializable] public sealed class StatusBuff
    {
        public string key,item,sourceHero,spell;
        public float t,duration;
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
        readonly Dictionary<string,NamedClip> mlynar,jian,texas2,courtClips;
        readonly BattleAudioTable audio;
        readonly AudioSource source;
        readonly BrushHitAudio brushSound;
        int lastBrushSound;
        internal void ReleaseBrushSound()=>brushSound.Dispose();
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

        internal float BattleLevel { get; private set; }=1f;
        internal void SetBattleLevel(float level)
        {
            float prior=BattleLevel;
            BattleLevel=Mathf.Clamp01(level);
            brushSound.SetLevel(BattleLevel);
            source.volume=BattleLevel;
            if(northCharge){if(BattleLevel<=0)northCharge.Stop();else if(prior>0)northCharge.volume*=BattleLevel/prior;}
            // Shared channels can outlive a volume change on desktop and mobile.
            // Keep the event cursor and announcement list intact when muted.
            if(BattleLevel<=0)
            {
                source.Stop();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                swings91.Clear();
#endif
                while(operatorVoices.Count>0)StopVoice(operatorVoices.Count-1);
                RetireCourt(true);
                StopBattleLoops();
            }
            else if(prior>0 && prior!=BattleLevel)
            {
                float scale=BattleLevel/prior;
                foreach(var v in operatorVoices)v.source.volume=v.level*BattleLevel;
                foreach(var v in courtVoices)v.source.volume*=scale;
                foreach(var v in loops.Values)v.volume*=scale;
            }
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            RefreshBattleCueVolume();
            if(BattleLevel<=0)RefreshItems(null);
            else if(prior>0 && prior!=BattleLevel)
                foreach(var v in itemVoices)if(v!=null && v.outcome!=null)v.channel.volume*=BattleLevel/prior;
            #endif
        }

        public BattleMedia(GameObject root)
        {
            brushSound=new BrushHitAudio(root);
            source=root.AddComponent<AudioSource>();
            source.playOnAwake=false;
            var table=JsonUtility.FromJson<MediaTable>(Resources.Load<TextAsset>("BattleMedia").text);
            foreach(var row in table.heroes.Concat(table.items).Concat(table.summons))assets[row.id]=row;
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            foreach(var row in table.items)equipmentIds132.Add(row.id);
            PrepareStunTone();
#endif
            audio=JsonUtility.FromJson<BattleAudioTable>(Resources.Load<TextAsset>("BattleAudio").text);
            profiles=audio.heroes.ToDictionary(row=>row.id);
            if(profiles.TryGetValue("wisdel",out var shortHit))contactClip=ClipAt(shortHit.hit,0);
            mlynar=audio.mlynar.ToDictionary(row=>row.id);
            jian=audio.jian.ToDictionary(row=>row.id);
            texas2=audio.texas2.ToDictionary(row=>row.id);
            courtClips=(audio.duke234??Array.Empty<NamedClip>()).ToDictionary(row=>row.id);
            foreach(var entry in new[]{("viviana",audio.viviana),("theresis",audio.theresis),("amiya",audio.amiya)})
                if(entry.Item2!=null)eventAudio[entry.Item1]=entry.Item2.ToDictionary(row=>row.id,row=>row.path);
        }

        struct LoadingIcon { public string path; public ResourceRequest request; }
        readonly List<LoadingIcon> loadingIcons=new List<LoadingIcon>(10);
        int lastIconRequestFrame=-1;

        string IconPath(string key)
        {
            return !string.IsNullOrEmpty(key) && assets.TryGetValue(key,out var row)?row.icon:null;
        }

        public Texture2D Icon(string key)=>
            key=="patriot"?NorthAssets.Pic("avatar"):LoadIcon(IconPath(key));

        public Texture2D LoadIcon(string path)
        {
            if(string.IsNullOrEmpty(path))return null;
            if(!icons.TryGetValue(path,out var icon))icons[path]=icon=Resources.Load<Texture2D>(path);
            return icon;
        }

        ResourceRequest QueueTexture(string path)
        {
            if(string.IsNullOrEmpty(path) || icons.ContainsKey(path))return null;
            foreach(var job in loadingIcons)
                if(job.path==path)return job.request;
            var request=Resources.LoadAsync<Texture2D>(path);
            loadingIcons.Add(new LoadingIcon{path=path,request=request});
            return request;
        }

        public void QueueItemIcon(string id)=>QueueTexture(IconPath(id));

        // The deployment coroutine can wait for a small, known set. Reuse any
        // request already issued by the UI and keep the scroll budget separate.
        public void QueueDockIcons(List<ResourceRequest> requests,string hero,string[] summons)
        {
            if(string.IsNullOrEmpty(hero))return;
            void Queue(string path)
            {
                var request=QueueTexture(path);
                if(request!=null && !requests.Contains(request))requests.Add(request);
            }
            Queue(IconPath(hero));
            for(int i=0;i<(LanClient.HasCommand(hero)?4:3);i++)Queue("SkillIcons/"+hero+"_"+i);
            if(summons!=null)
                for(int i=0;i<2 && i<summons.Length;i++)
                    if(!string.IsNullOrEmpty(summons[i]))Queue("FrontEnd/"+summons[i]);
            Queue("SkillIcons/recall");
            Queue(hero=="silence2"?"SkillIcons/drone":"SkillIcons/restore");
        }

#if UNITY_STANDALONE_WIN || UNITY_ANDROID
        readonly HashSet<string> equipmentIds132=new HashSet<string>(StringComparer.Ordinal);

        // Equipment can also be opened through a recipe or a scoreboard before
        // the shop has ever been drawn. Warm the original paths in small batches,
        // without delaying the roster or a deployment. Upgrades share textures.
        internal System.Collections.IEnumerator WarmEquipment132()
        {
            yield return null;
            var batch=new List<(string path,ResourceRequest request)>(4);
            void Adopt()
            {
                foreach(var pair in batch)
                    if(pair.request.asset is Texture2D image)icons[pair.path]=image;
                batch.Clear();
            }
            var unique=new HashSet<string>(StringComparer.Ordinal);
            foreach(var id in equipmentIds132)
            {
                var path=IconPath(id);
                if(string.IsNullOrEmpty(path) || !unique.Add(path) || icons.ContainsKey(path))continue;
                var request=Resources.LoadAsync<Texture2D>(path);
                request.priority=-10;
                batch.Add((path,request));
                if(batch.Count<4)continue;
                foreach(var pair in batch)if(!pair.request.isDone)yield return pair.request;
                Adopt();
                yield return null;
            }
            foreach(var pair in batch)if(!pair.request.isDone)yield return pair.request;
            Adopt();
        }
#endif

        public Texture2D VisibleIcon(string key)
        {
            if(key=="patriot")return Icon(key);
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(!string.IsNullOrEmpty(key) && equipmentIds132.Contains(key))return Icon(key);
#endif
            // Only non-equipment images use the one-request-per-frame queue.
            return VisibleTexture(IconPath(key));
        }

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
            int before=loadingIcons.Count;
            QueueTexture(path);
            if(loadingIcons.Count>before)lastIconRequestFrame=Time.frameCount;
            return null;
        }

        AudioSource draftMusic;
        const float DraftMusicGain=.3f;
        float draftMusicFade;

        internal void SetDraftMusic(bool play)
        {
            if(!play)
            {
                if(draftMusic!=null)draftMusic.Stop();
                return;
            }
            if(draftMusic==null)
            {
                draftMusic=source.gameObject.AddComponent<AudioSource>();
                draftMusic.playOnAwake=false;
                draftMusic.loop=true;
                draftMusic.spatialBlend=0;
                draftMusic.clip=Resources.Load<AudioClip>("Audio/Radiant");
            }
            if(!draftMusic.clip)return;
            // Give the streaming decoder a head start before the first audio buffer.
            draftMusicFade=0;
            draftMusic.volume=0;
            draftMusic.PlayScheduled(AudioSettings.dspTime+.2);
        }

        internal void FadeInDraftMusic()
        {
            if(draftMusicFade>=1 || !draftMusic || !draftMusic.isPlaying)return;
            // Follow actual playback so a slow first load cannot skip the fade.
            float seconds=draftMusic.timeSamples/(float)draftMusic.clip.frequency;
            // Radiant has a short accent at 2.9 s. Ease it down during the
            // opening fade and release before restoring the normal mix.
            float attack=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.78f,2.91f,seconds));
            float release=1-Mathf.InverseLerp(2.92f,3.55f,seconds);
            float accentGain=1-.59f*attack*release*release;
            draftMusicFade=Mathf.SmoothStep(0,1,seconds/4f)*accentGain;
            draftMusic.volume=DraftMusicGain*selectionGain*draftMusicFade;
        }

        AudioSource selection;
        float selectionGain=1;

        public void SetMix(float combat,float prompts)
        {
            selectionGain=prompts;
            if(draftMusic!=null)draftMusic.volume=DraftMusicGain*selectionGain*draftMusicFade;
            if(selection!=null)selection.volume=.75f*selectionGain;
            SetBattleLevel(combat);
        }

        string voicedHero;
        public void StopSelection()
        {
            voicedHero=null;
            if(selection==null)return;
            selection.Stop();
            selection.clip=null;
        }

        public void PlaySelection(string hero)
        {
            if(voicedHero==hero)return;
            StopSelection();
            if(suspended || !assets.TryGetValue(hero,out var row) || string.IsNullOrEmpty(row.voice))return;
            var clip=Clip(row.voice);
            if(clip==null)return;
            if(selection==null)
            {
                selection=source.gameObject.AddComponent<AudioSource>();
                selection.playOnAwake=false;
                selection.volume=.75f*selectionGain;
            }
            voicedHero=hero;
            selection.clip=clip;
            selection.Play();
        }

        void StopBattleLoops()
        {
            foreach(var voice in loops.Values)StopLoop(voice);
            loops.Clear();
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            wantedLoops.Clear();
            stoppedLoops.Clear();
            #endif
        }

        public void Reset()
        {
            lastBrushSound=0;
            brushSound.Reset();
            lastNorthCue.Clear();if(northCharge)northCharge.Stop();
            StopSelection();
            lastEvent=0;
            clock=-1;
            source.Stop();
            lastEliminationTone=float.NegativeInfinity;eliminations.Clear();
            ResetOperatorAudio();
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            ClearBattleCues();
            closedTides.Clear();
            ResetStunTone();
            hammerUntil91.Clear();
            swings91.Clear();
            RefreshItems(null);
            #endif
            StopBattleLoops();
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            listener=null;
            units.Clear();
            #endif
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
            foreach(var hit in snapshot.brushHits??Array.Empty<BrushHit>())
                if(hit!=null)lastBrushSound=Math.Max(lastBrushSound,hit.seq);
            Play(snapshot,self);
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            ResumeTide(snapshot);
            #endif
        }

        public void Suspend(bool inactive,Snapshot snapshot,string self)
        {
            suspended=inactive;
            if(inactive)Reset();
            else Prime(snapshot,self);
        }

#if UNITY_STANDALONE_WIN || UNITY_ANDROID
        // Authoritative item outcomes only. Never infer a success from a click, a hit or an item slot.
        // Source: release 2.5.4 installEquipmentFeedback212, local types plus delayed redemption.
        static (string path,float life) EquipmentSkin(string kind)
        {
            switch(kind)
            {
                case "actualize":
                    return ("Audio/c78e4bef442252ed27c2daeebcdaa6686ca76fe9196c49bf4a9bbe8dcb2dcbf5",0.67f);
                case "artsElixir":
                    return ("Audio/4c1a49b3a1f8e2f6717d5a6e2cdfa048397ebd23cb49708c058da2725d3cd145",0.6f);
                case "cleanse":case "mikael":
                    return ("Audio/1cb1812c4da12e2203078cf6f630e5e6a31fee2ad7708075c12f2907e6c3c9d6",0.61f);
                case "ghostblade":case "rally":
                    return ("Audio/6bdc5c3bd0b382d658868e6ee440983797487f8d514531506cf2528d1ca3c8e0",0.51f);
                case "gunblade":
                    return ("Audio/71d65ef36465563fe1a76c7f2f220f85288a18d7362fbc06e423316489a58806",0.32f);
                case "healArea":
                    return ("Audio/1cb1812c4da12e2203078cf6f630e5e6a31fee2ad7708075c12f2907e6c3c9d6",0.7f);
                case "ironElixir":
                    return ("Audio/10466d6e1e40b9750e04e33831e11b538cc9a347d4299f7c71ce5b2fdca8dec0",0.7f);
                case "locket":
                    return ("Audio/10466d6e1e40b9750e04e33831e11b538cc9a347d4299f7c71ce5b2fdca8dec0",0.67f);
                case "potion":case "refill":
                    return ("Audio/7727dd5591cd8c45894f3c0bf29c06d3e130091494384a9ced422cb6e7f112d0",0.68f);
                case "profane":
                    return ("Audio/a255f249ce01e4854444fb71066a13b8a42623024c73a9fd78f04cd45e25ada0",0.43f);
                case "randuin":
                    return ("Audio/e790974ff922443a8875d7f9bc051f0a1f82597beef062c278208b8cf694cc8f",0.56f);
                case "ravenous":case "tiamat":
                    return ("Audio/39e398e617afeb74d34760a54fc6a32242b3898e727a5aaf4bb2392f44a20e1f",0.41f);
                case "redemption":
                    return ("Audio/dc26d2d754e0c89e01405096e61bf41e796465674f8d5c2a72c4857eeda08ca9",2.5f);
                case "rocket":
                    return ("Audio/59efc0a787aa075262736af718234aab6879852cea6c110d2288d773a11e265e",0.42f);
                case "stasis":
                    return ("Audio/10466d6e1e40b9750e04e33831e11b538cc9a347d4299f7c71ce5b2fdca8dec0",2.5f);
                case "stride":
                    return ("Audio/4c1941b56bb07907f52ee4d0d0827ba3c240fc8bbc6d2c02c2ecf95b4292c421",0.42f);
                case "supportWard":
                    return ("Audio/eed4633ac1d2c2ad0ddaf51460742d81bcd696273e5cf2893a488d11b2ee3dab",0.58f);
                case "titanic":case "wrathElixir":
                    return ("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1",0.58f);
                case "vow":
                    return ("Audio/6988d3b9e098431b6c9a6b376ef678542ffb40b5bf6ea688619277fa8d6a9545",0.62f);
                default:return (null,0f);
            }
        }

        sealed class ItemVoice
        {
            internal AudioSource channel;
            internal CombatEvent outcome;
            internal double end;
            internal float gain;
        }

        // Keep the old six-item limit independent of combat channels and their priority rules.
        readonly ItemVoice[] itemVoices=new ItemVoice[6];

        bool ItemVisible(Snapshot view,CombatEvent e,bool starting,GroundSight sight)
        {
            if(string.IsNullOrEmpty(e.from) || !units.TryGetValue(e.from,out var owner) || owner.kind!="hero")return false;
            bool area=e.kind=="redemption" || e.kind=="healArea";
            if(starting && !owner.alive && !area)return false;
            if(e.kind=="gunblade" || e.kind=="mikael" || e.kind=="vow")
            {
                if(string.IsNullOrEmpty(e.to) || !units.TryGetValue(e.to,out var target))return false;
                if(e.kind=="gunblade" ? target.team==owner.team : target.team!=owner.team)return false;
            }
            if(!area && e.kind!="supportWard" || area && owner==listener)return true;
            if(sight!=null)return view.vision!=null && sight(e.x,e.z,view.vision);
            foreach(var circle in view.vision??Array.Empty<WorldEffect>())
            {
                if(circle==null || !(circle.r>=0))continue;
                float dx=circle.x-e.x,dz=circle.z-e.z;
                if(dx*dx+dz*dz<=circle.r*circle.r)return true;
            }
            return false;
        }

        void RefreshItems(Snapshot view,GroundSight sight=null)
        {
            double now=AudioSettings.dspTime;
            foreach(var v in itemVoices)
            {
                if(v==null || v.outcome==null)continue;
                if(view==null || now>=v.end || !ItemVisible(view,v.outcome,false,sight))
                {
                    v.channel.Stop();
                    v.channel.clip=null;
                    v.channel.enabled=false;
                    v.outcome=null;
                }
                else v.channel.volume=v.gain*BattleLevel*Mathf.Clamp01((float)(v.end-now)/.045f);
            }
        }

        void PlayItem(Snapshot view,CombatEvent e,GroundSight sight)
        {
            if(!e.equip212 || e.silent)return;
            var skin=EquipmentSkin(e.kind);
            float age=clock-e.time;
            if(skin.path==null || !(age>-.1f && age<.85f && age<skin.life) || !ItemVisible(view,e,true,sight))return;
            bool ownCast=e.kind=="redemption" && e.from==listener.id;
            float dx=listener.x-e.x,dz=listener.z-e.z;
            float distance=Mathf.Sqrt(dx*dx+dz*dz);
            if(!(distance<float.PositiveInfinity) || !ownCast && distance>52f)return;
            for(int i=0;i<itemVoices.Length;++i)
            {
                var v=itemVoices[i];
                if(v!=null && v.outcome!=null)continue;
                var clip=Clip(skin.path);
                if(!clip || !(clip.length>0))return;
                if(v==null)itemVoices[i]=v=new ItemVoice{channel=source.gameObject.AddComponent<AudioSource>()};
                v.outcome=e;
                v.end=AudioSettings.dspTime+Mathf.Min(clip.length,.85f);
                v.gain=.30f*Mathf.Max(ownCast?.46f:.09f,1f-distance/55f);
                var ch=v.channel;
                ch.playOnAwake=false;
                ch.enabled=true;
                ch.loop=false;
                ch.clip=clip;
                ch.time=0;
                ch.volume=v.gain*BattleLevel;
                ch.Play();
                if(clip.length>.85f)ch.SetScheduledEndTime(v.end);
                return;
            }
        }

        public void Play(Snapshot snapshot,string self)=>Play(snapshot,self,false);

        internal void Play(Snapshot snapshot,string self,bool liveItems,GroundSight sight=null)
#else
        public void Play(Snapshot snapshot,string self)
#endif
        {
            if(suspended || snapshot==null)return;
            if(clock>=0 && snapshot.time<clock){Prime(snapshot,self);return;}
            clock=snapshot.time;
            units.Clear();
            foreach(var u in snapshot.units??Array.Empty<Unit>())
                if(u!=null&&!string.IsNullOrEmpty(u.id))units[u.id]=u;
            units.TryGetValue(self??"",out listener);
            foreach(var hit in snapshot.brushHits??Array.Empty<BrushHit>())
            {
                if(hit==null || hit.seq<=lastBrushSound)continue;
                lastBrushSound=hit.seq;
                if(listener!=null && BattleLevel>0 && BrushImpact.Fresh(hit,snapshot))
                    brushSound.Play(hit.kind,hit.area);
            }
            BeginOperatorFrame(snapshot);
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            RetireBattleCues(snapshot);
            bool items=liveItems && BattleLevel>0 && listener!=null && listener.id==self &&
                       listener.kind=="hero" && string.IsNullOrEmpty(snapshot.winner);
            RefreshItems(items?snapshot:null,sight);
            PruneStages91(items);
            #endif
            while(pairTimes.Count>0 && clock-pairTimes.Peek().Item4>1.5f)pairs.Remove(pairTimes.Dequeue());
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e.id<=lastEvent)continue;
                lastEvent=e.id;
                if(e.type=="heroKill36"){RecordElimination(e,self,snapshot);continue;}
                // Consume the packet while muted so re-enabling never replays history.
                if(BattleLevel<=0)continue;
                #if UNITY_STANDALONE_WIN || UNITY_ANDROID
                if(items && e.type=="equipment160"){PlayItem(snapshot,e,sight);continue;}
                #endif
                if(clock-e.time>.7f)continue;
                units.TryGetValue(e.from??"",out var actor);
                #if UNITY_STANDALONE_WIN || UNITY_ANDROID
                // The two charge cues are part of the replicated cast, independent of solo item audio.
                bool solarCharge=actor?.hero=="nearl2" && e.type=="operator167" && e.slot==2 &&
                                 (e.action=="rCharge" || e.action=="rChargeEnd");
                if((items || solarCharge) && StageEvent91(e,actor,snapshot))continue;
                #endif
                if(NorthCue(e,actor))continue;
                Route(e,actor,snapshot);
            }
            ExpireEliminations();
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
            ObserveStuns(snapshot);
#endif
            if(BattleLevel<=0)return;
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(items)TickSwings91();
            SyncTideWindows(snapshot);
            #endif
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
                #if UNITY_STANDALONE_WIN || UNITY_ANDROID
                if(stages91.TryGetValue(u.hero,out var localBank))
                    foreach(var clip in localBank.Values)paths.Add(clip.path);
                if(eventClips.TryGetValue(u.hero,out var phaseBank))
                    foreach(var clip in phaseBank.Values)paths.Add(clip.path);
                #endif
                if(u.hero=="duke234")foreach(var cue in courtClips.Values)paths.Add(cue.path);
                if(eventAudio.TryGetValue(u.hero,out var bank))
                {
                    paths.UnionWith(bank.Values);
                    continue;
                }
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
            float gap=phase=="hit"?.07f:phase=="pulse"?.06f:phase=="operatorCast"?.025f:0;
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
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(e.type=="duke234" && RouteBloodEvent(e,actor,snapshot))return;
            #endif
            if(e.type=="duke234"){CourtSound(e,actor,snapshot);return;}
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
            if(eventAudio.TryGetValue(hero,out var bank))
            {
                if(actor!=null && actor.alive && (actor.hero==hero || hero=="theresis" && actor.kind=="theresisClone") &&
                    string.IsNullOrEmpty(snapshot.winner) && e.time-clock<=.1f)
                    RouteSkillSound(hero,bank,actor,e);
                return;
            }
            #if UNITY_STANDALONE_WIN || UNITY_ANDROID
            if(RouteBattleEvent(e,hero,actor,snapshot))return;
            #endif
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
            if(hero=="eyja")
            {
                if(e.type=="springBoard125"){Shot(ClipAt(p.cast,2),e,"cast",e.x,e.z,.37f);return;}
                if(e.type=="springBite125"){Shot(ClipAt(p.attack,0),e,"attack",e.ox,e.oz,.24f);return;}
                if(e.type=="springFire125"){Shot(ClipAt(p.attack,3),e,"pulse",e.ox,e.oz,.21f);return;}
            }
            int special=SkillEventRouter.OperatorCastSlot(e);
            if(special>=0)
            {
                // One fan of charms or a group of returning drones shares one onset.
                if(actor!=null && actor.alive && string.IsNullOrEmpty(snapshot.winner) &&
                    (actor.kind=="hero" && actor.hero==hero || SkillEventRouter.VisibleMon3tr(e,actor)))
                    Shot(ClipAt(p.cast,special),e,"operatorCast",x,z);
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
                    if((e.n<=0 && (e.absorbed171<=0 || actor!=listener)) || slot>=SkillLibrary.MaxSkills)break;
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
                voice.volume=gain*BattleLevel;
                if(voice.clip!=clip){voice.clip=clip;voice.Play();}
            }
            stoppedLoops.Clear();
            foreach(var id in loops.Keys)if(!wantedLoops.Contains(id))stoppedLoops.Add(id);
            foreach(var id in stoppedLoops){StopLoop(loops[id]);loops.Remove(id);}
        }
    }
}
