using Newtonsoft.Json.Linq;

namespace AshLan
{
    // Live solo cards already contain the exact kit used by the local VM.
    // Lobby and native guest cards use the renderer's precomputed differences.
    internal sealed class OperatorText
    {
        readonly JToken hero, kit, windows;

        internal OperatorText(JObject owner, JToken data, bool active)
        {
            hero = owner;
            kit = data;
            if (!active) windows = owner["textBindings"]?["windows"];
        }

        string Resolve(JToken row, string fallback, bool standard, bool unity)
        {
            if (!unity || windows == null || row == null) return fallback;
            string id = (string)(row["skillId"] ?? row["talentId"]);
            if (string.IsNullOrEmpty(id)) return fallback;
            return (string)windows[standard ? "standard" : "practice"]?[id] ?? fallback;
        }

        internal string Skill(int index, string fallback, bool standard, bool unity)
        {
            var list = kit["skills"] as JArray;
            var row = list != null && (uint)index < (uint)list.Count ? list[index] : hero["extraSkill202"];
            return Resolve(row, fallback, standard, unity);
        }

        internal string Talent(int index, string fallback, bool standard, bool unity)
        {
            if (!(hero["talents"] is JArray rows) || (uint)index >= (uint)rows.Count) return fallback;
            var row = rows[index];
            string text = Resolve(row, (string)row["desc"], standard, unity);
            return string.IsNullOrEmpty(text) ? fallback : (string)row["name"] + "　" + text;
        }

        internal JToken Rules => hero;
        internal JArray Auxiliary => hero["extraSkills"] as JArray;

        internal string AuxiliaryBody(JToken row, bool standard, bool unity) =>
            Resolve(row, (string)row?["desc"], standard, unity);
    }
}
