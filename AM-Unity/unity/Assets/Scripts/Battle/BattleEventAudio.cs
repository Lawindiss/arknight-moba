#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    // Only optional fields already emitted by Match. CombatEvent.mode is supplied by TrioMode32.
    public partial class CombatEvent
    {
        public bool empowered, migrated, trueDamage, enemy, teleport, visiblePetDeath201;
        public string group;
        public int serial, attackId, generation;
    }

    // Only the client-visible channel and its center, never the caster's hidden coordinates.
    [Serializable] public sealed class TideWindow47
    {
        public string owner,phase;
        public float start,end,x,z;
    }

    public partial class Snapshot { public TideWindow47[] gladiiaZones171; }

    sealed partial class BattleMedia
    {
        // The mixer owns these short clips separately from BP, announced kills and court windups.
        // No user volume is baked into a cached AudioClip or left behind when a source is reused.
        const int MaxBattleCues=24;
        sealed class CueVoice
        {
            internal AudioSource channel;
            internal string owner, hero, cue, tag91, follow91;
            internal int swing91;
            internal float baseGain, until;
            internal CombatEvent tideStart;
            internal bool projectedTide;
            internal double endDsp;
            internal bool own, linked;
        }

        readonly List<CueVoice> activeCues=new List<CueVoice>(MaxBattleCues);
        readonly Stack<CueVoice> freeCues=new Stack<CueVoice>(MaxBattleCues);

        // Keep only the previously audible start, never a hidden unit or running source.
        readonly List<(string owner,CombatEvent heard,float until)> hiddenTides=new List<(string,CombatEvent,float)>(2);

        // The DSP may finish a clip while the match clock is stalled. A completed
        // cast or a silent cast must not restart on repeated snapshots.
        readonly Dictionary<string,float> closedTides=new Dictionary<string,float>(2);

        void StopCue(int index)
        {
            var v=activeCues[index];
            activeCues.RemoveAt(index);
            v.channel.Stop();
            v.channel.clip=null;
            v.tideStart=null;
            v.tag91=v.follow91=null;
            v.channel.enabled=false;
            freeCues.Push(v);
        }

        void CancelCue(string owner,string hero,string name)
        {
            for(int i=activeCues.Count-1;i>=0;i--)
            {
                var v=activeCues[i];
                if(v.owner==owner && v.hero==hero && v.cue==name)StopCue(i);
            }
        }

        void ClearBattleCues()
        {
            hiddenTides.Clear();
            while(activeCues.Count>0)StopCue(activeCues.Count-1);
        }

        void RefreshBattleCueVolume()
        {
            if(BattleLevel<=0){ClearBattleCues();RetireCourt(true);return;}
            foreach(var v in activeCues)v.channel.volume=v.baseGain*BattleLevel;
        }

        void RetireBattleCues(Snapshot snapshot)
        {
            if(BattleLevel<=0 || !string.IsNullOrEmpty(snapshot.winner)){ClearBattleCues();return;}
            double dsp=AudioSettings.dspTime;
            for(int i=activeCues.Count-1;i>=0;i--)
            {
                var v=activeCues[i];
                if(clock>=v.until || dsp>=v.endDsp)
                {
                    if(v.tideStart!=null && v.cue=="rloop")closedTides[v.owner]=v.tideStart.time;
                    StopCue(i);
                    continue;
                }
                if(!v.linked)continue;
                if(v.follow91!=null && !units.ContainsKey(v.follow91)){StopCue(i);continue;}
                if(!units.TryGetValue(v.owner,out var owner))
                {
                    if(v.tideStart!=null && v.cue=="rloop")hiddenTides.Add((v.owner,v.tideStart,v.until));
                    StopCue(i);
                }
                else if(!owner.alive || owner.hero!=v.hero)StopCue(i);
                else if(v.tideStart!=null && (TideClosed(snapshot,v.tideStart) ||
                        v.projectedTide && !HasTideWindow(snapshot,v.owner,v.tideStart.time,v.cue=="rloop")))
                    StopCue(i);
            }
            for(int i=hiddenTides.Count-1;i>=0;i--)
            {
                var paused=hiddenTides[i];
                if(clock>=paused.until){hiddenTides.RemoveAt(i);continue;}
                if(!units.TryGetValue(paused.owner,out var unit))continue;
                hiddenTides.RemoveAt(i);
                var start=TideStart(snapshot,unit,paused.heard);
                if(start!=null && start.id==paused.heard.id)BeginTide(start,unit,true);
            }
        }

        bool ReserveCue(AudioClip clip,bool own,bool linked,int sameLimit)
        {
            // Hellagur can release four distinct strokes before the first recording ends.
            int same=0,replace=-1;
            foreach(var voice in activeCues)
            {
                if(voice.channel.clip==clip && ++same>=sameLimit)return false;
            }
            if(activeCues.Count<MaxBattleCues)return true;
            if(!own && !linked)return false;
            for(int i=0;i<activeCues.Count;i++)
                if(!activeCues[i].linked && !activeCues[i].own){replace=i;break;}
            if(replace<0)return false;
            StopCue(replace);
            return true;
        }

        // Event time coalesces simultaneous contacts, even when two local presentations deliver
        // different IDs for one cast. The actor is part of every key, so mirror matches stay independent.
        void Cue(CombatEvent e,string hero,string name,Unit owner,float x,float z,float gap=.08f,
            string identity=null,int number=0,int index=0,float delay=0,float limit=0,
            bool linked=false,float level=1,float offset=0,
            BattleCue? stage91=null,string tag91=null,string follow91=null)
        {
            if(name==null || e.silent || BattleLevel<=0)return;
            BattleCue row;
            if(stage91.HasValue)row=stage91.Value;
            else if(!eventClips.TryGetValue(hero,out var bank) || !bank.TryGetValue(name,out row))return;
            float gain=Gain(x,z);
            if(!(gain>0) || !(level>0))return;
            // The core filters post-removal cues to the teams that saw the defeat.
            // Such a cue can arrive without an attached unit and is throttled per team.
            string actorId=owner?.id??e.team;
            if(string.IsNullOrEmpty(actorId) && e.visiblePetDeath201)actorId="filtered-mon3tr";
            if(string.IsNullOrEmpty(actorId))return;
            var key=(actorId,row.path,name);
            if(throttles.TryGetValue(key,out float last) && e.time-last<gap)return;
            if((!string.IsNullOrEmpty(identity) || number>0) && !Remember((actorId,identity,number,name,index)))return;
            bool own=owner!=null && listener==owner;
            AudioClip clip=Clip(row.path);
            if(!clip || !(offset>=0 && offset<clip.length) || !ReserveCue(clip,own,linked,hero=="hellagur" && name=="slash"?4:3))return;
            float duration=clip.length-offset;
            if(limit>0)duration=Mathf.Min(duration,limit);
            var voice=freeCues.Count>0?freeCues.Pop():new CueVoice{channel=source.gameObject.AddComponent<AudioSource>()};
            var channel=voice.channel;
            channel.playOnAwake=false;
            channel.enabled=true;
            channel.loop=false;
            channel.clip=clip;
            channel.time=offset;
            voice.owner=actorId;
            voice.swing91=number;
            voice.tag91=tag91;
            voice.follow91=follow91;
            voice.tideStart=hero=="gladiia" && (name=="rloop" || name=="rstart")?e:null;
            voice.projectedTide=false;
            voice.hero=hero;
            voice.cue=name;
            voice.own=own;
            voice.linked=linked;
            voice.baseGain=gain*row.volume*level;
            voice.until=clock+delay+duration;
            voice.endDsp=AudioSettings.dspTime+delay+duration;
            channel.volume=voice.baseGain*BattleLevel;
            if(delay>0)channel.PlayDelayed(delay);else channel.Play();
            if(limit>0 && duration<clip.length-offset)channel.SetScheduledEndTime(voice.endDsp);
            throttles[key]=e.time;
            activeCues.Add(voice);
            if (name==StunKey) lastStunTone=clock;
            else if (hero=="duke234" && name=="stun") lastCourtStun=clock;
#if UNITY_EDITOR
            Played++;
            LastClip=row.path;
#endif
        }

        // The server may have swapped the caster for a possessed hero in the very snapshot
        // carrying rHit and take. Trust the typed court event, never an unprojected unit.
        bool RouteBloodEvent(CombatEvent e,Unit actor,Snapshot snapshot)
        {
            if(BattleLevel<=0 || !string.IsNullOrEmpty(snapshot.winner) || e.time>clock+.1f || e.silent)return true;
            if(e.action=="amberBreak")
            {
                // Only the already team-filtered break event survives removal of a shard.
                if(!string.IsNullOrEmpty(e.from) && (e.team=="A" || e.team=="E") &&
                    (actor==null || actor.kind=="amber234"))
                    Cue(e,"duke234","amberBreak",null,e.x,e.z,.095f);
                return true;
            }
            string name;
            switch(e.action)
            {
                case "rHit":name="column250";break;
                case "hit":
                    if(e.audio250!="column250" && e.audio250!="columnPet250")return false;
                    name=e.audio250;break;
                case "r": case "take": case "return": case "guard": case "stun":
                    name=e.action;break;
                default:return false;
            }
            if(actor==null)return true;
            bool crossing=e.action=="rHit" || e.action=="take" || e.action=="return";
            Unit owner=actor;
            if(name=="columnPet250")
            {
                if(actor.kind!="spawn234" || string.IsNullOrEmpty(actor.ownerId) ||
                   !units.TryGetValue(actor.ownerId,out owner))return true;
            }
            if(owner.kind!="hero" || !owner.alive || (!crossing && name!="columnPet250" && owner.hero!="duke234"))return true;
            if(!string.IsNullOrEmpty(e.to) && !units.ContainsKey(e.to))return true;
            float gap=name=="column250"?.24f:name=="columnPet250"?.34f:name=="stun"?.17f:.095f;
            bool target=Gain(e.tx,e.tz)>Gain(e.x,e.z);
            Cue(e,"duke234",name,owner,target?e.tx:e.x,target?e.tz:e.z,gap);
            return true;
        }

        bool RouteBattleEvent(CombatEvent e,string hero,Unit actor,Snapshot s)
        {
            if(!eventClips.ContainsKey(hero) || hero=="duke234")return false;
            if(hero=="wang" && (e.type!="operator167" || e.action!="chain" && e.action!="whiteHit"))return false;
            if(e.silent || BattleLevel<=0 || e.time>clock+.1f || !string.IsNullOrEmpty(s.winner))return true;
            if(e.type=="kaltsit201" && hero=="kaltsit" && string.IsNullOrEmpty(e.owner) && actor?.hero!="kaltsit")
            {
                // A doctor in fog is never queried. Use only a projected summon or the
                // server's one authorised removal notification for the enemy observer.
                if(!ValidMonsterEvent(e))return true;
                if(actor!=null && (actor.kind!="summon" ||
                   !string.IsNullOrEmpty(actor.role) && actor.role!="kaltsit-mon3tr"))return true;
                if(!string.IsNullOrEmpty(e.to) && !units.ContainsKey(e.to))return true;
                if(e.action=="petDeath" ? e.visiblePetDeath201 :
                   (e.action=="petHit" || e.action=="petSpawn") && actor?.alive==true)
                    MonsterCue(e,actor);
                return true;
            }
            var owner=actor;
            if((e.type=="kaltsit201" || e.type=="theresisQ" || e.type=="theresisR" || e.type=="theresisE") &&
               !string.IsNullOrEmpty(e.owner))units.TryGetValue(e.owner,out owner);
            if(owner==null || owner.kind!="hero" || owner.hero!=hero || !owner.alive)return true;
            if(!string.IsNullOrEmpty(e.to) && !units.ContainsKey(e.to) &&
               e.type!="inesPlace149" && e.type!="gladiia171")return true;

            switch(hero)
            {
                case "qiubai":case "hellagur":case "chongyue":case "crownslayer":
                    FourCues(e,owner);break;
                case "talulah":TalulahCue(e,owner,s);break;
                case "kaltsit":MonsterCue(e,owner);break;
                case "ray":case "magallan":case "lee":case "skadi":TrioCue(e,owner);break;
                case "ines":InesCue(e,owner);break;
                case "wang":Cue(e,hero,e.action,owner,e.x,e.z);break;
                case "theresis":RegentCue(e,owner,actor);break;
                case "viviana":CandleCue(e,owner);break;
                case "gladiia":TideCue(e,owner,s);break;
            }
            return true;
        }

        static readonly string[] FourImpacts={"hit0","hit1","hit2","hit3"};

        void FourCues(CombatEvent e,Unit owner)
        {
            string h=owner.hero, name;
            float x=e.x,z=e.z;
            if(e.type=="skill" || e.type=="op250")
            {
                if(string.IsNullOrEmpty(e.op250))return;
                name=e.type=="skill"?e.op250:e.action;
                if(name=="smoke" && e.migrated)name="moveSmoke";
                if(e.type=="skill"){x=owner.x;z=owner.z;}
            }
            else
            {
                bool hit=e.type=="hit";
                if((!hit && e.type!="attack") || (hit && e.n<=0))return;
                int slot=e.audioSlot;
                float dx=x-owner.x,dz=z-owner.z,d2=dx*dx+dz*dz;
                bool far=h=="qiubai" && d2>25;
                bool stab=h=="qiubai" && d2<=9 && (e.id&1)!=0;
                if(hit)
                {
                    name=(uint)slot<4 && eventClips[h].ContainsKey(FourImpacts[slot])?FourImpacts[slot]:
                        far?"hitFar":stab?"hitStab":"hit";
                }
                else
                {
                    bool strong=e.empowered || h=="chongyue" && owner.op250?.activeE>0 ||
                        h=="crownslayer" && owner.op250?.activeQ>0;
                    name=strong?"strong":far?"far":stab?"stab":"attack";
                }
            }
            float scale=listener==null || owner==listener?1:.68f;
            Cue(e,h,name,owner,x,z,.065f,level:scale/Mathf.Sqrt(1+.36f*Math.Max(0,activeCues.Count-2)));
        }

        static bool SameTalulahPhase(Snapshot s,CombatEvent e,string phase)
        {
            foreach(var p in s.events)
                if(p.type=="talulah202" && p.from==e.from && p.phase==phase && !p.silent &&
                   (phase=="qHit"?p.attack188Id==e.attack188Id:Mathf.Abs(p.time-e.time)<.0001f))
                    return true;
            return false;
        }

        void TalulahCue(CombatEvent e,Unit owner,Snapshot s)
        {
            string name;
            bool impact=false;
            if(e.type=="talulah202")
            {
                switch(e.phase)
                {
                    case "wEnd":CancelCue(owner.id,owner.hero,"wShield");return;
                    case "wStart":name="wShield";break;
                    case "wSlash":name="wSlash";break;
                    case "extraStart":name=e.enemy?"qSwing":"wShield";break;
                    case "qHit":case "burn":name="qImpact";impact=true;break;
                    case "rChannel":name="rCast";break;
                    case "rainWave":name="rWave";break;
                    default:return;
                }
            }
            else if(e.type=="attack" && e.attackLaunched188)
                name=SameTalulahPhase(s,e,"qHit")?"qSwing":"basicSwing";
            else if(e.type=="hit" && (e.n>0 || e.absorbed171>0))
            {
                impact=true;
                if(e.attackLaunched188 && e.audioSlot<0 && !SameTalulahPhase(s,e,"qHit"))name="basicHit";
                else if(e.audioSlot==2)name="rImpact";
                else if(e.audioSlot==1 && SameTalulahPhase(s,e,"wSlash"))name="wImpact";
                else return;
            }
            else return;
            units.TryGetValue(e.to??"",out var target);
            Cue(e,owner.hero,name,owner,impact?(target?.x??e.x):owner.x,impact?(target?.z??e.z):owner.z,
                number:e.attack188Id,delay:name=="wImpact"?.045f:0,
                limit:name=="rCast"?5:name=="wShield"?2.5f:2,linked:name=="rCast" || name=="wShield");
        }

        static bool ValidMonsterEvent(CombatEvent e)
        {
            const string prefix="kaltsit201-pet-";
            if(e.actor!=e.from || e.life<=0 || e.generation<=0 || string.IsNullOrEmpty(e.actor) ||
               !e.actor.StartsWith(prefix,StringComparison.Ordinal) || e.actor.Length==prefix.Length ||
               float.IsInfinity(e.x) || float.IsInfinity(e.z) || float.IsNaN(e.x) || float.IsNaN(e.z))return false;
            for(int i=prefix.Length;i<e.actor.Length;i++)
                if(e.actor[i]<'0' || e.actor[i]>'9')return false;
            return true;
        }

        void MonsterCue(CombatEvent e,Unit owner)
        {
            if(e.type!="kaltsit201")return;
            var name=e.action;
            if(name=="petHit" || name=="petSpawn" || name=="petDeath")
            {
                if((string.IsNullOrEmpty(e.actor) || !units.ContainsKey(e.actor)) &&
                   !(name=="petDeath" && e.visiblePetDeath201))return;
            }
            float x=e.x,z=e.z;
            if(!string.IsNullOrEmpty(e.to) && units.TryGetValue(e.to,out var target)){x=target.x;z=target.z;}
            if(name=="petHit")
            {
                Cue(e,"kaltsit",e.trueDamage?"trueClaw":"claw",owner,x,z,number:e.attackId);
                Cue(e,"kaltsit",e.trueDamage?"trueImpact":"impact",owner,x,z,number:e.attackId);
            }
            else if(name=="petDeath")
            {
                Cue(e,"kaltsit","roar",owner,x,z);
                Cue(e,"kaltsit","explosion",owner,x,z);
            }
            else if(name=="petSpawn" || name=="healHit" || name=="qStart" || name=="eCast" || name=="rStart")
                Cue(e,"kaltsit",name,owner,x,z,number:e.attackId);
        }

        void TrioCue(CombatEvent e,Unit owner)
        {
            string hero=owner.hero;
            if(e.type=="attack" && e.attackLaunched188)
                Cue(e,hero,"swing",owner,owner.x,owner.z,number:e.attack188Id);
            else if(e.type=="hit" && e.audioSlot<0 && (e.n>0 || e.absorbed171>0))
                Cue(e,hero,"hit",owner,e.x,e.z,number:e.attack188Id);
            else if(e.type=="skadi210" && hero=="skadi")
                Cue(e,hero,e.action,owner,e.x,e.z,.075f);
            else if(e.type=="trio209" && hero!="skadi")
            {
                string key=e.action;
                if(key=="magUltimate")key=e.mode;
                else if(key=="leeCharm" && e.mode=="attach")key="attach";
                else if(key=="leeBlink" && e.mode!="land")return;
                else if(key=="rayBite" || key=="magDeploy")return; // no dedicated 2.5.4 cue
                bool impact=key=="rayHit" || key=="leeBurst" || key=="magBomb" ||
                    key=="leeField" || key=="leeBlink" || key=="attach";
                Cue(e,hero,key,owner,impact?e.tx:e.x,impact?e.tz:e.z,.1f);
            }
        }

        void InesCue(CombatEvent e,Unit owner)
        {
            string key;
            float scale=1;
            switch(e.type)
            {
                case "attack":key=e.empowered?"inesEA":"inesA";break;
                case "inesAttackHit149":key=e.empowered?"inesEH":"inesHit";break;
                case "inesCast149":key=e.slot==0?"inesQ":e.slot==1?"inesE":e.slot==2?"inesR":null;break;
                case "inesArrival149h":key="inesRH";break;
                case "inesRoot149":key="inesRoot";break;
                case "inesPlace149":key="inesPlace";break;
                case "inesPickup149":
                    if(e.teleport)return;
                    key="inesR";scale=.8f;break;
                case "hit":
                    if(e.audioSlot<0 || e.n<=0)return;
                    key=e.audioSlot==0?"inesQHit":e.empowered?"inesEH":"inesHit";
                    if(e.audioSlot!=0)scale=.875f;
                    break;
                default:return;
            }
            Cue(e,owner.hero,key,owner,e.x,e.z,level:scale);
        }

        void RegentCue(CombatEvent e,Unit owner,Unit actor)
        {
            string name,token=null;
            switch(e.type)
            {
                case "attack":
                case "hit":
                    if(!e.attackLaunched188 || e.attack188Id<=0 || actor!=owner || e.audioSlot>=0)return;
                    if(e.type=="hit" && e.n<=0)return;
                    name=e.type=="attack"?"attackSwing":"attackHit";break;
                case "theresisQ":
                    if(e.phase!="hit" || actor==null || string.IsNullOrEmpty(e.to))return;
                    name=e.clone || actor.kind=="theresisClone"?"shadeHit":"qHit";token=e.castId;break;
                case "theresisE":
                    if(e.phase=="orbLaunch" || e.phase=="orbHit")name=e.phase;
                    else if(e.phase=="orbEnd" && e.reason=="range")name="orbReach";
                    else return;
                    token=e.orbId;break;
                case "theresisR":
                    if(e.phase=="cloneSpawn")name="shadeBorn";
                    else if(e.phase=="cloneEnd" && e.reason=="defeated")name="shadeDead";
                    else return;
                    token=e.group;break;
                default:return;
            }
            Cue(e,owner.hero,name,owner,e.x,e.z,e.type=="theresisE"?.01f:.07f,token,e.attack188Id);
        }

        void CandleCue(CombatEvent e,Unit owner)
        {
            string h=owner.hero;
            if(e.type=="attack" || e.type=="hit")
            {
                if(!e.attackLaunched188 || e.attack188Id<=0 || e.audioSlot>=0)return;
                if(e.type=="hit" && e.n<=0)return;
                bool building=units.TryGetValue(e.to??"",out var u) && (u.kind=="tower" || u.kind=="base");
                if(!building && owner.viviana196?.eRemaining>0)return;
                string name=e.type=="hit"?"hit":owner.viviana196?.enlightenedRemaining>0?"strong":"swing";
                Cue(e,h,name,owner,e.x,e.z,number:e.attack188Id);
                return;
            }
            if(e.type!="viviana196")return;
            Unit target=VisibleContact(e.hitTargets);
            switch(e.phase)
            {
                case "qCast":case "eCast":case "shieldStart":
                    Cue(e,h,e.phase,owner,e.x,e.z,identity:e.castId,number:e.serial);break;
                case "qHit":
                    Cue(e,h,e.final?"qFinal":"qSlash",owner,e.x,e.z,.04f,e.castId,e.serial,e.index);
                    if(target!=null)Cue(e,h,"qImpact",owner,target.x,target.z,.04f,e.castId,e.serial,e.index);
                    break;
                case "eAttack":
                    Cue(e,h,"eAttack",owner,e.x,e.z,identity:e.castId);
                    if(target!=null)Cue(e,h,"eContact",owner,target.x,target.z,identity:e.castId);
                    break;
                case "rCharge":
                    Cue(e,h,"rCharge",owner,e.x,e.z,identity:e.castId,number:e.serial,linked:true);break;
                case "rEnd":case "rRelease":
                    CancelCue(owner.id,h,"rCharge");
                    if(e.phase=="rRelease")Cue(e,h,"rRelease",owner,e.x,e.z,identity:e.castId,number:e.serial);
                    break;
                case "rImpact":
                    if(target!=null)Cue(e,h,"rImpact",owner,target.x,target.z,identity:e.castId,number:e.serial);
                    break;
            }
        }

        void TideCue(CombatEvent e,Unit owner,Snapshot snapshot)
        {
            string h=owner.hero;
            if(e.type=="attack" && e.attackLaunched188)Cue(e,h,"a",owner,owner.x,owner.z,number:e.attack188Id);
            else if(e.type=="hit" && e.audioSlot<0 && e.n>0)Cue(e,h,"hit",owner,e.x,e.z,number:e.attack188Id);
            else if(e.type=="gladiia171")
            {
                // A catch-up packet can contain both a start and its cancellation.
                if((e.stage=="rWindup" || e.stage=="rStart") && TideClosed(snapshot,e))return;
                switch(e.stage)
                {
                    case "qCast":case "eCast":
                        Cue(e,h,e.stage=="qCast"?"q":"e",owner,owner.x,owner.z,
                            delay:Mathf.Max(0,.1f-(clock-e.time)),linked:true);break;
                    case "qHit":case "eHit":Cue(e,h,e.stage=="qHit"?"qhit":"ehit",owner,e.x,e.z);break;
                    case "rWindup":Cue(e,h,"rstart",owner,e.x,e.z,linked:true);break;
                    case "rStart":BeginTide(e,owner);break;
                    case "rPulse":Cue(e,h,"rhit",owner,e.x,e.z);break;
                    case "rEnd":case "rCancel":
                        CancelCue(owner.id,h,"rloop");
                        CancelCue(owner.id,h,"rstart");
                        if(e.stage=="rEnd")Cue(e,h,"rend",owner,e.x,e.z);
                        break;
                }
            }
        }

        // The original R bed is one 4.48s recording. It must stop even if a final event is lost.
        void BeginTide(CombatEvent e,Unit owner,bool interrupted=false)
        {
            float elapsed=Mathf.Max(0,clock-e.time);
            float remaining=(e.duration>0?e.duration:4.5f)-elapsed;
            if(remaining<=0)return;
            foreach(var v in activeCues)if(v.owner==owner.id && v.cue=="rloop")return;
            // Only this exact interrupted cast may reuse its original event timestamp.
            Cue(e,"gladiia","rloop",owner,e.x,e.z,gap:interrupted?0:.08f,limit:remaining,linked:true,offset:elapsed);
        }

        CombatEvent TideStart(Snapshot s,Unit u,CombatEvent heard=null)
        {
            if(u.kind!="hero" || u.hero!="gladiia" || !u.alive)return null;
            for(int i=(s.events?.Length??0)-1;i>=0;i--)
            {
                var e=s.events[i];
                if(e.type!="gladiia171" || e.from!=u.id || e.time>clock)continue;
                if(e.stage=="rCancel" || e.stage=="rEnd" || e.stage=="rWindup")return null;
                if(e.stage=="rStart")return e;
                if(e.stage=="rPulse" && e.silent)return null;
            }
            // Continuous replay sends only new events. A pulse alone is never proof.
            if(s.gladiiaZones171!=null)
                foreach(var z in s.gladiiaZones171)
                    if(ActiveTide(z) && z.owner==u.id)
                    {
                        if(heard!=null)return Mathf.Abs(z.start-heard.time)<.01f?heard:null;
                        // Prime may not have the old packet. Use the visible channel as an audio
                        // timestamp only. Never append to snapshot.events or advance the cursor.
                        return new CombatEvent{from=u.id,hero=u.hero,time=z.start,duration=z.end-z.start,x=z.x,z=z.z};
                    }
            return null;
        }

        bool ActiveTide(TideWindow47 z) =>
            z!=null && !string.IsNullOrEmpty(z.owner) && z.phase=="channel" &&
            z.start<=clock && clock<z.end && z.end-z.start<=4.51f;

        bool TideClosed(Snapshot s,CombatEvent start)
        {
            // Control messages stop the old bed even past the one-shot age filter.
            for(int i=(s.events?.Length??0)-1;i>=0;i--)
            {
                var e=s.events[i];
                if(e.time<start.time || e.time>clock || e.from!=start.from || e.type!="gladiia171")continue;
                if(e.stage=="rCancel" || e.stage=="rEnd")return true;
            }
            return false;
        }

        bool HasTideWindow(Snapshot s,string owner,float start,bool bed)
        {
            if(s.gladiiaZones171!=null)
                foreach(var z in s.gladiiaZones171)
                    if(ActiveTide(z) && z.owner==owner && (!bed || Mathf.Abs(z.start-start)<.01f))return true;
            return false;
        }

        // Run after ordinary events. A first visible frame can arrive well after rStart.
        // Seek only the public bed, never the elapsed pulses or the windup.
        void SyncTideWindows(Snapshot s)
        {
            if(s.gladiiaZones171==null || !string.IsNullOrEmpty(s.winner))return;
            foreach(var z in s.gladiiaZones171)
            {
                if(!ActiveTide(z) || !units.TryGetValue(z.owner,out var owner) || !owner.alive ||
                   owner.hero!="gladiia" || owner.kind!="hero")continue;
                bool playing=false;
                foreach(var v in activeCues)
                    if(v.tideStart!=null && v.owner==z.owner)
                    {
                        v.projectedTide=true;
                        if(v.cue=="rloop")playing=true;
                    }
                if(playing || !(Gain(z.x,z.z)>0) ||
                   closedTides.TryGetValue(z.owner,out float done) && Mathf.Abs(done-z.start)<.01f)continue;
                var start=TideStart(s,owner);
                if(start==null || start.silent)
                {
                    // Once explicitly suppressed, an event-free return from brush
                    // must not turn this same cast into an audible one.
                    closedTides[z.owner]=z.start;
                    continue;
                }
                if(Mathf.Abs(start.time-z.start)>=.01f)continue;
                BeginTide(start,owner,true);
                foreach(var v in activeCues)
                    if(v.tideStart==start)v.projectedTide=true;
            }
        }

        void ResumeTide(Snapshot s)
        {
            if(suspended || BattleLevel<=0 || s==null || !string.IsNullOrEmpty(s.winner))return;
            foreach(var u in units.Values)
            {
                var e=TideStart(s,u);
                if(e!=null)BeginTide(e,u);
            }
        }
    }
}
#endif
