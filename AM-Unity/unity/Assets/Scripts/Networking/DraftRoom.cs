using System;
using UnityEngine;

namespace AshLan
{
    [Serializable] public class DraftTurn { public string team,seatId; }
    [Serializable] public class DraftBans { public string[] A,E; }
    [Serializable] public class DraftSeat : Seat
    {
        public bool confirmed,bot;
#if UNITY_STANDALONE_WIN
        // Existing snapshot member, read by the local BP strip only.
        public string lane163;
#endif
    }
    [Serializable] public class DraftView
    {
        public int revision,remainingMs,confirmMs,turnMs,banCount,teamSize;
        public string phase,id;
        public DraftTurn turn;
        public DraftSeat[] seats;
        public string[] available,systemBans149x;
        public DraftBans bans;
    }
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
                if(nativeRoom!=null)
                {
                    if(!nativeRoom.CanStart){notice="请等待所有队员准备并确认出战阵容。";return;}
                    options.seats=nativeRoom.Seats;
                }
                options.noLeaders=nativeRoom?.NoLeaders==true;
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
            var completed115=draftView;
            draftView=null;
            if(fromDraft && nativeRoom==null && room==null){LaunchDeployment(false,true,completed115:completed115);return;}
#if UNITY_STANDALONE_WIN
            if(nativeRoom?.Host==true && localMatch.CanSchedule && options.map=="sanctuary-forest-185")
            {
                // As in solo deployment, defer the expensive arena and unit work
                // out of the GUI event. The room is not playable until commit.
                if(deployment!=null || battlefield!=null)return;
                frontTransition=true;loadingSeats=null;
                loadStage="正在准备联机战场";loadFraction=.05f;notice="";
                deployment=StartCoroutine(RunDeployment(PrepareRoomDeployment()));
                return;
            }
#endif
            BeginLocal();
            StartNativeBattle();
        }

        System.Collections.IEnumerator PrepareRoomDeployment()
        {
            var build=PrepareDeployment(true);
            while(build.MoveNext())yield return build.Current;
            if(localView==null || nativeRoom?.Host!=true)throw new InvalidOperationException("Missing room after deployment");
            StartNativeBattle();
        }

        void StartNativeBattle()
        {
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
            if(RoomLeaders.Excluded(nativeRoom?.NoLeaders==true,choice?.pick)){notice=RoomLeaders.Label;return;}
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
            if(!Application.isMobilePlatform)
            {
                var area=BattlePanelBounds(Screen.width/InterfaceScale,Screen.height/InterfaceScale);
                DrawPrtsDraft(area.width,height);
                return;
            }
            GUILayout.Label("BP   /   "+draftView.phase+"   "+Mathf.CeilToInt(draftView.remainingMs/1000f)+" s");
            foreach(var s in draftView.seats)GUILayout.Label(s.team+"    "+s.name+"    "+s.hero);
            if(draftView.phase=="confirm")
            {
                if(GUILayout.Button("Confirm loadout"))AdvanceDraft(new DraftChoice{player=LocalId,summons=options.summons});
            }
            else if(draftView.turn?.seatId==LocalId)
            {
                selectScroll=GUILayout.BeginScrollView(selectScroll,GUILayout.Height(Mathf.Max(90,height-265)));
                // Bans include trial bosses. Picks follow this seat's current permissions.
                var turn=draftView;
                bool ban=turn.phase=="ban";
                foreach(var h in (ban?frontCatalog??BattleCatalog:BattleCatalog).heroes)
                {
                    if((!ban && h.unavailable) || (turn.available!=null && Array.IndexOf(turn.available,h.id)<0))continue;
                    if(GUILayout.Button(h.name+"   "+h.id))AdvanceDraft(new DraftChoice{player=LocalId,pick=h.id});
                }
                GUILayout.EndScrollView();
            }
            if(GUILayout.Button("退出"))ExitBattle();
        }
    }
}
