using System;
using System.Linq;

namespace AshRules
{
    // Public columns of the original web scoreboard. Keep it separate from
    // visible bodies and private loadouts, including after a player leaves fog.
    public struct DuelScore
    {
        public string Id;
        public int Level, Kills, Deaths, Cs, Gold;
        public bool Alive;
        public double Respawn;
        public string[] Items;
    }

    public sealed partial class DuelMatch
    {
        public DuelScore[] PublicScores()
        {
            if (disposed) throw new ObjectDisposedException(nameof(DuelMatch));
            return Array.ConvertAll(players, p => new DuelScore {
                Id = p.Id, Level = p.Level, Kills = p.Kills, Deaths = p.Deaths, Cs = p.Cs, Gold = p.Gold,
                Alive = p.Alive, Respawn = p.Respawn, Items = p.Bag?.Items.ToArray() ?? Array.Empty<string>()
            });
        }
    }
}
