using System;
using Newtonsoft.Json.Linq;

namespace AshRules
{
    // Public clocks for a visible operator. Ranks and recharge stay private.
    public sealed class DuelEyjaState
    {
        public double QRemaining, RRemaining, Range, AutoRange;
    }

    public sealed partial class DuelMatch
    {
        sealed class EyjaRules
        {
            internal readonly double[] Mana = new double[3], Cooldowns = new double[3], Range = new double[3];
            internal EyjaRules(JToken hero)
            {
                for (int slot = 0; slot != 3; slot++)
                {
                    var skill = hero["skills"][slot];
                    Mana[slot] = (double)skill["mana"];
                    Cooldowns[slot] = (double)skill["cd"];
                    Range[slot] = (double?)skill["range"] ?? 0;
                    if (Range[slot] == 0) Range[slot] = (double)hero["range"];
                }
            }
        }

        bool CastEyja(Actor p, int slot, double? x, double? z)
        {
            bool aim = x.HasValue && Math.Abs(x.Value) < 1000 && Math.Abs(z.Value) < 1000;
            double dx = aim ? x.Value - p.Body.X : p.Face * 10, dz = aim ? z.Value - p.Body.Z : 0;
            double d = DuelNavigation.Hypot(dx, dz);
            if (d == 0) d = 1;
            double distance = Math.Min(d, eyja.Range[slot]);
            double tx = p.Body.X + dx / d * distance, tz = p.Body.Z + dz / d * distance;
            p.Mp -= eyja.Mana[slot];
            p.Cooldowns[slot] = eyja.Cooldowns[slot] * (1 - .05 * (p.Ranks[slot] - 1)) * 100 / (100 + p.Gear.Haste);
            Emit("skill", p, slot: slot, aimX: tx, aimZ: tz);
            if (slot == 0) p.QBuff = 7;
            else if (slot == 1)
            {
                double power = p.Arts * (1 + (p.Ranks[1] - 1) * .12);
                ArtsArea(p, tx, tz, 5.4, power * 2.5, 1, false);
            }
            else
            {
                p.QBuff = 0;
                p.RBuff = 10;
                ClearCompanion(p, 0);
            }
            if (slot < 2) SpawnCompanion(p, slot, tx, tz);

            // The talent rolls once after the complete cast. The same
            // reduction applies to all three remaining cooldowns.
            double fraction = .05 + NextSample() * .1;
            for (int i = 0; i < p.Cooldowns.Length; ++i) p.Cooldowns[i] *= 1 - fraction;
            CancelWindup(p, "skill");
            p.MoveLockedUntil = p.ProtectedUntil = 0;
            FinishInstantOrder(p);
            return true;
        }

        void FinishInstantOrder(Actor p)
        {
            double basicUntil = p.BasicUntil;
            var previousTarget = p.LaneTarget;
            StopChase(p);
            p.LaneTarget = previousTarget;
            p.BasicUntil = basicUntil;
            p.Body.ClearDestination();
            p.Body.CancelBoost(time);
            if (lanes != null) Sync(p);
        }

        static double AutoRange(Actor p) => p.RBuff > 0 ? 18 : p.QBuff > 0 ? p.BaseRange * .9 : p.BaseRange;

        static void UpdateEyja(Actor p)
        {
            p.QBuff = Math.Max(0, p.QBuff - Dt);
            p.RBuff = Math.Max(0, p.RBuff - Dt);
            if (p.Stun <= 0) p.Range = AutoRange(p);
        }

        void ArtsArea(Actor p, double x, double z, double radius, double amount, int slot, bool basic, LaneMatch.Unit primary = null)
        {
            bool InRange(double a, double b) => DuelNavigation.Hypot(a - x, b - z) <= radius;
            // Structures, the enemy operator, then spawned units retain the
            // order in Match.units even if some of them die during the hit.
            if (lanes != null)
                foreach (var u in NearbyUnits(p, true))
                    if (u.Structure && InRange(u.At.X, u.At.Z))
                        DamageUnit(p, u, basic ? amount : amount * .55, true, slot, enhancedAttack: basic && primary == u);
            var target = p.Enemy;
            if (target.Alive && InRange(target.Body.X, target.Body.Z))
                Damage(p, amount, true, slot, enhancedAttack: basic, collateral: basic && primary != null);
            foreach (var u in NearbyUnits(p, false))
                if (InRange(u.At.X, u.At.Z)) DamageUnit(p, u, amount, true, slot, enhancedAttack: basic && primary == u);
        }

        void ResolveArtsAttack(Pending job)
        {
            var p = job.Owner;
            if (job.Star != null && !ActiveCompanion(job.Star, p)) return;
            if (job.Skill == 2 && job.Star == null)
                ArtsArea(p, job.TargetX, job.TargetZ, 6.3, job.Damage, 2, true, job.Target);
            else if (job.Target != null) DamageUnit(p, job.Target, job.Damage, true, job.Skill, enhancedAttack: job.Star == null);
            else Damage(p, job.Damage, true, job.Skill, enhancedAttack: job.Star == null);
        }
    }
}
