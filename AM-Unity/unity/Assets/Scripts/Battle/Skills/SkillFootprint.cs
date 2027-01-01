using UnityEngine;

namespace AshLan
{
    // Client prediction only. Keep the dimensions in server X/Z units. A cast
    // distance limits the endpoint, while the footprint can extend beyond it.
    internal enum SkillArea { None, Sector, Strip, Capsule, Disk, Lock, Dash, Aura, Empower, Self, Square }
    internal enum SkillLock { None, Whirlpool, Link, Strike, Decay, Shield, Trap, Operator, Flame, Nearest, Heal }

    internal struct SkillFootprint
    {
        internal SkillArea area;
        internal SkillLock pick;
        internal float reach,radius,angle,secondary;
        internal bool fixedLength,dual,texas;

        // Match.line adds reach(1) to a projectile's half-width. This is not
        // the separate mark distance, or a universal allowance for all shots.
        internal const float LineAllowance = .9f;
        internal SkillParameters parameters;
        internal float bodyPadding, snapRadius, endBlast, outerAura, startExtra, endExtra;
        internal bool firstOnly, heroesOnly;
        internal float FullWidth => (radius + Padding) * 2;

        internal static SkillFootprint For(Unit me, int slot, AimShape guide)
        {
            var p = guide?.Parameters;
            var skill = p?.Skill;
            var kit = p?.Mechanism;
            var s = new SkillFootprint {
                parameters = p, reach = guide?.range ?? 0, radius = guide?.radius ?? 0, angle = guide?.angle ?? 0
            };
            if (guide?.shape == "hexWater") { s.area = SkillArea.Sector; s.fixedLength = true; return s; }
            if (guide?.shape == "hexArea") { s.area = SkillArea.Disk; return s; }
            if (me == null || (uint)slot > 3 || slot == 3 && !LanClient.HasCommand(me.hero)) return default;
            if (OperatorTargeting.Locked(me, slot))
            {
                s.area = SkillArea.Lock;
                s.pick = SkillLock.Operator;
                s.dual = me.hero == "talulah" || me.hero == "lee";
                if (me.hero == "typhon" && guide == null) { s.reach = 23; s.radius = 3.2f; }
                return s;
            }
            float HalfWidth(float fallback) => guide == null || p == null && guide.width <= 0 ? fallback : guide.width * .5f;
            float HitWidth(float fallback) => HalfWidth(fallback - 1) + ((float?)kit?["hitPadding"] ?? 1);
            float AttackRange() => me.attackReachP0 > 0 ? me.attackReachP0 : me.range + 1;
            float Adjust(float value) => p?.AdjustRange(value) ?? value;

            switch (me.hero)
            {
                case "patriot":
                    if (guide?.shape != "line") { s.area = SkillArea.Aura; s.reach = s.radius; break; }
                    s.area = SkillArea.Strip;
                    s.fixedLength = true;
                    var strike = slot == 0 ? skill?["thrust"] : skill;
                    s.startExtra = (float?)strike?["backReach"] ?? 0;
                    s.endExtra = (float?)strike?["frontReach"] ?? 0;
                    break;
                case "texas2":
                    s.texas = true;
                    s.bodyPadding = .75f;
                    if (slot == 0)
                    {
                        s.area = SkillArea.Sector;
                        s.fixedLength = true;
                        s.secondary = ((float?)skill?["edgeDistance"] ?? 8) -
                            s.bodyPadding * ((float?)skill?["edgeBodyRadiusRatio"] ?? .25f);
                    }
                    if (slot == 1) { s.area = SkillArea.Capsule; s.pick = SkillLock.Strike; s.radius = HalfWidth(1.5f); }
                    if (slot == 2) { s.area = SkillArea.Disk; s.secondary = (float?)skill?["rainRadius"] ?? 9; }
                    break;
                case "theresis":
                    if (slot == 2 || slot == 1 && !me.AimRecast) { s.area = SkillArea.Self; break; }
                    s.area = SkillArea.Strip;
                    s.fixedLength = true;
                    s.dual = s.firstOnly = slot == 1;
                    s.bodyPadding = .75f;
                    s.radius = HalfWidth(0);
                    break;
                case "jian":
                    if (slot == 0)
                    {
                        s.area = SkillArea.Empower;
                        s.reach = AttackRange() + ((float?)skill?["rangeBonus"] ?? 0);
                        break;
                    }
                    s.area = SkillArea.Capsule;
                    s.radius = HalfWidth(1.1f);
                    s.bodyPadding = 1;
                    if (slot == 1)
                    {
                        s.pick = SkillLock.Nearest;
                        s.endBlast = (float?)skill?["endRadius"] ?? 0;
                    }
                    break;
                case "ulpian":
                    if (slot == 1) { s.area = SkillArea.Empower; s.reach = AttackRange(); }
                    else { s.area = SkillArea.Capsule; s.radius = HalfWidth(slot == 0 ? 1.8f : 2.25f) + (p?.LinePadding ?? LineAllowance); }
                    break;
                case "wisdel":
                    if (slot == 0 && me.range > 0) { s.area = SkillArea.Disk; s.reach = me.range; s.radius = 1; }
                    else s.area = SkillArea.Self;
                    break;
                case "eyja":
                    if (slot == 2 && me.spring125 != null && me.spring125.phase != 2)
                    {
                        s.area = SkillArea.Capsule;
                        s.fixedLength = true;
                        break;
                    }
                    s.area = slot == 1 ? SkillArea.Disk : SkillArea.Empower;
                    if (slot != 1) s.reach = slot == 2 ? (float?)skill?["attackRange"] ?? AttackRange() : AttackRange();
                    break;
                case "saria":
                    s.dual = true;
                    var fist = CalciumState.Read(me);
                    if (slot == 0)
                    {
                        s.area = SkillArea.Strip;
                        s.fixedLength = true;
                        if (guide == null) { s.reach = 13.5f; s.radius = 1.2f; }
                    }
                    else if (slot == 2 && fist?.phase != "ready" && fist?.phase != "ground")
                    {
                        s.dual = false;
                        s.area = SkillArea.Strip;
                        s.fixedLength = true;
                        float min = (float?)skill?["minRange"] ?? 6;
                        s.reach = p == null ? (fist?.reach ?? min) : Mathf.Lerp(min, s.reach, fist?.charge ?? 0);
                        if (guide == null) s.radius = 2.3f;
                    }
                    else
                    {
                        s.area = SkillArea.Aura;
                        s.reach = slot == 1 ? guide?.radius ?? 11.7f : (float?)skill?["auraRadius"] ?? 14.4f;
                    }
                    break;
                case "ascln":
                    if (slot == 1) s.area = SkillArea.Disk;
                    else { s.area = SkillArea.Aura; s.reach = s.radius; }
                    break;
                case "typhon":
                    if (slot == 2) { s.area = SkillArea.Self; break; }
                    s.area = SkillArea.Empower;
                    s.reach = slot == 0 ? Adjust(me.typhonFar ? (float?)skill?["nearRange"] ?? 13 :
                        SkillParameters.Rank(skill?["farRange"], me, 0, 18.5f)) : me.range;
                    break;
                case "logos":
                    if (slot == 0) { s.area = SkillArea.Aura; if (p == null) s.reach = 18; }
                    if (slot == 1) { s.area = SkillArea.Lock; s.pick = SkillLock.Decay; }
                    if (slot == 2) { s.area = SkillArea.Sector; s.fixedLength = s.heroesOnly = true; }
                    break;
                case "surtr" when slot == 2:
                case "mlynar" when slot == 2:
                    s.area = SkillArea.Empower;
                    s.reach = Adjust(guide?.range ?? me.range) + 1;
                    break;
                case "zuole" when slot == 2:
                    s.area = SkillArea.Sector;
                    s.fixedLength = true;
                    s.outerAura = (float?)skill?["auraRadius"] ?? 0;
                    break;
                case "mlynar":
                    s.area = SkillArea.Capsule;
                    // These dash definitions use width as the distance from the path.
                    s.radius = guide?.width ?? 2;
                    break;
                case "mon3tr":
                    var mode = p?.Hero["mechanics170"];
                    if (slot == 2 || slot == 1 && me.AimRecall) { s.area = SkillArea.Self; break; }
                    if (me.skillStock?.meltdown == true)
                    {
                        if (slot == 0)
                        {
                            s.area = me.AimOverload ? SkillArea.Aura : SkillArea.Sector;
                            s.angle = (float?)skill?["biteAngle"] ?? 120;
                            s.reach = (float?)mode?[me.AimOverload ? "overloadRange" : "biteRange"] ?? s.reach;
                        }
                        else
                        {
                            s.area = SkillArea.Capsule;
                            s.reach = (float?)mode?["dashRange"] ?? s.reach;
                            s.radius = HalfWidth(s.radius);
                        }
                        s.fixedLength = true;
                    }
                    else if (slot == 0)
                    {
                        s.area = SkillArea.Lock;
                        s.pick = SkillLock.Heal;
                        s.dual = true;
                        s.radius = (float?)mode?["jumpRange"] ?? 0;
                    }
                    else { s.area = SkillArea.Disk; s.radius = (float?)mode?["auraRange"] ?? s.radius; }
                    break;
                case "exusiai":
                    if (slot == 1) { s.area = SkillArea.Lock; s.pick = SkillLock.Link; }
                    else s.area = SkillArea.Dash;
                    break;
                case "dionysus" when slot == 0:
                    s.area = SkillArea.Strip;
                    s.fixedLength = true;
                    if (me.dioReach126 > 0 && p == null) s.reach = me.dioReach126;
                    s.radius = HalfWidth(.9f) + ((float?)skill?["hitTolerance"] ?? 1);
                    break;
                case "ines" when slot < 2:
                    s.area = SkillArea.Capsule;
                    s.radius = HalfWidth(1.8f);
                    break;
                case "ines":
                    s.area = SkillArea.Self;
                    int rankInes = me.skillLv?.Length > 2 ? me.skillLv[2] : 1;
                    s.reach += Mathf.Max(0, rankInes - 1) * ((float?)skill?["rangePerRank"] ?? 10);
                    break;
                case "schwarz":
                    if (slot == 1) { s.area = SkillArea.Dash; break; }
                    var scoped = p?.Hero["mechanics149m"]?["r"]?["range"];
                    if (slot == 0)
                    {
                        s.area = SkillArea.Capsule;
                        if (me.skillStock?.rActive == true)
                            s.reach = Adjust(SkillParameters.Rank(scoped, me, 2, me.range));
                        else if (p == null) s.reach = Mathf.Max(me.range, s.reach);
                        s.radius = HitWidth(2);
                        s.fixedLength = true;
                    }
                    else
                    {
                        s.area = SkillArea.Empower;
                        s.reach = Adjust(SkillParameters.Rank(scoped, me, 2, 23)) + 1;
                    }
                    break;
                case "ceobe" when slot != 1:
                    s.area = SkillArea.Capsule;
                    s.fixedLength = s.firstOnly = true;
                    s.heroesOnly = slot == 2;
                    s.radius = HitWidth(0);
                    break;
                case "bagpipe" when slot != 0:
                    s.area = SkillArea.Capsule;
                    s.fixedLength = true;
                    s.radius = HitWidth(0);
                    if (slot == 2 && me.skillStock?.ammo >= ((int?)kit?["cost"] ?? 3))
                        s.endBlast = (float?)kit?["radius"] ?? 0;
                    break;
                case "haruka":
                    if (slot == 0)
                    {
                        s.area = SkillArea.Lock;
                        s.pick = SkillLock.Shield;
                        s.snapRadius = (float?)kit?["allyPickRadius"] ?? 3;
                    }
                    if (slot == 1)
                    {
                        s.area = SkillArea.Disk;
                        s.radius += (float?)kit?["hitPadding"] ?? 1;
                        s.pick = SkillLock.Trap;
                    }
                    if (slot == 2)
                    {
                        s.area = SkillArea.Capsule;
                        s.fixedLength = s.dual = true;
                        s.radius = HitWidth(4);
                    }
                    break;
                case "chen":
                    s.area = slot == 0 ? SkillArea.Sector : SkillArea.Strip;
                    s.fixedLength = true;
                    if (slot > 0) s.radius = HalfWidth(slot == 1 ? 3.5f : 4);
                    break;
                case "swire2" when slot == 0:
                    s.area = SkillArea.Lock;
                    s.pick = SkillLock.Shield;
                    break;
                case "swire2" when slot == 2:
                    s.area = SkillArea.Strip;
                    s.fixedLength = s.firstOnly = true;
                    s.radius = HalfWidth(0);
                    break;
                case "silence2" when slot != 0:
                    s.dual = true;
                    s.area = slot == 1 ? SkillArea.Disk : SkillArea.Aura;
                    if (slot == 2) s.reach = s.radius;
                    break;
                case "amiya":
                    if (me.amiya1512?.form == "guard" && slot == 1)
                    {
                        s.area = SkillArea.Capsule;
                        s.reach = Adjust((float?)kit?["guard"]?["range"] ?? s.reach);
                        s.radius = Adjust((float?)kit?["guard"]?["width"] ?? 3);
                    }
                    else if (me.amiya1512?.form == "guard" && slot == 2)
                    {
                        s.area = SkillArea.Sector;
                        s.fixedLength = true;
                        s.reach = Adjust((float?)kit?["guard"]?["range"] ?? s.reach);
                        float cosine = (float?)kit?["guard"]?["minimumAimCosine"] ?? -.15f;
                        s.angle = Mathf.Acos(Mathf.Clamp(cosine, -1, 1)) * 2 * Mathf.Rad2Deg;
                    }
                    else if (me.amiya1512?.form == "medic" && slot > 0)
                    {
                        s.area = slot == 1 ? SkillArea.Disk : SkillArea.Aura;
                        s.dual = true;
                        s.reach = Adjust((float?)kit?["medic"]?["range"] ?? s.reach);
                        if (slot == 1) s.radius = Adjust((float?)kit?["medic"]?["radius"] ?? s.radius);
                    }
                    else { s.area = SkillArea.Empower; s.reach = AttackRange(); }
                    break;
                case "mudrock" when slot > 0:
                case "gdglow" when slot == 1:
                    s.area = SkillArea.Aura;
                    s.reach = s.radius;
                    break;
                case "dusk" when slot != 1 && p != null:
                    s.area = SkillArea.Empower;
                    s.reach = slot == 0 ? AttackRange() : Adjust((float?)p.Hero["range"] ?? me.range) +
                        SkillParameters.Rank(kit?["rangeBonus"], me, 2, 0) + 1;
                    break;
                case "cqbw":
                    s.area = slot == 1 ? SkillArea.Disk : SkillArea.Strip;
                    s.fixedLength = slot == 2;
                    break;
                case "nearl2" when slot == 2:
                    if (SunCharge.Ready(me))
                    {
                        s.area = SkillArea.Strip;
                        s.fixedLength = true;
                        s.reach = (float?)kit?["dashRange"] ?? SunCharge.Reach;
                        s.radius = (float?)kit?["dashContact"] ?? SunCharge.Radius;
                    }
                    break;
                case "gladiia":
                    if (slot == 2)
                    {
                        s.area = SkillArea.Disk;
                        s.pick = SkillLock.Whirlpool;
                        s.snapRadius = (float?)kit?["targetRadius"] ?? 4;
                    }
                    else { s.area = SkillArea.Strip; s.radius = HalfWidth(1.5f); s.fixedLength = true; }
                    break;
                case "viviana" when slot == 1:
                    s.area = SkillArea.Dash;
                    s.fixedLength = true;
                    break;
                case "viviana" when slot == 2:
                    if (guide?.shape == "circle")
                    {
                        s.area = SkillArea.Disk;
                        s.pick = SkillLock.Flame;
                        s.secondary = (float?)kit?["maximumRadius"] ?? s.radius;
                        s.radius = (float?)kit?["minimumRadius"] ?? 4;
                    }
                    break;
                case "talulah":
                    if (slot == 2) { s.area = SkillArea.Strip; s.radius = HalfWidth(22); s.fixedLength = true; }
                    else if (slot == 1 && guide?.shape == "cone")
                    {
                        s.area = SkillArea.Sector;
                        s.angle = (float?)skill?["coneAngle"] ?? 100;
                        s.fixedLength = true;
                    }
                    else s.area = SkillArea.Self;
                    break;
                case "kaltsit":
                    s.area = guide?.shape == "self" ? SkillArea.Self : SkillArea.Disk;
                    if (slot < 2) s.radius = (float?)kit?["pathRadius"] ?? 1.25f;
                    break;
                case "skadi":
                    var wave = me.skadi210;
                    if (slot == 1)
                    {
                        s.area = SkillArea.Sector;
                        s.fixedLength = true;
                        bool final = wave?.CanContinue == true && wave.eStage + 1 == wave.StageCount;
                        var stage = final ? kit?["final"] : kit;
                        s.reach = s.radius = wave?.eStages > 0 ? wave.eRadius :
                            (float?)stage?["radius"] ?? (final ? 7 : 6.5f);
                        s.angle = wave?.eStages > 0 ? wave.eAngle : 2 * ((float?)stage?["halfAngle"] ?? (final ? 40 : 60));
                    }
                    else if (slot == 2)
                    {
                        s.area = SkillArea.Disk;
                        s.radius = wave?.eStages > 0 ? wave.rRadius : (float?)kit?["radius"] ?? 6.5f;
                        int rank = me.skillLv?.Length > 2 ? me.skillLv[2] : 1;
                        s.reach = wave?.eStages > 0 ? wave.rRange :
                            SkillParameters.Rank(kit?["range"], me, 2, 16 + 2 * Mathf.Clamp(rank - 1, 0, 2));
                    }
                    else s.area = SkillArea.Self;
                    break;
                case "ray" when slot == 1 && guide?.shape == "circle":
                    s.area = SkillArea.Disk;
                    s.radius = (float?)skill?["corpsePickRadius"] ?? 3;
                    break;
                case "magallan" when slot == 1:
                    s.area = SkillArea.Disk;
                    s.radius = me.trio209?.mode == "frost" ? (float?)p?.Hero["skills"]?[0]?["frostRadius"] ?? 8 : 1;
                    break;
                case "magallan" when slot == 2:
                case "lee" when slot == 0:
                    s.area = guide?.shape == "self" ? SkillArea.Self : SkillArea.Strip;
                    s.radius = (float?)skill?[me.hero == "lee" ? "projectileRadius" : "laserRadius"] ?? .85f;
                    s.fixedLength = true;
                    break;
                case "qiubai" when slot == 2:
                    s.area = SkillArea.Empower;
                    s.reach = Mathf.Max(me.range, s.reach);
                    break;
                case "duke234" when slot == 1:
                case "crownslayer" when slot == 2:
                    s.area = SkillArea.Aura;
                    break;
                case "duke234" when slot == 0 && me.duke234?.controlled == true:
                    s.area = SkillArea.Aura;
                    s.reach = s.radius;
                    break;
                case "chongyue" when slot == 0 || slot == 2:
                    s.area = SkillArea.Strip;
                    s.radius = HalfWidth(1.5f);
                    break;
                default:
                    s.Catalogue(guide);
                    if (me.hero == "chongyue" && slot == 1 && me.op250?.empower == true && me.op250.power > 0)
                        s.reach = (float?)skill?["empoweredRange"] ?? 8.05f;
                    break;
            }
            return s;
        }

