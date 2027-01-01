using System;
using System.Collections.Generic;

namespace AshRules
{
    // Transport-neutral projection for the single-seat, level-one training slice.
    public sealed class TrainingSnapshot
    {
        public long Tick;
        public double TimeSeconds, HeroX, HeroZ, DummyX, DummyZ, DummyHp, DummyMaxHp, HeroHp, DamageDealt, MP, QCooldown, AttackCooldown;
        public string DummyId, AttackPhase, ChaseTarget, AttackTarget;
        public int AttackId;
        public double AttackStart, AttackLaunch, AttackEnd;
        public double? DestinationX, DestinationZ;
        public bool Ended, QLearned;
        public int SwordStacks;
    }

    public sealed class TrainingEvent
    {
        public long Id { get; }
        public long Tick { get; }
        public string Type { get; }
        public string Action { get; }
        public string From { get; }
        public string To { get; }
        public double Amount { get; }
        public int AttackId { get; }

        internal TrainingEvent(long id, long tick, string type, string action, string from, string to, double amount, int attackId)
        {
            Id = id; Tick = tick; Type = type; Action = action; From = from; To = to; Amount = amount;
            AttackId = attackId;
        }
    }

    public sealed class TrainingMatch : IDisposable
    {
        const double Dt = FixedStepClock.TickMilliseconds / 1000.0;
        const double Epsilon = 1e-8;
        const string DummyPrefix = "training176-";
        const double DummyMaxHp = 10000;
        readonly List<TrainingEvent> events = new List<TrainingEvent>();
        readonly string seat;
        readonly DuelNavigation navigation;
        readonly DuelBody body;
        int dummySequence;
        double moveLockedUntil;
        bool cursorWindup, cancelled;
        int attackId;
        double attackStart, attackLaunch;
        string dummyId, chaseTarget, windupTarget;
        (bool Ground, double X, double Z)? bufferedMove;
        readonly double heroHp, ad, attackInterval, attackRange, acquisitionRange, maxMp, mpRegen;
        readonly double qCost, qWindup, qCooldown, qDamage, qRange, passiveInterval, bonusPerStack;
        readonly int maxStacks, stacksPerHit;
        // Keep the baseline's binary64 accumulated time for due-callback comparisons.
        // Tick is the authoritative integer for snapshots, replay inputs and event cursors.
        double t, dummyX, dummyZ, damageDealt, mp, passiveProgress;
        double launchAt = -1, qStrikeAt = -1, attackReady, qReady, chaseUntil;
        bool qLearned, ended, disposed;
        int stacks;
        long tick;
        public uint Seed { get; } // The migrated actions perform no random draws.
        public string MapId { get; }

        public TrainingMatch(RuleCatalog catalog, string mapId, string seatId, uint seed)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (string.IsNullOrWhiteSpace(seatId) || seatId.StartsWith(DummyPrefix, StringComparison.Ordinal))
                throw new ArgumentException("Invalid seat ID.", nameof(seatId));
            MapId = mapId;
            seat = seatId;
            Seed = seed;
            var pack = catalog.GetMap(mapId);
            var map = pack["map"];
            if (mapId == "prts-duel149h") navigation = new DuelNavigation(pack);
            var hero = catalog.GetHero("chen");
            var stats = hero["base"];
            var q = hero["mechanics152"]["q"];
            var passive = hero["mechanics152"]["passive"];
            heroHp = (double)stats["hp"];
            ad = (double)stats["ad"];
            attackInterval = 1 / Math.Max(.25, (double)stats["as"]);
            double baseRange = (double)hero["range"];
            attackRange = baseRange + 1;
            acquisitionRange = baseRange + 10;
            mp = maxMp = (double)stats["mp"];
            mpRegen = (double)stats["mpRegen"];
            body = new DuelBody(catalog, map, navigation, "A", stats);
            qCost = (double)hero["skills"][0]["mana"];
            qWindup = (double)q["windup"];
            qCooldown = (double)q["cd"][0];
            qDamage = (double)q["base"][0] + ad * (double)q["ad"];
            qRange = (double)q["range"];
            passiveInterval = (double)passive["interval"];
            bonusPerStack = (double)passive["physicalPerStack"];
            maxStacks = (int)passive["max"];
            stacksPerHit = (int?)passive["stacksPerHit"] ?? 1;
        }

        bool CanOrder(string seatId) => !ended && seatId == seat && navigation != null;
        static bool Finite(double n) => !double.IsNaN(n) && !double.IsInfinity(n);

        public bool PlaceDummy(string seatId, double tx, double tz)
        {
            if (!CanOrder(seatId) || dummyId != null || !Finite(tx) || !Finite(tz)) return false;
            (dummyX, dummyZ) = navigation.Resolve(tx, tz);
            dummyId = DummyPrefix + ++dummySequence;
            Emit("training176", "dummyAdd");
            return true;
        }

