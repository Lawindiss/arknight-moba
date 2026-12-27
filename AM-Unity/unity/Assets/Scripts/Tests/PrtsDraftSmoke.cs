#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Opt-in Windows capture via the same local VM, pick/confirm handlers,
        // public draft seats and deployment coroutine as the desktop client.
        IEnumerator PrtsDraftSmoke(string folder)
        {
            string heroBefore=options.hero,teamBefore=options.team,mapBefore=options.map;
            var oldSkills=options.summons;
            bool record=options.record,training=options.training,draft=options.draft;
            options.team="A";options.map="sanctuary-forest-185";options.hero="chen";
            options.draft=true;options.record=options.training=false;
            options.summons=new[]{"flash","heal"};
            LaunchDeployment(false);
            float deadline=Time.realtimeSinceStartup+60;
            while((frontTransition || draftView==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            if(draftView?.phase!="ban" || draftView.turn?.seatId!=LocalId)
            {FailSmoke("BP opening "+notice);yield break;}
            yield return new WaitForEndOfFrame();
            bool banSeen=false,picked=false,enemy=false;
            int bans=0;
            while(draftView!=null && draftView.phase!="confirm" && Time.realtimeSinceStartup<deadline)
            {
                if(draftView.turn?.seatId!=LocalId)
                {
                    if(!enemy && draftView.turn?.team=="E")
                    {
                        yield return new WaitForEndOfFrame();
                        SaveFrontFrame(folder,"41-draft-red");enemy=true;
                    }
                    // Advance the test VM clock only. Never change the system
                    // time or bypass the real AI choice and validation logic.
                    typeof(EmbeddedMatch).GetMethod("Call",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                        .Invoke(localMatch,new object[]{null,"(()=>{const prev=Date.now;Date.now=()=>prev()+3200;})()"});
                    AdvanceDraft();
                    yield return null;
                    continue;
                }
                bool ban=draftView.phase=="ban";
                string id=ban?Array.Find(draftView.available,k=>k!="chen" && k!="amiya" && k!="weedy"):
                    DraftContains(draftView.available,"chen")?"chen":draftView.available[0];
                SelectDraftPreview(DraftEntry(id));
                var art=RequestPrts(id);
                if(art?.request!=null)yield return art.request;
                yield return new WaitForEndOfFrame();
                if(art?.tex==null || media.Icon(id)==null || art.tex==media.Icon(id))
                {FailSmoke("BP portrait "+id);yield break;}
                if(ban && !banSeen)
                {
                    SaveFrontFrame(folder,"40-draft-ban");banSeen=true;
                    draftScroll.y=10000;
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"45-draft-roster");
                    draftScroll=Vector2.zero;
                }
                if(!ban){SaveFrontFrame(folder,"42-draft-pick");picked=true;}
                int revision=draftView.revision;
                SubmitDraftAction();
                if(draftView==null || draftView.revision<=revision || DraftContains(draftView.available,id))
                {FailSmoke("BP turn "+id+" "+notice);yield break;}
                if(ban)bans++;
                yield return null;
            }
            if(draftView?.phase!="confirm" || !enemy || !picked || bans!=3 ||
                draftView.bans?.A?.Length!=3 || draftView.bans.E?.Length!=3 ||
                Array.Exists(draftView.seats,e=>string.IsNullOrEmpty(e.hero)))
            {FailSmoke("BP roster "+notice);yield break;}
            string hero=Array.Find(draftView.seats,e=>e.id==LocalId).hero;
            options.summons[1]="ignite";
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"43-draft-confirm");
            SubmitDraftAction();
            bool loaded=false;
            while((frontTransition || localView==null) && Time.realtimeSinceStartup<deadline)
            {
                if(!loaded && loadingSeats?.Length==10 && loadFraction>=.86f)
                {
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"44-draft-deploy");
                    loaded=true;
                }
                yield return null;
            }
            if(!loaded || InputCaster()?.hero!=hero || options.summons?[1]!="ignite" || localView?.roster?.Length!=10)
            {FailSmoke("BP deployment "+notice);yield break;}
            Debug.Log("PORT_DRAFT_PASS bans=6 picks=10 player="+hero+" flash+ignite");
            CloseLocal();
            options.hero=heroBefore;options.team=teamBefore;options.map=mapBefore;
            options.record=record;options.training=training;options.draft=draft;options.summons=oldSkills;
            yield return null;
        }
    }
}
#endif