        void Catalogue(AimShape guide)
        {
            switch(guide?.shape)
            {
                case "line":
                    area=SkillArea.Strip;
                    radius=guide.Parameters!=null || guide.width>0?guide.width*.5f:1.5f;
                    fixedLength=true;
                    break;
                case "circle":area=SkillArea.Disk;break;
                case "square":area=SkillArea.Square;break;
                case "cone":
                    area=SkillArea.Sector;fixedLength=true;
                    // All cone guides are in degrees. Even a 2° cone is valid.
                    if (parameters == null && angle <= 0) angle = 110;
                    break;
                case "dash":area=SkillArea.Dash;fixedLength=true;break;
                case "selfCircle":area=SkillArea.Aura;if(reach<=0)reach=radius;break;
                case "self":case "buff":area=SkillArea.Self;reach=0;break;
            }
        }

        internal float Padding => bodyPadding;
        internal bool NeedsTarget=>area==SkillArea.Lock || pick==SkillLock.Strike || pick==SkillLock.Whirlpool || pick==SkillLock.Flame || pick==SkillLock.Nearest;

        internal bool Contains(Vector2 offset,Vector2 end,Vector2 dir, Unit target = null)
        {
            float padding = Padding;
            if (padding > 0 && target != null)
            {
                if (target.bodySize > 0) padding = target.bodySize;
                else if (!texas && target.r172 > 0) padding = target.r172;
            }
            if (heroesOnly && target != null && target.kind != "hero") return false;
            if (endBlast > 0 && (offset-end).sqrMagnitude <= endBlast*endBlast) return true;
            if (outerAura > 0)
            {
                if (offset.sqrMagnitude > outerAura*outerAura) return false;
                if (target?.kind == "hero") return true;
            }
            const float eps=.0001f;
            float along=Vector2.Dot(offset,dir);
            switch(area)
            {
                case SkillArea.Aura:return offset.magnitude<=reach+eps;
                case SkillArea.Disk:return (offset-end).sqrMagnitude<=(radius+padding+eps)*(radius+padding+eps);
                case SkillArea.Square:
                    return Mathf.Abs(offset.x-end.x)<=radius+eps && Mathf.Abs(offset.y-end.y)<=radius+eps;
                case SkillArea.Sector:
                    float d=offset.magnitude;
                    return d<=reach+padding+eps && along+eps>=d*Mathf.Cos(angle*Mathf.Deg2Rad*.5f);
                case SkillArea.Strip:
                    return along>=-startExtra-eps && along<=end.magnitude+endExtra+eps &&
                        Mathf.Abs(offset.x*dir.y-offset.y*dir.x)<=radius+padding+eps;
                case SkillArea.Capsule:
                    return (offset-dir*Mathf.Clamp(along,0,end.magnitude)).magnitude<=radius+padding+eps;
                default:return false;
            }
        }
    }

