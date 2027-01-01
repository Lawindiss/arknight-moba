using System;
using System.Collections.Generic;
using System.Linq;

namespace AshRules
{
    /// <summary>The two selected summoner spells and their independent clocks.</summary>
    public sealed class SummonerSpells
    {
        readonly double[] cooldowns = new double[2];
        public IReadOnlyList<string> Ids { get; }
        public IReadOnlyList<double> Cooldowns { get; }

        public SummonerSpells(string first, string second)
        {
            if (first == second || !RuleCatalog.SummonerIds.Contains(first) || !RuleCatalog.SummonerIds.Contains(second))
                throw new ArgumentException("Two distinct summoner spells are required.");
            Ids = Array.AsReadOnly(new[] { first, second });
            Cooldowns = Array.AsReadOnly(cooldowns);
        }

        internal SummonerSpells Fresh() => new SummonerSpells(Ids[0], Ids[1]);

        public bool Ready(int slot) => slot >= 0 && slot < 2 && cooldowns[slot] <= 0;

        internal void Commit(int slot, double seconds, double haste)
        {
            cooldowns[slot] = seconds * (100 / (100 + haste));
        }

        internal void Tick(double dt)
        {
            cooldowns[0] = Math.Max(0, cooldowns[0] - dt);
            cooldowns[1] = Math.Max(0, cooldowns[1] - dt);
        }
    }

    public sealed partial class DuelMatch
    {
        public DuelMatch(RuleCatalog catalog, DuelSeat blue, DuelSeat red, uint seed,
            SummonerSpells blueSpells, SummonerSpells redSpells) : this(catalog, blue, red, seed)
        {
            players[0].Summoners = blueSpells?.Fresh() ?? throw new ArgumentNullException(nameof(blueSpells));
            players[1].Summoners = redSpells?.Fresh() ?? throw new ArgumentNullException(nameof(redSpells));
        }

        public bool Summon(string seatId, int slot, double? x = null, double? z = null)
        {
            var p = Player(seatId);
            if (p == null) return false;
            // The JS action wrapper restores a failed order only for a living
            // actor. An order sent after death may clear its stale chase.
            if (!p.Alive) { StopChase(p); return false; }
            if (p.Stun > 0 || p.Cast != null || !p.Summoners.Ready(slot)) return false;
            string kind = p.Summoners.Ids[slot];
            double cooldown;
            switch (kind)
            {
                case "flash":
                    if (!x.HasValue || !z.HasValue || !(Math.Abs(x.Value) < 1000 && Math.Abs(z.Value) < 1000)) return false;
                    p.Body.Flash(time, x.Value, z.Value);
                    cooldown = 90;
                    break;
                case "heal":
                    Heal(p, p.MaxHp * .2 * (1 + p.Gear.HealPower), HealSource.Ability);
                    cooldown = 90;
                    break;
                case "ghost":
                    p.GhostTime = 6;
                    cooldown = 75;
                    break;
                case "barrier":
                    p.Shield = p.MaxHp * .22;
                    p.ShieldTime = 5;
                    cooldown = 80;
                    break;
                case "ignite":
                    // Only the other seat is an operator, even with lanes or companions enabled.
                    if (p.Distance > 12.6 || !p.Enemy.Alive || !SeesOpponent(p)) return false;
                    Damage(p, 230, false, trueDamage: true);
                    cooldown = 85;
                    break;
                case "exhaust":
                    const double reach = 12.6;
                    var target = lanes != null ? lanes.SummonTarget(p.Pawn, reach, x, z) : SummonCompanionTarget(p, reach, x, z);
                    if (lanes != null && target == null) return false;
                    if (target == null || target.Hero)
                    {
                        if (p.Distance > reach || !p.Enemy.Alive || !SeesOpponent(p)) return false;
                        p.Enemy.SlowTime = 4;
                    }
                    else target.Slow = 4;
                    cooldown = 80;
                    break;
                case "smite":
                    // Smite targeting is not offered in either training mode.
                    return false;
                default: return false;
            }
            p.Summoners.Commit(slot, cooldown, p.Gear.SummonHaste);
            Emit("summon", p, action: kind);
            // A successful summon cancels the route and the long chase. The
            // last in-range basic order can still fire until its short expiry.
            FinishInstantOrder(p);
            return true;
        }

        static void UpdateSummoners(Actor p)
        {
            p.Summoners.Tick(Dt);
            p.SlowTime = Math.Max(0, p.SlowTime - Dt);
            if (!p.Alive) return;
            p.GhostTime = Math.Max(0, p.GhostTime - Dt);
            p.ShieldTime = Math.Max(0, p.ShieldTime - Dt);
            if (p.ShieldTime == 0) p.Shield = 0;
        }
    }
}
