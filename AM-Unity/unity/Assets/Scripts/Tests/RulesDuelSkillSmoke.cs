#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // The same orders as the local service's SkillCheck. Only the normal
        // player entry points change the world. TCP publishes intermediate
        // frames while the next learning point is earned through lane XP.
        IEnumerable VerifyDuelSkills()
        {
            StartRulesDuel(DuelRole.Host, loopbackPort: 0);
            var host = rulesDuel;
            RequireDuel(host?.HasLanes == true, "skill host " + notice);
            using (var guest = new RulesDuelSession(frontRules, frontCatalog, DuelRole.Guest, "127.0.0.1",
                loopbackPort: host.RoomPort, lanes: true))
            {
                foreach (var f in AwaitDuel(guest, () => host.Ready && guest.Ready, "skill join")) yield return f;
                IEnumerable Tick(int tick)
                {
                    while (host.State.Tick < tick)
                    {
                        int step = Math.Min(240, tick - (int)host.State.Tick);
                        RequireDuel(!host.State.Ended, "match ended early");
                        host.Advance(step);
                        long expected = host.State.Tick;
                        foreach (var f in AwaitDuel(guest, () => guest.State.Tick == expected, "skill " + expected))
                            yield return f;
                    }
                }

                var approach = new BattleOrder { type = "moveTo", x = 2, z = 2 };
                DuelSkill(false, 2);
                RequireDuel(!previewAim && DuelSkills.Points == 1 && DuelSkills.Ranks[2] == 0, "early R");
                DuelSkill(false, 1);
                RequireDuel(DuelSkills.Ranks[1] == 1 && DuelSkills.Points == 0 &&
                    DuelOrder(new BattleOrder { type = "moveTo", x = -2, z = -2 }) && guest.Submit(approach), "open E");
                foreach (var f in AwaitDuel(guest, () => host.ReceivedOrders == 1, "red path")) yield return f;
                foreach (var f in Tick(235)) yield return f;
                DuelSkill(false, 1);
                RequireDuel(previewAim && duelSkillSlot == 1 && duelShapes[1].range == 12 && duelShapes[1].radius == 3.5f,
                    "E aim geometry");
                foreach (var f in CaptureDuel("11-chen-e-aim")) yield return f;
                DuelPoint(new Point { x = 2, z = 2 }, null);
                foreach (var f in Tick(236)) yield return f;
                RequireDuel(guest.Enemy?.Cast?.Slot == 1 && DuelSkills.Cooldowns[1] > 0, "E telegraph and cooldown");
                foreach (var f in Tick(246)) yield return f;
                RequireDuel(host.Enemy?.Hp == 809 && guest.Self.Hp == 809, "E hit " + guest.Self.Hp);

                foreach (var f in Tick(5070)) yield return f;
                RequireDuel(guest.Submit(approach), "red return");
                foreach (var f in AwaitDuel(guest, () => host.ReceivedOrders == 2, "return path")) yield return f;
                foreach (var f in Tick(5301)) yield return f;
                RequireDuel(host.Self.Level == 6 && host.Self.SwordStacks == 15 && DuelSkills.CanLearn[2],
                    $"R conditions level={host.Self.Level}, stacks={host.Self.SwordStacks}");
                foreach (int slot in new[] { 2, 0, 3 }) DuelSkill(false, slot, true);
                RequireDuel(DuelSkills.PassiveRank == 1 && DuelSkills.CanCast[2] &&
                    Array.TrueForAll(DuelSkills.Ranks, r => r == 1), "passive and three skill ranks");
                DuelSkill(false, 2);
                RequireDuel(previewAim && duelSkillSlot == 2 && duelShapes[2].range == 14 && duelShapes[2].radius == 4,
                    "R aim geometry");
                DuelPoint(new Point { x = 2, z = 2 }, null);
                foreach (var f in Tick(5302)) yield return f;
                RequireDuel(host.Self.SwordStacks == 0 && host.Self.Cast?.Invulnerable == true &&
                    guest.Enemy?.Cast?.Slot == 2 && guest.Enemy.Cast.Invulnerable, "missing R on guest");
                foreach (var f in Tick(5310)) yield return f;
                var redView = RulesDuelView.Convert(guest.State, "E", null);
                var seen = Array.Find(redView.units, u => u.id == host.PlayerId);
                RequireDuel(seen?.chen152?.cast?.slot == 2 && seen.skillLv == null && seen.skillCd == null &&
                    guest.Self.Hp == 1112 && guest.Enemy.Cast.Strikes == 2, "R motion or skill privacy");
                foreach (var f in CaptureDuel("12-chen-r")) yield return f;
                foreach (var f in Tick(5329)) yield return f;
                RequireDuel(guest.Self.Hp == 632 && host.Enemy?.Hp == guest.Self.Hp, "ten hits " + guest.Self.Hp);
                foreach (var s in new[] { host.State, guest.State })
                {
                    var hits = Array.FindAll(s.Events, e => e.Type == "chen152" && e.Action == "hit" &&
                        e.Slot == 2 && e.To == guest.PlayerId);
                    RequireDuel(hits.Length == 10, "R hit count " + hits.Length);
                    for (int i = 0; i < hits.Length; i++)
                        RequireDuel(hits[i].Strike == i && hits[i].Final == (i == 9), "R hit order " + i);
                }
                foreach (var f in Tick(5332)) yield return f;
                RequireDuel(host.Self.Cast == null && DuelOrder(new BattleOrder { type = "skill", i = 0 }), "release R");
                foreach (var f in Tick(5340)) yield return f;
                Debug.Log("CSHARP_CHEN_PASS TCP E=809 R=1112,632 hits=10 level=6 passive=1 ticks=5340");
            }
            OpenDuelSetup();
        }
    }
}
#endif
