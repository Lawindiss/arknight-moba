using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using AshRules;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        const string DuelSaved = "已保存到 C# 训练录像";
        bool recordDuel, duelLibrary, duelPaused;
        string duelDigest, duelPerspective, duelSample;
#if UNITY_ANDROID && !UNITY_EDITOR
        TextAsset embeddedDuelSample;
#endif
        string[] duelFiles = Array.Empty<string>();
        Vector2 duelScroll;
        DuelPlayback duelPlayback;
        int duelSpeed;
        long duelTarget;
        string DuelRecordingDirectory
        {
            get
            {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
                if (duelRecordingTestRoot != null) return duelRecordingTestRoot;
#endif
                return Path.Combine(Application.persistentDataPath, "duel-recordings");
            }
        }
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        string duelRecordingTestRoot;
#endif
        string DuelConfigDigest()
        {
            if (duelDigest != null) return duelDigest;
            using var sha = SHA256.Create();
            var bytes = Resources.Load<TextAsset>("Match/Config").bytes;
            return duelDigest = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        string FinishDuelRecording()
        {
            if (rulesDuel?.CanSave != true) return "";
            try
            {
                string json = rulesDuel.SaveInputs(Application.version, DuelConfigDigest());
                string mode = rulesDuel.HasLanes ? "推塔" : "对练";
                var name = $"{DateTime.Now:yyyyMMdd-HHmmss}-{mode}-{Guid.NewGuid():N}.json";
                var dir = DuelRecordingDirectory;
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, name);
                using (var output = new FileStream(file + ".tmp", FileMode.CreateNew, FileAccess.Write))
                using (var writer = new StreamWriter(output, new UTF8Encoding(false))) writer.Write(json);
                File.Move(file + ".tmp", file);
                return DuelSaved;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Duel recording: " + error.GetType().Name);
                return error is InvalidDataException ? error.Message : "录像保存失败，请检查可用空间";
            }
        }

        void CloseDuelPlayback()
        {
            duelPlayback?.Dispose();
            duelPlayback = null;
            duelLibrary = false;
            duelSample = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            embeddedDuelSample = null;
#endif
            duelFiles = Array.Empty<string>();
        }

        void OpenDuelLibrary(bool includeSample = true)
        {
            CloseDuelPlayback();
            duelLibrary = true;
            duelSetup = true;
            duelScroll = Vector2.zero;
            media.Reset();
            notice = "";
            try
            {
                string root = DuelRecordingDirectory;
                if (Directory.Exists(root))
                    duelFiles = Directory.GetFiles(root, "*.json").OrderByDescending(Path.GetFileName).ToArray();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                // A verified Windows package can include a built-in recording.
                // Keep it read-only, outside the player's personal recordings.
                string sample = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings", "prts-duel.json"));
                if (includeSample && File.Exists(sample))
                {
                    duelSample = sample;
                }
#elif UNITY_ANDROID && !UNITY_EDITOR
                // A combined build embeds the identical verified Windows sample
                // after the browser match. A local file always has a full path.
                if (includeSample) embeddedDuelSample = Resources.Load<TextAsset>("VerifiedDuel");
                if (embeddedDuelSample != null) duelSample = "prts-duel.json";
#endif
                if (duelSample != null) duelFiles = new[] { duelSample }.Concat(duelFiles).ToArray();
            }
            catch (Exception) { notice = "无法读取训练录像目录"; }
        }

        void StartDuelPlayback(string path)
        {
            try
            {
                string text;
#if UNITY_ANDROID && !UNITY_EDITOR
                if (path == duelSample && embeddedDuelSample != null) text = embeddedDuelSample.text;
                else
#endif
                {
                    if (new FileInfo(path).Length > DuelRecording.MaxBytes) throw new InvalidDataException("录像过大");
                    text = File.ReadAllText(path);
                }
                duelPlayback = DuelRecording.Open(frontRules, text, Application.version, DuelConfigDigest());
                duelLibrary = false;
                duelPaused = false;
                duelPerspective = "A";
                duelSpeed = 1;
                duelTarget = 0;
                ResetDuelView();
                SyncDuelPlayback(true);
            }
            catch (Exception error) { DuelPlaybackError(error); }
        }

        void DuelPlaybackError(Exception error)
        {
            OpenDuelLibrary();
            notice = error is InvalidDataException ? error.Message : "录像内容无效或无法读取";
        }

        void SyncDuelPlayback(bool reset)
        {
            var state = duelPlayback.View(duelPerspective);
            string id = state.Private.Player;
            var view = RulesDuelView.Convert(state, duelPerspective, reset ? null : drawnDuel);
            if (reset) battlefield.ResetPresentation();
            battlefield.Sync(view, duelPerspective, id);
            if (reset)
            {
                battlefield.SetCameraLock(true);
                battlefield.RecenterCamera();
                if (!duelPaused) media.Prime(view, id);
            }
            else if (!duelPaused) media.Play(view, id);
            drawnDuel = state;
            if (duelPlayback.Verified) duelPaused = true;
            if (duelPaused) media.Reset();
        }

        void SeekDuelPlayback(long destination)
        {
            duelTarget = Math.Min(duelPlayback.Duration, Math.Max(0, destination));
            if (duelTarget < duelPlayback.Tick) duelPlayback.Rewind();
            media.Reset();
            rulesClock = new FixedStepClock();
            previousClockTime = ClockTime();
            if (duelTarget == duelPlayback.Tick) SyncDuelPlayback(true);
        }

        void ShowDuelMoment(long tick)
        {
            duelPaused = false;
            SeekDuelPlayback(Math.Max(0, tick - 100));
        }

        static string DuelTime(long tick)
        {
            long seconds = tick / 20;
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        void UpdateDuelPlayback()
        {
            try
            {
                long now = ClockTime();
                var elapsed = TimeSpan.FromTicks(Math.Max(0, now - previousClockTime));
                previousClockTime = now;
                if (duelTarget > duelPlayback.Tick)
                {
                    // Rewinding rebuilds the authority from tick zero. Bound the
                    // work per render and never play the skipped combat audio.
                    double until = Time.realtimeSinceStartupAsDouble + .006;
                    do { duelPlayback.Advance((int)Math.Min(24L, duelTarget - duelPlayback.Tick)); }
                    while (duelTarget > duelPlayback.Tick && Time.realtimeSinceStartupAsDouble < until);
                    if (duelTarget == duelPlayback.Tick) SyncDuelPlayback(true);
                    return;
                }
                if (duelPaused) return;
                int steps = rulesClock.Advance(elapsed, 24);
                if (steps <= 0) return;
                duelPlayback.Advance(steps * duelSpeed);
                duelTarget = duelPlayback.Tick;
                SyncDuelPlayback(false);
            }
            catch (Exception error) { DuelPlaybackError(error); }
        }

        void DrawDuelLibrary(float width, float height)
        {
            DeployFill(new Rect(0, 0, width, height), BattlePaper);
            float w = Mathf.Min(width - 24, 620), x = (width - w) / 2;
            BattleLabel(new Rect(x, 12, w - 92, 30), "C# 训练录像   /   机关直道", battleText, BattleWhite);
            if (BattleButton(new Rect(x + w - 85, 12, 85, 30), "返回"))
            { CloseDuelPlayback(); notice = ""; return; }
            string note = duelFiles.Length == 0 ? "暂无录像。先开启录制，离开本机或房主对局后自动保存。" :
                "使用当前版本和配置重新执行双方指令，可切换队伍视野。";
            BattleLabel(new Rect(x, 51, w, 26), string.IsNullOrEmpty(notice) ? note : notice,
                battleKey, string.IsNullOrEmpty(notice) ? BattleDim : BattleRed);
            string chosen = null;
            var rect = new Rect(x, 86, w, Mathf.Max(1, height - 96));
            duelScroll = GUI.BeginScrollView(rect, duelScroll, new Rect(0, 0, w - 22, duelFiles.Length * 43));
            int first = Mathf.Max(0, (int)duelScroll.y / 43);
            int end = Math.Min(duelFiles.Length, first + Mathf.CeilToInt(rect.height / 43) + 1);
            for (int i = first; i < end; i++)
            {
                string stem = Path.GetFileNameWithoutExtension(duelFiles[i]);
                string label = duelFiles[i] == duelSample ? "示例录像    网页与 Windows 同房    /    兵线推塔" :
                    stem.Length > 18 && DateTime.TryParseExact(stem.Substring(0, 15), "yyyyMMdd-HHmmss",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date)
                    ? $"{date:yyyy-MM-dd   HH:mm:ss}      {stem.Substring(16, 2)}      播放"
                    : "读取录像  " + (i + 1);
                if (BattleButton(new Rect(0, i * 43, w - 22, 37), label)) chosen = duelFiles[i];
            }
            GUI.EndScrollView();
            if (chosen != null) StartDuelPlayback(chosen);
        }

        void DrawDuelPlayback(float width, float height)
        {
            var replay = duelPlayback;
            bool seeking = duelTarget > replay.Tick;
            bool blue = duelPerspective == "A";
            var me = Array.Find(drawnDuel.Units, u => u.Id == drawnDuel.Private.Player);
            DeployFill(new Rect(0, 0, width, 84), BattlePaper);
            float dx = (width - 12) / 6;
            Rect Control(int i) => new Rect(6 + i * dx, 5, dx - 4, 28);
            if (BattleButton(Control(5), "录像库")) { OpenDuelLibrary(); return; }
            if (BattleButton(Control(0), replay.Verified ? "重播" : duelPaused ? "继续" : "暂停"))
            {
                duelPaused = !duelPaused;
                if (replay.Verified) SeekDuelPlayback(0);
                else if (!seeking) SyncDuelPlayback(true);
            }
            if (BattleButton(Control(1), "−10 秒")) SeekDuelPlayback(duelTarget - 200);
            if (BattleButton(Control(2), "+10 秒")) SeekDuelPlayback(duelTarget + 200);
            if (BattleButton(Control(3), duelSpeed + "×")) duelSpeed = duelSpeed == 4 ? 1 : duelSpeed * 2;
            if (BattleButton(Control(4), blue ? "视野 · 蓝方" : "视野 · 红方"))
            {
                duelPerspective = blue ? "E" : "A";
                if (!seeking) SyncDuelPlayback(true);
            }
            string verdict = drawnDuel.Lane?.Winner;
            string status = seeking ? "正在定位" : replay.Verified ?
                (verdict == "A" ? "蓝方胜 · " : verdict == "E" ? "红方胜 · " : "") + "结果已核对"
                : $"HP {me.Hp:0} / {me.MaxHp:0}    击杀 {me.Kills}    阵亡 {me.Deaths}";
            float edge = width - 6;
            void Moment(string caption, long tick)
            {
                if (tick <= 0 || edge < 430) return;
                edge -= 85;
                if (BattleButton(new Rect(edge, 35, 81, 21), caption + "  " + DuelTime(tick)))
                    ShowDuelMoment(tick);
            }
            Moment("尾声", replay.Duration);
            Moment("拆塔", replay.FirstTower);
            Moment("阵亡", replay.FirstDefeat);
            BattleLabel(new Rect(8, 34, edge - 14, 24),
                $"C# 回放   {DuelTime(replay.Tick)} / {DuelTime(replay.Duration)}    {status}", battleKey, BattleWhite);
            float target = GUI.HorizontalSlider(new Rect(10, 61, width - 20, 18), duelTarget, 0, replay.Duration);
            if (Mathf.Abs(target - duelTarget) > .5f) SeekDuelPlayback(Mathf.RoundToInt(target));
            var area = new Rect(0, 84, width, Mathf.Max(1, height - 84));
            TrainingViewport(area);
            battlefield.Overlay(area, drawnDuel.Private.Player == "local" ? "A" : "E", drawnDuel.Private.Player,
                null, false, (_, __) => { }, null, groundOnly: true, minimap: DuelMini(area));
        }
    }
}
