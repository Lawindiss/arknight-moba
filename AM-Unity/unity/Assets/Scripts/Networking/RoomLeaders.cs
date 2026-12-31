using System;
using System.Linq;

namespace AshLan
{
    internal static class RoomLeaders
    {
        internal const string Label="领袖角色不参与对局";
        internal static bool Excluded(bool enabled,string hero)=>enabled && (hero=="theresis" || hero=="duke234" || hero=="patriot");
    }

    public sealed partial class NativeRoom
    {
        internal bool NoLeaders {get;private set;}
        internal bool RoomOptionsSupported {get;private set;}
        internal bool CanEditOptions=>Host && !trainingDuel && !Drafting && !Playing &&
            peers.All(peer=>peer.id==null || peer.leaderRuleCapable);
        internal int TeamSize=>Math.Max(1,Array.Find(catalog.maps,m=>m.id==Map)?.teamSize??1);
        internal bool UsesDraft=>choice.draft;
        string FreeOrdinaryHero(string team,string id)
        {
            bool Free(string key)=>!RoomLeaders.Excluded(true,key) && key!="amiya" && key!="weedy" &&
                !seats.Any(s=>s.id!=id && s.team==team && s.hero==key);
            var available=Array.Find(catalog.heroes,h=>h!=null && !h.unavailable && !string.IsNullOrEmpty(h.id) && Free(h.id));
            if(available==null)throw new InvalidOperationException("该阵营没有可用的普通干员");
            return available.id;
        }

        internal string SeatConflict(string id,string team,string hero)
        {
            if(Playing || Drafting || trainingDuel)return "当前无法调整席位";
            if(team!="A" && team!="E")return "请选择阵营";
            var seat=seats.Find(s=>s.id==id);
            if(seat==null)return "席位不可用";
            if(RoomLeaders.Excluded(NoLeaders,hero))return RoomLeaders.Label;
            if(hero=="theresis"?!seat.theresisTrialUnlocked:hero=="duke234"?!seat.dukeTrialUnlocked:
                !catalog.heroes.Any(h=>h.id==hero && !h.unavailable))return "干员尚未解锁";
            if(FixedTeams && !Scrim.HasSeat(team,hero))return "此阵营没有该固定席位";
            if(seats.Any(s=>s.id!=id && s.team==team && s.hero==hero))return "同队已有该干员";
            if(seats.Count(s=>s.id!=id && s.team==team)>=TeamSize)return "该阵营已满";
            return null;
        }

        void AdoptSeat(Seat s)
        {
            if(s==null)return;
            choice.team=s.team;choice.hero=s.hero;choice.summons=(string[])s.summons.Clone();
        }
        void ChangedRule()
        {
            modeRevision++;
            foreach(var seat in seats)seat.ready=seat.id==PlayerId;
            AdoptSeat(seats.Find(s=>s.id==PlayerId));
            Lobby();
        }
        internal bool SetNoLeaders(bool enabled)
        {
            if(!CanEditOptions)return false;
            if(NoLeaders==enabled)return true;
            if(enabled)foreach(var seat in seats)
                if(RoomLeaders.Excluded(true,seat.hero))seat.hero=FreeOrdinaryHero(seat.team,seat.id);
            choice.noLeaders=NoLeaders=enabled;
            ChangedRule();
            return true;
        }
        internal bool SetRoomDraft(bool enabled)
        {
            if(!CanEditOptions || FixedTeams || HexMode)return false;
            if(choice.draft==enabled)return true;
            choice.draft=enabled;ChangedRule();return true;
        }

        string EditRoomSeat(string id,string team,string hero,string[] spells)
        {
            if(!Host || !CanEditOptions)return "当前无法调整席位";
            var problem=SeatConflict(id,team,hero);
            if(problem!=null)return problem;
            if(spells==null || spells.Length!=2 || spells[0]==spells[1] ||
                !Summoners.Contains(spells[0]) || !Summoners.Contains(spells[1]))return "携带技能无效";
            var seat=seats.Find(s=>s.id==id);
            seat.team=team;seat.hero=hero;seat.summons=(string[])spells.Clone();seat.ready=id==PlayerId;
            if(id==PlayerId)AdoptSeat(seat);
            Lobby();return null;
        }
        internal string ChangeSeat(string team,string hero,string[] spells)
        {
            if(Host)return EditRoomSeat(PlayerId,team,hero,spells);
            if(!RoomOptionsSupported || Reconnecting || PlayerId==null || Playing || Drafting)return "房主暂不支持修改席位";
            SendAction(new RoomMessage{type="seat",team=team,hero=hero,summons=spells,modeRevision=modeRevision});
            return null;
        }
        internal void SetReady(bool value)
        {
            if(!Playing && !Drafting && !Host && (value || RoomOptionsSupported))
                SendAction(new RoomMessage{type="ready",modeRevision=modeRevision,notReady=!value});
        }
    }
}
