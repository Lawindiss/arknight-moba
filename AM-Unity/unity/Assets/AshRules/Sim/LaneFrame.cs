using Newtonsoft.Json;

namespace AshRules
{
    // Independent values for callers, never references to a live route, target
    // or projectile. A frame carries events emitted by its own tick only.
    public sealed class LaneFrame
    {
        public int Tick, Wave, Sequence, CostA, CostE;
        public double TimeSeconds, NextWave;
        public string Winner;
        public LaneUnit[] Units;
        public LaneEvent[] Events;
        public LaneShot[] Shots;
    }

    public struct LaneUnit
    {
        public string Id, Team, Kind, Role, Lane, Target;
        public bool Alive, FirstWave, Protected, SeenA, SeenE;
        public int RouteIndex, Generation;
        public double X, Z, Hp, MaxHp, Ad, Armor, Mr, Range, Speed, BodyRadius, AttackCooldown, AttackEnd, Stun, Slow;
    }

    public struct LaneEvent
    {
        public int Id;
        public string Type, From, To, Team, Subject, Winner, DamageType, ProjectileId, Reason;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string Objective, Action;
        public bool EnemySaw;
        internal int? SkillSlot;
        public double? X, Z;
        public double Amount, Duration, RawDamage;
    }

    public struct LaneShot
    {
        public string Id, From, To;
        public double X, Z, TargetX, TargetZ, Progress, Duration;
    }
}
