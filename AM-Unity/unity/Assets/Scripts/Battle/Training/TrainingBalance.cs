#if UNITY_EDITOR_WIN
using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace AshLan
{
    // Only the explicitly enabled Windows editor reads this project-local mailbox.
    // No listeners, scene objects, player prefs, Resources writes or network orders.
    internal sealed class TrainingBalance : IDisposable
    {
        const string Setting = "AshLan.TrainingBalance.Enabled";
        const string Version = "2022.3.62f3c1";
        const int CommandLimit = 131072;
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "AshBalance"));
        internal static bool Enabled { get; private set; } = SessionState.GetBool(Setting, false);

        [MenuItem("LAN/Ash Balance/启用联调并复制连接目录")]
        static void Enable()
        {
            if (Application.unityVersion != Version)
            {
                Debug.LogWarning("Ash Balance 仅支持 Unity " + Version);
                return;
            }
            Directory.CreateDirectory(Folder);
            EditorGUIUtility.systemCopyBuffer = Folder;
            SessionState.SetBool(Setting, Enabled = true);
            Debug.Log("Ash Balance 已启用。进入单机自由训练后，在浏览器选择已复制的目录 " + Folder);
        }

        [MenuItem("LAN/Ash Balance/停用并恢复本局默认值")]
        internal static void Disable() => SessionState.SetBool(Setting, Enabled = false);

        [Serializable]
        sealed class Command
        {
            public string json;
        }

        [Serializable]
        sealed class Receipt
        {
            public ContentEntry view = null;
            public string error = "";
        }

        internal EmbeddedMatch Match { get; }
        readonly Func<string, string, string> call;
        readonly string statePath, commandPath;
        readonly ContentEntry hero;
        readonly string[] descriptions;
        readonly AimShape[] aim;
        string receipt, previous;
        double nextPoll, nextHeartbeat;
        bool disposed;

        internal TrainingBalance(EmbeddedMatch match, string owner, Func<string, string, string> invoke)
        {
            if (!Enabled || Application.unityVersion != Version ||
                string.IsNullOrEmpty(owner) || !Regex.IsMatch(owner, @"^[A-Za-z0-9]+$"))
                throw new InvalidOperationException("当前环境不支持训练联调。");
            Match = match;
            call = invoke;
            hero = Array.Find(match.Catalog.heroes, h => h.id == owner);
            descriptions = hero?.skillDescriptions;
            aim = hero?.aim;
            Directory.CreateDirectory(Folder);
            statePath = Path.Combine(Folder, "Session.json");
            commandPath = Path.Combine(Folder, "Command.json");
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            var kit = Path.Combine(root, "game", "skills");
            var tool = Path.Combine(root, "tools", "ash-balance");
            string Read(string dir, string name) => File.ReadAllText(Path.Combine(dir, name), Utf8);
            // Only trusted scripts at fixed source paths are installed in the VM.
            // The native bridge parses named-entry arguments as JSON, including the definition.
            var script = "(function(){\n" + Read(tool, "model.js") +
                "\nconst compileOperator = AshBalanceModel.compiler(function(module, require, structuredClone) {\n" +
                Read(kit, "Catalog.cjs") + "\n});\n" + Read(tool, "bridge.js") + "\n})();";
            var definition = Read(Path.Combine(kit, "operators"), owner + ".json");
            var session = Guid.NewGuid().ToString("N");
            call(null, script);
            var existing = new FileInfo(commandPath);
            if (existing.Exists && existing.Length <= CommandLimit)
                previous = File.ReadAllText(commandPath, Utf8);
            receipt = call("ashBalanceOpen", "{\"session\":\"" + session + "\",\"definition\":" + definition + "}");
        }

        // Call runs synchronously on the VM owner's FIFO. Never edit between
        // the internals of a single tick or touch the combat VM from a file watcher.
        internal void Poll()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (disposed || now < nextPoll) return;
            nextPoll = now + 0.25;
            var command = new FileInfo(commandPath);
            if (command.Exists && command.Length > 0 && command.Length <= CommandLimit)
            {
                string json = File.ReadAllText(commandPath, Utf8);
                if (json != previous && Utf8.GetByteCount(json) <= CommandLimit)
                {
                    previous = json;
                    var payload = JsonUtility.ToJson(new Command { json = json });
                    receipt = call("ashBalanceReceive", payload);
                    var result = JsonUtility.FromJson<Receipt>(receipt);
                    if (hero != null && result.view?.id == hero.id && string.IsNullOrEmpty(result.error))
                    {
                        hero.skillDescriptions = result.view.skillDescriptions;
                        hero.aim = result.view.aim;
                    }
                    nextHeartbeat = 0;
                }
            }
            if (now < nextHeartbeat) return;
            nextHeartbeat = now + 1;
            Publish(receipt);
        }

        void Publish(string value)
        {
            var time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
            string temp = statePath + ".tmp";
            File.WriteAllText(temp, "{\"time\":" + time + ",\"state\":" + value + "}", Utf8);
            if (File.Exists(statePath)) File.Replace(temp, statePath, null);
            else File.Move(temp, statePath);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (hero != null)
            {
                hero.skillDescriptions = descriptions;
                hero.aim = aim;
            }
            try { call("ashBalanceClose", "{}"); }
            catch (Exception error) { Debug.LogWarning("Ash Balance 结束联调时未能还原配置。" + error.Message); }
            try { Publish("null"); }
            catch (IOException error) { Debug.LogWarning(error.Message); }
            catch (UnauthorizedAccessException error) { Debug.LogWarning(error.Message); }
        }
    }

    public sealed partial class LanClient
    {
        TrainingBalance trainingBalance;
        void StopTrainingBalance()
        {
            trainingBalance?.Dispose();
            trainingBalance = null;
        }

        void PollTrainingBalance()
        {
            if (!TrainingBalance.Enabled || localMatch == null || !options.training || options.trial ||
                options.dukeTrial || options.draft || options.hexMode || options.scrim?.Length > 0 ||
                room != null || nativeRoom != null || connected || playingReplay != null ||
                rulesTraining != null || localView == null || !string.IsNullOrEmpty(localView.winner))
            {
                if (trainingBalance != null) StopTrainingBalance();
                return;
            }
            if (trainingBalance != null && trainingBalance.Match != localMatch) StopTrainingBalance();
            try
            {
                trainingBalance ??= localMatch.OpenTrainingBalance(options.hero);
                trainingBalance.Poll();
            }
            catch (Exception error)
            {
                StopTrainingBalance();
                TrainingBalance.Disable();
                Debug.LogWarning("Ash Balance 已停用，请检查目录及游戏版本后重新启用。" + error.Message);
            }
        }
    }
}
#endif
