#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && ASH_BALANCE_TRAINING && !UNITY_EDITOR)
using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
#if UNITY_EDITOR_WIN
using UnityEditor;
#endif
using UnityEngine;

namespace AshLan
{
    // The opt-in Windows editor and the dedicated training player use distinct local folders.
    // No listener, network order, external script or Resources write.
    internal sealed class TrainingBalance : IDisposable
    {
        const string Version = "2022.3.62f3c1";
        const int CommandLimit = 131072;
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);
#if UNITY_EDITOR_WIN
        const string Setting = "AshLan.TrainingBalance.Enabled";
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
#else
        // A new player process gets its own mailbox. Multiple instances cannot consume the same request.
        static readonly string Instance = Guid.NewGuid().ToString("N");
        internal static string Folder => Path.Combine(Application.persistentDataPath, "AshBalance", "Client-" + Instance);
        internal static bool Enabled { get; private set; } = true;
        internal static void Disable() => Enabled = false;
        internal static void Retry() => Enabled = true;
#endif

        [Serializable]
        sealed class Command
        {
            public string json;
        }

        internal EmbeddedMatch Match { get; }
        readonly Func<string, string, string> call;
        readonly string statePath, commandPath;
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
            Directory.CreateDirectory(Folder);
            statePath = Path.Combine(Folder, "Session.json");
            commandPath = Path.Combine(Folder, "Command.json");
#if UNITY_EDITOR_WIN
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
#else
            var kit = UnityEngine.Object.FindObjectOfType<TrainingKit>();
            var script = kit != null ? kit.Program : null;
            var definition = kit != null ? kit.Definition(owner) : null;
            if (string.IsNullOrEmpty(script) || string.IsNullOrEmpty(definition))
                throw new InvalidOperationException("缺少当前干员的内置训练配置，请重新构建训练版。");
#endif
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
                    // The next local snapshot carries the new AimRevision.
                    // Do not patch lobby cards or cache an incomplete view here.
                    nextHeartbeat = 0;
                }
            }
            if (now < nextHeartbeat) return;
            nextHeartbeat = now + 1;
            // Sample the current operator between commands on the same VM queue.
            Publish(receipt ?? call("ashBalanceRead", "{}"));
            receipt = null;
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
            if (localMatch == null || !options.training || options.trial ||
                options.dukeTrial || options.draft || options.hexMode || options.scrim?.Length > 0 ||
                room != null || nativeRoom != null || connected || playingReplay != null ||
                rulesTraining != null || localView == null || !string.IsNullOrEmpty(localView.winner))
            {
                if (trainingBalance != null) StopTrainingBalance();
                return;
            }
#if !UNITY_EDITOR
            bool page = Input.GetKeyDown(KeyCode.F9);
            if (page) TrainingBalance.Retry();
#endif
            if (!TrainingBalance.Enabled || (trainingBalance != null && trainingBalance.Match != localMatch))
                StopTrainingBalance();
            if (!TrainingBalance.Enabled) return;
            try
            {
                trainingBalance ??= localMatch.OpenTrainingBalance(options.hero);
                trainingBalance.Poll();
#if !UNITY_EDITOR
                if (page) OpenTrainingPage(!Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift));
#endif
            }
            catch (Exception error)
            {
                StopTrainingBalance();
                TrainingBalance.Disable();
#if !UNITY_EDITOR
                TrainingNotice("联调暂不可用，请检查目录权限与版本。按 F9 重试。");
#endif
                Debug.LogWarning("Ash Balance 已停用，请检查目录及游戏版本后重新启用。" + error.Message);
            }
        }
    }
}
#endif
