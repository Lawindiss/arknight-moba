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
        internal bool CanEditOptions=>Host && !trainingDuel && !FixedTeams && !Drafting && !Playing &&
            peers.All(peer=>peer.id==null || peer.leaderRuleCapable);
        string FreeOrdinaryHero(string team,string id)
        {
            bool Free(string key)=>!RoomLeaders.Excluded(true,key) && key!="amiya" && key!="weedy" &&
                !seats.Any(s=>s.id!=id && s.team==team && s.hero==key);
            var available=Array.Find(catalog.heroes,h=>h!=null && !h.unavailable && !string.IsNullOrEmpty(h.id) && Free(h.id));
            if(available==null)throw new InvalidOperationException("该阵营没有可用的普通干员");
            return available.id;
        }

        void AdoptSeat(Seat s)
        {
            if(s==null)return;
            choice.team=s.team;choice.hero=s.hero;choice.summons=(string[])s.summons.Clone();
        }
        void ChangedRule()
        {
            lobbyRevision++;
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
    }
}
