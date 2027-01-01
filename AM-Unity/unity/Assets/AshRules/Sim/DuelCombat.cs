using System;

namespace AshRules
{
    // Both training modes use Chen and Eyjafjalla, the standard weapon
    // profile in attackDefault199. The attack interval still starts at input.
    internal static class BasicAttackTiming
    {
        internal static double StandardWindup(double interval) =>
            Math.Max(.025, Math.Min(.10, interval * .10));

        // Match the short, planted movement window in installWalkAttack188.
        internal static double FollowThrough(double interval, double elapsed) =>
            Math.Min(.15, Math.Min(interval * .125, Math.Max(0, interval - elapsed) * .5));
    }

    public sealed partial class DuelMatch
    {
        // Windups and flying attacks share the original pending13 ordering.
        // A cancelled windup never becomes a projectile. A projectile keeps its
        // launch damage and duration while following the moving target.
        sealed class Pending
        {
            internal Actor Owner;
            internal bool CursorAttack, RefundLostTarget;
            internal LaneMatch.Unit Target, Star;
            internal int Skill = -1;
            internal Func<bool> Resolve;
            internal string ProjectileId;
            internal double Start, Due, Duration, Damage;
            internal double OriginX, OriginZ, X, Z, TargetX, TargetZ, Progress;
        }

        void TryWindup(Actor p, bool cursor = false, bool refundLostTarget = false)
        {
            if (!p.Alive || p.Stun > 0 || p.Cooldown > Epsilon || p.Windup != null ||
                time + Epsilon < p.MoveLockedUntil || (!cursor && p.Body.Walked) || !CanTarget(p, p.LaneTarget) || !p.InRange) return;
            double windup = LegacyAttackTiming
                ? Math.Min(.30, Math.Max(.06, p.Interval * .24))
                : BasicAttackTiming.StandardWindup(p.Interval);
            if (Math.Abs(p.AimZ - p.Body.Z) > .03) p.Face = Math.Sign(p.AimZ - p.Body.Z);
            p.AttackId = ++attackSequence;
            p.AttackStart = time;
            p.AttackLaunch = time + windup;
            p.AttackEnd = time + p.Interval;
            p.Windup = new Pending { Owner = p, CursorAttack = cursor, RefundLostTarget = refundLostTarget,
                Target = p.LaneTarget, Start = time, Due = time + windup };
            p.Cooldown = p.Interval;
            p.MoveLockedUntil = p.Windup.Due;
            p.Phase = "windup";
            pending.Add(p.Windup);
            Emit("attackWindup188", p, p.Enemy, other: p.LaneTarget?.Id);
        }

        void CancelWindup(Actor p, string reason)
        {
            if (p.Windup == null) return;
            p.Windup = null;
            p.Phase = "cancelled";
            p.MoveLockedUntil = p.ProtectedUntil = p.BufferUntil = 0;
            Emit("attackCancel188", p, reason: reason);
        }

