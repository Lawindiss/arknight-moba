using System;

namespace AshRules
{
    public sealed partial class LaneMatch
    {
        sealed class Shot
        {
            internal Unit Source, Target;
            internal int Generation;
            internal double Start;
            internal LaneShot View;
        }

        bool Protected(Unit unit)
        {
            if (!unit.Structure) return false;
            foreach (var guard in unit.Guards) if (guard.Alive) return true;
            return false;
        }

        static double Sight(Unit eye) => eye.Hero ? 26 : eye.Minion ? 18 : eye.Kind == "tower" ? 25 : 32;
        static double Detection(Unit eye) => eye.Hero || eye.Minion ? 0 : eye.Kind == "tower" ? eye.Range : 16;

        internal bool Visible(string team, Unit target)
        {
            if (target.Structure || target.Team == team || target.RevealedUntil > time) return true;
            foreach (var eye in units)
            {
                if (!eye.Alive || eye.Companion || eye.Team != team) continue;
                double radius = Sight(eye), detection = Detection(eye);
                double d = eye.Distance(target);
                if (d > radius) continue;
                if (detection > 0 && d <= detection) return true;
                bool hidden = false;
                foreach (var brush in brushes)
                {
                    if (!brush.Contains(target.At)) continue;
                    hidden = !brush.Contains(eye.At);
                    break;
                }
                if (!hidden) return true;
            }
            return false;
        }

        static double Reach(Unit p, Unit target, double margin = .08) =>
            Math.Max(p.Range + margin, target.Minion ? p.Radius + target.Radius + margin : 0);

        void MinionTurn(Unit p)
        {
            bool wasFighting = p.Target != null;
            p.Target = duel == null ? SelectTarget(p) : SelectWithHelp(p);
            var target = p.Target;
            if (target == null)
            {
                if (wasFighting) p.Plan = null;
                March(p);
                return;
            }
            double d = AttackDistance(p.At, target);
            if (p.Role == "ranged" && d > p.Range + 1e-8 && !MovementLocked(p))
            {
                double distance = p.Distance(target);
                double standOff = p.Range - Math.Min(.35, p.Range * .04) + Math.Max(0, distance - d);
                var stop = target.At + (p.At - target.At) / distance * standOff;
                Move(p, stop);
                return;
            }
            if (d > Reach(p, target)) { Move(p, target.At); return; }
            duel?.RollLaneItem();
            if (p.Cooldown > 0) return;
            p.Cooldown = p.Interval;
            p.MoveUntil = time + Math.Max(.08, Math.Min(1.4, p.Interval * .9));
            // All three ordinary minion roles hit immediately, even ranged
            // units. The launch event follows the hit and any resulting death.
            Damage(p, target, p.Ad);
            Emit(new LaneEvent { Type = "attack", From = p.Id, To = target.Id, X = target.At.X, Z = target.At.Z });
        }

        bool CanShoot(Unit p, Unit u) => p.Alive && u.Alive && !u.Structure && u.Team != p.Team &&
            p.Distance(u) <= p.Range + 1e-8 && Visible(p.Team, u);

        void StructureTurn(Unit p)
        {
            if (Winner != null || duel == null && p.Cooldown > 1e-8) return;
            Unit target = null;
            double best = double.PositiveInfinity;
            foreach (var u in units)
            {
                if (!CanShoot(p, u)) continue;
                double d = p.Distance(u);
                // The JS comparator applies the -100 minion preference to
                // the left operand first. The order affects ties on a ring.
                if (d > p.Range) continue;
                if (p.Aggro == u && time < p.AggroUntil) { target = u; best = d; break; }
                if (target != null && (u.Minion ? -100 : 0) + d - (target.Minion ? -100 : 0) - best >= 0) continue;
                best = d;
                target = u;
            }
            if (target == null) return;
            duel?.RollLaneItem();
            if (p.Cooldown > 1e-8) return;
            if (p.Target != target) { p.Target = target; ++p.Generation; }
            p.Cooldown = p.Interval;
            double flight = Math.Max(minimumFlight, best / projectileSpeed);
            string projectileId = NextProjectile();
            Emit(new LaneEvent {
                Type = "attack", From = p.Id, To = target.Id, X = target.At.X, Z = target.At.Z,
                Duration = flight, ProjectileId = projectileId
            });
            var shot = new Shot {
                Source = p, Target = target, Start = time, Generation = p.Generation,
                View = new LaneShot {
                    Id = projectileId, From = p.Id, To = target.Id,
                    X = p.At.X, Z = p.At.Z, TargetX = target.At.X, TargetZ = target.At.Z, Duration = flight
                }
            };
            shots.Add(shot);
            duel?.QueueShot(() => ResolveShot(shot));
        }

