using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // BP notifications play independently of the selected operator's voice.
        AudioSource draftCue;
        DraftAudioState heardDraft;
        float draftTurnDue;
        int draftTurnRevision;
        bool draftCuePlaying;
        bool DraftAudible => Application.isFocused && !AudioListener.pause && UiLevel19A>0 && isActiveAndEnabled;

        void StopDraftCue(bool cancelTurn=true)
        {
            if(cancelTurn)draftTurnDue=0;
            draftCuePlaying=false;
            if(!draftCue)return;
            draftCue.Stop();
            draftCue.clip=null;
        }

        void PlayDraftCue(string key)
        {
            if(!DraftAudible)return;
            StopDraftCue(key!="select" && key!="tick");
            var clip=Resources.Load<AudioClip>("DraftCues/"+key);
            if(!clip)return;
            if(!draftCue)
            {
                draftCue=gameObject.AddComponent<AudioSource>();
                draftCue.playOnAwake=false;
                draftCue.spatialBlend=0;
            }
            draftCue.clip=clip;
            draftCue.volume=UiLevel19A;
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
                else draftCue.volume=UiLevel19A;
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
