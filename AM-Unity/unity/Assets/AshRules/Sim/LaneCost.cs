using System;
using Newtonsoft.Json.Linq;

namespace AshRules
{
    public sealed partial class LaneMatch
    {
        readonly DeploymentPoints blue, red;

        // The empty roster has equal net worth on both sides. Only passive
        // generation and tower destruction contribute in autonomous matches.
        sealed class DeploymentPoints
        {
            readonly double max, rate, lateRate, lateAt, tower;
            double value;

            internal DeploymentPoints(JToken rules)
            {
                value = (double?)rules?["start"] ?? 0;
                max = (double?)rules?["max"] ?? 500;
                rate = (double?)rules?["rate"] ?? .5;
                lateAt = (double?)rules?["lateAt"] ?? 600;
                lateRate = (double?)rules?["lateRate"] ?? .75;
                tower = (double?)rules?["tower"] ?? 15;
            }

            internal int Balance => (int)Math.Floor(value + 1e-7);

            void Gain(double n) => value = Math.Max(value, Math.Min(max, value + n));

            internal void Advance(double time) => Gain((time >= lateAt ? lateRate : rate) * Dt);

            internal int DestroyTower()
            {
                int previous = Balance;
                Gain(Round(tower));
                return Balance - previous;
            }
        }
    }
}
