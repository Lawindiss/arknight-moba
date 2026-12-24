using System;
using System.Collections.Generic;
using System.Linq;

namespace AshRules
{
    public sealed partial class LaneMatch
    {
        // A lane checkpoint or a combat destination can lie inside the
        // arena's collision mesh. Project the goal, never the moving unit.
        internal sealed class RoutePlan
        {
            internal Point Raw, Goal;
            internal Point[] Path;
            internal bool Projected;
            internal int RouteIndex, Index;
            internal double Stall, RetryAt;

            internal bool Arrived(Unit p, Point checkpoint) => Projected && Path != null &&
                RouteIndex == p.RouteIndex && (Raw - checkpoint).Length < .001 && (p.At - Goal).Length < .2;
        }

        IEnumerable<Point> Destinations(Point raw)
        {
            var seen = new HashSet<(int, int)>();
            var options = new List<Point>();
            void Add(Point q)
            {
                if (!Walkable(q)) return;
                var key = ((int)Round(q.X * 1000), (int)Round(q.Z * 1000));
                if (seen.Add(key)) options.Add(q);
            }
            var resolved = nav.Resolve(raw.X, raw.Z);
            Add(new Point(resolved.X, resolved.Z));
            foreach (var q in nav.Arena.Projections(raw, .8, 1e-8)) Add(q);
            return options.OrderBy(q => (q - raw).Length).Take(24);
        }

        // A short moving-target adjustment can reuse the previous route.
        // A stalled plan must still be rebuilt from today's approach point.
        void PlanRoute(Unit p, RoutePlan plan, Point raw)
        {
            plan.RetryAt = time + .75;
            plan.Index = 0;
            plan.Projected = !Walkable(raw);
            var choices = plan.Projected ? Destinations(raw) : new[] { raw };
            foreach (var goal in choices)
            {
                plan.Goal = goal;
                if ((p.At - goal).Length < .02 || ClearLine(p.At, goal))
                {
                    plan.Path = new[] { goal };
                    return;
                }
                var path = new List<(double X, double Z)>();
                nav.FindPath(p.At.X, p.At.Z, goal.X, goal.Z, path);
                if (path.Count == 0) continue;
                plan.Path = path.Select(q => new Point(q.X, q.Z)).ToArray();
                return;
            }
        }

        void Move(Unit p, Point raw)
        {
            if (nav.Arena == null || p.Target != null && ClearLine(p.At, raw))
            {
                p.Plan = null;
                Steer(p, raw);
                return;
            }
            var plan = p.Plan;
            if (plan == null || (plan.Raw - raw).Length > 2 || plan.RouteIndex != p.RouteIndex)
                plan = p.Plan = new RoutePlan { Raw = raw, RouteIndex = p.RouteIndex };
            if (plan.Path == null)
            {
                if (time < plan.RetryAt) return;
                PlanRoute(p, plan, raw);
                if (plan.Path == null) return;
            }
            // Body separation may carry a unit past a node. Walk toward the
            // furthest visible remaining node with the normal speed budget.
            int last = plan.Path.Length - 1;
            while (plan.Index < last && (p.At - plan.Path[plan.Index]).Length < .15) ++plan.Index;
            for (int i = last; i > plan.Index; i--)
            {
                if (!ClearLine(p.At, plan.Path[i])) continue;
                plan.Index = i;
                break;
            }
            var before = p.At;
            Steer(p, plan.Path[plan.Index]);
            plan.Stall = (p.At - before).Length < .001 && (before - plan.Goal).Length > .2 ? plan.Stall + Dt : 0;
            if (plan.Stall < .6) return;
            plan.Path = null;
            plan.Stall = 0;
            plan.RetryAt = time;
        }
    }
}