    public sealed partial class Battlefield
    {
        static Vector2 SkillPosition(Unit u)=>new Vector2(u.x,u.z);
        bool SkillVisible(Actor a)=>a.unit.alive && seen.Contains(a.unit.id) && a.root.activeSelf;
        static bool SkillEnemy(Unit u,Unit me)=>u.team!=me.team && u.kind!="tower" && u.kind!="base" &&
            u.kind!="support1512" && !u.chess23 && !u.protectedObjective;

        // Body selection for a piercing-width shot. Use the front of the hit
        // circle, not the unit centre or pointer distance. Consult visible rows only.
        Unit InjectorContact(Unit me,SkillFootprint spec,Vector2 direction)
        {
            Unit first=null;
            float nearest=float.PositiveInfinity;
            foreach(var actor in actors.Values)
            {
                if(!SkillVisible(actor))continue;
                var u=actor.unit;
                if(u.id==me.id)continue;
                if(u.team==me.team)
                {
                    if(u.kind!="hero" || u.hp>=u.maxHp)continue;
                }
                else if(!SkillEnemy(u,me) || u.kind=="construct" || u.kind=="sentry" ||
                    u.kind=="treasure" || u.kind=="trialChest" || u.kind=="hexPoint206" || u.kind=="chess167")continue;
                var v=SkillPosition(u)-SkillPosition(me);
                float d=Vector2.Dot(v,direction),side=v.x*direction.y-v.y*direction.x;
                if(d<0||d>spec.reach||Mathf.Abs(side)>spec.radius)continue;
                float edge=Mathf.Max(0,d-Mathf.Sqrt(Mathf.Max(0,spec.radius*spec.radius-side*side)));
                if(edge<nearest || edge==nearest && string.CompareOrdinal(u.id,first?.id)<0){first=u;nearest=edge;}
            }
            return first;
        }

