using System;
using System.Collections.Generic;

namespace AshRules
{
    public sealed partial class LaneMatch
    {
        internal sealed class Pursuit
        {
            internal Unit Target;
            internal double At, Distance, Stall, NextScan;
        }

        static int Rank(Unit u) => u.Minion ? 0 : u.Hero ? 3 : 2;
        static int ByDistance(Unit self, Unit a, Unit b)
        {
            int rank = Rank(a).CompareTo(Rank(b));
            if (rank != 0) return rank;
            int d = self.Distance(a).CompareTo(self.Distance(b));
            return d != 0 ? d : string.CompareOrdinal(a.Id, b.Id);
        }

        Unit SelectTarget(Unit p)
        {
            var options = new List<Unit>();
            foreach (var u in units)
            {
                if (u.Hero && p.Ignore == u)
                {
                    if (!u.Alive || p.Distance(u) > minionSense || p.Distance(u) <= p.Range) p.Ignore = null;
                    else continue;
                }
                if (!u.Alive || u.Team == p.Team || p.Distance(u) > minionSense + 1e-8 ||
                    Protected(u) || !Visible(p.Team, u)) continue;
                options.Add(u);
            }
            if (options.Count == 0) { p.Pursuit = null; return null; }
            options.Sort((a, b) => ByDistance(p, a, b));
            Unit Choose(Unit u)
            {
                if (p.Pursuit?.Target != u)
                    p.Pursuit = new Pursuit { Target = u, At = time, Distance = p.Distance(u), NextScan = time + .2 };
                return u;
            }
            var current = options.Contains(p.Target) ? p.Target : null;
            var ready = options.Find(u => AttackDistance(p.At, u) <= Reach(p, u));
            if (current != null && AttackDistance(p.At, current) <= Reach(p, current) &&
                (current.Kind == "tower" || ready == null || Rank(current) == Rank(ready))) return Choose(current);
            if (ready != null) return Choose(ready);
            var detour = p.Detour;
            if (current != null && detour?.Target == current && detour.Path != null && time < detour.Expires) return current;
            var cached = p.Pursuit;
            if (current != null && cached?.Target == current && time < cached.NextScan) return current;
            if (cached != null) cached.NextScan = time + .2;

            // The nearest target can be screened by a whole formation. Score
            // a bounded set of clear approaches instead of committing forever.
            int primary = 0, others = 0;
            var candidates = new List<Unit>();
            foreach (var u in options)
            {
                int count = Rank(u) == Rank(options[0]) ? ++primary : ++others;
                if (count <= 8 || u == current) candidates.Add(u);
            }
            var scores = new Dictionary<Unit, int>();
            Unit clear = null;
            foreach (var candidate in candidates)
            {
                var q = Approach(p, candidate, -.02);
                int blocked = ClearLine(p.At, q) ? 0 : 100;
                foreach (var b in units)
                {
                    if (!b.Alive || !b.Minion || b == p || b == candidate) continue;
                    if (!Passes(p.At, q, p.Radius, b)) blocked++;
                }
                scores[candidate] = blocked;
                if (blocked == 0 && clear == null) clear = candidate;
            }
            if (clear != null)
            {
                if (current != null && Rank(current) == Rank(clear) && scores[current] == 0 &&
                    p.Distance(current) <= p.Distance(clear) + 1) return Choose(current);
                return Choose(clear);
            }
            if (current != null && cached?.Target == current)
            {
                double elapsed = Math.Min(.5, Math.Max(0, time - cached.At));
                double d = p.Distance(current);
                cached.Stall = d < cached.Distance - .015 ? 0 : cached.Stall + elapsed;
                cached.At = time;
                cached.Distance = d;
                if (cached.Stall < .6) return current;
            }
            candidates.Sort((a, b) => scores[a] == scores[b] ? ByDistance(p, a, b) : scores[a].CompareTo(scores[b]));
            return Choose(candidates[0]);
        }

        static Point Approach(Unit p, Unit target, double margin)
        {
            double d = p.Distance(target);
            double travel = Math.Max(0, d - Math.Max(0, Reach(p, target, margin)));
            return p.At + (target.At - p.At) * travel / (d > 0 ? d : 1);
        }

        void March(Unit p)
        {
            // Continue on the remaining polyline after combat. The nearest
            // reachable projection may skip a checkpoint, but never goes back.
            int last = p.Route.Length - 1;
            int index = p.RouteIndex;
            double best = double.PositiveInfinity;
            for (int i = index - 1; i < last; i++)
            {
                var a = p.Route[i];
                var segment = p.Route[i + 1] - a;
                if (segment.Squared < 1e-8) continue;
                double t = Math.Max(0, Math.Min(1, (p.At - a).Dot(segment) / segment.Squared));
                var projection = a + segment * t;
                double d = (p.At - projection).Squared;
                if (d >= best || !Walkable(projection) || !ClearLine(p.At, projection)) continue;
                index = Math.Min(last, i + 1 + (t >= 1 - Epsilon ? 1 : 0));
                best = d;
            }
            if (index > p.RouteIndex) p.Plan = null;
            while (index < last && ((p.At - p.Route[index]).Length < 2 || p.Plan?.Arrived(p, p.Route[index]) == true))
            {
                ++index;
                p.Plan = null;
            }
            p.RouteIndex = index;
            var goal = p.Route[index];
            if (index < last) p.Terminal = false;
            else
            {
                bool passed = (p.At - goal).Dot(goal - p.Route[index - 1]) >= 0;
                if (p.Terminal || passed && ClearLine(p.At, goal) || (p.At - goal).Length < 2 ||
                    p.Plan?.Arrived(p, goal) == true)
                {
                    var core = units.Find(u => u.Kind == "base" && u.Team != p.Team && u.Alive);
                    if (core != null) { p.Terminal = true; goal = core.At; }
                }
                if (!p.Terminal && passed) return;
            }
            Move(p, goal);
        }
    }
}
