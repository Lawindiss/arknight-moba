using System;
using System.Collections.Generic;

namespace AshRules
{
    public sealed partial class LaneMatch
    {
        const double MaxRadius = 2.15;
        readonly BodyGrid grid = new BodyGrid();
        // Unit vectors for 0, ±22.5°, ±45° and ±90° in binary64. The CRT
        // rounds sin(pi/4) differently across platforms. A single bit can
        // change which minion on a contact ring gets targeted first.
        static readonly Point[] Steering = {
            new Point(1, 0),
            new Point(0.9238795325112867, 0.3826834323650898),
            new Point(0.9238795325112867, -0.3826834323650898),
            new Point(0.7071067811865476, 0.7071067811865475),
            new Point(0.7071067811865476, -0.7071067811865475),
            new Point(6.123233995736766e-17, 1),
            new Point(6.123233995736766e-17, -1)
        };

        // V8 computes a positive acute angle first. Correcting the negative
        // x quadrant with the low part of pi before the final subtraction
        // avoids a one-bit bearing error that can spread through dense waves.
        double Heading(double z, double x)
        {
            if (nav.Arena == null || x == 0 || z == 0) return Math.Atan2(z, x);
            double magnitude = Math.Atan(Math.Abs(z / x));
            const double PiTail = 1.2246467991473532e-16;
            if (x < 0) magnitude = Math.PI - (magnitude - PiTail);
            return z < 0 ? -magnitude : magnitude;
        }

        bool MovementLocked(Unit p) => time < p.MoveUntil - 1e-8;
        bool Walkable(Point a) => nav.Walkable(a.X, a.Z);
        bool ClearLine(Point a, Point b) => nav.WalkLine(a.X, a.Z, b.X, b.Z);

        // A body may leave an overlap created by spawning. The entire segment
        // must preserve at least the existing separation, up to the two radii.
        static bool Passes(Point a, Point b, double radius, Unit other)
        {
            var delta = b - a;
            var offset = other.At - a;
            double r = radius + other.Radius;
            double minimum = Math.Min(r * r, offset.Squared) - Epsilon;
            double t = delta.Squared > 0 ? Math.Max(0, Math.Min(1, offset.Dot(delta) / delta.Squared)) : 0;
            return (a + delta * t - other.At).Squared >= minimum;
        }

        static bool Passes(Point a, Point b, double radius, List<Unit> neighbors)
        {
            foreach (var other in neighbors) if (!Passes(a, b, radius, other)) return false;
            return true;
        }

        static double WalkBudget(Unit p) => p.Speed * (p.Slow > 0 ? 1 - (p.SlowFraction ?? .4) : 1) * Dt;

        void Steer(Unit p, Point goal)
        {
            if (MovementLocked(p) || !Walkable(p.At)) return;
            var delta = goal - p.At;
            double d = delta.Length;
            if (d < .02) return;
            double step = Math.Min(d, WalkBudget(p));
            var target = p.Target;
            if (target != null && AttackDistance(p.At, target) > Reach(p, target) &&
                (ClearLine(p.At, target.At) || target.Kind == "base"))
            {
                if (AvoidPocket(p, target, step)) return;
            }
            else p.Detour = null;

            bool contact = false;
            if (target != null)
            {
                double distance = p.Distance(target);
                double stop = p.Role == "ranged" ? p.Range - .15 : Reach(p, target, .04);
                step = Math.Min(step, Math.Max(0, distance - stop));
                contact = AttackDistance(p.At, target) <= Reach(p, target) + .42;
            }
            if (step <= Epsilon) return;
            var neighbors = grid.Near(p, step + p.Radius + MaxRadius);
            var forward = p.Forward;
            bool march = target == null && forward.Squared > 0;
            double tangent = march ? Heading(forward.Z, forward.X) - Heading(delta.Z, delta.X) : 0;
            for (int i = 0; i < Steering.Length + (march ? 3 : 0); i++)
            {
                double cos, sin;
                if (i < Steering.Length)
                {
                    cos = Steering[i].X;
                    sin = Steering[i].Z;
                }
                else
                {
                    double angle = i == Steering.Length ? tangent + Math.PI / 2 :
                        i == Steering.Length + 1 ? tangent - Math.PI / 2 : tangent;
                    cos = Math.Cos(angle);
                    sin = Math.Sin(angle);
                }
                var direction = new Point(delta.X * cos - delta.Z * sin, delta.X * sin + delta.Z * cos) / d;
                if (march && direction.Dot(forward) < -Epsilon) continue;
                var next = p.At + direction * step;
                if (contact && (next - target.At).Length >= p.Distance(target) - Epsilon) continue;
                if (!ClearLine(p.At, next) || !Passes(p.At, next, p.Radius, neighbors)) continue;
                Walk(p, next);
                break;
            }
        }

        void Walk(Unit p, Point goal)
        {
            var from = p.At;
            double x = from.X, z = from.Z;
            nav.Walk(ref x, ref z, goal.X, goal.Z, WalkBudget(p));
            p.At = new Point(x, z);
            grid.Update(p, from);
        }
    }
}