        // Use the same pointer and snapshot for preview and click. Link always
        // prioritises another ally, even if the cursor is over an enemy.
        Unit SkillTarget(Unit me,SkillFootprint spec,Vector2 cursor)
        {
            if(spec.pick==SkillLock.None)return null;
            if(me.hero=="swire2" && spec.pick==SkillLock.Shield)return CoinHeal(me,spec.reach,cursor,parameters:spec.parameters);
            if(spec.pick==SkillLock.Operator)
                return OperatorTargeting.Find(current,me,spec.reach,cursor.x,cursor.y,HeroesOnly,parameters:spec.parameters);
            Unit best=null;
            float score=float.PositiveInfinity;
            foreach(var a in actors.Values)
            {
                var u=a.unit;
                if(!SkillVisible(a))continue;
                bool ally=u.team==me.team;
                float range=Vector2.Distance(SkillPosition(u),SkillPosition(me));
                float d=Vector2.Distance(SkillPosition(u),cursor);
                float padding=spec.texas && u.bodySize>0?u.bodySize:spec.Padding;
                if(spec.pick!=SkillLock.Trap && range>spec.reach+padding)continue;
                switch(spec.pick)
                {
                    case SkillLock.Nearest:
                        if(!SkillEnemy(u,me) || u.VisualCompanion)continue;
                        if(best!=null && (u.kind=="hero")!=(best.kind=="hero"))
                        {
                            if(best.kind=="hero")continue;
                            score=float.PositiveInfinity;
                        }
                        d=range;
                        break;
                    case SkillLock.Heal:
                        if(!ally || u.kind=="tower" || u.kind=="base" || u.chess23)continue;
                        break;
                    case SkillLock.Link:
                        if(u==me || u.kind!="hero")continue;
                        if(!ally)d+=10000;
                        break;
                    case SkillLock.Shield:
                        if(!ally || u.kind!="hero" || d>spec.snapRadius)continue;
                        break;
                    default:
                        if(!SkillEnemy(u,me))continue;
                        if((spec.pick==SkillLock.Decay || spec.pick==SkillLock.Flame) && u.kind!="hero")continue;
                        if(spec.pick==SkillLock.Whirlpool && d>spec.snapRadius)continue;
                        if(spec.pick==SkillLock.Trap && d>spec.radius)continue;
                        break;
                }
                if(d>score)continue;
                if(d==score && best!=null && (spec.pick==SkillLock.Strike
                    ?range>=Vector2.Distance(SkillPosition(best),SkillPosition(me))
                    :string.CompareOrdinal(u.id,best.id)>=0))continue;
                best=u;score=d;
            }
            return best??(spec.pick==SkillLock.Shield || spec.pick==SkillLock.Heal || spec.pick==SkillLock.Link?me:null);
        }