        void ResolvePending()
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var job = pending[i];
                if (job.Resolve != null)
                {
                    if (job.Resolve()) pending.RemoveAt(i);
                    continue;
                }
                var p = job.Owner;
                if (job.ProjectileId != null)
                {
                    // No projectile-slow fields in this lineup. Using the
                    // original launch clock avoids accumulating interpolation error.
                    job.Progress = Math.Min(1, (time - job.Start) / job.Duration);
                    if (job.Target == null || job.Target.Alive)
                    {
                        job.TargetX = job.Target?.At.X ?? p.Enemy.Body.X;
                        job.TargetZ = job.Target?.At.Z ?? p.Enemy.Body.Z;
                    }
                    job.X = job.OriginX + (job.TargetX - job.OriginX) * job.Progress;
                    job.Z = job.OriginZ + (job.TargetZ - job.OriginZ) * job.Progress;
                    if (job.Progress < 1 - Epsilon) continue;
                    pending.RemoveAt(i);
                    if (p.Alive && (job.Target?.Alive ?? p.Enemy.Alive)) ResolveArtsAttack(job);
                    continue;
                }
                if (time + (LegacyAttackTiming ? 0 : Epsilon) < job.Due) continue;
                pending.RemoveAt(i);
                if (p.Windup != job) continue;
                if (!p.Alive || p.Stun > 0)
                {
                    CancelWindup(p, "interrupted");
                    continue;
                }
                if (!(job.Target?.Alive ?? p.Enemy.Alive))
                {
                    // Only the unlaunched cursor attack can own this reservation.
                    // Spells and control effects have already removed their windup.
                    if (job.RefundLostTarget) p.Cooldown = 0;
                    CancelWindup(p, job.RefundLostTarget ? "invalid-target" : "interrupted");
                    continue;
                }
                // A due attack enters the item hook before the legacy range
                // check. An interrupted reservation never reaches that hook.
                NextSample();
                if (TargetDistance(p, job.Target) > p.Range + 1 ||
                    !CanTarget(p, job.Target) || p.Body.Destination.HasValue || p.Cast != null)
                {
                    CancelWindup(p, "invalid-target");
                    continue;
                }
                Launch(job);
            }
        }

        void Launch(Pending swing)
        {
            var p = swing.Owner;
            p.Windup = null;
            p.Phase = "recovery";
            p.AttackLaunch = time;
            int effect = p.RBuff > 0 ? 2 : p.QBuff > 0 ? 0 : -1;
            double interval = p.Interval * (effect == 2 ? .65 : effect == 0 ? .8 : 1);
            p.AttackEnd = swing.Start + interval;
            p.ProtectedUntil = LegacyAttackTiming && !swing.CursorAttack ? time + .06 : time;
            p.BufferUntil = 0;
            p.Cooldown = Math.Max(0, interval - (time - swing.Start) + Dt);
            p.MoveLockedUntil = LegacyAttackMovement
                ? swing.Start + Math.Min(1.4, interval * .9) * .9
                : time + BasicAttackTiming.FollowThrough(interval, time - swing.Start);
            p.Body.CancelBoost(time);
            string projectile = null;
            if (p.Hero == "eyja")
            {
                projectile = lanes?.NextProjectile() ?? "flight195-" + ++projectileSequence;
                pending.Add(new Pending {
                    Owner = p, Target = swing.Target, ProjectileId = projectile, Start = time,
                    Duration = Math.Max(.15, TargetDistance(p, swing.Target) / 65), Skill = effect,
                    Damage = p.BasicDamage * (effect == 2 ? 1.9 : effect == 0 ? 1.25 : 1),
                    OriginX = p.Body.X, OriginZ = p.Body.Z, X = p.Body.X, Z = p.Body.Z,
                    TargetX = swing.Target?.At.X ?? p.Enemy.Body.X, TargetZ = swing.Target?.At.Z ?? p.Enemy.Body.Z
                });
            }
            else
            {
                bool critical = swing.Target?.Structure != true && p.Gear.Crit > 0 && NextSample() < p.Gear.Crit;
                double amount = p.Ad * (critical ? 2 : 1);
                if (swing.Target != null) DamageUnit(p, swing.Target, amount * (1 + p.Stacks * chen.Bonus));
                else Damage(p, amount, false);
            }
            Emit("attack", p, p.Enemy, projectile: projectile, slot: effect, other: swing.Target?.Id);
        }

        void Damage(Actor p, double amount, bool magic, int slot = -1, bool trueDamage = false, bool enhancedAttack = false, bool collateral = false)
        {
            var target = p.Enemy;
            if (Immune(target)) return;
            bool skill = slot >= 0 && !enhancedAttack;
            p.RevealedUntil = time + 1.5;
            if (p.Hero == "chen" && !trueDamage && !magic) amount *= 1 + p.Stacks * chen.Bonus;
            double resistance = EquipmentResistance(p.Team, target.Armor, target.Mr, magic);
            double damage = Math.Floor(amount * (trueDamage ? 1 : 100 / (100 + resistance)) + .5);
            double absorbed = Math.Min(damage, target.Shield);
            target.Shield -= absorbed;
            if (absorbed > 0 && target.Shield <= 0) Emit("shieldBreak", target, target);
            damage = Math.Floor(damage - absorbed + .5);
            double before = target.Hp;
            target.Hp = Math.Max(0, before - damage);
            target.Body.CancelBoost(time);
            Emit("hit", p, target, amount: Math.Min(damage, Math.Ceiling(before)),
                damageType: trueDamage ? "true" : magic ? "arts" : "physical", slot: slot);
            if (target.Hp <= 0)
            {
                target.Alive = false;
                target.QBuff = target.RBuff = 0;
                target.SetStats();
                target.Shield = target.ShieldTime = target.GhostTime = 0;
                target.Deaths++;
                target.Respawn = Math.Ceiling(12 + target.Level * 1.2);
                p.Kills++;
                AwardKill(p);
            }
            if (damage + absorbed > 0) SwordOnHit(p, slot, trueDamage);
            if (lanes != null)
            {
                Sync(p);
                Sync(target);
                if (!target.Alive) lanes.InvalidateShots(target.Pawn);
                if (damage + absorbed > 0)
                {
                    target.LastAttackerAt = target.Alive ? time : double.NegativeInfinity;
                    lanes.Provoke(p.Pawn, target.Pawn, !skill);
                }
            }
            HealOnDamage(p, Math.Min(damage, Math.Ceiling(before)), !skill && !trueDamage && !collateral);
            if (!target.Alive && target.Hero == "chen") CancelChen(target);
        }

        // The 1v1 settlement has no assists, farm or inventory rewards. The
        // victim's debt reduces future bounties. Passive income never pays it.
        void AwardKill(Actor p)
        {
            var victim = p.Enemy;
            double normal = Math.Min(420, 300 + Math.Max(0, victim.Level - 6) * 10);
            int price = Math.Max(60, (int)Math.Floor(normal - victim.Debt + Epsilon));
            bool suppressed = time >= 360 && victim.CombatIncome - p.CombatIncome + Epsilon <
                Math.Max(100, p.CombatIncome * .05);
            int bonus = suppressed ? 0 : Math.Min(700, Math.Max(0, (int)Math.Floor(victim.Potential - 100 + Epsilon)));
            if (bonus > 0) victim.Potential = Math.Max(0, victim.Potential - bonus - 100);
            victim.Debt = Math.Min(normal - 60, victim.Debt + .4 * price);
            double recovered = Math.Min(p.Debt, price * .2);
            p.Debt = Math.Max(0, p.Debt - recovered - bonus * .2);
            p.Potential += Math.Max(0, price - recovered / .2) / 3.5;
            p.CombatIncome += price;
            p.Wallet.Credit(price + bonus);
            Emit("gold", to: p, team: p.Team, amount: price);
            if (bonus > 0) Emit("gold", to: p, team: p.Team, amount: bonus);
            Emit("heroKill36", p, victim, p.Team);
            AddExperience(p, 160);
            int before = (int)Math.Floor(p.Cost + 1e-7);
            p.Cost = Math.Min(500, p.Cost + 8);
            int gained = (int)Math.Floor(p.Cost + 1e-7) - before;
            if (gained > 0) Emit("costGain", team: p.Team, reason: "hero", amount: gained);
        }

        void AddExperience(Actor p, double amount)
        {
            p.Xp += amount;
            while (p.Level < xpLevelCap && p.Xp >= 280 + 100 * (p.Level - 1))
            {
                p.Xp -= 280 + 100 * (p.Level - 1);
                p.Level++;
                p.Points++;
                double oldHp = p.MaxHp;
                p.SetStats();
                if (p.Alive) p.Hp = Math.Min(p.MaxHp, p.Hp + p.MaxHp - oldHp);
                Emit("level", to: p, team: p.Team);
            }
            if (p.Level >= xpLevelCap) p.Xp = 0;
        }
    }
}
