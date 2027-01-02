#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && ASH_BALANCE_TRAINING && !UNITY_EDITOR)
using System;
using UnityEngine;
#if UNITY_EDITOR_WIN
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
#endif

namespace AshLan
{
    // Only the build scene receives a kit. The player never loads executable
    // code or operator definitions from the writable Balance directory.
    [DisallowMultipleComponent, AddComponentMenu("")]
    public sealed class TrainingKit : MonoBehaviour
    {
        [SerializeField, HideInInspector] string program = null;
        [SerializeField, HideInInspector] string[] owners = null;
        [SerializeField, HideInInspector] string[] definitions = null;

        internal string Program => program;

        internal string Definition(string owner)
        {
            if (string.IsNullOrEmpty(owner) || owners == null || definitions == null) return null;
            int index = Array.IndexOf(owners, owner);
            return index >= 0 && index < definitions.Length ? definitions[index] : null;
        }

#if UNITY_EDITOR_WIN
        public void Install(string json)
        {
            var kit = JObject.Parse(json);
            var ids = kit["owners"] as JArray;
            var rows = kit["definitions"] as JArray;
            if (kit["program"]?.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)kit["program"]) ||
                ids == null || rows == null || ids.Count == 0 || rows.Count != ids.Count)
                throw new FormatException("Invalid training program or definition count.");

            var unique = new HashSet<string>(StringComparer.Ordinal);
            var keys = new string[ids.Count];
            var sources = new string[ids.Count];
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i].Type != JTokenType.String || rows[i].Type != JTokenType.String)
                    throw new FormatException("Invalid training kit entry at index " + i);
                string key = (string)ids[i];
                string source = (string)rows[i];
                var owner = JObject.Parse(source)["ownerId"];
                if (string.IsNullOrWhiteSpace(key) || !unique.Add(key) ||
                    owner?.Type != JTokenType.String || (string)owner != key)
                    throw new FormatException("Invalid or duplicate training operator at index " + i + " (" + key + ")");
                keys[i] = key;
                sources[i] = source;
            }

            program = (string)kit["program"];
            owners = keys;
            definitions = sources;
        }
#endif
    }
}
#endif
