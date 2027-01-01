#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.IO;
using AshRules;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        void BeginTestRecordings()
        {
            var args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-duelEvidence");
            string folder = flag >= 0 && flag + 1 < args.Length ? Path.GetFullPath(args[flag + 1]) : Application.temporaryCachePath;
            duelRecordingTestRoot = Path.Combine(folder, "recordings-" + Guid.NewGuid().ToString("N"));
            recordDuel = true;
        }

        IEnumerable SeekTestReplay(long tick)
        {
            duelPaused = true;
            SeekDuelPlayback(tick);
            int slices = 0;
            while (duelPlayback.Tick < tick)
            {
                RequireDuel(slices++ < 1500, "replay seek stalled");
                UpdateDuelPlayback();
                RequireDuel(duelPlayback != null, "seek to " + tick + " " + notice);
                yield return null;
            }
            RequireDuel(drawnDuel.Tick == tick, "wrong seek clock " + drawnDuel.Tick);
        }

        IEnumerable VerifyDuelRecordings()
        {
            RequireDuel(rulesDuel == null && localMatch == null && duelSetup, "recording handoff");
            recordDuel = false;
            OpenDuelLibrary(false);
            var files = duelFiles;
            RequireDuel(files.Length == 9, $"expected nine host/local recordings, got {files.Length}");
            int commands = 0, hosts = 0, completed = 0, duelDeaths = 0, eyja = 0;
            long ticks = 0;
            foreach (string file in files)
            {
                string raw = File.ReadAllText(file);
                RequireDuel(!raw.Contains("ticket") && !raw.Contains("127.0.0.1") && !raw.Contains("token") &&
                    !raw.Contains("\"Units\""), "recording contains network or snapshot data");
                StartDuelPlayback(file);
                RequireDuel(duelPlayback != null && !duelLibrary && drawnDuel.Tick == 0 &&
                    drawnDuel.Units.Length == 1 && drawnDuel.Private.Player == "local", "blue opening " + notice);
                string remote = duelPlayback.View("E").Private.Player;
                bool hosted = remote.StartsWith("guest", StringComparison.Ordinal);
                if (hosted) hosts++;
                commands += duelPlayback.Commands;
                ticks += duelPlayback.Duration;
                if (drawnDuel.Lane == null)
                {
                    foreach (var f in SeekTestReplay(DuelKillTick)) yield return f;
                    RequireDuel(duelPlayback.View("A").Units[0].Kills == 1, "missing lethal attack");
                    duelPerspective = "E";
                    SyncDuelPlayback(true);
                    RequireDuel(Array.Exists(drawnDuel.Units, u => u.Id == remote && !u.Alive), "missing red death");
                    foreach (var f in SeekTestReplay(DuelRespawnTick)) yield return f;
                    RequireDuel(drawnDuel.Units.Length == 1 && drawnDuel.Units[0].Alive, "red respawn and vision");
                    foreach (var f in SeekTestReplay(DuelShotTick)) yield return f;
                    RequireDuel(drawnDuel.Projectiles.Length == 1, "rewind lost a projectile");
                    if (hosted) foreach (var f in CaptureDuel("07-replay-red")) yield return f;
                    duelDeaths++;
                }
                else if (hosted && duelPlayback.Duration == 6754)
                {
                    duelPerspective = "E";
                    SyncDuelPlayback(true);
                    foreach (var f in SeekTestReplay(6553)) yield return f;
                    RequireDuel(drawnDuel.Companions?.Length == 1 && drawnDuel.Companions[0].Slot == 1 &&
                        Array.Exists(drawnDuel.Units, u => u.Id == remote && u.Eyja?.RRemaining > 9),
                        "red R missing during playback");
                    // Playback includes inputs stamped at the selected tick.
                    // At 6551 both stars exist. R is submitted at 6552.
                    foreach (var f in SeekTestReplay(6551)) yield return f;
                    RequireDuel(drawnDuel.Companions?.Length == 2 && duelPlayback.View("A").Companions == null,
                        "lost star or revealed owner after rewind");
                    foreach (var f in SeekTestReplay(6552)) yield return f;
                    RequireDuel(drawnDuel.Companions?.Length == 1 && drawnDuel.Companions[0].Slot == 1 &&
                        Array.Exists(drawnDuel.Units, u => u.Id == remote && u.Eyja?.RRemaining == 10),
                        "R input missed on its exact tick");
                    eyja++;
                }
                else if (hosted && duelPlayback.Duration == 265)
                {
                    foreach (var f in SeekTestReplay(201)) yield return f;
                    RequireDuel(drawnDuel.Companions?.Length == 1 && drawnDuel.Companions[0].Owner == null &&
                        drawnDuel.Units.Length == 1, "summoner leaked during playback");
                    eyja++;
                }
                else if (hosted && duelPlayback.Duration == 363)
                {
                    foreach (var f in SeekTestReplay(279)) yield return f;
                    RequireDuel(duelPlayback.View("E").Companions?.Length == 1, "missing E before tower death");
                    eyja++;
                }
                foreach (var f in SeekTestReplay(duelPlayback.Duration)) yield return f;
                RequireDuel(duelPlayback.Verified && duelPaused && localMatch == null, "event/terminal verification");
                if (drawnDuel.Ended)
                {
                    RequireDuel(drawnDuel.Lane.Winner == "A" && drawnDuel.Units[0].Cs > 0, "replayed lane result");
                    completed++;
                    foreach (var f in CaptureDuel("08-replay-finish")) yield return f;
                }
                OpenDuelLibrary(false);
            }
            RequireDuel(hosts == 6 && completed == 1 && duelDeaths == 2 && eyja == 3 && commands > 50,
                "insufficient replay coverage");
            Debug.Log($"CSHARP_REPLAY_PASS games={files.Length} hosts={hosts} finish={completed} ticks={ticks} commands={commands}");
            CloseDuelPlayback();

            string[] args = Environment.GetCommandLineArgs();
            int import = Array.IndexOf(args, "-duelImport");
            if (import < 0) yield break;
            RequireDuel(import + 1 < args.Length && File.Exists(args[import+1]), "missing C# server recording");
            string external = Path.GetFullPath(args[import+1]);
            if (Path.GetFileName(external) == "prts-duel.json")
            {
                OpenDuelLibrary();
                RequireDuel(duelFiles.Length == files.Length + 1 && duelFiles[0] == duelSample &&
                    string.Equals(duelSample, external, StringComparison.OrdinalIgnoreCase), "bundled sample missing");
                foreach (var f in CaptureDuel("09-import-library")) yield return f;
                external = duelFiles[0];
            }
            StartDuelPlayback(external);
            RequireDuel(duelPlayback != null && drawnDuel.Lane != null && drawnDuel.Units.Length == 1 &&
                drawnDuel.Private.Player == "local" && duelPlayback.Duration > 100, "import opening " + notice);
            long end = duelPlayback.Duration;
            foreach (var f in SeekTestReplay(end - 80)) yield return f;
            RequireDuel(!drawnDuel.Ended && drawnDuel.Units[0].Cs > 0, "import lane progress");
            foreach (var f in CaptureDuel("09-import-blue")) yield return f;
            duelPerspective = "E";
            SyncDuelPlayback(true);
            foreach (var f in SeekTestReplay(end)) yield return f;
            RequireDuel(duelPlayback.Verified && duelPaused && drawnDuel.Ended && drawnDuel.Lane.Winner == "A" &&
                Array.Exists(drawnDuel.Lane.Units, u => u.Id == "baseE" && !u.Alive && u.Hp == 0) &&
                Array.Exists(drawnDuel.Events, e => e.Type == "end" && e.Tick == end), "import result");
            foreach (var f in CaptureDuel("10-import-finish")) yield return f;
            Debug.Log($"CSHARP_IMPORT_PASS winner=A ticks={end} commands={duelPlayback.Commands}");
            CloseDuelPlayback();
        }
    }
}
#endif
