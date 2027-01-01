using System;
using Newtonsoft.Json.Linq;

namespace AshRules
{
    /// <summary>Animation and telegraph data for a currently visible cast.</summary>
    public sealed class DuelSkillCast
    {
        public int Slot, Strikes;
        public double X, Z, Dx, Dz, Range, Width, Windup;
        public bool Full, Invulnerable;
    }

    public sealed partial class DuelMatch
    {
        sealed partial class Actor
        {
            internal ChenCast Cast;
        }

        sealed class SkillRule
        {
            internal readonly double Mana, Windup, Duration, Range, Width, Cosine, Interval;
            internal readonly double Stun, Slow, SlowTime, PhysicalAd, MagicAd, MagicAp;
            internal readonly double[] Cooldowns, Physical, Magic;
            internal readonly int Hits;

            internal SkillRule(JToken hero, int slot, string key)
            {
                var spec = hero["mechanics152"][key];
                Mana = (double)hero["skills"][slot]["mana"];
                Cooldowns = spec["cd"].ToObject<double[]>();
                Windup = (double)spec["windup"];
                Duration = (double?)spec["duration"] ?? Windup;
                Hits = (int?)spec["hits"] ?? 1;
                Interval = (double?)spec["interval"] ?? 0;
                Range = (double)spec["range"];
                Width = (double?)spec["width"] ?? 0;
                // mechanics152 uses radians. The labels in skills[] use degrees.
                Cosine = Math.Cos(((double?)spec["angle"] ?? 0) * .5);
                Stun = (double?)spec["stun"] ?? 0;
                Slow = (double?)spec["slow"] ?? 0;
                SlowTime = (double?)spec["slowTime"] ?? 0;
                Physical = (spec["base"] ?? spec["physical"]).ToObject<double[]>();
                PhysicalAd = (double)(spec["ad"] ?? spec["physicalAd"]);
                Magic = spec["magic"]?.ToObject<double[]>();
                MagicAd = (double?)spec["magicAd"] ?? 0;
                MagicAp = (double?)spec["ap"] ?? 0;
            }
        }

        sealed class ChenRules
        {
            internal readonly int Max, StacksPerHit;
            internal readonly double Interval, Bonus;
            internal readonly SkillRule[] Spells;

            internal ChenRules(JToken hero)
            {
                var passive = hero["mechanics152"]["passive"];
                Max = (int)passive["max"];
                StacksPerHit = (int?)passive["stacksPerHit"] ?? 1;
                Interval = (double)passive["interval"];
                Bonus = (double)passive["physicalPerStack"];
                Spells = new[] { new SkillRule(hero, 0, "q"), new SkillRule(hero, 1, "e"), new SkillRule(hero, 2, "r") };
            }
        }

        // Capture origin, direction, learned rank and equipment scaling at
        // issue time. Re-evaluate target positions separately on every slash.
        sealed class ChenCast
        {
            internal int Slot, Strikes;
            internal SkillRule Rule;
            internal double Start, End, X, Z, Dx, Dz, Physical, Magic;
            internal bool Full;

            internal bool Covers(double x, double z)
            {
                double a = x - X, b = z - Z;
                double d = DuelNavigation.Hypot(a, b);
                if (d > Rule.Range + Rule.Width) return false;
                double along = a * Dx + b * Dz;
                if (Slot == 0)
                    return d <= Rule.Range + Epsilon && (d < .001 || along / d >= Rule.Cosine - Epsilon);
                return along >= 0 && along <= Rule.Range + Epsilon &&
                    Math.Abs(a * Dz - b * Dx) <= Rule.Width * .5 + Epsilon;
            }
        }

        bool Immune(Actor p) => p.Alive && p.Cast?.Slot == 2 && time < p.Cast.End - Epsilon;

        DuelSkillCast CastView(Actor p)
        {
            var c = p.Cast;
            return c == null ? null : new DuelSkillCast {
                Slot = c.Slot, Strikes = c.Strikes, X = c.X, Z = c.Z, Dx = c.Dx, Dz = c.Dz,
                Range = c.Rule.Range, Width = c.Rule.Width, Windup = c.Rule.Windup,
                Full = c.Full, Invulnerable = Immune(p)
            };
        }

        bool CastChen(Actor p, int slot, double? x, double? z)
        {
            var rule = chen.Spells[slot];
            bool full = p.Stacks == chen.Max;
            bool aim = x.HasValue && Math.Abs(x.Value) < 1000 && Math.Abs(z.Value) < 1000;
            double dx = aim ? x.Value - p.Body.X : 0, dz = aim ? z.Value - p.Body.Z : 0;
            double d = DuelNavigation.Hypot(dx, dz);
            if (d > .01) { dx /= d; dz /= d; }
            else { dx = p.Face; dz = 0; }
            int rank = p.Ranks[slot] - 1;
            StopChase(p);
            p.Body.ClearDestination();
            p.Mp -= rule.Mana;
            p.Cooldowns[slot] = rule.Cooldowns[rank] * 100 / (100 + Math.Max(0, p.Gear.Haste));
            if (Math.Abs(dz) > .03) p.Face = Math.Sign(dz);
            p.Cast = new ChenCast {
                Slot = slot, Rule = rule, X = p.Body.X, Z = p.Body.Z, Dx = dx, Dz = dz,
                Start = time + rule.Windup, End = time + rule.Duration, Full = full,
                Physical = rule.Physical[rank] + p.Ad * rule.PhysicalAd,
                Magic = (rule.Magic?[rank] ?? 0) + p.Ad * rule.MagicAd + p.Gear.Ap * rule.MagicAp
            };
            if (slot == 2)
            {
                p.Stacks = 0;
                p.StackProgress = 0;
                Emit("chen152", p, team: p.Team, action: "sword", reason: "r");
            }
            p.MoveLockedUntil = p.ProtectedUntil = 0;
            double aimX = p.Body.X + dx * rule.Range, aimZ = p.Body.Z + dz * rule.Range;
            Emit("skill", p, team: p.Team, slot: slot, aimX: aimX, aimZ: aimZ);
            Emit("chen152", p, team: p.Team, action: "cast", slot: slot, aimX: aimX, aimZ: aimZ, effect: p.Cast);
            CancelWindup(p, "skill");
            p.Body.CancelBoost(time);
            return true;
        }

