using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace AshRules
{
    /// <summary>
    /// Additional authoritative state for the loadout checks. These private
    /// inventory and cooldown fields are separate from the existing team wire format.
    /// </summary>
    public sealed class DuelLoadoutSnapshot
    {
        public string[] Items, Summons;
        public double[] SummonCooldowns;
        public int Gold, PendingIncome;
        public double Carry, Ad, Ap, Armor, Mr, AttackSpeed, Haste, CritChance;
        public double Shield, ShieldTime, GhostTime, SlowTime;
    }

    public sealed partial class DuelMatch
    {
        // Opening balances and spell selection belong to each seat. Trades
        // create a bag on demand so the two original samples do not rebuild
        // the full item catalog on every replay.
        readonly Lazy<EquipmentCatalog> equipment;

        sealed partial class Actor
        {
            internal readonly GoldAccount Wallet;
            internal int Gold => Wallet.Balance;
            internal int NetWorth => Gold + Gear.ItemValue;
            internal EquipmentInventory Bag;
            internal Bonuses Gear;
            internal SummonerSpells Summoners = new SummonerSpells("flash", "heal");
            internal double Shield, ShieldTime, GhostTime, SlowTime;
        }

        struct Bonuses
        {
            internal int ItemValue;
            internal double Hp, Mp, Ad, Ap, Armor, Mr, AttackSpeed, AttackSpeedPercent, Move, MovePercent, Haste;
            internal double HpRegen, MpRegen, HealPower, Crit, LifeSteal, Omni, ArmorPen, MagicPen, MagicPenPct;
            internal double Lethality, SummonHaste, Tenacity;
            double omniEffect, omniBase;
            bool hasRing;

            internal void Add(JObject item)
            {
                double Get(string key) => (double?)item[key] ?? 0;
                ItemValue += (int)item["cost"];
                Hp += Get("hp");
                Mp += Get("mp");
                Ad += Get("ad");
                Ap += Get("ap");
                Armor += Get("armor");
                Mr += Get("mr");
                AttackSpeed += Get("as");
                AttackSpeedPercent += Get("asPct");
                Move += Get("ms");
                MovePercent += Get("msPct");
                Haste += Get("haste");
                HpRegen += Get("hpRegen");
                MpRegen += Get("mpRegen");
                HealPower += Get("healPower");
                Crit += Get("crit");
                LifeSteal += Get("lifesteal");
                ArmorPen = Math.Min(.65, ArmorPen + Get("armorPen"));
                MagicPen += Get("magicPen");
                MagicPenPct = Math.Min(.65, MagicPenPct + Get("magicPenPct"));
                Lethality += Get("lethality");
                Tenacity += Get("tenacity");
                var fx = item["effects160"];
                // items160 sums the regular stats but takes the strongest
                // numeric copy of a named effect, even across distinct items.
                omniBase += Get("omni");
                omniEffect = Math.Max(omniEffect, (double?)fx?["omni"] ?? 0);
                Omni = omniBase + omniEffect;
                SummonHaste = Math.Max(SummonHaste, (double?)fx?["summonHaste"] ?? 0);
                if (!hasRing && (int?)fx?["doranRing"] > 0)
                {
                    hasRing = true;
                    MpRegen += .5;
                }
            }
        }

        public DuelLoadoutSnapshot Loadout(string seatId)
        {
            if (disposed) throw new ObjectDisposedException(nameof(DuelMatch));
            var p = Array.Find(players, u => u.Id == seatId) ?? throw new ArgumentException("Unknown seat", nameof(seatId));
            return new DuelLoadoutSnapshot {
                Items = p.Bag?.Items.ToArray() ?? Array.Empty<string>(),
                Summons = p.Summoners.Ids.ToArray(), SummonCooldowns = p.Summoners.Cooldowns.ToArray(),
                Gold = p.Gold, PendingIncome = p.Wallet.PendingIncome, Carry = p.Wallet.Carry,
                Ad = p.Ad, Ap = p.Gear.Ap, Armor = p.Armor, Mr = p.Mr, AttackSpeed = 1 / p.Interval,
                Haste = p.Gear.Haste, CritChance = Math.Min(1, p.Gear.Crit),
                Shield = p.Shield, ShieldTime = p.ShieldTime, GhostTime = p.GhostTime, SlowTime = p.SlowTime
            };
        }

        /// <summary>
        /// One controller's complete training view. Build the private section
        /// from the projecting team, never from an order-supplied actor ID.
        /// </summary>
        public DuelSnapshot TrainingView(string team)
        {
            var frame = SnapshotForTeam(team);
            var p = players[team == "A" ? 0 : 1];
            frame.Private = new DuelSeatState {
                Player = p.Id, Loadout = Loadout(p.Id), Skills = SkillView(p), CanShop = !p.Alive || p.Body.InFountain,
                VisibleEnemyShield = frame.Units.Length == 2 ? (double?)p.Enemy.Shield : null
            };
            foreach (var u in frame.Units)
            {
                var actor = ForTeam(u.Team);
                u.Cast = CastView(actor);
                if (actor.Hero == "eyja") u.Eyja = new DuelEyjaState {
                    QRemaining = actor.QBuff, RRemaining = actor.RBuff, Range = actor.Range, AutoRange = AutoRange(actor)
                };
            }
            return frame;
        }

        public bool Buy(string seatId, string itemId)
        {
            var p = Player(seatId);
            if (p == null) return false;
            if (p.Bag == null) p.Bag = new EquipmentInventory(equipment.Value, p.Wallet);
            if (!p.Bag.Buy(itemId, p.Alive, p.Body.InFountain, p.Summoners.Ids.Contains("smite"))) return false;
            ApplyGear(p, true);
            Emit("equipment160", p, action: "purchase", reason: itemId);
            return true;
        }

        public bool Sell(string seatId, string itemId)
        {
            var p = Player(seatId);
            if (p?.Bag == null || !p.Bag.Sell(itemId, p.Alive, p.Body.InFountain, out int refund)) return false;
            ApplyGear(p, false);
            if (refund > 0) Emit("gold", to: p, team: p.Team, amount: refund);
            return true;
        }

        void ApplyGear(Actor p, bool purchase)
        {
            double oldHp = p.MaxHp, oldMp = p.MaxMp;
            p.Gear = default;
            foreach (var id in p.Bag.Items) p.Gear.Add(equipment.Value.Find(id));
            p.SetStats();
            p.Body.EquipSpeed(time, p.Gear.Move, p.Gear.MovePercent);
            // On purchase only the increase in the maxima is restored. Selling
            // removes any excess but never charges health or mana for a refund.
            if (purchase)
            {
                if (p.Alive) p.Hp = Math.Max(1, p.Hp + p.MaxHp - oldHp);
                p.Mp = Math.Max(0, p.Mp + p.MaxMp - oldMp);
            }
            p.Hp = Math.Min(p.MaxHp, p.Hp);
            p.Mp = Math.Min(p.MaxMp, p.Mp);
            if (lanes != null) Sync(p);
        }

        // Structures keep their base defenses. All other targets use the
        // same percentage-then-flat penetration, including visible summons.
        internal double EquipmentResistance(string team, double armor, double mr, bool magic)
        {
            var gear = ForTeam(team).Gear;
            return Math.Max(0, magic ? mr * (1 - gear.MagicPenPct) - gear.MagicPen :
                armor * (1 - gear.ArmorPen) - gear.Lethality);
        }

        void HealOnDamage(Actor p, double amount, bool basic)
        {
            if (amount <= 0 || p.Gear.Omni <= 0 && (!basic || p.Gear.LifeSteal <= 0)) return;
            double power = 1 + p.Gear.HealPower;
            // Distinct calls preserve the first and coalesced healing events.
            if (p.Gear.Omni > 0) Heal(p, amount * p.Gear.Omni * power, HealSource.LifeSteal);
            if (basic && p.Gear.LifeSteal > 0) Heal(p, amount * p.Gear.LifeSteal * power, HealSource.LifeSteal);
            if (lanes != null) Sync(p);
        }

        void UpdateGear(Actor p)
        {
            if (p.Bag == null || !p.Alive) return;
            Heal(p, p.Gear.HpRegen * p.MaxHp * .001 * .25, HealSource.Regeneration);
            p.Mp = Math.Min(p.MaxMp, p.Mp + p.Gear.MpRegen * 2 * .25);
        }

        enum HealSource { Ability, Fountain, Regeneration, LifeSteal }

        sealed class HealNotice
        {
            internal Actor Actor;
            internal HealSource Source;
            internal double Next, Pending;
        }

        readonly List<HealNotice> healing = new List<HealNotice>();

        // Apply healing immediately. Merge repeated floating numbers from the
        // same source for 300 ms, independently of the regeneration clock.
        void Heal(Actor p, double amount, HealSource source)
        {
            if (amount <= 0 || !p.Alive || p.Hp >= p.MaxHp) return;
            double gain = Math.Min(amount, p.MaxHp - p.Hp);
            p.Hp += gain;
            if (gain <= .01) return;
            var existing = healing.Find(n => n.Actor == p && n.Source == source);
            if (existing == null)
            {
                existing = new HealNotice { Actor = p, Source = source };
                healing.Add(existing);
            }
            if (time < existing.Next || existing.Pending > 0) existing.Pending += gain;
            else
            {
                Emit("combatHeal160", p, p, p.Team, amount: gain);
                existing.Next = time + .3;
            }
        }

        void FlushHealing()
        {
            foreach (var n in healing)
            {
                if (n.Pending <= 0 || time < n.Next) continue;
                Emit("combatHeal160", n.Actor, n.Actor, n.Actor.Team, amount: Math.Floor(n.Pending * 100 + .5) / 100);
                n.Pending = 0;
                n.Next = time + .3;
            }
        }
    }
}
