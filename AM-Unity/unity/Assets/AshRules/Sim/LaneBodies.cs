using System;
using System.Collections.Generic;

namespace AshRules
{
    public sealed partial class LaneMatch
    {
        const double AllyGap = 1, PushSpeed = 4;
        const int PassesPerTick = 3;

        // Pair order matters. A rebuild inserts bodies by ordinal ID, then a
        // unit crossing a cell boundary joins the end of its new cell.
        sealed class BodyGrid
        {
            const double Cell = 6.4;
            readonly Dictionary<(int X, int Z), List<Unit>> bins = new Dictionary<(int, int), List<Unit>>();
            internal readonly List<Unit> Rows = new List<Unit>();
            static int Index(double x) => (int)Math.Floor(x / Cell);
            static (int X, int Z) Key(Point p) => (Index(p.X), Index(p.Z));

            internal void Build(List<Unit> units)
            {
                foreach (var bin in bins.Values) bin.Clear();
                Rows.Clear();
                foreach (var u in units) if (u.Minion && u.Alive) Rows.Add(u);
                Rows.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
                foreach (var u in Rows) Insert(u);
            }

            void Insert(Unit unit)
            {
                var cell = Key(unit.At);
                if (!bins.TryGetValue(cell, out var bin)) bins.Add(cell, bin = new List<Unit>());
                bin.Add(unit);
            }

            internal void Update(Unit unit, Point from)
            {
                var previous = Key(from);
                if (previous == Key(unit.At)) return;
                bins[previous].Remove(unit);
                Insert(unit);
            }

            internal List<Unit> Near(Unit p, double radius)
            {
                var neighbors = new List<Unit>();
                for (int x = Index(p.At.X - radius); x <= Index(p.At.X + radius); x++)
                for (int z = Index(p.At.Z - radius); z <= Index(p.At.Z + radius); z++)
                {
                    if (!bins.TryGetValue((x, z), out var bin)) continue;
                    foreach (var other in bin) if (other != p && other.Alive) neighbors.Add(other);
                }
                return neighbors;
            }
        }

        void Separate(double elapsed)
        {
            grid.Build(units);
            foreach (var u in grid.Rows) u.PushBudget = u.Stun <= 0 && Walkable(u.At) ? PushSpeed * Math.Min(.1, elapsed) : 0;
            for (int pass = 0; pass < PassesPerTick; pass++)
            {
                bool changed = false;
                foreach (var a in grid.Rows)
                foreach (var b in grid.Near(a, a.Radius + MaxRadius + AllyGap))
                {
                    if (string.CompareOrdinal(a.Id, b.Id) >= 0 || a.PushBudget + b.PushBudget <= Epsilon) continue;
                    var delta = a.At - b.At;
                    double hard = a.Radius + b.Radius;
                    double preferred = hard + (a.Team == b.Team ? AllyGap : 0);
                    if (delta.Squared >= (preferred - Epsilon) * (preferred - Epsilon)) continue;
                    double d = delta.Length;
                    bool soft = d >= hard - Epsilon;
                    double overlap = (soft ? preferred : hard) - d;
                    if (d < Epsilon)
                    {
                        // Symmetry breaker shared with the original simulation.
                        uint hash = 2166136261;
                        foreach (char ch in a.Id + ":" + b.Id) hash = unchecked((hash ^ ch) * 16777619);
                        double angle = hash / 4294967296.0 * Math.PI * 2;
                        delta = new Point(Math.Cos(angle), Math.Sin(angle));
                        d = 1;
                    }
                    var direction = delta / d;
                    double moved = Push(a, direction, b.PushBudget > Epsilon ? overlap / 2 : overlap, soft);
                    moved += Push(b, direction * -1, overlap - moved, soft);
                    if (moved > Epsilon) changed = true;
                }
                if (!changed) return;
            }
        }

        double Push(Unit p, Point direction, double amount, bool soft)
        {
            double n = Math.Min(amount, p.PushBudget);
            if (n <= Epsilon || soft && p.Detour?.Path != null && time < p.Detour.Expires) return 0;
            var enemy = p.Target?.Alive == true ? p.Target : null;
            if (soft && enemy != null && AttackDistance(p.At, enemy) <= Reach(p, enemy)) return 0;
            var forward = enemy == null ? p.Forward : soft ? enemy.At - p.At : default;
            double d = forward.Length;
            if (d > 0)
            {
                double away = direction.Dot(forward) / d;
                if (away < 0) direction -= forward * away / d;
                if (direction.Length <= Epsilon) return 0;
                direction /= direction.Length;
            }
            var neighbors = soft ? grid.Near(p, n + p.Radius + MaxRadius) : null;
            for (double scale = 1; scale >= .25; scale *= .5)
            {
                var both = p.At + direction * n * scale;
                for (int axis = 0; axis < 3; axis++)
                {
                    var q = axis == 0 ? both : axis == 1 ? new Point(both.X, p.At.Z) : new Point(p.At.X, both.Z);
                    double length = (q - p.At).Length;
                    if (length <= Epsilon || !ClearLine(p.At, q) || soft && !Passes(p.At, q, p.Radius, neighbors)) continue;
                    if (p.Start.HasValue && Walkable(p.Start.Value) && !ClearLine(p.Start.Value, q)) continue;
                    if ((q - p.At).Dot(forward) < -Epsilon) continue;
                    var from = p.At;
                    p.At = q;
                    p.PushBudget = Math.Max(0, p.PushBudget - length);
                    grid.Update(p, from);
                    return length;
                }
            }
            return 0;
        }
    }
}
