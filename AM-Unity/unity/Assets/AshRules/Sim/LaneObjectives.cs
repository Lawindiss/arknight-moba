using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace AshRules
{
    public sealed partial class LaneMatch
    {
        // Empty rosters never contest jungle objectives. Their initial map
        // notices still occupy event IDs between projectile and combat events.
        sealed class ObjectiveClock
        {
            internal string Kind;
            internal Point Home;
            internal double Remaining;
            internal bool Warned, Spawned;
        }

        readonly List<ObjectiveClock> objectives = new List<ObjectiveClock>();

        void AddObjectives(JToken map)
        {
            if (nav.Arena == null || !(map["objectives"] is JArray definitions)) return;
            foreach (var row in definitions)
            {
                string kind = (string)row["epic163"];
                if (kind != "dragon" && kind != "baron") continue;
                objectives.Add(new ObjectiveClock {
                    Kind = kind, Home = new Point(row), Remaining = kind == "dragon" ? 300 : 1200
                });
            }
        }

        // Match adds objectives at the start of tick one, after any manual
        // opening wave and before later minions. Even ticks run in reverse.
        int ObjectiveTurn(bool reverse)
        {
            if (objectives.Count == 0) return -1;
            int boundary = units.FindIndex(u => u.Minion && !u.BeforeObjectives);
            if (boundary < 0) boundary = units.Count;
            return reverse ? units.Count - boundary : boundary;
        }

        void AdvanceObjectives(bool reverse)
        {
            for (int i = 0; i < objectives.Count; i++)
            {
                var clock = objectives[reverse ? objectives.Count - 1 - i : i];
                if (clock.Spawned) continue;
                // Countdown completion revives the objective. Its first
                // active turn emits the spawn notice one tick later.
                if (clock.Remaining > 0) { clock.Remaining -= Dt; continue; }
                clock.Spawned = true;
                ObjectiveNotice(clock, "spawn");
            }
        }

        void WarnObjectives()
        {
            foreach (var clock in objectives)
            {
                if (clock.Warned || clock.Remaining > 30 || clock.Remaining <= 0) continue;
                clock.Warned = true;
                ObjectiveNotice(clock, "soon");
            }
        }

        void ObjectiveNotice(ObjectiveClock clock, string action) => Emit(new LaneEvent {
            Type = "objective163", Objective = clock.Kind, Action = action, X = clock.Home.X, Z = clock.Home.Z
        });
    }
}
