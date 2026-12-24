using System;

namespace AshRules
{
    // Optional participants keep their own movement, skills and wallet.
    // The lane needs only their live combat properties and one ordered turn.
    public sealed partial class LaneMatch
    {
        internal DuelNavigation Navigation => nav;
        DuelMatch duel;
        double LastStep;
        readonly double minionChase, helpDuration, towerAggro, heatStep, resetHeat;
        readonly int maxHeat;

        internal sealed partial class Unit
        {
            internal bool Hero => Kind == "hero";
            internal bool Structure => Kind == "tower" || Kind == "base";
            internal Unit Ignore, Help, Aggro;
            internal Point? ChaseStart;
            internal Point HelpOrigin;
            internal double Stun, Slow, RevealedUntil, HelpUntil, AggroUntil, HeatedAt = double.NegativeInfinity;
            internal int Heat;
            internal double? SlowFraction;
        }

        internal Unit AddOperator(DuelMatch match, string team, string id)
        {
            duel = match;
            var unit = new Unit { Id = id, Kind = "hero", Team = team };
            units.Insert(units.FindLastIndex(u => u.Team == team) + 1, unit);
            return unit;
        }

        internal void FinishOperatorTurn() { if (Winner == null) Separate(LastStep); }
        internal System.Collections.Generic.IEnumerable<Unit> EnemyUnits(Unit source, bool structures)
        {
            foreach (var u in units)
                if (!u.Hero && u.Alive && (structures || !u.Structure) && u.Team != source.Team) yield return u;
        }

        internal Unit SummonTarget(Unit source, double range, double? x, double? z)
        {
            var aim = x.HasValue && z.HasValue ? new Point(x.Value, z.Value) : source.At;
            Unit closest = null;
            double best = double.PositiveInfinity;
            foreach (var u in units)
            {
                if (!u.Alive || u.Team == source.Team || source.Distance(u) > range || !Visible(source.Team, u)) continue;
                double distance = (u.At - aim).Length;
                if (distance < best) { closest = u; best = distance; }
            }
            return closest;
        }

        internal Unit InRange(Unit p, double range) =>
            units.Find(u => u.Alive && u.Team != p.Team && u.Distance(p) <= range && Visible(p.Team, u));

        internal Unit Find(string id) => units.Find(u => u.Id == id);
        internal string NextProjectile() => "flight195-" + ++sequence;

        internal void Provoke(Unit attacker, Unit victim, bool basic)
        {
            foreach (var u in units)
            {
                if (!u.Alive || u.Team != victim.Team) continue;
                if (u.Structure && u.Distance(attacker) <= u.Range)
                {
                    u.Aggro = attacker;
                    u.AggroUntil = time + towerAggro;
                }
                if (!basic || !u.Minion || u.Distance(attacker) > minionSense + 1e-8 ||
                    u.Distance(victim) > minionSense || !Visible(u.Team, attacker)) continue;
                if (u.Target?.Kind == "tower" && u.Target.Alive && u.Distance(u.Target) <= u.Range + 1e-8) continue;
                if (u.Help != attacker) u.HelpOrigin = u.At;
                u.Help = attacker;
                u.HelpUntil = time + helpDuration;
            }
        }

        Unit SelectWithHelp(Unit p)
        {
            var target = p.Help;
            if (target != null)
            {
                if (!target.Alive || time >= p.HelpUntil || p.Distance(target) > minionSense + 1e-8 ||
                    !Visible(p.Team, target) || (p.HelpOrigin - target.At).Length > minionSense ||
                    (p.HelpOrigin - p.At).Length > minionChase)
                {
                    if (p.Distance(target) > p.Range) p.Ignore = target;
                    p.Help = target = null;
                }
                else if (p.Distance(target) > Reach(p, target)) target = PreferReachable(p, target);
            }
            target ??= SelectTarget(p);
            if (target?.Hero != true) { p.ChaseStart = null; return target; }
            p.ChaseStart ??= p.At;
            var origin = p.Help == null ? p.ChaseStart.Value : p.HelpOrigin;
            if ((p.At - origin).Length <= minionChase && (target.At - origin).Length <= minionSense) return target;
            p.Ignore = target;
            p.Help = null;
            return null;
        }

        Unit PreferReachable(Unit p, Unit hero)
        {
            var q = Approach(p, hero, -.02);
            if (!units.Exists(u => u != p && u.Minion && u.Alive && u.Team == p.Team &&
                !Passes(p.At, q, p.Radius, u))) return hero;
            Unit found = null;
            foreach (var u in units)
            {
                if (!u.Alive || u.Team == p.Team || p.Distance(u) > p.Range + 1 + 1e-8 ||
                    Protected(u) || !Visible(p.Team, u) || p.Distance(u) > Reach(p, u)) continue;
                if (p.Target == u) return u;
                if (found == null || ByDistance(p, u, found) < 0) found = u;
            }
            return found ?? hero;
        }
    }
}
