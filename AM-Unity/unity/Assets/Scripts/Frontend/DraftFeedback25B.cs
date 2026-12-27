using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    // The Windows BP owns two independent, non-looping sources. A new notification
    // replaces the old notification, never the current operator's introduction.
    public sealed partial class LanClient
    {
        AudioSource draftCue25B;
        int cueGeneration25B;
        DraftAudioState25B heard25B;
        float turnDue25B;
        int turnRevision25B;
        bool cuePending25B, cuePlaying25B;

        // The PC preview has a button bus and a combat bus, but no separate BP slider.
        // Keep the 2.5.4 gain pair (.55, .85) at the default feedback setting (55).
        float DraftVoiceLevel25B => UiLevel19A<=.55f ? UiLevel19A*(.85f/.55f) : .85f+(UiLevel19A-.55f)/3f;
        bool DraftAudible25B => PcSettingsSupported && !pcBlurred && UiLevel19A>0 && isActiveAndEnabled;

        static void ReleaseDraftClip25B(AudioSource speaker)
        {
            if(!speaker)return;
            speaker.Stop();
            var clip=speaker.clip;
            speaker.clip=null;
            if(clip)Destroy(clip);
        }

        void StopDraftCue25B()
        {
            cueGeneration25B++;
            turnDue25B=0;
            cuePending25B=cuePlaying25B=false;
            ReleaseDraftClip25B(draftCue25B);
        }

        // Only fixed internal cue names are passed here. No downloaded paths or music.
        static string CuePath25B(string key) => Path.Combine(Application.streamingAssetsPath,"DraftCues",key+".wav");

        void PlayDraftCue25B(string key)
        {
            if(!DraftAudible25B)return;
            StopDraftCue25B();
            string file=CuePath25B(key);
            if(!File.Exists(file))
            {
                if(key=="select")UiSound(UiCue.Select);
                else if(key=="cancel")UiSound(UiCue.Back);
                else if(key=="lock" || key=="allyPick" || key=="allyBan" || key=="finish")UiSound(UiCue.Confirm);
                return;
            }
            cuePending25B=true;
            StartCoroutine(LoadDraftSound21B(file,cueGeneration25B,key));
        }

        bool DraftExit25B(Rect rect)
        {
            if(!PcSettingsSupported)return PrtsButton(rect,"退出禁选");
            // Keep the existing widget and its hit testing. Only the BP cancel sound
            // should respond to this hit, not the generic Back cue as well.
            int prior=uiFrame19A;
            try { uiFrame19A=Time.frameCount; return PrtsButton(rect,"退出禁选"); }
            finally { uiFrame19A=prior; }
        }

        void DraftTile25B(ContentEntry entry)
        {
            if(PcSettingsSupported)PlayDraftCue25B("select");
            else UiSound(UiCue.Select);
            SelectDraftPreview(entry);
        }

        struct DraftAudioState25B
        {
            public string id,phase,seat;
            public int seconds,allyBan,enemyBan,allyPick,enemyPick;
            public bool ready, picked;
            public DraftAudioState25B(DraftView v,string me)
            {
                this=default;
                id=v.id;phase=v.phase;seat=v.turn?.seatId;
                seconds=(Mathf.Max(0,v.remainingMs)+999)/1000;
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
        void SyncDraftCues25B()
        {
            // Outside BP, avoid even a Unity native property read on each combat frame.
            if(draftView==null && heard25B.id==null && !cuePending25B && !cuePlaying25B)return;
            if(!PcSettingsSupported)return;
            var prior=heard25B;
            if(!DraftAudible25B)
            {
                if(cuePending25B || cuePlaying25B || turnDue25B>0)StopDraftCue25B();
            }
            else if(cuePlaying25B)
            {
                if(!draftCue25B || !draftCue25B.isPlaying || battlefield!=null || localView!=null)
                {
                    cuePlaying25B=false;
                    ReleaseDraftClip25B(draftCue25B);
                }
                else draftCue25B.volume=UiLevel19A;
            }
            if(draftView==null)
            {
                heard25B=default;
                if(prior.id!=null)
                {
                    bool loading=frontTransition || deployment!=null || room?.phase=="loading" || room?.phase=="countdown";
                    bool completed=prior.phase=="complete" || (prior.phase=="confirm" && loading);
                    if(battlefield==null && localView==null)PlayDraftCue25B(completed?"finish":"cancel");
                    else StopDraftCue25B();
                }
                return;
            }
            var now=heard25B=new DraftAudioState25B(draftView,LocalId);
            if(!DraftAudible25B)return;
            bool first=prior.id!=now.id,turn=prior.phase!=now.phase || prior.seat!=now.seat;
            string cue=null;
            if(first)cue="intro";
            else if(now.phase=="confirm" && (prior.phase!="confirm" || (!prior.ready && now.ready)))cue="lock";
            else if(prior.phase=="ban" && now.phase=="pick")cue="banComplete";
            else if(now.allyBan>prior.allyBan)cue="allyBan";
            else if(now.enemyBan>prior.enemyBan)cue="enemyBan";
            else if(now.allyPick>prior.allyPick)cue="allyPick";
            else if(now.enemyPick>prior.enemyPick)cue="enemyPick";
            else if(now.seconds!=prior.seconds && now.seconds>0 && now.seconds<=5)cue="tick";
            if(cue!=null)PlayDraftCue25B(cue);
            if(first || turn)
            {
                turnRevision25B=draftView.revision;
                turnDue25B=now.seat==LocalId && (now.phase=="ban" || now.phase=="pick") ? Time.unscaledTime+.65f : 0;
            }
            // A lock reply can update the seat before the server moves the turn.
            // Never announce a turn after a lock, expiry, or revision change.
            if(turnDue25B<=0)return;
            if(turnRevision25B!=draftView.revision || now.seconds==0 || busy ||
               (now.phase=="pick" && (now.picked || pendingLock21B!=null)))turnDue25B=0;
            else if(Time.unscaledTime>=turnDue25B)PlayDraftCue25B(now.phase=="ban"?"yourBan":"yourPick");
        }
    }
}
