using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace AshRules
{
    /// <summary>
    /// PRTS training duel with optional lane simulation. Each side controls one Chen or Eyjafjalla.
    /// No Unity objects, JS callbacks, AI or secondary simulation clock.
    /// </summary>
    public sealed partial class DuelMatch : IDisposable
    {
        public const string MapId = "prts-duel149h";
        const double Dt = FixedStepClock.TickMilliseconds / 1000.0;
        const double Epsilon = 1e-8;
        readonly Actor[] players;
        readonly List<DuelEvent> events = new List<DuelEvent>();
        readonly List<Pending> pending = new List<Pending>();
        readonly double passiveGold, xpStart, xpRate;
        readonly int xpLevelCap;
        readonly ChenRules chen;
        readonly EyjaRules eyja;
        readonly DuelNavigation navigation;
        double time;
        long tick, projectileSequence;
        int attackSequence;
        bool ended, disposed;

        // The differential driver supplies the same seeded sequence to both
        // implementations. Unity never shares its presentation RNG with combat.
        public uint Seed { get; }
        uint randomState;
        internal int RandomDraws { get; private set; }

        // Item processing in the original attack path samples before the
        // minion/structure cooldown check, even when a hit is not launched.
        internal void RollLaneItem() => NextSample();

        double NextSample()
        {
            RandomDraws++;
            randomState = unchecked(randomState * 1664525u + 1013904223u);
            return randomState / 4294967296.0;
        }

        sealed partial class Actor
        {
            internal readonly string Id, Hero, Team;
            internal readonly DuelBody Body;
            internal readonly JToken Stats;
            internal readonly double BaseRange, MpRegen;
            internal double Range, Arts, QBuff, RBuff;
            internal Actor Enemy;
            internal bool Alive = true, Chasing, LastChaseTick;
            internal int Kills, Deaths, Level = 1, Stacks;
            internal double Hp, MaxHp, Mp, MaxMp, Ad, BasicDamage, Armor, Mr, Interval;
            internal double Respawn, Cooldown, Stun, StackProgress;
            internal double ChaseUntil, BasicUntil, RevealedUntil, MoveLockedUntil, ProtectedUntil;
            internal double Xp, Cost, Debt, Potential, CombatIncome;
            internal Pending Windup;
            internal int AttackId;
            internal double AttackStart, AttackLaunch, AttackEnd;
            internal string Phase = "idle";
            internal (bool Ground, double X, double Z)? BufferedMove;
            internal (double X, double Z)? HeldInput;
            internal double BufferUntil;

            internal Actor(RuleCatalog catalog, JToken map, DuelNavigation navigation, DuelSeat seat, string team, int gold)
            {
                Id = seat.Id;
                Team = team;
                Hero = seat.Hero;
                Wallet = new GoldAccount(gold);
                var hero = catalog.GetHero(Hero);
                Stats = hero["base"];
                Body = new DuelBody(catalog, map, navigation, team, Stats);
                Range = BaseRange = (double)hero["range"];
                MpRegen = (double?)Stats["mpRegen"] ?? 9;
                SetStats();
                Hp = MaxHp;
                Mp = MaxMp;
            }

            internal void SetStats()
            {
                double Value(string key) => (double)Stats[key] + ((double?)Stats[key + "Per"] ?? 0) * (Level - 1);
                Range = BaseRange;
                MaxHp = Value("hp") + Gear.Hp + 40 * PassiveRank;
                MaxMp = Value("mp") + Gear.Mp;
                Ad = (Value("ad") + Gear.Ad + 2 * PassiveRank) * (Hero == "eyja" && Alive ? 1.1 : 1);
                // Arts attacks scale with base attack and AP. Bonus AD only
                // changes the displayed attack value for this ranged hero.
                double arts = (Value("ad") + 2 * PassiveRank) * (Alive ? 1.1 : 1);
                BasicDamage = Hero == "eyja" ? arts + .35 * Gear.Ap : Ad;
                Arts = Hero == "eyja" ? arts + .55 * Gear.Ap : Ad;
                Armor = Value("armor") + Gear.Armor + 2 * PassiveRank;
                Mr = Value("mr") + Gear.Mr + 2 * PassiveRank;
                double speed = (Value("as") + Gear.AttackSpeed) * (1 + Gear.AttackSpeedPercent);
                Interval = 1 / Math.Max(.25, Math.Min(2.5, speed));
            }

            internal double Distance => DuelBody.Distance(Body.X - Enemy.Body.X, Body.Z - Enemy.Body.Z);
            internal double AimX => LaneTarget?.At.X ?? Enemy.Body.X;
            internal double AimZ => LaneTarget?.At.Z ?? Enemy.Body.Z;
            internal double AimDistance => DuelBody.Distance(Body.X - AimX, Body.Z - AimZ);
            internal bool InRange => AimDistance <= Range + 1;
        }

        public DuelMatch(RuleCatalog catalog, DuelSeat blue, DuelSeat red, uint seed)
            : this(catalog, blue, red, seed, null) { }

        DuelMatch(RuleCatalog catalog, DuelSeat blue, DuelSeat red, uint seed, LaneMatch lanes)
        {
            this.lanes = lanes;
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            equipment = new Lazy<EquipmentCatalog>(() => new EquipmentCatalog(catalog));
            Validate(blue);
            Validate(red);
            if (blue.Id == red.Id) throw new ArgumentException("Seat IDs must be distinct.");
            var pack = catalog.GetMap(MapId);
            navigation = lanes?.Navigation ?? new DuelNavigation(pack);
            var balance = catalog.GetSection("balance");
            int gold = (int?)balance["startGold"] ?? 650;
            players = new[] {
                new Actor(catalog, pack["map"], navigation, blue, "A", gold),
                new Actor(catalog, pack["map"], navigation, red, "E", gold)
            };
            players[0].Enemy = players[1];
            players[1].Enemy = players[0];
            chen = new ChenRules(catalog.GetHero("chen"));
            eyja = new EyjaRules(catalog.GetHero("eyja"));
            passiveGold = (double?)balance["passiveGold"] ?? 1.6;
            var passive = catalog.GetSection("combat1517")["passiveXP"];
            xpStart = (double)passive["start"];
            xpRate = (double)passive["perSecond"];
            xpLevelCap = (int)passive["maxLevel"];
            Seed = seed;
            randomState = seed;
        }

        static void Validate(DuelSeat seat)
        {
            if (seat == null) throw new ArgumentNullException(nameof(seat));
            if (string.IsNullOrWhiteSpace(seat.Id) || seat.Id.StartsWith("eyjaCompanion", StringComparison.Ordinal) || seat.Id == "baseA" || seat.Id == "baseE" ||
                seat.Id == "towerA0" || seat.Id == "towerE0")
                throw new ArgumentException("Invalid seat ID.", nameof(seat));
            if (seat.Hero != "chen" && seat.Hero != "eyja")
                throw new ArgumentException("This duel supports Chen and Eyjafjalla.", nameof(seat));
        }

        Actor Player(string id) => ended ? null : players[0].Id == id ? players[0] : players[1].Id == id ? players[1] : null;
        static bool Finite(double n) => !double.IsNaN(n) && !double.IsInfinity(n);

        bool SeesOpponent(Actor p) => p.Enemy.RevealedUntil > time ||
            (lanes != null ? lanes.Visible(p.Team, p.Enemy.Pawn) : p.Body.Sees(p.Alive, p.Enemy.Body.X, p.Enemy.Body.Z));

        public bool MoveTo(string seatId, double x, double z) => MoveOrder(Player(seatId), true, x, z);
        public bool Move(string seatId, double x, double z) => MoveOrder(Player(seatId), false, x, z);

        bool MoveOrder(Actor p, bool ground, double x, double z)
        {
            if (p == null || !Finite(x) || !Finite(z)) return false;
            // A ground click cancels auto-pursuit before the original
            // movement handler rejects a dead operator.
            if (ground && !p.Alive) { StopChase(p); return false; }
            double length = DuelBody.Distance(x, z);
            if (!ground && length <= .05)
            {
                p.HeldInput = null;
                if (p.BufferedMove?.Ground == false) p.BufferedMove = null;
                p.Body.Move(time, x, z);
                return true;
            }

            // Buffer the turn until release. After that the body can accept
            // direction changes while its feet finish the contact frames.
            if (p.Alive && (p.Windup != null || time < p.ProtectedUntil ||
                !ground && p.Chasing && time < p.BufferUntil && p.HeldInput.HasValue &&
                DuelBody.Distance(x / Math.Max(1, length) - p.HeldInput.Value.X,
                    z / Math.Max(1, length) - p.HeldInput.Value.Z) <= .05))
            {
                p.BufferedMove = (ground, x, z);
                return true;
            }
            StopChase(p);
            if (LegacyAttackMovement) p.MoveLockedUntil = 0;
            if (ground) p.Body.MoveTo(time, x, z);
            else p.Body.Move(time, x, z);
            return true;
        }

        static void StopChase(Actor p)
        {
            if (p.Chasing) p.Body.ClearDestination();
            if (p.LaneTarget != null) p.ProtectedUntil = 0;
            p.Chasing = false;
            p.LaneTarget = null;
            p.BasicUntil = 0;
            p.BufferUntil = 0;
            p.BufferedMove = null;
            p.HeldInput = null;
        }

        // A stores the target on the swing, without starting a chase.
        bool CursorAttack(string seatId, string targetId, bool resume, bool refundLostTarget)
        {
            var p = Player(seatId);
            if (p == null || !p.Alive || p.Stun > 0 || p.Cast != null || p.Windup != null ||
                p.Cooldown > Epsilon || time + Epsilon < p.MoveLockedUntil) return false;
            var unit = targetId == p.Enemy.Id ? null : lanes?.Find(targetId) ?? companions.Find(s => s.Id == targetId);
            if ((unit == null && targetId != p.Enemy.Id) || !CanTarget(p, unit) || TargetDistance(p, unit) > p.Range + 1)
                return false;
            var dest = p.Body.Destination;
            bool walk = resume && !p.Chasing && dest.HasValue;
            StopChase(p);
            p.Body.Stop(time);
            p.LaneTarget = unit;
            TryWindup(p, true, refundLostTarget);
            p.LaneTarget = null;
            if (walk) p.BufferedMove = (true, dest.Value.X, dest.Value.Z);
            return true;
        }

        public bool Attack(string seatId, string targetId, bool hardLock = false)
        {
            var p = Player(seatId);
            if (p == null || !p.Alive || p.Stun > 0) return false;
            var unit = targetId != p.Enemy.Id ? (lanes?.Find(targetId) ?? companions.Find(s => s.Id == targetId)) : null;
            if (unit == null && targetId != p.Enemy.Id || !CanTarget(p, unit)) return false;
            double distance = TargetDistance(p, unit);
            if (!hardLock && (p.Windup != null || p.Cooldown > .32 || distance > p.Range + 10)) return false;
            if (p.Windup != null && p.Windup.Target != unit)
            {
                CancelWindup(p, "move");
                p.Cooldown = 0;
                p.BufferedMove = null;
            }
            p.LaneTarget = unit;
            var held = p.Body.HeldDirection(time);
            p.Body.Stop(time);
            p.Chasing = true;
            p.ChaseUntil = hardLock ? double.PositiveInfinity : time + 4;
            p.BasicUntil = time + 4;
            if (!p.InRange)
            {
                p.Body.Follow(time, p.AimX, p.AimZ);
                p.BufferedMove = null;
                p.HeldInput = null;
                p.BufferUntil = 0;
                return true;
            }
            bool protectedOrder = p.Windup != null || time < p.ProtectedUntil || time < p.BufferUntil;
            TryWindup(p);
            if (!protectedOrder)
            {
                p.HeldInput = held;
                p.BufferedMove = null;
                p.BufferUntil = time + Math.Min(.32, p.Cooldown) + .06;
            }
            return true;
        }

        void RefreshChase(Actor p)
        {
            p.LastChaseTick = false;
            if (!p.Chasing) return;
            if (time > p.ChaseUntil || !CanTarget(p, p.LaneTarget))
            {
                // A standing actor has one last basic-target search in the
                // current turn before the JS order wrapper clears attackUntil.
                p.LastChaseTick = lanes != null && !p.Body.Destination.HasValue && time + Dt < p.BasicUntil;
                var buffered = p.BufferedMove;
                double until = p.ProtectedUntil;
                StopChase(p);
                if (lanes != null && buffered.HasValue)
                {
                    p.BufferedMove = buffered;
                    p.ProtectedUntil = until;
                }
                return;
            }
            p.BasicUntil = time + 1;
            if (p.InRange)
            {
                p.Body.ClearDestination();
                TryWindup(p);
            }
            else p.Body.Follow(time, p.AimX, p.AimZ);
        }

        public void Step()
        {
            if (ended) return;
            tick++;
            foreach (var p in players)
            {
                BeginChen(p);
                if (p.SlowTime <= 0) p.SlowFraction = null;
                RefreshChase(p);
                if (!p.Alive || p.Stun > 0)
                {
                    CancelWindup(p, p.Alive ? "control" : "death");
                    p.MoveLockedUntil = 0;
                }
                p.Body.RefreshBoost(time, p.Alive);
                double rate = (time >= 600 ? .75 : .5) * (p.NetWorth < p.Enemy.NetWorth * .8 ? 1.3 : 1);
                p.Cost = Math.Min(500, p.Cost + rate * Dt);
            }

            // Keep the baseline's accumulated binary64 time for due callbacks.
            // Pending jobs are processed newest first, then actor order alternates.
            ExpireCompanions();
            double previousTime = time;
            time += Dt;
            if (lanes != null) lanes.Step();
            else
            {
                ResolvePending();
                int first = tick % 2 == 1 ? 0 : 1;
                StepActor(players[first]);
                StepActor(players[1 - first]);
            }
            UpdateCompanions();
            foreach (var p in players)
            {
                // Legacy auto-target and companions use the scaled range.
                // Only living operators get the outer stats pass. A minion
                // that lands the lethal hit after the operator's turn leaves
                // this range unchanged until stats run again.
                if (p.Alive) p.Range = p.BaseRange;
                if (p.Hero == "chen" && p.Alive) UpdateChen(p);
                p.Body.RefreshBoost(time, p.Alive);
                if (lanes?.Winner == null && time > xpStart && p.Level < xpLevelCap)
                    AddExperience(p, (time - Math.Max(previousTime, xpStart)) * xpRate);
                if (p.Windup != null || time < p.ProtectedUntil || time < p.BufferUntil && p.Chasing) continue;
                p.HeldInput = null;
                if (p.BufferedMove.HasValue)
                {
                    var move = p.BufferedMove.Value;
                    p.BufferedMove = null;
                    if (p.Alive && p.Stun <= 0) MoveOrder(p, move.Ground, move.X, move.Z);
                }
            }
            if (tick % 5 == 0) foreach (var p in players) UpdateGear(p);
            FlushHealing();
            if (lanes != null)
            {
                foreach (var p in players) Sync(p);
                lanes.FinishOperatorTurn();
                if (lanes.Winner != null) End();
            }
        }

        void StepActor(Actor p)
        {
            UpdateSummoners(p);
            p.Cooldown = Math.Max(0, p.Cooldown - Dt);
            for (int i = 0; i < p.Cooldowns.Length; i++) p.Cooldowns[i] = Math.Max(0, p.Cooldowns[i] - Dt);
            p.Stun = Math.Max(0, p.Stun - Dt);
            if (!p.Alive)
            {
                p.Body.Step(time, false);
                p.Respawn -= Dt;
                if (p.Respawn <= 0)
                {
                    p.Alive = true;
                    p.SetStats();
                    p.Respawn = 0;
                    p.Hp = p.MaxHp;
                    p.Mp = p.MaxMp;
                    p.Body.Respawn(time);
                }
                return;
            }
            if (p.Hero == "eyja") UpdateEyja(p);
            if (p.Stun > 0)
            {
                p.Body.Step(time, false);
                return;
            }
            if (time > 30)
            {
                p.Wallet.Credit(passiveGold * Dt, passive: true);
                int amount = p.Wallet.CollectNotice(time);
                if (amount > 0) Emit("gold", to: p, team: p.Team, amount: amount);
            }
            p.Mp = Math.Min(p.MaxMp, p.Mp + p.MpRegen * Dt);
            if (p.Body.InFountain)
            {
                Heal(p, p.MaxHp * .18 * Dt, HealSource.Fountain);
                p.Mp = Math.Min(p.MaxMp, p.Mp + p.MaxMp * .16 * Dt);
            }
            double previousZ = p.Body.Z;
            double movement = (p.SlowTime > 0 ? 1 - (p.SlowFraction ?? .4) : 1) * (p.GhostTime > 0 ? 1.4 : 1);
            p.Body.Step(time, p.Cast == null && time + Epsilon >= p.MoveLockedUntil, movement);
            if (Math.Abs(p.Body.Z - previousZ) > .003) p.Face = Math.Sign(p.Body.Z - previousZ);
            if ((p.Chasing || p.LastChaseTick || time < p.BasicUntil) && !p.Body.Destination.HasValue)
            {
                if (lanes != null && (p.LastChaseTick || !p.InRange || !CanTarget(p, p.LaneTarget)))
                {
                    var fallback = lanes.InRange(p.Pawn, p.Range);
                    if (fallback != null)
                    {
                        var original = p.LaneTarget;
                        p.LaneTarget = fallback.Hero ? null : fallback;
                        TryWindup(p);
                        p.LaneTarget = original;
                    }
                }
                else TryWindup(p);
            }
        }

        void Emit(string type, Actor from = null, Actor to = null, string team = null, string action = null,
            string reason = null, string damageType = null, string projectile = null, double amount = 0,
            int slot = -1, double? aimX = null, double? aimZ = null, string other = null, int? strike = null,
            bool final = false, ChenCast effect = null)
        {
            int attackId = type == "attackWindup188" || type == "attackCancel188" || type == "attack" ? from.AttackId : 0;
            events.Add(new DuelEvent(events.Count + 1L, tick, time, type, from?.Id, other ?? to?.Id, team, action,
                reason, damageType, projectile, amount, attackId, slot, aimX, aimZ, strike: strike, final: final,
                dx: effect?.Dx, dz: effect?.Dz, range: effect?.Rule.Range, width: effect?.Rule.Width,
                windup: action == "cast" ? effect?.Rule.Windup : null, duration: action == "cast" ? effect?.Rule.Duration : null));
        }

        // This cursor is for the authoritative replay recorder. A client consumes
        // SnapshotForTeam, which clips the rolling event window to current vision.
        public DuelEvent[] EventsAfter(long id)
        {
            if (disposed) throw new ObjectDisposedException(nameof(DuelMatch));
            int start = (int)Math.Min(events.Count, Math.Max(0L, id));
            return events.GetRange(start, events.Count - start).ToArray();
        }

        public DuelSnapshot Snapshot() => Project(null);

        public DuelSnapshot SnapshotForTeam(string team)
        {
            if (team != "A" && team != "E") throw new ArgumentException("Expected team A or E.", nameof(team));
            return Project(players[team == "A" ? 0 : 1]);
        }

        DuelSnapshot Project(Actor observer)
        {
            if (disposed) throw new ObjectDisposedException(nameof(DuelMatch));
            string hidden = observer == null || SeesOpponent(observer) ? null : observer.Enemy.Id;
            var lane = observer == null ? null : lanes?.Project(observer.Team);
            var stars = CompanionView(observer, hidden);
            bool Known(string id) => id == null || observer == null || id == observer.Id ||
                id != hidden && (id == observer.Enemy.Id || lane?.Includes(id) == true || stars != null && Array.Exists(stars, s => s.Id == id));
            var units = new List<DuelUnit>(2);
            foreach (var p in players)
            {
                if (p.Id == hidden) continue;
                bool showAccount = observer == null || p == observer;
                bool showOrder = observer == null || observer == p && (!p.Chasing || Known(p.LaneTarget?.Id ?? p.Enemy.Id));
                units.Add(new DuelUnit {
                    Id = p.Id, Team = p.Team, Hero = p.Hero, Alive = p.Alive, X = p.Body.X, Z = p.Body.Z,
                    Hp = p.Hp, MaxHp = p.MaxHp, Mp = p.Mp, MaxMp = p.MaxMp, Speed = p.Body.Speed,
                    AttackPhase = p.Cooldown > Epsilon ? p.Phase : "idle", AttackCooldown = p.Cooldown,
                    AttackId = p.AttackId, AttackStart = p.AttackStart, AttackLaunch = p.AttackLaunch, AttackEnd = p.AttackEnd,
                    Walking = p.Body.Walked, CastRemaining = p.Cast != null ? Math.Max(0, p.Cast.End - time) : 0,
                    CastDuration = p.Cast?.Rule.Duration ?? 0,
                    QLearned = showAccount && p.Ranks[0] > 0, QCooldown = showAccount ? p.Cooldowns[0] : 0, Stun = p.Stun, Respawn = p.Respawn,
                    Kills = p.Kills, Deaths = p.Deaths, Level = p.Level, Gold = showAccount ? p.Gold : 0,
                    Xp = showAccount ? p.Xp : 0, SwordStacks = p.Stacks,
                    ChaseTarget = showOrder && p.Chasing ? p.LaneTarget?.Id ?? p.Enemy.Id : null,
                    Cs = lanes == null ? (int?)null : p.Cs,
                    DestinationX = showOrder ? p.Body.Destination?.X : null,
                    DestinationZ = showOrder ? p.Body.Destination?.Z : null
                });
            }

            var recent = new List<DuelEvent>();
            for (int i = events.Count - 1; i >= 0 && time - events[i].TimeSeconds < 1.2; i--)
            {
                var e = events[i];
                if (observer != null && ((e.From?.StartsWith("eyjaCompanion", StringComparison.Ordinal) == true && !Known(e.From)) ||
                    (e.To?.StartsWith("eyjaCompanion", StringComparison.Ordinal) == true && !Known(e.To)))) continue;
                if (lane != null && (!Known(e.From) || !Known(e.To) ||
                    e.Type == "minionDeath" && e.Team != observer.Team && !e.EnemySaw ||
                    (e.Type == "costGain" || e.Type == "combatReward1517" || e.Type == "lastHit") && e.Team != observer.Team)) continue;
                if (observer != null && e.Type != "heroKill36")
                {
                    if (e.Type == "equipment160" && e.From != observer.Id) continue;
                    if (e.Type == "gold" || e.Type == "level")
                    {
                        if (e.Team != observer.Team) continue;
                    }
                    else if (hidden != null && (e.From == hidden || e.To == hidden)) continue;
                }
                recent.Add(e);
            }
            recent.Reverse();
            var projectiles = new List<DuelProjectile>();
            foreach (var shot in pending)
            {
                if (shot.ProjectileId == null) continue;
                if (observer != null && observer != shot.Owner && !(lane != null ?
                    lanes.SeesPoint(observer.Team, shot.X, shot.Z) : observer.Body.Sees(observer.Alive, shot.X, shot.Z))) continue;
                string target = shot.Target?.Id ?? shot.Owner.Enemy.Id;
                bool hiddenTarget = !Known(target);
                projectiles.Add(new DuelProjectile {
                    Id = shot.ProjectileId, X = shot.X, Z = shot.Z, Duration = shot.Duration, Progress = shot.Progress,
                    From = Known(shot.Star?.Id ?? shot.Owner.Id) ? (shot.Star?.Id ?? shot.Owner.Id) : null, To = hiddenTarget ? null : target,
                    TargetX = hiddenTarget ? (double?)null : shot.TargetX,
                    TargetZ = hiddenTarget ? (double?)null : shot.TargetZ
                });
            }
            if (lane != null) lanes.AddVisibleShots(projectiles, observer.Team, Known);
            return new DuelSnapshot {
                Companions = stars,
                Lane = lane,
                Tick = tick, TimeSeconds = tick * Dt, Ended = ended, Units = units.ToArray(),
                CostA = (int)Math.Floor(players[0].Cost + 1e-7), CostE = (int)Math.Floor(players[1].Cost + 1e-7),
                Events = recent.ToArray(), Projectiles = projectiles.ToArray(),
                Vision = observer == null ? Array.Empty<DuelVision>() :
                    lanes?.Sources(observer.Team) ?? observer.Body.Vision(observer.Alive)
            };
        }

        public void End() { ended = true; }

        public void Dispose()
        {
            End();
            disposed = true;
            pending.Clear();
            events.Clear();
            healing.Clear();
        }
    }
}