        // Match the wall clearance used by Navigator.walkClear24 on both
        // 5v5 maps. Bounds avoid walking every polygon on each sweep sample.
        sealed class SkillWall
        {
            readonly Rect bounds;
            readonly Vector2[] points;
            readonly string tower;
            internal SkillWall(PathLine wall)
            {
                // The four nexus towers in the arena kept their original 2.5.4
                // plinths. The relocated ones carry their live ID in the hull.
                if(wall.id?.StartsWith("hull254-",System.StringComparison.Ordinal)==true)
                    tower=wall.id.Substring("hull254-".Length);
                else switch(wall.id)
                {
                    case "sr-wall-005":tower="towerA6";break;
                    case "sr-wall-003":tower="towerA7";break;
                    case "sr-wall-084":tower="towerE6";break;
                    case "sr-wall-086":tower="towerE7";break;
                }
                points=System.Array.ConvertAll(wall.points,p=>new Vector2(p.x,p.z));
                var lo=points[0];var hi=lo;
                foreach(var p in points){lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);}
                bounds=Rect.MinMaxRect(lo.x-.65f,lo.y-.65f,hi.x+.65f,hi.y+.65f);
            }
            bool Retired(Battlefield field)=>tower!=null && field.actors.TryGetValue(tower,out var a)
                && a.unit?.kind=="tower" && !a.unit.alive && bounds.Contains(SkillPosition(a.unit));