        void CancelChen(Actor p, int slot = -1)
        {
            p.Cast = null;
            Emit("chen152", p, team: p.Team, action: "cancel", slot: slot);
        }

        void BeginChen(Actor p)
        {
            if (p.Cast == null) return;
            if (p.Cast.Slot == 2) p.Stun = 0;
            else if (p.Stun > 0 || !p.Alive) CancelChen(p);
        }

        void UpdateChen(Actor p)
        {
            var c = p.Cast;
            if (c != null)
            {
                if (c.Slot != 2 && p.Stun > 0) CancelChen(p, c.Slot);
                else
                {
                    if (c.Slot == 2) p.Stun = 0;
                    while (c.Strikes < c.Rule.Hits && time >= c.Start + c.Strikes * c.Rule.Interval - Epsilon)
                    {
                        Strike(p, c);
                        c.Strikes++;
                    }
                    if (time >= c.End - Epsilon)
                    {
                        p.Cast = null;
                        Emit("chen152", p, team: p.Team, action: "end", slot: c.Slot);
                    }
                }
            }
            if (p.Stacks >= chen.Max || p.Cast?.Slot == 2) return;
            p.StackProgress += Dt;
            while (p.StackProgress >= chen.Interval - Epsilon && p.Stacks < chen.Max)
            {
                p.StackProgress = Math.Max(0, p.StackProgress - chen.Interval);
                GainSword(p, "auto");
            }
        }

        void Strike(Actor p, ChenCast c)
        {
            bool final = c.Slot == 2 && c.Strikes == c.Rule.Hits - 1;
            int? strike = c.Slot == 2 ? c.Strikes : (int?)null;
            void Hit(Actor hero, LaneMatch.Unit minion)
            {
                double hp = hero?.Hp ?? minion.Hp, shield = hero?.Shield ?? 0;
                bool Alive() => hero?.Alive ?? minion.Alive;
                void Apply(double amount, bool magic)
                {
                    if (hero != null) Damage(p, amount, magic, c.Slot);
                    else DamageUnit(p, minion, magic ? amount : amount * (1 + p.Stacks * chen.Bonus), magic, c.Slot);
                }
                if (!final) Apply(c.Physical, false);
                if ((c.Slot == 1 || final) && Alive()) Apply(c.Magic, true);
                if ((hero?.Hp ?? minion.Hp) >= hp && (hero?.Shield ?? 0) >= shield) return;
                if (Alive())
                {
                    if (c.Slot == 0)
                    {
                        if (hero != null)
                        {
                            // Stuns go through control23. The full E slow below is applied directly.
                            hero.Stun = Math.Max(hero.Stun, c.Rule.Stun * (1 - Math.Min(.6, hero.Gear.Tenacity)));
                            CancelWindup(hero, "control");
                        }
                        else minion.Stun = Math.Max(minion.Stun, c.Rule.Stun);
                    }
                    if (c.Slot == 1 && c.Full)
                    {
                        if (hero != null)
                        {
                            hero.SlowTime = Math.Max(hero.SlowTime, c.Rule.SlowTime);
                            hero.SlowFraction = Math.Max(hero.SlowFraction ?? 0, c.Rule.Slow);
                        }
                        else
                        {
                            minion.Slow = Math.Max(minion.Slow, c.Rule.SlowTime);
                            minion.SlowFraction = Math.Max(minion.SlowFraction ?? 0, c.Rule.Slow);
                        }
                    }
                }
                Emit("chen152", p, hero, p.Team, "hit", slot: c.Slot, other: minion?.Id, strike: strike, final: final);
            }

            // Operators precede minions in the original array. These are
            // untargeted area hits and may reach across the edge of a brush.
            var enemy = p.Enemy;
            if (enemy.Alive && c.Covers(enemy.Body.X, enemy.Body.Z)) Hit(enemy, null);
            foreach (var u in NearbyUnits(p, false))
                if (c.Covers(u.At.X, u.At.Z)) Hit(null, u);
            Emit("chen152", p, team: p.Team, action: "slash", slot: c.Slot, strike: strike, final: final, effect: c);
        }

        void SwordOnHit(Actor p, int slot, bool trueDamage)
        {
            if (p.Hero == "chen" && p.Alive && !trueDamage && slot < 2)
                GainSword(p, slot == 0 ? "q" : slot == 1 ? "e" : "attack", chen.StacksPerHit);
        }

        void GainSword(Actor p, string reason, int amount = 1)
        {
            if (p.Stacks >= chen.Max || amount <= 0) return;
            p.Stacks += Math.Min(chen.Max - p.Stacks, amount);
            if (p.Stacks == chen.Max) p.StackProgress = 0;
            Emit("chen152", p, team: p.Team, action: "sword", reason: reason);
        }
    }
}
