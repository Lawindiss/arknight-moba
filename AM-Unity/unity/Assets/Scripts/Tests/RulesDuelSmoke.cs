#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using AshRules;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AshLan
{
    public sealed partial class LanClient
    {
        // The same encounter is checked live, over TCP and after a replay seek.
        // Each tick is 50 ms. Eyja fires two ticks after the order and her
        // projectile reaches Chen three ticks later at this distance.
        const int DuelMeetTick = 235, DuelShotTick = DuelMeetTick + 2, DuelHitTick = DuelShotTick + 3;
        const int DuelKillTick = 515, DuelRespawnTick = DuelKillTick + 279;

        static void RequireDuel(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("C# 1v1: " + message);
        }

        IEnumerator VerifyRulesDuel()
        {
            // Pixel checks follow the caster across large simulated time jumps.
            // Isolate this run from the player's saved free-camera preference.
            cameraPreference = 0;
            var run = RunDuelSmoke();
            while (true)
            {
                try { if (!run.MoveNext()) break; }
                catch (Exception e) { FailSmoke(e.ToString()); yield break; }
                yield return run.Current;
            }
            Debug.Log("CSHARP_LANE_DUEL_PASS visible waves, Q, tower, core victory, TCP mode check, projectile, last hit and reward privacy");
            Debug.Log("CSHARP_DUEL_LOADOUT_PASS trade, spell selection, flash, ghost, barrier, ignite, TCP receipts and seat privacy");
            Debug.Log($"CSHARP_DUEL_PASS local seat switch, TCP host/guest, fog, projectile {DuelShotTick}, kill {DuelKillTick}, respawn {DuelRespawnTick}, return to roster");
#if UNITY_EDITOR
            EditorApplication.Exit(0);
#else
            Application.Quit(0);
#endif
        }

        IEnumerable AwaitDuel(RulesDuelSession peer, Func<bool> condition, string phase)
        {
            float end = Time.realtimeSinceStartup + 15;
            while (!condition())
            {
                RequireDuel(Time.realtimeSinceStartup < end,
                    $"{phase} timed out, local tick {rulesDuel.State?.Tick}, peer tick {peer.State?.Tick}, orders {rulesDuel.ReceivedOrders}/{peer.ReceivedOrders}");
                rulesDuel.Pump();
                peer.Pump();
                yield return null;
            }
            SyncRulesDuel();
        }

        // Only the graphical player check requests images. Batch/nographics
        // players and the Editor must not wait for an end-of-frame callback.
        IEnumerable CaptureDuel(string name)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            string[] args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-duelEvidence");
            if (flag >= 0 && flag + 1 < args.Length && !Application.isBatchMode)
            {
                string folder = System.IO.Path.GetFullPath(args[flag + 1]);
                System.IO.Directory.CreateDirectory(folder);
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder, name, frame =>
                {
                    if (name != "04-blue-aim" && name != "11-chen-e-aim" && name != "13-eyja-aim") return;
                    var target = rulesDuel.Enemy;
                    RequireDuel(previewAim && target != null, "missing aim target");
                    battlefield.CheckAimPixels(frame, rulesDuel.PlayerId, (float)target.X, (float)target.Z,
                        name == "04-blue-aim" ? 0 : name == "11-chen-e-aim" ? 1 : 2);
                });
            }
#endif
            yield break;
        }

        IEnumerable VerifyLocalLoadout()
        {
            StartRulesDuel(DuelRole.Local);
            RequireDuel(rulesDuel?.Ready == true && rulesDuel.State.Private.CanShop, "opening shop");
            ToggleDuelStore();
            yield return null;
            duelItem = "arena_1001";
            foreach (var frame in CaptureDuel("02-shop")) yield return frame;
            RequireDuel(DuelTrade() && rulesDuel.Self.Gold == 350 && !DuelTrade(), "boots and duplicate rejection");
            sellDuelItem = true;
            RequireDuel(DuelTrade() && rulesDuel.Self.Gold == 560 && rulesDuel.Loadout.Items.Length == 0, "local sale");
            duelItem = "arena_1036";
            sellDuelItem = false;
            RequireDuel(DuelTrade(), "local AD purchase");
            DuelSwitch();
            RequireDuel(!duelStore && duelItem == null && rulesDuel.Loadout.Items.Length == 0 && rulesDuel.Self.Gold == 650 &&
                !Array.Exists(rulesDuel.State.Events, e => e.Type == "equipment160"), "shop state crossed seats");
            DuelSummon(0);
            RequireDuel(duelAimedSlot == 0, "flash aiming");
            DuelSwitch();
            RequireDuel(!DuelAiming && rulesDuel.Loadout.Items[0] == "arena_1036", "flash selection crossed seats");
            double from = rulesDuel.Self.X;
            DuelSummon(0);
            DuelPoint(new Point { x = 0, z = 0 }, null);
            RequireDuel(rulesDuel.Self.X > from && rulesDuel.Loadout.SummonCooldowns[0] == 90, "local flash");
            SyncRulesDuel();
            yield return null;
            OpenDuelSetup();
        }

        // Run the same controls and presentation on the guest after respawn.
        // The host object remains the sole clock even while it has no view.
        IEnumerable VerifyGuestLoadout(RulesDuelSession host, RulesDuelSession guest)
        {
            long start = guest.State.Tick;
            rulesDuel = guest;
            try
            {
                ResetDuelView();
                SyncRulesDuel();
                ToggleDuelStore();
                duelItem = "arena_1028";
                yield return null;
                RequireDuel(DuelTrade(), "guest buy");
                foreach (var f in AwaitDuel(host, () => host.ActionSequence == 2, "buy receipt")) yield return f;
                host.Advance(1);
                foreach (var f in AwaitDuel(host, () => guest.State.Tick == start + 1, "purchase view")) yield return f;
                RequireDuel(guest.State.Private.Accepted && guest.State.Private.ActionSequence == 2 &&
                    guest.Self.MaxHp == 1170 && guest.Loadout.Items[0] == "arena_1028" &&
                    host.Loadout.Items.Length == 0 && host.State.Private.VisibleEnemyShield == null &&
                    !Array.Exists(host.State.Events, e => e.Type == "equipment160"), "guest purchase projection");
                sellDuelItem = true;
                RequireDuel(DuelTrade(), "guest sale");
                foreach (var f in AwaitDuel(host, () => host.ActionSequence == 3, "sale receipt")) yield return f;
                host.Advance(1);
                foreach (var f in AwaitDuel(host, () => guest.State.Tick == start + 2, "sale view")) yield return f;
                RequireDuel(guest.Loadout.Items.Length == 0 && guest.Self.MaxHp == 1020 &&
                    guest.Self.Gold == 530, "guest refund");
                ToggleDuelStore();
                DuelSummon(0);
                RequireDuel(host.Submit(new BattleOrder { type = "summon", i = 1 }), "host ghost");
                foreach (var f in AwaitDuel(host, () => host.ActionSequence == 4, "barrier receipt")) yield return f;
                host.Advance(1);
                foreach (var f in AwaitDuel(host, () => guest.State.Tick == start + 3, "barrier view")) yield return f;
                RequireDuel(guest.Loadout.Shield > 224 && guest.Loadout.SummonCooldowns[0] > 79 &&
                    host.Loadout.GhostTime > 5 && guest.Loadout.GhostTime == 0 &&
                    host.State.Private.VisibleEnemyShield == null && host.Enemy == null &&
                    !Array.Exists(host.State.Events, e => e.Action == "barrier"), "private cooldown and shield");
                int moves = host.ReceivedOrders;
                DuelMeet();
                RequireDuel(host.Submit(new BattleOrder { type = "moveTo", x = -3, z = -3 }), "host move");
                foreach (var f in AwaitDuel(host, () => host.ReceivedOrders > moves, "second meeting")) yield return f;
                host.Advance(240);
                foreach (var f in AwaitDuel(host, () => guest.State.Tick == start + 243, "second reveal")) yield return f;
                RequireDuel(guest.Enemy != null && guest.State.Private.VisibleEnemyShield.HasValue, "second opponent");
                double hp = host.Self.Hp;
                DuelSummon(1);
                foreach (var f in AwaitDuel(host, () => host.ActionSequence == 5, "ignite receipt")) yield return f;
                host.Advance(1);
                foreach (var f in AwaitDuel(host, () => guest.State.Tick == start + 244, "ignite view")) yield return f;
                RequireDuel(guest.State.Private.Accepted && guest.Enemy.Hp == hp - 230 &&
                    host.Self.Hp == guest.Enemy.Hp && guest.Loadout.SummonCooldowns[1] > 84, "guest ignite");
            }
            finally { rulesDuel = host; }
        }

        IEnumerator RunDuelSmoke()
        {
            float deadline = Time.realtimeSinceStartup + 60;
            while (!frontReady && loadFailure == null && Time.realtimeSinceStartup < deadline) yield return null;
            RequireDuel(frontReady, loadFailure ?? "roster timeout");
            LaunchRulesPreview();
            while (frontTransition && Time.realtimeSinceStartup < deadline) yield return null;
            RequireDuel(rulesTraining != null && localMatch == null, "training entry " + notice);
            manualDuelTicks = true;
            try
            {
                PreviewOrder("dummyAdd");
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                CheckPracticeAttacks();
#endif
                string dummy = trainingState.DummyId;
                long pausedTick = trainingState.Tick;
                OpenDuelSetup();
                yield return null;
                foreach (var frame in CaptureDuel("01-setup")) yield return frame;
                foreach (var frame in VerifyLaneObservation()) yield return frame;
                RequireDuel(rulesTraining.Snapshot().DummyId == dummy && rulesTraining.Snapshot().Tick == pausedTick &&
                    rulesDuel == null && duelSetup && lanes == null && localMatch == null,
                    "leaving lanes must preserve the paused practice session");
                foreach (var frame in VerifyLocalLoadout()) yield return frame;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                foreach (var frame in CheckTouchDuel()) yield return frame;
#endif
                BeginTestRecordings();
                StartRulesDuel(DuelRole.Local);
                var local = rulesDuel;
                RequireDuel(local?.Ready == true && local.Team == "A" && !DuelAttack() &&
                    local.State.Units.Length == 1, "initial blue fog " + notice);
                DuelMeet();
                local.Advance(DuelMeetTick);
                SyncRulesDuel();
                RequireDuel(DuelAttack(), "blue attack");
                DuelSwitch();
                RequireDuel(local.Team == "E" && DuelAttack(), "red attack");
                local.Advance(1);
                RequireDuel(local.Self.AttackPhase == "windup" && local.State.Projectiles.Length == 0, "early red shot");
                local.Advance(DuelShotTick - DuelMeetTick - 1);
                SyncRulesDuel();
                RequireDuel(local.State.Projectiles.Length == 1 && local.State.Projectiles[0].From == local.PlayerId &&
                    local.Enemy.Hp == local.Enemy.MaxHp, "red projectile");
                foreach (var frame in CaptureDuel("03-red")) yield return frame;
                yield return null;
                local.Advance(DuelHitTick - DuelShotTick);
                SyncRulesDuel();
                RequireDuel(local.State.Projectiles.Length == 0 && local.Self.Hp < local.Self.MaxHp &&
                    local.Enemy.Hp < local.Enemy.MaxHp, "both heroes took damage");
                local.Advance(DuelKillTick - DuelHitTick);
                SyncRulesDuel();
                RequireDuel(!local.Self.Alive && local.Self.Deaths == 1, $"local kill at {DuelKillTick}");
                yield return null;
                local.Advance(DuelRespawnTick - DuelKillTick - 1);
                RequireDuel(!local.Self.Alive, "early respawn");
                local.Advance(1);
                SyncRulesDuel();
                RequireDuel(local.Self.Alive && local.Self.Hp == local.Self.MaxHp &&
                    local.Enemy == null && !DuelAttack(), $"red respawn and fog at {DuelRespawnTick}");
                DuelMeet();
                local.Advance(240);
                SyncRulesDuel();
                RequireDuel(DuelAttack(), "post-respawn engagement");
                DuelSwitch();
                DuelSkill(false);
                RequireDuel(local.Self.QLearned, "learn Q");
                DuelSkill(false);
                var enemy = local.Enemy;
                RequireDuel(previewAim && enemy != null, "aim Q");
                foreach (var frame in CaptureDuel("04-blue-aim")) yield return frame;
                DuelPoint(new Point { x = (float)enemy.X, z = (float)enemy.Z }, null);
                local.Advance(3);
                SyncRulesDuel();
                RequireDuel(local.Self.QCooldown > 0, "Q on cooldown");
                ResumeRulesTraining();
                RequireDuel(rulesDuel == null && dummy != null && trainingState.DummyId == dummy &&
                    trainingState.Tick == pausedTick, "single-seat training changed while paused");
                yield return null;

                OpenDuelSetup();
                CycleDuelSpell(duelBlueSpells, 1);
                StartRulesDuel(DuelRole.Host, loopbackPort: 0);
                RequireDuel(rulesDuel != null, "host startup " + notice);
                var host = rulesDuel;
                using (var guest = new RulesDuelSession(frontRules, frontCatalog, DuelRole.Guest, "127.0.0.1",
                    redSpells: new[] { "barrier", "ignite" }, loopbackPort: host.RoomPort))
                {
                    foreach (var frame in AwaitDuel(guest, () => host.Ready && guest.Ready, "join")) yield return frame;
                    RequireDuel(host.HasAuthority && !guest.HasAuthority && guest.Self.Team == "E" &&
                        host.Enemy == null && guest.Enemy == null && guest.State.Units.Length == 1, "initial TCP views");
                    RequireDuel(host.Loadout.Summons[1] == "ghost" && guest.Loadout.Summons[0] == "barrier" &&
                        guest.Loadout.Summons[1] == "ignite", "guest-selected spells");
                    RequireDuel(guest.Submit(new BattleOrder { type = "buy", target = host.PlayerId, id = "arena_1056" }),
                        "send unlisted purchase to host");
                    foreach (var frame in AwaitDuel(guest, () => host.ActionSequence == 1, "rejection")) yield return frame;
                    guest.Advance(10);
                    RequireDuel(guest.State.Tick == 0, "guest advanced the simulation");
                    DuelMeet();
                    RequireDuel(guest.Submit(new BattleOrder { type = "moveTo", x = 3, z = 3 }), "remote move");
                    foreach (var frame in AwaitDuel(guest, () => host.ReceivedOrders == 1, "move")) yield return frame;
                    host.Advance(DuelMeetTick);
                    foreach (var frame in AwaitDuel(guest, () => guest.State.Tick == DuelMeetTick, "reveal")) yield return frame;
                    RequireDuel(!guest.State.Private.Accepted && guest.State.Private.ActionSequence == 1 &&
                        guest.Loadout.Items.Length == 0 && host.Loadout.Items.Length == 0 && !host.State.Private.CanShop &&
                        !host.Submit(new BattleOrder { type = "buy", id = "arena_1028" }), "authority trade restrictions");
                    var guestView = RulesDuelView.Convert(guest.State, "E", null);
                    var opponent = Array.Find(guestView.units, u => u.id == host.PlayerId);
                    RequireDuel(opponent != null && opponent.items == null && opponent.sumCd == null, "opponent loadout leaked");
                    RequireDuel(DuelAttack() && guest.Enemy?.Id == host.PlayerId, "host attack and visibility");
                    RequireDuel(guest.Submit(new BattleOrder { type = "attack", target = guest.Enemy.Id }), "remote attack");
                    foreach (var frame in AwaitDuel(guest, () => host.ReceivedOrders == 2, "attack")) yield return frame;
                    host.Advance(DuelShotTick - DuelMeetTick);
                    foreach (var frame in AwaitDuel(guest, () => guest.State.Tick == DuelShotTick, "projectile")) yield return frame;
                    var shot = RulesDuelView.Convert(guest.State, "E", null);
                    RequireDuel(shot.flyingProjectiles195.Length == 1 && shot.flyingProjectiles195[0].owner == guest.PlayerId,
                        "remote projectile");
                    host.Advance(DuelHitTick - DuelShotTick);
                    foreach (var frame in AwaitDuel(guest, () => guest.State.Tick == DuelHitTick, "hit")) yield return frame;
                    RequireDuel(guest.Self.Hp == host.Enemy.Hp && guest.Enemy.Hp == host.Self.Hp &&
                        guest.Self.Hp < guest.Self.MaxHp && guest.Enemy.Hp < guest.Enemy.MaxHp &&
                        Array.Exists(guest.State.Events, e => e.Type == "hit"), "remote hit projection");
                    host.Advance(DuelKillTick - DuelHitTick);
                    foreach (var frame in AwaitDuel(guest, () => guest.State.Tick == DuelKillTick, "kill")) yield return frame;
                    RequireDuel(host.Self.Kills == 1 && !guest.Self.Alive && guest.Self.Deaths == 1 &&
                        !Array.Exists(guest.State.Events, e => e.Type == "gold"), "remote death and reward privacy");
                    host.Advance(DuelRespawnTick - DuelKillTick);
                    foreach (var frame in AwaitDuel(guest, () => guest.State.Tick == DuelRespawnTick, "respawn")) yield return frame;
                    RequireDuel(guest.Self.Alive && guest.Self.Hp == guest.Self.MaxHp && guest.Enemy == null &&
                        host.Enemy == null && guest.State.Units.Length == 1, "remote respawn and fog");
                    foreach (var frame in VerifyGuestLoadout(host, guest)) yield return frame;
                }
                foreach (var frame in VerifyLaneDuel()) yield return frame;
                foreach (var frame in VerifyDuelRecordings()) yield return frame;
                CloseLocal();
                RequireDuel(rulesDuel == null && rulesTraining == null && localMatch == null && battlefield == null &&
                    !frontTransition && frontReady, "return to roster");
                yield return null;
            }
            finally
            {
                manualDuelTicks = false;
                if (rulesTraining != null) CloseLocal();
                recordDuel = false;
                duelRecordingTestRoot = null;
            }
        }
    }
}
#endif