        // Training-only relocation preserves identity, unlike removing and re-adding a dummy.
        public bool MoveDummy(string seatId, string target, double tx, double tz)
        {
            if (!CanOrder(seatId) || dummyId == null || target != dummyId || !Finite(tx) || !Finite(tz)) return false;
            (dummyX, dummyZ) = navigation.Resolve(tx, tz);
            return true;
        }

        public bool Submit(string seatId, string type, string target = null, bool hardLock = false, bool resumeMove = false)
        {
            if (!CanOrder(seatId)) return false;
            switch (type)
            {
                case "learnQ":
                    if (qLearned) return false;
                    qLearned = true;
                    return true;
                case "dummyAdd":
                    return PlaceDummy(seat, body.X + 3, body.Z);
                case "dummyRemove":
                    if (dummyId == null || target != dummyId) return false;
                    dummyId = null;
                    Emit("training176", "dummyRemove");
                    return true;
                case "cursorAttack":
                    if (target != dummyId || !VisibleDummy() || qStrikeAt >= 0 || launchAt >= 0 ||
                        t + Epsilon < attackReady || !InRange(attackRange)) return false;
                    var dest = body.Destination;
                    StopOrder();
                    body.Stop(t);
                    TryWindup(true);
                    if (resumeMove && dest.HasValue) bufferedMove = (true, dest.Value.X, dest.Value.Z);
                    return true;
                case "attack":
                    if (target != dummyId || !VisibleDummy() || qStrikeAt >= 0 ||
                        !hardLock && (launchAt >= 0 || attackReady - t > .32 || !InRange(acquisitionRange))) return false;
                    if (launchAt >= 0 && windupTarget != target) CancelWindup(true);
                    body.Stop(t);
                    bufferedMove = null;
                    chaseTarget = target;
                    chaseUntil = hardLock ? double.PositiveInfinity : t + 4;
                    if (InRange(attackRange)) TryWindup();
                    else if (launchAt < 0) body.Follow(t, dummyX, dummyZ);
                    return true;
                case "skillQ":
                    if (dummyId == null || target != dummyId || !qLearned || qStrikeAt >= 0 || t + Epsilon < qReady || mp < qCost) return false;
                    mp -= qCost;
                    qStrikeAt = t + qWindup;
                    qReady = t + qCooldown;
                    StopOrder();
                    Emit("skill");
                    Emit("chen152", "cast");
                    CancelWindup(false);
                    moveLockedUntil = 0;
                    body.CancelBoost(t);
                    return true;
                default:
                    return false;
            }
        }

        bool InRange(double range)
        {
            double a = body.X - dummyX, b = body.Z - dummyZ;
            return a * a + b * b <= range * range;
        }

        bool VisibleDummy() => dummyId != null && body.Sees(true, dummyX, dummyZ);

        void TryWindup(bool cursor = false)
        {
            if ((!cursor && body.Walked) || launchAt >= 0 || t + Epsilon < attackReady || !InRange(attackRange)) return;
            cursorWindup = cursor;
            cancelled = false;
            attackId++;
            attackStart = t;
            windupTarget = dummyId;
            attackLaunch = launchAt = t + BasicAttackTiming.StandardWindup(attackInterval);
            moveLockedUntil = launchAt;
            attackReady = t + attackInterval;
            Emit("attackWindup188", to: dummyId, swing: attackId);
        }

        void CancelWindup(bool refund)
        {
            if (launchAt < 0) return;
            launchAt = -1;
            cancelled = true;
            moveLockedUntil = 0;
            if (refund) attackReady = t;
            Emit("attackCancel188", swing: attackId);
        }

        void StopOrder()
        {
            body.ClearDestination();
            chaseTarget = null;
            bufferedMove = null;
        }

        bool ProtectSwing => launchAt >= 0;

        public bool MoveTo(string seatId, double tx, double tz)
        {
            if (!CanOrder(seatId) || !Finite(tx) || !Finite(tz)) return false;
            if (ProtectSwing)
            {
                bufferedMove = (true, tx, tz);
                return true;
            }
            StopOrder();
            body.MoveTo(t, tx, tz);
            return true;
        }

        public bool Move(string seatId, double directionX, double directionZ)
        {
            if (!CanOrder(seatId) ||
                Math.Abs(directionX) > 1 || Math.Abs(directionZ) > 1 ||
                double.IsNaN(directionX) || double.IsNaN(directionZ)) return false;
            double length = DuelBody.Distance(directionX, directionZ);
            if (length > .05)
            {
                if (ProtectSwing)
                {
                    bufferedMove = (false, directionX, directionZ);
                    return true;
                }
                StopOrder();
            }
            else if (bufferedMove?.Ground == false) bufferedMove = null;
            body.Move(t, directionX, directionZ);
            return true;
        }

