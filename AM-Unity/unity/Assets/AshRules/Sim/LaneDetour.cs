using System;
using System.Collections.Generic;

namespace AshRules
{
    public sealed partial class LaneMatch
    {
        // A shared budget bounds the work spent escaping pockets in a crowd.
        int planBudget;
        static readonly (int X, int Z)[] Directions = {
            (1, 0), (1, 1), (1, -1), (0, 1), (0, -1), (-1, 1), (-1, -1), (-1, 0)
        };

        internal sealed class Detour
        {
            internal Unit Target;
            internal List<Point> Path;
            internal Point Goal, Facing;
            internal Point? Anchor;
            internal int Index;
            internal double Expires, RetryAt, Stall, LastDistance, LastTime;
        }

        sealed class Node
        {
            internal Point At;
            internal int X, Z;
            internal Node Previous;
            internal double Cost, Estimate;
        }

        bool AvoidPocket(Unit p, Unit target, double step)
        {
            double d = p.Distance(target);
            var state = p.Detour;
            if (state?.Target != target)
                state = p.Detour = new Detour { Target = target };
            else
                state.Stall = d < state.LastDistance - .015 ? 0 : state.Stall + Math.Min(.1, time - state.LastTime);
            state.LastDistance = d;
            state.LastTime = time;
            if (Follow(p, state, step)) return true;
            var neighbors = grid.Near(p, Math.Min(24, d) + p.Radius + MaxRadius);
            var approach = p.At + (target.At - p.At) / d * Math.Max(0, d - Reach(p, target, .04));
            int blockers = 0;
            foreach (var u in neighbors)
                if (u.Team == p.Team && !Passes(p.At, approach, p.Radius, u)) blockers++;
            if (blockers < 2 && (state.Stall < .2 || blockers == 0 && target.Kind != "base")) return false;
            if (time >= state.RetryAt && Plan(p, state, neighbors) && Follow(p, state, step)) return true;
            return blockers >= 2;
        }

        bool Follow(Unit p, Detour state, double step)
        {
            if (state.Path == null) return false;
            while (state.Index < state.Path.Count && (state.Path[state.Index] - p.At).Length < .06) state.Index++;
            if (state.Index == state.Path.Count || time > state.Expires || (state.Target.At - state.Goal).Length > 1)
            {
                state.Path = null;
                state.RetryAt = time;
                return false;
            }
            var next = state.Path[state.Index];
            var delta = next - p.At;
            double n = Math.Min(delta.Length, step);
            var q = p.At + delta / delta.Length * n;
            if (!ClearLine(p.At, q) || !Passes(p.At, q, p.Radius, grid.Near(p, n + p.Radius + MaxRadius)))
            {
                state.Path = null;
                state.RetryAt = time + .15;
            }
            else Walk(p, next);
            return true;
        }

        // A* runs in the target's local coordinate system. Equal estimates
        // retain insertion order. Sample points have the normal body radius
        // in the reference planner, but actual steps use the unit's radius.
        bool Plan(Unit p, Detour state, List<Unit> neighbors)
        {
            if (planBudget <= 0) return false;
            --planBudget;
            state.RetryAt = time + .6;
            var target = state.Target;
            double d = p.Distance(target);
            var direction = (target.At - p.At) / d;
            var lateral = new Point(-direction.Z, direction.X);
            double forward = Math.Ceiling(Math.Min(22, d + 4));
            double reach = p.Role == "ranged" ? p.Range - .15 : Reach(p, target, .04);
            double back = Math.Min(1, p.Radius * .5);
            if (!state.Anchor.HasValue)
            {
                state.Anchor = p.At;
                state.Facing = direction;
            }
            bool Legal(Point a, Point b) => (b - state.Anchor.Value).Dot(state.Facing) >= -back - Epsilon &&
                ClearLine(a, b) && Passes(a, b, 1.7, neighbors);
            double footprintRadius = target.Footprint?.Measure(target.At).Radius ?? 0;
            double Remaining(Point q) => Math.Max(0, (q - target.At).Length - footprintRadius - reach);
            var start = new Node { At = p.At, Estimate = Remaining(p.At) };
            var open = new List<Node> { start };
            var nodes = new Dictionary<(int, int), Node> { [(0, 0)] = start };
            var closed = new HashSet<(int, int)>();
            while (open.Count > 0 && closed.Count < 240)
            {
                int first = 0;
                for (int i = 1; i < open.Count; i++)
                    if (open[i].Estimate < open[first].Estimate - Epsilon) first = i;
                var current = open[first];
                open.RemoveAt(first);
                closed.Add((current.X, current.Z));
                var offset = current.At - target.At;
                double distance = offset.Length;
                var goal = distance > 0 ? target.At + offset / distance * reach : target.At;
                if (target.Kind == "base" ? AttackDistance(current.At, target) <= reach :
                    distance <= reach || distance <= reach + 2 && Legal(current.At, goal))
                {
                    var path = new List<Point>();
                    for (var node = current; node.Previous != null; node = node.Previous) path.Add(node.At);
                    path.Reverse();
                    if (target.Kind != "base" && distance > reach) path.Add(goal);
                    if (path.Count == 0) return false;
                    state.Path = path;
                    state.Index = 0;
                    state.Goal = target.At;
                    state.Expires = time + Math.Min(5, 2 + current.Cost / Math.Max(1, p.Speed));
                    return true;
                }
                foreach (var dir in Directions)
                {
                    int x = current.X + dir.X, z = current.Z + dir.Z;
                    if (x < -1 || x > forward || Math.Abs(z) > 12 || closed.Contains((x, z))) continue;
                    var q = p.At + (direction * x + lateral * z);
                    double cost = current.Cost + (dir.X == 0 || dir.Z == 0 ? 1 : Math.Sqrt(2));
                    nodes.TryGetValue((x, z), out var node);
                    if (node != null && node.Cost <= cost + Epsilon || !Legal(current.At, q)) continue;
                    if (node == null)
                    {
                        node = new Node { At = q, X = x, Z = z };
                        nodes.Add((x, z), node);
                        open.Add(node);
                    }
                    node.Cost = cost;
                    node.Estimate = cost + Remaining(q);
                    node.Previous = current;
                }
            }
            return false;
        }
    }
}
