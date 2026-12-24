using System;

namespace AshRules
{
    // Only expose items exercised by the command-driven differential. The same
    // list gates the Unity menu, TCP host and HTTP room.
    public static class DuelPractice
    {
        static readonly string[] Items = {
            "arena_1001", "arena_1004", "arena_1006", "arena_1018", "arena_1027", "arena_1028", "arena_1029",
            "arena_1031", "arena_1033", "arena_1036", "arena_1042", "arena_1052", "arena_2022", "arena_3067",
            "arena_1011", "arena_1026", "arena_1037", "arena_1038", "arena_1053", "arena_1055", "arena_1057",
            "arena_1058", "arena_1086", "arena_2019", "arena_2020", "arena_2021", "arena_3006", "arena_3020",
            "arena_3024", "arena_3035", "arena_3036", "arena_3044", "arena_3051", "arena_3066", "arena_3086",
            "arena_3108", "arena_3111", "arena_3113", "arena_3114", "arena_3133", "arena_3134", "arena_3135",
            "arena_3158", "arena_3801", "arena_4630", "arena_4642", "arena_6690"
        };
        static readonly string[] Spells = { "flash", "heal", "ghost", "barrier", "ignite", "exhaust" };

        // Each menu sorts a private copy. No consumer can change what a
        // different seat or the server will accept.
        public static string[] CopyItems() => (string[])Items.Clone();

        public static string NextSpell(string current, string other)
        {
            int index = Array.IndexOf(Spells, current);
            do { index = (index + 1) % Spells.Length; } while (Spells[index] == other);
            return Spells[index];
        }

        public static bool Item(string id) => Array.IndexOf(Items, id) >= 0;
        public static bool Pair(string[] pair) => pair != null && pair.Length == 2 && pair[0] != pair[1] &&
            Array.IndexOf(Spells, pair[0]) >= 0 && Array.IndexOf(Spells, pair[1]) >= 0;
    }
}