        // autoAttackChase200 refreshes before advancing time. Only a chase
        // owns a live target. A new ground order can reuse its exact coordinates.
        void RefreshChase()
        {
            if (chaseTarget == null || launchAt >= 0) return;
            if (t > chaseUntil || chaseTarget != dummyId || !VisibleDummy())
            {
                body.ClearDestination();
                chaseTarget = null;
                return;
            }
            if (InRange(attackRange))
            {
                body.ClearDestination();
                TryWindup();
                return;
            }
            body.Follow(t, dummyX, dummyZ);
        }

        public void Step()
        {
            if (ended) return;
            RefreshChase();
            body.RefreshBoost(t, true);
            tick++;
            t += Dt;
            if (launchAt >= 0 && t + Epsilon >= launchAt)
            {
                if (windupTarget != dummyId || !VisibleDummy())
                    CancelWindup(cursorWindup);
                else
                {
                    launchAt = -1;
                    attackLaunch = t;
                    moveLockedUntil = t + BasicAttackTiming.FollowThrough(attackInterval, t - attackStart);
                    Hit(ad, attackId);
                    Emit("attack", to: dummyId, swing: attackId);
                    body.CancelBoost(t);
                }
            }
            body.Step(t, qStrikeAt < 0 && t + Epsilon >= moveLockedUntil);
            if (chaseTarget != null && !body.Destination.HasValue) TryWindup();
            mp = Math.Min(maxMp, mp + mpRegen * Dt);
            if (body.InFountain) mp = Math.Min(maxMp, mp + maxMp * .16 * Dt);
            if (qStrikeAt >= 0 && t + Epsilon >= qStrikeAt)
            {
                qStrikeAt = -1;
                if (dummyId != null && InRange(qRange))
                {
                    Hit(qDamage);
                    Emit("chen152", "hit", dummyId);
                }
                Emit("chen152", "slash");
                Emit("chen152", "end");
            }
            if (stacks < maxStacks)
            {
                passiveProgress += Dt;
                if (passiveProgress + Epsilon >= passiveInterval)
                {
                    passiveProgress = Math.Max(0, passiveProgress - passiveInterval);
                    GainStack();
                }
            }
            if (bufferedMove.HasValue && !ProtectSwing)
            {
                var move = bufferedMove.Value;
                if (move.Ground) MoveTo(seat, move.X, move.Z);
                else Move(seat, move.X, move.Z);
            }
        }

        void Hit(double baseDamage, int swing = 0)
        {
            double damage = Math.Floor(baseDamage * (1 + stacks * bonusPerStack) + .5);
            damageDealt += Math.Min(DummyMaxHp, damage);
            Emit("hit", to: dummyId, amount: damage, swing: swing);
            GainStack(stacksPerHit);
        }

        void GainStack(int amount = 1)
        {
            if (stacks >= maxStacks || amount <= 0) return;
            stacks += Math.Min(maxStacks - stacks, amount);
            if (stacks == maxStacks) passiveProgress = 0;
            Emit("chen152", "sword");
        }

        void Emit(string type, string action = null, string to = null, double amount = 0, int swing = 0)
        {
            events.Add(new TrainingEvent(events.Count + 1L, tick, type, action, seat, to, amount, swing));
        }

        public TrainingEvent[] EventsAfter(long id)
        {
            if (disposed) throw new ObjectDisposedException(nameof(TrainingMatch));
            int start = (int)Math.Min(events.Count, Math.Max(0L, id));
            return events.GetRange(start, events.Count - start).ToArray();
        }

        public TrainingSnapshot Snapshot()
        {
            if (disposed) throw new ObjectDisposedException(nameof(TrainingMatch));
            return new TrainingSnapshot {
                Tick = tick, TimeSeconds = tick * Dt, HeroX = body.X, HeroZ = body.Z,
                DummyX = dummyX, DummyZ = dummyZ, DummyId = dummyId,
                ChaseTarget = chaseTarget, DestinationX = body.Destination?.X, DestinationZ = body.Destination?.Z,
                DummyHp = dummyId != null ? DummyMaxHp : 0, DamageDealt = damageDealt,
                HeroHp = heroHp, DummyMaxHp = dummyId != null ? DummyMaxHp : 0,
                AttackCooldown = Math.Max(0, attackReady - t),
                AttackId = attackId, AttackTarget = windupTarget,
                AttackStart = attackStart, AttackLaunch = attackLaunch, AttackEnd = attackReady,
                AttackPhase = launchAt >= 0 ? "windup" : t + Epsilon >= attackReady ? "idle" :
                    cancelled ? "cancelled" : "recovery",
                SwordStacks = stacks, Ended = ended, MP = mp, QLearned = qLearned, QCooldown = Math.Max(0, qReady - t)
            };
        }

        public void End() { ended = true; }

        public void Dispose()
        {
            End();
            disposed = true;
            events.Clear();
        }
    }
}
