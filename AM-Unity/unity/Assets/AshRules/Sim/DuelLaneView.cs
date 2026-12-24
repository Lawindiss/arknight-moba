using System;
using System.Collections.Generic;

namespace AshRules
{
    // Only the data a player may render. No opponent routes, hidden target IDs,
    // raw pending jobs, or per-unit visibility flags are sent to the client.
    public sealed class DuelLaneView
    {
        public string Winner;
        public double NextWave;
        public DuelLaneUnit[] Units;

        internal bool Includes(string id)
        {
            foreach (var unit in Units) if (unit.Id == id) return true;
            return false;
        }
    }

    public struct DuelLaneUnit
    {
        public string Id, Kind, Role, Team;
        public bool Alive, Protected, Attacking, TargetingMe;
        public double X, Z, Hp, MaxHp, Stun, Range, Speed;
    }

    public sealed partial class LaneMatch
    {
        internal DuelLaneView Project(string team)
        {
            var visible = new List<DuelLaneUnit>();
            foreach (var u in units)
            {
                if (u.Hero || u.Companion || u.Minion && !u.Alive || !Visible(team, u)) continue;
                visible.Add(new DuelLaneUnit {
                    Id = u.Id, Kind = u.Kind, Role = u.Role, Team = u.Team,
                    Alive = u.Alive, Protected = Protected(u), X = u.At.X, Z = u.At.Z,
                    Hp = u.Hp, MaxHp = u.MaxHp, Stun = u.Stun, Range = u.Range, Speed = u.Speed,
                    TargetingMe = u.Alive && u.Target?.Hero == true && u.Target.Team == team && u.Distance(u.Target) <= u.Range,
                    Attacking = u.Alive && (u.Minion ? MovementLocked(u) : u.Cooldown > u.Interval - .45)
                });
            }
            return new DuelLaneView { Winner = Winner, NextWave = nextWave, Units = visible.ToArray() };
        }

        internal DuelVision[] Sources(string team)
        {
            var eyes = new List<DuelVision>();
            foreach (var u in units)
            {
                if (u.Team != team || !u.Alive || u.Companion) continue;
                eyes.Add(new DuelVision {
                    Kind = u.Kind, X = u.At.X, Z = u.At.Z, Radius = Sight(u), Detection = Detection(u)
                });
            }
            return eyes.ToArray();
        }

        internal bool SeesPoint(string team, double x, double z) =>
            Visible(team, new Unit { At = new Point(x, z) });

        internal void AddVisibleShots(List<DuelProjectile> result, string team, Func<string, bool> known)
        {
            foreach (var shot in shots)
            {
                var q = shot.View;
                if (shot.Source.Team != team && !SeesPoint(team, q.X, q.Z)) continue;
                bool target = known(q.To);
                result.Add(new DuelProjectile {
                    Id = q.Id, X = q.X, Z = q.Z, Duration = q.Duration, Progress = q.Progress,
                    From = q.From, To = target ? q.To : null, TargetX = target ? (double?)q.TargetX : null,
                    TargetZ = target ? (double?)q.TargetZ : null
                });
            }
        }
    }
}
