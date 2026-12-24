using Newtonsoft.Json;

namespace AshRules
{
    /// <summary>Assignment to one side of the two-seat duel.</summary>
    public sealed class DuelSeat
    {
        public string Id { get; }
        public string Hero { get; }

        public DuelSeat(string id, string hero)
        {
            Id = id;
            Hero = hero;
        }
    }

    // The objects in a snapshot are copies. An observer cannot mutate the match.
    public sealed class DuelUnit
    {
        public string Id, Team, Hero, AttackPhase, ChaseTarget;
        public double X, Z, Hp, MaxHp, Mp, MaxMp, Speed, AttackCooldown, Respawn, Stun, QCooldown;
        public double? DestinationX, DestinationZ;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? Cs;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public DuelSkillCast Cast;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public DuelEyjaState Eyja;
        public int Gold, Kills, Deaths, SwordStacks, Level, AttackId;
        public double AttackStart, AttackLaunch, AttackEnd, CastRemaining, CastDuration;
        public double Xp;
        public bool Alive, QLearned, Walking;
    }

    public sealed class DuelProjectile
    {
        public string Id, From, To;
        public double X, Z, Progress, Duration;
        public double? TargetX, TargetZ;
    }

    public struct DuelVision
    {
        public string Kind;
        public double X, Z, Radius, Detection;
    }

    public sealed class DuelEvent
    {
        public long Id { get; }
        public long Tick { get; }
        public double TimeSeconds { get; }
        public string Type { get; }
        public string From { get; }
        public string To { get; }
        public string Team { get; }
        public string Action { get; }
        public string Reason { get; }
        public string DamageType { get; }
        public string ProjectileId { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Minion { get; }
        internal bool EnemySaw { get; }
        public double Amount { get; }
        public int AttackId { get; }
        public int Slot { get; }
        public double? AimX { get; }
        public double? AimZ { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? Strike { get; }
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool Final { get; }

        // Immutable direction is needed even when the cast has ended before
        // the receiving client's next visible frame.
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public double? Dx { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public double? Dz { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public double? Range { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public double? Width { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public double? Windup { get; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public double? Duration { get; }

        [JsonConstructor]
        internal DuelEvent(long id, long tick, double timeSeconds, string type, string from, string to, string team,
            string action, string reason, string damageType, string projectileId, double amount, int attackId,
            int slot, double? aimX, double? aimZ, string minion = null, bool enemySaw = false,
            int? strike = null, bool final = false, double? dx = null, double? dz = null,
            double? range = null, double? width = null, double? windup = null, double? duration = null)
        {
            Id = id;
            Tick = tick;
            TimeSeconds = timeSeconds;
            Type = type;
            From = from;
            To = to;
            Team = team;
            Action = action;
            Reason = reason;
            DamageType = damageType;
            ProjectileId = projectileId;
            Minion = minion;
            EnemySaw = enemySaw;
            Amount = amount;
            AttackId = attackId;
            Slot = slot;
            AimX = aimX;
            AimZ = aimZ;
            Strike = strike;
            Final = final;
            Dx = dx;
            Dz = dz;
            Range = range;
            Width = width;
            Windup = windup;
            Duration = duration;
        }
    }

    public sealed class DuelSnapshot
    {
        public long Tick;
        public double TimeSeconds;
        public int CostA, CostE;
        public bool Ended;
        public DuelUnit[] Units;
        public DuelEvent[] Events;
        public DuelProjectile[] Projectiles;
        public DuelVision[] Vision;

        // Absent from the referee trace and from older training clients.
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public DuelSeatState Private;

        // Optional, visible-only lane data. Referee frames stay off the wire.
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public DuelLaneView Lane;

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public DuelCompanion[] Companions;
    }

    public sealed class DuelSeatState
    {
        public string Player;
        public DuelLoadoutSnapshot Loadout;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public DuelSkillSnapshot Skills;
        public bool CanShop;
        public double? VisibleEnemyShield;
        public int ActionSequence;
        public bool Accepted;
    }
}
