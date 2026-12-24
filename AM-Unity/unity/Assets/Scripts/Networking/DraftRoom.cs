using System;
using UnityEngine;

namespace AshLan
{
    [Serializable] public class DraftTurn { public string team,seatId; }
    [Serializable] public class DraftView { public int revision; public string phase,id; public DraftTurn turn; public Seat[] seats; public int remainingMs; }
    [Serializable] class DraftChoice { public string player,pick; public string[] summons; }

    [Serializable] class WebPick {public string type,draftId,hero;public int revision;public string[] summons;}

    public sealed partial class LanClient
    {
        DraftView draftView;
        float draftRefresh;
        void Deploy()
        {
            try
            {
                if(nativeRoom!=null)options.seats=nativeRoom.Seats;
                if(options.draft && !options.trial)
                {
                    SetDraft(localMatch.BeginDraft(options));return;
                }
                StartSelectedMatch();
            }catch(Exception e){notice=e.Message;}
        }
        void StartSelectedMatch()
        {
            bool fromDraft=draftView!=null;
            if(draftView!=null)
            {
                var seat=Array.Find(draftView.seats,p=>p.id==LocalId);
                if(seat!=null){options.hero=seat.hero;options.summons=seat.summons;}
            }
            draftView=null;
            if(fromDraft && nativeRoom==null && room==null){LaunchDeployment(false,true);return;}
            BeginLocal();
            if(localView!=null && nativeRoom?.Host==true)
            {
                // Guest and reconnect clients need the host's live geometry.
                string custom=activeMap.GrandSanctuary?JsonUtility.ToJson(new Config{map=activeMap}):
                    options.map.StartsWith("custom-")?JsonUtility.ToJson(new Config{map=localMatch.Map(options.map)}):null;
                nativeRoom.StartMatch(custom);nativeRoom.Publish(localMatch);
            }
        }
        void SetDraft(string json)
        {
            draftView=JsonUtility.FromJson<DraftView>(json);
            nativeRoom?.DraftState(json);
            if(draftView.phase=="complete" && (nativeRoom==null || nativeRoom.Host))StartSelectedMatch();
        }
        void AdvanceDraft(DraftChoice choice=null)
        {
            if(room!=null)
            {
                if(choice!=null && !busy)StartCoroutine(LobbyAction("draft149s",JsonUtility.ToJson(new WebPick{
                    type=choice.pick==null?"confirm":"choose",draftId=draftView.id,revision=draftView.revision,hero=choice.pick,summons=choice.summons})));
                return;
            }
            if(nativeRoom!=null && !nativeRoom.Host)
            {
                if(choice!=null)nativeRoom.DraftChoice(new RoomMessage{type=choice.pick==null?"confirm":"pick",hero=choice.pick,summons=choice.summons});
                return;
            }
            try{SetDraft(localMatch.DraftUpdate(choice==null?"null":JsonUtility.ToJson(choice)));}
            catch(Exception e){notice=e.Message;}
        }
        void DrawDraft(float height)
        {
            GUILayout.Label("BP   /   "+draftView.phase+"   "+Mathf.CeilToInt(draftView.remainingMs/1000f)+" s");
            foreach(var s in draftView.seats)GUILayout.Label(s.team+"    "+s.name+"    "+s.hero);
            if(draftView.phase=="confirm")
            {
                if(GUILayout.Button("Confirm loadout"))AdvanceDraft(new DraftChoice{player=LocalId,summons=options.summons});
            }
            else if(draftView.turn?.seatId==LocalId)
            {
                selectScroll=GUILayout.BeginScrollView(selectScroll,GUILayout.Height(Mathf.Max(90,height-265)));
                foreach(var h in BattleCatalog.heroes)
                    if(!h.unavailable && GUILayout.Button(h.name+"   "+h.id))AdvanceDraft(new DraftChoice{player=LocalId,pick=h.id});
                GUILayout.EndScrollView();
            }
            if(GUILayout.Button("退出"))ExitBattle();
        }
    }
}
