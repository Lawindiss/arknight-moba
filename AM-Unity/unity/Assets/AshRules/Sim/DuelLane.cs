using System;

namespace AshRules
{
    public sealed partial class DuelMatch
    {
        readonly LaneMatch lanes;
        double firstWaveXp;

        sealed partial class Actor
        {
            internal LaneMatch.Unit Pawn, LaneTarget;
            internal double LastAttackerAt = double.NegativeInfinity;
            internal int Cs;
        }

        public static DuelMatch WithLanes(RuleCatalog catalog, DuelSeat blue, DuelSeat red, uint seed,
            SummonerSpells blueSpells = null, SummonerSpells redSpells = null)
        {
            var match = new DuelMatch(catalog, blue, red, seed, new LaneMatch(catalog, MapId));
            if (blueSpells != null) match.players[0].Summoners = blueSpells.Fresh();
            if (redSpells != null) match.players[1].Summoners = redSpells.Fresh();
            match.firstWaveXp = (double?)catalog.GetSection("balance")["firstWaveXpMul"] ?? 2;
            foreach (var p in match.players)
            {
                if (p.Id.StartsWith("m", StringComparison.Ordinal) && long.TryParse(p.Id.Substring(1), out _))
                    throw new ArgumentException("Seat ID is reserved for a minion: " + p.Id);
                p.Pawn = match.lanes.AddOperator(match, p.Team, p.Id);
                Sync(p);
            }
            return match;
        }

        internal LaneFrame LaneSnapshot() => lanes.Snapshot();
        internal int LaneBalance(string team) => (int)Math.Floor(ForTeam(team).Cost + 1e-7);

        Actor ForTeam(string team) => players[team == "A" ? 0 : 1];

        internal void QueueShot(Func<bool> callback) => pending.Add(new Pending { Resolve = callback });
        internal void ResolveLaneJobs() => ResolvePending();

        bool CanTarget(Actor p, LaneMatch.Unit target) => target == null ?
            p.Enemy.Alive && SeesOpponent(p) :
            target.Alive && target.Team != p.Team && (lanes?.Visible(p.Team, target) ?? p.Body.Sees(p.Alive, target.At.X, target.At.Z));

        internal void AdvanceOperator(LaneMatch.Unit unit)
        {
            var p = ForTeam(unit.Team);
            StepActor(p);
            Sync(p);
        }

        static void Sync(Actor p)
        {
            var u = p.Pawn;
            u.Alive = p.Alive;
            u.At = new LaneMatch.Point(p.Body.X, p.Body.Z);
            u.RevealedUntil = p.RevealedUntil;
            u.Hp = p.Hp;
            u.MaxHp = p.MaxHp;
            u.Armor = p.Armor;
            u.Mr = p.Mr;
        }

        internal int PublishLaneEvent(LaneEvent e)
        {
            int id = events.Count + 1;
            events.Add(new DuelEvent(id, tick, time, e.Type, e.From, e.To, e.Team, null,
                e.Reason, e.DamageType, e.ProjectileId, e.Amount, 0, e.SkillSlot ?? -1, null, null,
                e.Type == "minionDeath" ? e.Subject : null, e.EnemySaw));
            return id;
        }

        internal int DeploymentReward(string team, int amount)
        {
            var p = ForTeam(team);
            int before = (int)Math.Floor(p.Cost + 1e-7);
            p.Cost = Math.Min(500, p.Cost + amount);
            return (int)Math.Floor(p.Cost + 1e-7) - before;
        }

        internal bool ApplyLaneDamage(LaneMatch.Unit source, LaneMatch.Unit victim, double amount)
        {
            var target = ForTeam(victim.Team);
            if (Immune(target)) return false;
            double absorbed = Math.Min(target.Shield, amount);
            target.Shield -= absorbed;
            if (absorbed > 0 && target.Shield <= 0) Emit("shieldBreak", target, target);
            double damage = Math.Floor(amount - absorbed + .5);
            double prior = target.Hp;
            target.Hp = Math.Max(0, prior - damage);
            target.Body.CancelBoost(time);
            PublishLaneEvent(new LaneEvent {
                Type = "hit", From = source.Id, To = target.Id, DamageType = "physical",
                Amount = Math.Min(damage, Math.Ceiling(prior))
            });
            if (target.Hp <= 0)
            {
                target.Alive = false;
                target.QBuff = target.RBuff = 0;
                target.Shield = target.ShieldTime = target.GhostTime = 0;
                target.Deaths++;
                target.Respawn = Math.Ceiling(12 + target.Level * 1.2);
                var attacker = target.Enemy;
                if (time - target.LastAttackerAt <= 15 + Epsilon)
                {
                    attacker.Kills++;
                    AwardKill(attacker);
                }
                else
                {
                    PublishLaneEvent(new LaneEvent { Type = "heroKill36", From = source.Id, To = target.Id, Team = source.Team });
                    if (attacker.Alive && attacker.Distance < 22) AddExperience(attacker, 160);
                }
                target.LastAttackerAt = double.NegativeInfinity;
                if (target.Hero == "chen") CancelChen(target);
            }
            Sync(target);
            return damage + absorbed > 0;
        }

        internal void LaneImpact(LaneMatch.Unit source, LaneMatch.Unit target, int slot, bool trueDamage, double actual,
            bool enhancedAttack)
        {
            var p = ForTeam(source.Team);
            bool killed = target.Hp <= 0;
            if (killed && !target.Companion && p.Alive && (source.Hero || p.Pawn.Distance(target) < 22))
            {
                double xp = target.Minion ? (target.Role == "siege" ? 80 : 45) * (target.FirstWave ? firstWaveXp : 1)
                    : target.Kind == "tower" ? 100 : 95;
                AddExperience(p, xp);
                if (source.Hero && target.Minion)
                {
                    p.Cs++;
                    int amount = target.Role == "siege" ? 60 : target.Role == "ranged" ? 20 : 24;
                    double recovered = Math.Min(p.Debt, amount * .2);
                    p.Debt -= recovered;
                    p.CombatIncome += amount;
                    p.Potential += Math.Max(0, amount - recovered / .2) / 17.5;
                    p.Wallet.Credit(amount);
                    Emit("gold", to: p, team: p.Team, amount: amount);
                    Emit("lastHit", to: p, team: p.Team);
                    int reward = DeploymentReward(p.Team, 1);
                    if (reward > 0) Emit("costGain", team: p.Team, reason: "minion", amount: reward);
                }
                if (target.Structure)
                {
                    int amount = source.Hero ? (target.Kind == "tower" ? 200 : 24) : 8;
                    p.Wallet.Credit(amount);
                    Emit("gold", to: p, team: p.Team, amount: amount);
                }
            }
            if (source.Hero)
            {
                p.RevealedUntil = time + 1.5;
                SwordOnHit(p, slot, trueDamage);
                if (killed && target.Minion) Emit("combatReward1517", to: p, team: p.Team);
                HealOnDamage(p, actual, !trueDamage && (slot < 0 || enhancedAttack));
            }
            Sync(p);
        }
    }
}
