using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // BP notifications play independently of the selected operator's voice.
        AudioSource draftCue, fadingDraftCue;
        float draftCueGain, draftCueAttack, fadingDraftGain;
        double draftFadeStart;
        const float DraftReleaseSeconds=.09f;
        DraftAudioState heardDraft;
        float draftTurnDue;
        int draftTurnRevision;
        bool draftCuePlaying;
        bool DraftAudible => Application.isFocused && !AudioListener.pause && UiLevel19A>0 && isActiveAndEnabled;

        void StopDraftCue(bool cancelTurn=true)
        {
            if(cancelTurn)draftTurnDue=0;
            draftCuePlaying=false;
            ClearDraftSource(draftCue);
            ClearDraftSource(fadingDraftCue);
        }

        static void ClearDraftSource(AudioSource source)
        {
            if(!source)return;
            source.Stop();
            source.clip=null;
        }

        // Match the louder ban and turn sounds to the quieter pick sounds.
        static float DraftCueGain(string key)
        {
            switch(key)
            {
                case "yourBan": case "yourPick": case "banComplete": return .23f;
                case "enemyBan": case "lock": return .27f;
                case "allyBan": case "finish": return .35f;
                case "allyPick": case "enemyPick": return .62f;
                case "select": return .36f;
                default: return 1f;
            }
        }

        void UpdateDraftGain()
        {
            float attack=draftCueAttack>0 ? Mathf.SmoothStep(0,1,
                draftCue.timeSamples/(draftCue.clip.frequency*draftCueAttack)) : 1;
            draftCue.volume=UiLevel19A*draftCueGain*attack;
            if(!fadingDraftCue || !fadingDraftCue.clip)return;
            float elapsed=(float)(AudioSettings.dspTime-draftFadeStart);
            if(elapsed>=DraftReleaseSeconds || !fadingDraftCue.isPlaying)
                ClearDraftSource(fadingDraftCue);
            else fadingDraftCue.volume=UiLevel19A*fadingDraftGain*
                Mathf.SmoothStep(1,0,elapsed/DraftReleaseSeconds);
        }

        void PlayDraftCue(string key)
        {
            if(!DraftAudible)return;
            if(key!="select" && key!="tick")draftTurnDue=0;
            var clip=Resources.Load<AudioClip>("DraftCues/"+key);
            if(!clip)return;
            // Reuse two voices so replacing a notification never cuts its main transient.
            ClearDraftSource(fadingDraftCue);
            if(draftCue && draftCue.isPlaying)
            {
                var spare=fadingDraftCue;
                fadingDraftCue=draftCue;
                fadingDraftGain=Mathf.Clamp01(draftCue.volume/UiLevel19A);
                draftFadeStart=AudioSettings.dspTime;
                draftCue=spare;
            }
            if(!draftCue)
            {
                draftCue=gameObject.AddComponent<AudioSource>();
                draftCue.playOnAwake=false;
                draftCue.spatialBlend=0;
            }
            draftCue.clip=clip;
            draftCueGain=DraftCueGain(key);
            draftCueAttack=key=="select" || key=="tick" || key=="cancel" ? 0 : .12f;
            draftCue.volume=draftCueAttack>0 ? 0 : UiLevel19A*draftCueGain;
            draftCue.Play();
            draftCuePlaying=true;
        }

        struct DraftAudioState
        {
            public string id,phase;
            public int turnIndex;
            public int seconds,allyBan,enemyBan,allyPick,enemyPick;
            public bool ready, picked;
            public DraftAudioState(DraftView v,string me)
            {
                this=default;
                id=v.id;phase=v.phase;turnIndex=v.turnIndex;

                string team="A";
                if(v.seats!=null)foreach(var row in v.seats)
                    if(row!=null && row.id==me){team=row.team;ready=row.confirmed;picked=!string.IsNullOrEmpty(row.hero);break;}
                allyBan=(team=="E"?v.bans?.E:v.bans?.A)?.Length??0;
                enemyBan=(team=="E"?v.bans?.A:v.bans?.E)?.Length??0;
                if(v.seats!=null)foreach(var row in v.seats)
                {
                    if(string.IsNullOrEmpty(row?.hero))continue;
                    if(row.team==team)allyPick++;else enemyPick++;
                }
            }
        }

        // Compare public BP snapshots for local VM, host, guest and web. Repeated
        // revisions, reconnects and API echoes must not replay earlier picks.
        void SyncDraftCues()
        {
            // Outside BP, avoid even a Unity native property read on each combat frame.
            if(draftView==null && heardDraft.id==null && !draftCuePlaying)return;
            if(draftView!=null)media?.FadeInDraftMusic();
            var prior=heardDraft;
            if(!DraftAudible)
            {
                if(draftCuePlaying || draftTurnDue>0)StopDraftCue();
            }
            else if(draftCuePlaying)
            {
                if(!draftCue || !draftCue.isPlaying || battlefield!=null || localView!=null)
                {
                    StopDraftCue(false);
                }
                else UpdateDraftGain();
            }
            if(draftView==null)
            {
                draftTurnDue=0;
                heardDraft=default;
                if(prior.id!=null)
                {
                    bool loading=frontTransition || deployment!=null || room?.phase=="loading" || room?.phase=="countdown";
                    bool completed=prior.phase=="complete" || (prior.phase=="confirm" && loading);
                    if(battlefield==null && localView==null)PlayDraftCue(completed?"finish":"cancel");
                    else StopDraftCue();
                }
                return;
            }
            var now=new DraftAudioState(draftView,LocalId);
            now.seconds=Mathf.CeilToInt(DraftSeconds);
            heardDraft=now;
            if(!DraftAudible)return;
            bool first=prior.id!=now.id,turn=prior.phase!=now.phase || prior.turnIndex!=now.turnIndex;
            string cue=null;
            // Let the music open BP on its own. Announce subsequent turns normally.
            if(first)StopDraftCue();
            else if(now.phase=="confirm" && (prior.phase!="confirm" || (!prior.ready && now.ready)))cue="lock";
            else if(prior.phase=="ban" && now.phase=="pick")cue="banComplete";
            else if(now.allyBan>prior.allyBan)cue="allyBan";
            else if(now.enemyBan>prior.enemyBan)cue="enemyBan";
            else if(now.allyPick>prior.allyPick)cue="allyPick";
            else if(now.enemyPick>prior.enemyPick)cue="enemyPick";
            else if(now.seconds!=prior.seconds && now.seconds>0 && now.seconds<=5)cue="tick";
            if(cue!=null)PlayDraftCue(cue);
            if(!first && turn)
            {
                draftTurnRevision=draftView.revision;
                draftTurnDue=DraftTurnMine && (now.phase=="ban" || now.phase=="pick") ? Time.unscaledTime+.65f : 0;
            }
            // A lock reply can update the seat before the server moves the turn.
            // Never announce a turn after a lock, expiry, or revision change.
            if(draftTurnDue<=0)return;
            if(draftTurnRevision!=draftView.revision || now.seconds==0 || DraftPending ||
               (now.phase=="pick" && now.picked))draftTurnDue=0;
            else if(Time.unscaledTime>=draftTurnDue)PlayDraftCue(now.phase=="ban"?"yourBan":"yourPick");
        }
    }
}