            internal void NearestEdge(Battlefield field,Vector2 p,ref Vector2 result,ref float best)
            {
                if(Retired(field))return;
                var a=points[points.Length-1];
                foreach(var b in points)
                {
                    var axis=b-a;
                    if(axis.sqrMagnitude>.000001f)
                    {
                        var foot=a+axis*Mathf.Clamp01(Vector2.Dot(p-a,axis)/axis.sqrMagnitude);
                        var normal=new Vector2(-axis.y,axis.x).normalized*.76f;
                        for(int side=-1;side<=1;side+=2)
                        {
                            var q=foot+side*normal;
                            float d=(p-q).sqrMagnitude;
                            if(d>=best || !field.SkillClear(q))continue;
                            best=d;result=q;
                        }
                    }
                    a=b;
                }
            }

            internal void ClosestContact(Battlefield field,Vector2 from,Vector2 p,ref Vector2 normal,ref float best)
            {
                if(!bounds.Contains(p) || Retired(field))return;
                var a=points[points.Length-1];
                foreach(var b in points)
                {
                    var edge=b-a;
                    var t=Mathf.Clamp01(Vector2.Dot(p-a,edge)/Mathf.Max(.000001f,edge.sqrMagnitude));
                    var offset=p-a-t*edge;
                    if(offset.sqrMagnitude<best)
                    {
                        best=offset.sqrMagnitude;
                        float s=Mathf.Clamp01(Vector2.Dot(from-a,edge)/Mathf.Max(.000001f,edge.sqrMagnitude));
                        normal=from-a-s*edge;
                    }
                    a=b;
                }
            }