        void ResolveShots()
        {
            for (int i = shots.Count - 1; i >= 0; i--) ResolveShot(shots[i]);
        }

        bool ResolveShot(Shot shot)
        {
            var p = shot.Source;
            var u = shot.Target;
            if (u.Alive)
            {
                shot.View.TargetX = u.At.X;
                shot.View.TargetZ = u.At.Z;
            }
            double progress = Math.Min(1, (time - shot.Start) / shot.View.Duration);
            shot.View.Progress = progress;
            shot.View.X = p.At.X + (shot.View.TargetX - p.At.X) * progress;
            shot.View.Z = p.At.Z + (shot.View.TargetZ - p.At.Z) * progress;
            if (progress < 1 - 1e-8) return false;
            shots.Remove(shot);
            if (shot.Generation != p.Generation || !CanShoot(p, u)) return true;
            bool heat = p.Kind == "tower" && u.Hero;
            int stack = heat && time - p.HeatedAt < resetHeat - 1e-8 ? Math.Min(maxHeat, p.Heat + 1) : 0;
            double raw = p.Ad * (1 + heatStep * stack);
            // A blocked shot disappears without registering an impact or heating the tower.
            if (!Damage(p, u, raw)) return true;
            if (heat) { p.Heat = stack; p.HeatedAt = time; }
            Emit(new LaneEvent { Type = "structureHit154", From = p.Id, To = u.Id, RawDamage = raw, X = u.At.X, Z = u.At.Z });
            return true;
        }

        void Emit(LaneEvent e)
        {
            e.Id = duel == null ? ++eventId : duel.PublishLaneEvent(e);
            events.Add(e);
        }

        internal bool Damage(Unit p, Unit u, double amount, bool magic = false, int slot = -1, bool trueDamage = false,
            bool enhancedAttack = false)
        {
            if (Protected(u)) return false;
            double resist = magic ? u.Mr : u.Armor * (p.Kind == "tower" ? 1 - armorPen : 1);
            if (duel != null && p.Hero && !u.Structure) resist = duel.EquipmentResistance(p.Team, u.Armor, u.Mr, magic);
            double damage = trueDamage ? Round(amount) : Round(amount * (100 / (100 + Math.Max(0, resist))));
            if (u.Hero)
            {
                bool landed = duel.ApplyLaneDamage(p, u, damage);
                if (!u.Alive) InvalidateShots(u);
                return landed;
            }
            double before = u.Hp;
            u.Hp = Math.Max(0, before - damage);
            Emit(new LaneEvent {
                Type = "hit", From = p.Id, To = u.Id, X = u.At.X, Z = u.At.Z,
                Amount = Math.Min(damage, Math.Ceiling(before)), SkillSlot = slot, DamageType = trueDamage ? "true" : magic ? "arts" : "physical"
            });
            if (duel != null) duel.LaneImpact(p, u, slot, trueDamage, Math.Min(damage, Math.Ceiling(before)), enhancedAttack);
            if (u.Hp > 0) return damage > 0;
            u.Alive = false;
            if (u.Companion) { InvalidateShots(u); return true; }
            if (u.Minion)
            {
                Emit(new LaneEvent {
                    Type = "minionDeath", Subject = u.Id, Team = u.Team,
                    EnemySaw = Visible(p.Team, u), X = u.At.X, Z = u.At.Z
                });
            }
            else
            {
                ++u.Generation;
                u.Target = null;
                if (u.Kind == "tower")
                {
                    Emit(new LaneEvent { Type = "towerDestroyed", Subject = u.Id, Team = u.Team, X = u.At.X, Z = u.At.Z });
                    int gain = duel != null ? duel.DeploymentReward(p.Team, 15) : (p.Team == "A" ? blue : red).DestroyTower();
                    if (gain > 0) Emit(new LaneEvent {
                        Type = "costGain", Amount = gain, Team = p.Team, Reason = "tower", X = u.At.X, Z = u.At.Z
                    });
                }
                else
                {
                    Winner = p.Team;
                    Emit(new LaneEvent { Type = "end", Winner = p.Team });
                }
            }
            InvalidateShots(u);
            return true;
        }

        internal void InvalidateShots(Unit u)
        {
            foreach (var structure in units)
            {
                if (!structure.Structure || structure.Target != u) continue;
                ++structure.Generation;
                structure.Target = null;
            }
        }
    }
}
