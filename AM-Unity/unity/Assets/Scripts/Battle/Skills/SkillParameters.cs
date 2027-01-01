using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AshLan
{
    public partial class Unit
    {
        // Optional fields from visible snapshot rows. Old recordings omit them.
        public float bodySize, r172, bodyRadius189, radius;
        public bool boss23;
        public bool AimOverload, AimRecall, AimRecast;
        public int AimRevision;
        public float AimBeastRadius;
    }

    // Immutable rule inputs for one slot. Resolve unit conversions only when
    // loading a card. Dynamic forms, ranks and recasts are selected at aim time.
    internal sealed class SkillParameters
    {
        internal readonly JObject Hero;
        internal readonly JToken Skill;
        internal readonly JToken Mechanism;
        internal readonly float LinePadding;
        readonly float rangeOffset;
        AimShape variant;

        internal float AdjustRange(float n) => Mathf.Max(1, n + rangeOffset);

        internal static float Rank(JToken values, Unit me, int slot, float fallback)
        {
            if (!(values is JArray array) || array.Count == 0) return fallback;
            int level = me?.skillLv?.Length > slot ? me.skillLv[slot] : 1;
            return (float)array[Mathf.Clamp(level - 1, 0, array.Count - 1)];
        }

        // Reuse a guide while its values are unchanged. A cast pulse may still
        // refer to the old guide, so never mutate it in place.
        internal AimShape Variant(AimShape source, string shape, float range, float radius = 0)
        {
            if (variant == null || variant.shape != shape || variant.range != range || variant.radius != radius)
            {
                variant = source.Copy();
                variant.shape = shape;
                variant.range = range;
                variant.radius = radius;
                variant.Parameters = this;
            }
            return variant;
        }

        static JToken Kit(string id, JObject hero)
        {
            switch (id)
            {
                case "schwarz": return hero["mechanics149m"];
                case "ceobe": return hero["mechanics149w"];
                case "bagpipe": case "haruka": return hero["mechanics149y"];
                case "chen": return hero["mechanics152"];
                case "swire2": return hero["mechanics158"];
                case "amiya": case "silence2": case "mudrock": return hero["mechanics1512"];
                case "cqbw": return hero["mechanics1514"];
                case "gdglow": return hero["mechanics1516"];
                case "dusk": return hero["mechanics1517"];
                case "nearl2": case "wang": return hero["mechanics167"];
                case "surtr": return hero["mechanics170"];
                case "gladiia": return hero["mechanics171"];
                case "logos": case "wisdel": return hero["mechanics195"];
                case "viviana": return hero["mechanics196"];
                case "kaltsit": return hero["mechanics201"];
                case "skadi": return hero["mechanics210"];
                default: return null;
            }
        }

        internal SkillParameters(JObject hero, JToken skill, int slot, AimShape guide)
        {
            Hero = hero;
            LinePadding = (float?)hero["previewLineAllowance"] ?? SkillFootprint.LineAllowance;
            Skill = skill;
            rangeOffset = (float?)hero["previewRangeOffset"] ?? 0;
            string id = (string)hero["key"];
            var kit = Kit(id, hero);
            var m = slot < 3 ? kit?[slot == 0 ? "q" : slot == 1 ? "e" : "r"] : null;
            if (id == "surtr" && slot == 1) m = hero["molten171"]?["e"] ?? m;
            Mechanism = m;
            // Some legacy exports describe an animation or a prior version of
            // the spell. Use the same input as the final behavior in each case.
            float Range() => (float?)m?["range"] ?? guide.range;
            float Radius() => (float?)m?["radius"] ?? guide.radius;
            float Width() => (float?)m?["width"] ?? guide.width;
            switch (id)
            {
                case "ulpian":
                    if (slot == 0 || slot == 2)
                    {
                        if (slot == 0) guide.shape = "capsule";
                        guide.radius = guide.width * .5f + LinePadding;
                        if (guide.range <= 0) guide.range = (float?)hero["range"] ?? guide.range;
                    }
                    break;
                case "jian":
                    if (slot == 2) guide.range = (float?)skill["effectiveRange"] ?? guide.range;
                    break;
                case "exusiai":
                    if (slot != 1)
                    {
                        guide.range = (float?)skill["dash"] ?? guide.range;
                        guide.shape = "line";
                    }
                    break;
                case "logos":
                    guide.range = Range();
                    if (slot == 2) guide.angle = (float?)m?["angleDegrees"] ?? guide.angle;
                    break;
                case "surtr":
                    guide.range = AdjustRange(Range());
                    if (slot == 0) guide.angle = (float?)m?["angle"] ?? guide.angle;
                    if (slot == 1) guide.width = Width();
                    break;
                case "mon3tr":
                    if (slot < 2)
                        guide.range = (float?)hero["mechanics170"]?[slot == 0 ? "qRange" : "bodyRange"] ?? guide.range;
                    break;
                case "wang":
                    if (slot == 0) guide.radius = (float?)kit?["black"]?["contact"] ?? guide.radius;
                    if (slot == 1) guide.radius = (float?)kit?["white"]?["aura"] ?? guide.radius;
                    if (slot == 2) guide.radius = (float?)m?["half"] ?? guide.radius;
                    break;
                case "schwarz":
                    if (slot == 0) guide.range = AdjustRange(Range());
                    if (slot == 1) guide.range = (float?)m?["dash"] ?? guide.range;
                    break;
                case "ceobe":
                    if (slot == 0) guide.range = AdjustRange(Range());
                    if (slot == 2) guide.range = Mathf.Max(Range(),
                        ((float?)hero["previewMapSpan"] ?? 0) + ((float?)m?["mapPadding"] ?? 0));
                    break;
                case "bagpipe":
                    if (slot > 0) guide.range = AdjustRange(Range());
                    break;
                case "haruka":
                    guide.range = AdjustRange(Range());
                    guide.radius = Radius();
                    break;
                case "chen":
                    guide.range = AdjustRange(Range());
                    guide.width = Width();
                    if (slot == 0 && m?["angle"] != null) guide.angle = (float)m["angle"] * Mathf.Rad2Deg;
                    break;
                case "swire2":
                    guide.range = AdjustRange(Range());
                    if (slot == 2) guide.width = (float?)m?["projectileWidth"] ?? guide.width;
                    break;
                case "silence2":
                    if (slot == 1) guide.range = AdjustRange(Range());
                    if (slot > 0) guide.radius = AdjustRange(Radius());
                    break;
                case "mudrock": case "gdglow":
                    if (slot > 0) guide.radius = AdjustRange(Radius());
                    break;
                case "cqbw":
                    guide.range = AdjustRange(Range());
                    guide.radius = AdjustRange(Radius());
                    break;
                case "dusk":
                    if (slot == 1)
                    {
                        guide.range = AdjustRange((float?)m?["castRange"] ?? guide.range);
                        guide.radius = Radius();
                    }
                    break;
                case "nearl2":
                    if (slot == 0)
                    {
                        guide.range = Range();
                        if (m?["angle"] != null) guide.angle = (float)m["angle"] * Mathf.Rad2Deg;
                    }
                    if (slot == 1) guide.radius = Radius();
                    break;
                case "gladiia":
                    guide.range = Range();
                    guide.radius = Radius();
                    guide.width = Width();
                    break;
                case "viviana":
                    if (slot == 0)
                    {
                        guide.range = Radius();
                        guide.angle = (float?)m?["angle"] ?? guide.angle;
                    }
                    if (slot == 1) guide.range = (float?)m?["distance"] ?? guide.range;
                    if (slot == 2)
                    {
                        guide.range = Range();
                        guide.radius = (float?)m?["maximumRadius"] ?? guide.radius;
                    }
                    break;
                case "kaltsit":
                    if (slot != 2) guide.range = (float?)kit?["pet"]?["deployRange"] ?? guide.range;
                    break;
            }
        }
    }
}