            internal bool Blocks(Battlefield field,Vector2 p) =>
                bounds.Contains(p) && !Retired(field) && CoversPoint(p);

            // Rendering also needs the original closed joint on replay seeks,
            // before actor retirement has caught up with the requested frame.
            internal bool ClosedFootprint(Vector2 p)=>bounds.Contains(p) && CoversPoint(p);

            bool CoversPoint(Vector2 p)
            {
                var a=points[points.Length-1];
                bool inside=false;
                foreach(var b in points)
                {
                    var axis=b-a;
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,axis)/Mathf.Max(.000001f,axis.sqrMagnitude));
                    if((p-a-t*axis).sqrMagnitude<.65f*.65f)return true;
                    if((a.y>p.y)!=(b.y>p.y) && p.x<a.x+axis.x*(p.y-a.y)/axis.y)inside=!inside;
                    a=b;
                }
                return inside;
            }
        }
        readonly System.Collections.Generic.List<SkillWall> skillWalls=new System.Collections.Generic.List<SkillWall>();
        bool SkillClear(Vector2 p)
        {
            if(Mathf.Abs(p.x)>halfX-.5f || Mathf.Abs(p.y)>halfZ-.5f)return false;
            if(skillWalls.Count>0 && (Mathf.Abs(p.x)>extent-3 || Mathf.Abs(p.y)>extent-3))return false;
            foreach(var wall in skillWalls)if(wall.Blocks(this,p))return false;
            return true;
        }

        Vector2 CrossingLanding(Vector2 origin,Vector2 delta)
        {
            // Match.dash23 samples forward every .15. Mlynar can cross
            // a blocked cell and lands at the last clear sample.
            float length=delta.magnitude;
            if(length<.0001f)return Vector2.zero;
            var direction=delta/length;
            var last=Vector2.zero;
            for(float d=.15f;d<=length+.15f;d+=.15f)
            {
                var offset=direction*Mathf.Min(d,length);
                if(SkillClear(origin+offset))last=offset;
            }
            return last;
        }

        Vector2 SkillLanding(Vector2 origin,Vector2 delta,bool blink,float step=.2f)
        {
            // Texas searches backwards from her destination. Sweeps and
            // ordinary dashes stop at the first obstruction instead.
            int n=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/step-.0001f));
            for(int i=1;i<=n;i++)
            {
                var at=delta*((blink?n+1-i:i)/(float)n);
                if(SkillClear(origin+at)){if(blink)return at;}
                else if(!blink)return delta*((i-1)/(float)n);
            }
            return blink?Vector2.zero:delta;
        }
    }
}
