using System;
using System.Collections.Generic;
using Point = AshRules.LaneMatch.Point;
using Unit = AshRules.LaneMatch.Unit;

namespace AshRules
{
    // Separate from heroes and lane structures so both training modes can
    // expose exactly the visible summons. A companion supplies no vision.
    public sealed class DuelCompanion
    {
        public string Id, Team, Owner;
        public int Slot;
        public double X, Z, Hp, MaxHp, Range, Speed, Stun, Expires;
        public bool Attacking, TargetingMe;
    }

    public sealed partial class LaneMatch
    {
        internal sealed partial class Unit
        {
            internal bool Companion => Kind == "summon";
            internal int CompanionSlot;
            internal bool CompanionTargetsHero;
            internal double Expires, AnimUntil, PathUntil;
            internal Point PathGoal;
            internal int Waypoint;
            internal List<(double X, double Z)> Path;
        }

        internal void AddCompanion(Unit s)
        {
            s.Id = "eyjaCompanion" + ++sequence;
            units.Add(s);
        }

        internal void RemoveCompanion(Unit s) => units.Remove(s);
    }

    public sealed partial class DuelMatch
    {
        readonly List<Unit> companions = new List<Unit>();

        static Point Position(Actor p) => new Point(p.Body.X, p.Body.Z);
        static double TargetDistance(Actor p, Unit target) => target == null ? p.Distance : (Position(p) - target.At).Length;

        IEnumerable<Unit> NearbyUnits(Actor p, bool structures)
        {
            if (lanes != null)
            {
                foreach (var u in lanes.EnemyUnits(p.Pawn, structures)) yield return u;
                yield break;
            }
            foreach (var s in companions)
                if (s.Alive && s.Team != p.Team) yield return s;
        }

        Unit SummonCompanionTarget(Actor p, double reach, double? x, double? z)
        {
            var aim = x.HasValue && z.HasValue ? new Point(x.Value, z.Value) : Position(p);
            double best = p.Distance <= reach && CanTarget(p, null) ? (Position(p.Enemy) - aim).Length : double.PositiveInfinity;
            Unit chosen = null;
            foreach (var s in companions)
            {
                if (!CanTarget(p, s) || TargetDistance(p, s) > reach) continue;
                double d = (s.At - aim).Length;
                if (d < best) { best = d; chosen = s; }
            }
            return chosen;
        }

        void DamageUnit(Actor p, Unit target, double amount, bool magic = false, int slot = -1, bool trueDamage = false, bool enhancedAttack = false)
        {
            if (lanes != null)
            {
                lanes.Damage(p.Pawn, target, amount, magic, slot, trueDamage, enhancedAttack);
                return;
            }
            // Only a summoned unit can be targeted in the lane-free mode.
            double resist = EquipmentResistance(p.Team, target.Armor, target.Mr, magic);
            double n = Math.Floor(amount * (trueDamage ? 1 : 100 / (100 + resist)) + .5);
            p.RevealedUntil = time + 1.5;
            double before = target.Hp;
            target.Hp = Math.Max(0, before - n);
            target.Alive = target.Hp > 0;
            Emit("hit", p, other: target.Id, slot: slot, amount: Math.Min(n, Math.Ceiling(before)),
                damageType: trueDamage ? "true" : magic ? "arts" : "physical");
            if (n > 0) SwordOnHit(p, slot, trueDamage);
            HealOnDamage(p, Math.Min(n, Math.Ceiling(before)), !trueDamage && (slot < 0 || enhancedAttack));
        }

        Point Resolved(double x, double z)
        {
            var pt = navigation.Resolve(x, z);
            return new Point(pt.X, pt.Z);
        }

        Point FollowPoint(Actor p) => Resolved(p.Body.X + 4, p.Body.Z - 4);

        void ClearCompanion(Actor p, int slot)
        {
            foreach (var u in companions)
            {
                if (u.Team != p.Team || u.CompanionSlot != slot) continue;
                u.Alive = false;
                u.Hp = 0;
            }
        }

        void SpawnCompanion(Actor p, int slot, double x, double z)
        {
            ClearCompanion(p, slot);
            var star = new Unit {
                Kind = "summon", Role = "costStar", Team = p.Team, CompanionSlot = slot,
                At = slot == 0 ? FollowPoint(p) : Resolved(x, z), Expires = time + 7,
                MaxHp = Math.Floor(300 + p.MaxHp * .2 + .5),
                Ad = Math.Floor(30 + p.Arts * .35 + .5), Armor = 20, Mr = 20,
                Range = p.Range + 6, Speed = p.Body.Speed * 1.1, Interval = 1.4, Cooldown = .3
            };
            star.Hp = star.MaxHp;
            if (lanes != null) lanes.AddCompanion(star);
            else star.Id = "eyjaCompanion" + ++projectileSequence;
            companions.Add(star);
        }

        bool ActiveCompanion(Unit star, Actor owner) => star.Alive && owner.Alive && time < star.Expires &&
            (star.CompanionSlot == 1 || owner.QBuff > 0);

        void ExpireCompanions()
        {
            // Expiry precedes pending projectile callbacks in the JS match.
            foreach (var star in companions)
                if (star.Expires <= time + Dt || !ActiveCompanion(star, ForTeam(star.Team))) star.Alive = false;
        }

