using System;
using System.Collections.Generic;
using System.Linq;

namespace AshRules
{
    public sealed partial class LaneMatch
    {
        // Only minions attacking an opposing core use the collision outline.
        // Sensing, pursuit and tower range all keep ordinary center distance.
        double AttackDistance(Point from, Unit target)
        {
            double ordinary = (from - target.At).Length;
            if (target.Footprint == null) return ordinary;
            var choices = new List<(Point Hit, double Distance)>();
            foreach (var edge in target.Footprint.Edges)
            {
                var hit = edge.A + edge.Delta * edge.Fraction(from, false);
                double d = (from - hit).Length;
                if (d < ordinary && d > .001) choices.Add((hit, d));
            }
            // A nearer wall edge is not hittable if the approach crosses
            // another wall. A failed search must never fall back to the center.
            foreach (var choice in choices.OrderBy(c => c.Distance))
            {
                var contact = choice.Hit + (from - choice.Hit) / choice.Distance * .66;
                if (Walkable(contact) && ClearLine(from, contact)) return choice.Distance;
            }
            return double.PositiveInfinity;
        }
    }
}
