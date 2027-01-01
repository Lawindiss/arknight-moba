using System;
using System.Linq;

namespace AshLan
{
    public sealed partial class NativeRoom
    {
        // Older hosts understand "ready" only. Negotiate editing separately
        // from snapshot framing so they can still host newer clients.
        bool lobbyEdit, bpEnabled;
        int lobbyRevision;
        public bool CanSwitchBp => Host && !FixedTeams && CanEditLobby && peers.All(p=>p.id==null || p.lobbyEdit);

        public void SetBp(bool enabled)
        {
            if(!CanSwitchBp)throw new InvalidOperationException("当前房间无法更改禁选规则");
            if(BpEnabled==enabled)return;
            if(!enabled && seats.GroupBy(s=>(s.team,s.hero)).Any(g=>g.Count()>1))
                throw new InvalidOperationException("同队有重复干员，请先调整席位");
            choice.draft=enabled;
            lobbyRevision++;
            foreach(var seat in seats)seat.ready=seat.id==PlayerId;
            Lobby();
        }

        internal void CommitDraft(Seat[] picks)
        {
            if(!Host || !Drafting || Playing || picks==null)return;
            // A reconnect may have missed the final draft state. Include the
            // confirmed loadout in its welcome message as well as the first view.
            foreach(var seat in seats)
            {
                var pick=Array.Find(picks,p=>p.id==seat.id);
                if(pick==null || string.IsNullOrEmpty(pick.hero) || !ValidSpells(pick.summons))continue;
                seat.hero=pick.hero;
                seat.summons=(string[])pick.summons.Clone();
            }
        }
        public bool CanEditLobby => !trainingDuel && (Host || lobbyEdit) && !Playing && !Drafting && !Reconnecting;
        public bool BpEnabled => !trainingDuel && (Host ? choice.draft : bpEnabled);
        public bool CanCancelDraft => Host && Drafting && !Playing && peers.All(p=>p.id==null || p.lobbyEdit);
        public bool Connected(string player) => player==PlayerId || peers.Any(p=>p.id==player);

        bool Selectable(string hero,bool unlocked,bool dukeUnlocked)
        {
            if(hero=="theresis")return unlocked;
            if(hero=="duke234")return dukeUnlocked;
            if(hero=="amiya" || string.IsNullOrEmpty(hero))return false;
            return catalog.heroes.Any(h=>h.id==hero && !h.unavailable);
        }

        static bool ValidSpells(string[] spells) => spells?.Length==2 && spells[0]!=spells[1] &&
            Summoners.Contains(spells[0]) && Summoners.Contains(spells[1]);

        // Exclude the requesting seat when switching sides or editing in place.
        public string SeatConflict(string player,string team,string hero)
        {
            if(team!="A" && team!="E")return "请选择阵营";
            if(RoomLeaders.Excluded(NoLeaders,hero))return RoomLeaders.Label;
            if(FixedTeams && !Scrim.HasSeat(team,hero))return "请选择该阵营的固定席位";
            if(seats.Count(s=>s.team==team && s.id!=player)>=TeamSize)return "该阵营已满";
            if(!BpEnabled && seats.Any(s=>s.team==team && s.id!=player && s.hero==hero))return "同队已有这名干员";
            return null;
        }

        string AllocateSeat(RoomMessage request)
        {
            if(seats.Count>=RoomLimit)return "房间已满，请等待空位";
            if((request.team!="A" && request.team!="E") || !Selectable(request.hero,request.unlocked,request.dukeUnlocked) ||
                !ValidSpells(request.summons))return "请检查阵营、干员和携带技能";

            string side=request.team, other=side=="A"?"E":"A";
            if(SeatConflict(null,side,request.hero)==null)return null;
            bool flexible=request.lobbyEdit && !trainingDuel;
            if((flexible || (tunnel!=null && !FixedTeams)) && SeatConflict(null,other,request.hero)==null)
            {
                request.team=other;
                return null;
            }
            // Only a client that can inspect and edit an assigned seat may be
            // placed into a different free slot. It always enters unready.
            if(flexible)
            {
                foreach(var team in new[]{side,other})
                {
                    var candidates=FixedTeams?Scrim.Heroes:catalog.heroes.Select(h=>h.id);
                    string hero=candidates.FirstOrDefault(id=>Selectable(id,request.unlocked,request.dukeUnlocked) && SeatConflict(null,team,id)==null);
                    if(hero==null)continue;
                    request.team=team;
                    request.hero=hero;
                    if(FixedTeams)request.summons=new[]{"flash",Array.IndexOf(Scrim.Heroes,hero)%5==1?"smite":"heal"};
                    return null;
                }
            }
            return "该席位已被占用，请更换阵营或干员";
        }

        void SyncSelection()
        {
            var mine=seats.Find(s=>s.id==PlayerId);
            if(mine==null || Drafting || Playing || trainingDuel)return;
            choice.team=mine.team;
            choice.hero=mine.hero;
            choice.summons=(string[])mine.summons.Clone();
        }

        public void SetReady(bool ready)
        {
            if(!Host && !Playing && !Drafting && (ready || CanEditLobby))
                SendAction(new RoomMessage{type=ready?"ready":"unready",revision=lobbyRevision});
        }

        public void ChangeSeat(string team,string hero,string[] summons)
        {
            if(!CanEditLobby || PlayerId==null)throw new InvalidOperationException("当前无法调整席位");
            var request=new RoomMessage{type="loadout",team=team,hero=hero,summons=summons,revision=lobbyRevision};
            if(!Host){SendAction(request);return;}
            string error=ApplySeat(PlayerId,request);
            if(error!=null)throw new InvalidOperationException(error);
        }

        string ApplySeat(string player,RoomMessage request)
        {
            var mine=seats.Find(s=>s.id==player);
            if(mine==null || Playing || Drafting || trainingDuel)return "当前无法调整席位";
            if(!Selectable(request.hero,mine.theresisTrialUnlocked,mine.dukeTrialUnlocked))return "该干员尚未解锁";
            if(!ValidSpells(request.summons))return "请选择两个不同的携带技能";
            var reason=SeatConflict(player,request.team,request.hero);
            if(reason!=null)return reason;
            mine.team=request.team;
            mine.hero=request.hero;
            mine.summons=(string[])request.summons.Clone();
            mine.ready=mine.id==PlayerId;
            if(mine.id==PlayerId)SyncSelection();
            Lobby();
            return null;
        }

        internal void DraftError(string player,string message)
        {
            peers.Find(p=>p.id==player)?.Send(new RoomMessage{type="error",error=message});
        }

        public void CancelDraft()
        {
            if(!CanCancelDraft)return;
            Drafting=false;
            lobbyRevision++;
            lastDraft=null;
            foreach(var lost in seats.Where(s=>!Connected(s.id)).ToArray())
            {
                tickets.Remove(lost.id);
                lastOrders.Remove(lost.id);
                seats.Remove(lost);
            }
            foreach(var seat in seats)seat.ready=seat.id==PlayerId;
            Broadcast(new RoomMessage{type="draftCancelled"});
            Lobby();
        }
    }
}