        void UpdateCompanions()
        {
            foreach (var s in companions)
            {
                var p = ForTeam(s.Team);
                if (!ActiveCompanion(s, p)) { s.Alive = false; continue; }
                if (lanes == null)
                {
                    s.Cooldown = Math.Max(0, s.Cooldown - Dt);
                    s.Stun = Math.Max(0, s.Stun - Dt);
                    s.Slow = Math.Max(0, s.Slow - Dt);
                }
                s.Speed = p.Body.Speed * 1.1;
                s.Target = null;
                s.CompanionTargetsHero = false;
                if (TargetDistance(p, s) > 24)
                {
                    s.At = FollowPoint(p);
                    s.Path = null;
                }
                if (s.Stun > 0) continue;
                bool target = StarTarget(p, s, out var unit);
                var follow = FollowPoint(p);
                if ((s.CompanionSlot == 0 || !target) && (s.At - follow).Length > 1.5)
                    NavigateCompanion(s, follow);
                if (target && s.Cooldown <= 0) FireStar(p, s, unit);
            }
            for (int i = companions.Count - 1; i >= 0; --i)
            {
                if (companions[i].Alive) continue;
                lanes?.RemoveCompanion(companions[i]);
                companions.RemoveAt(i);
            }
        }

        bool StarTarget(Actor p, Unit s, out Unit selected)
        {
            var center = s.CompanionSlot == 1 ? s.At : Position(p);
            selected = null;
            double best = (Position(p.Enemy) - center).Length;
            bool hero = best <= p.Range && CanTarget(p, null);
            if (hero && p.LaneTarget == null && (p.Chasing || time < p.BasicUntil)) return true;
            if (!hero) best = double.PositiveInfinity;
            if (lanes != null)
                foreach (var m in lanes.EnemyUnits(p.Pawn, false))
                {
                    if (!m.Minion || !lanes.Visible(p.Team, m)) continue;
                    double d = (m.At - center).Length;
                    if (d > p.Range) continue;
                    if (m == p.LaneTarget) { selected = m; return true; }
                    if (d < best) { selected = m; best = d; }
                }
            return selected != null || hero;
        }

        void NavigateCompanion(Unit s, Point goal)
        {
            if (s.Path == null || time > s.PathUntil || (goal - s.PathGoal).Length > 3)
            {
                s.Path ??= new List<(double X, double Z)>();
                navigation.FindPath(s.At.X, s.At.Z, goal.X, goal.Z, s.Path);
                s.PathUntil = time + 1.2;
                s.PathGoal = goal;
                s.Waypoint = 0;
            }
            double x = s.At.X, z = s.At.Z;
            while (s.Waypoint < s.Path.Count && DuelNavigation.Hypot(x - s.Path[s.Waypoint].X, z - s.Path[s.Waypoint].Z) < .25)
                s.Waypoint++;
            while (s.Waypoint + 1 < s.Path.Count && navigation.WalkLine(x, z, s.Path[s.Waypoint + 1].X, s.Path[s.Waypoint + 1].Z))
                s.Waypoint++;
            if (s.Waypoint >= s.Path.Count && !navigation.WalkLine(x, z, goal.X, goal.Z)) return;
            var next = s.Waypoint < s.Path.Count ? s.Path[s.Waypoint] : (goal.X, goal.Z);
            navigation.Walk(ref x, ref z, next.X, next.Z, s.Speed * (s.Slow > 0 ? 1 - (s.SlowFraction ?? .4) : 1) * Dt);
            var at = new Point(x, z);
            if ((at - s.At).Length <= .001) s.PathUntil = 0;
            else s.AnimUntil = 0;
            s.At = at;
        }

        void FireStar(Actor owner, Unit star, Unit target)
        {
            var at = target?.At ?? Position(owner.Enemy);
            string id = lanes?.NextProjectile() ?? "flight195-" + ++projectileSequence;
            double duration = Math.Max(.22, Math.Min(.48, (star.At - at).Length / 36));
            star.Target = target ?? owner.Enemy.Pawn;
            star.CompanionTargetsHero = target == null;
            star.AnimUntil = time + .45;
            star.Cooldown = star.Interval;
            events.Add(new DuelEvent(events.Count + 1L, tick, time, "attack", star.Id, target?.Id ?? owner.Enemy.Id,
                null, null, null, null, id, 0, 0, -1, null, null));
            pending.Add(new Pending {
                Owner = owner, Star = star, Target = target, Skill = star.CompanionSlot, ProjectileId = id, Start = time,
                Duration = duration, Damage = star.Ad, OriginX = star.At.X, OriginZ = star.At.Z, X = star.At.X, Z = star.At.Z,
                TargetX = at.X, TargetZ = at.Z
            });
        }

        DuelCompanion[] CompanionView(Actor observer, string hidden)
        {
            if (companions.Count == 0) return null;
            var visible = new List<DuelCompanion>();
            foreach (var s in companions)
            {
                if (!s.Alive || observer != null && s.Team != observer.Team && !CanTarget(observer, s)) continue;
                var p = ForTeam(s.Team);
                visible.Add(new DuelCompanion {
                    Id = s.Id, Team = s.Team, Owner = p.Id == hidden ? null : p.Id, Slot = s.CompanionSlot,
                    X = s.At.X, Z = s.At.Z, Hp = s.Hp, MaxHp = s.MaxHp, Stun = s.Stun, Range = s.Range,
                    Speed = s.Speed, Expires = s.Expires, Attacking = time < s.AnimUntil,
                    TargetingMe = observer != null && observer.Team != s.Team && s.CompanionTargetsHero
                });
            }
            return visible.Count != 0 ? visible.ToArray() : null;
        }
    }
}
