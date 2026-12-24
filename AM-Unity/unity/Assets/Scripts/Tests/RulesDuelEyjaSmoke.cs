#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using AshRules;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Match the public service's input sequence, with a real TCP guest.
        // This test controls the red UI while only the blue host advances time.
        IEnumerable VerifyEyjaSkills()
        {
            StartRulesDuel(DuelRole.Host, loopbackPort: 0);
            var host = rulesDuel;
            RequireDuel(host?.HasLanes == true, "Eyja host " + notice);
            using (var guest = new RulesDuelSession(frontRules, frontCatalog, DuelRole.Guest, "127.0.0.1",
                loopbackPort: host.RoomPort, lanes: true))
            {
                foreach (var f in AwaitDuel(guest, () => host.Ready && guest.Ready, "Eyja join")) yield return f;
                rulesDuel = guest;
                try
                {
                    ResetDuelView();
                    SyncRulesDuel();
                    IEnumerable To(int tick, int orders)
                    {
                        foreach (var f in AwaitDuel(host, () => host.ReceivedOrders == orders, "Eyja orders " + orders))
                            yield return f;
                        while (host.State.Tick < tick)
                        {
                            RequireDuel(!host.State.Ended, "premature victory");
                            host.Advance(Math.Min(240, tick - (int)host.State.Tick));
                            foreach (var f in AwaitDuel(host, () => guest.State.Tick == host.State.Tick, "Eyja " + tick))
                                yield return f;
                        }
                    }
                    void Deploy(float at)
                    {
                        DuelSkill(false, 1);
                        RequireDuel(previewAim && duelSkillSlot == 1, "missing star placement");
                        DuelPoint(new Point { x = at, z = at }, null);
                    }
                    RequireDuel(duelHero.id == "eyja" && DuelSkills.Points == 1 &&
                        Mathf.Abs(duelShapes[1].range - 19.8f) < .001f && duelShapes[1].radius == 5.4f,
                        "wrong guest hotbar");
                    DuelSkill(false, 1);
                    RequireDuel(DuelOrder(new BattleOrder { type = "buy", id = "arena_1052" }) &&
                        host.Submit(new BattleOrder { type = "moveTo", x = -2, z = -2 }) &&
                        DuelOrder(new BattleOrder { type = "moveTo", x = 2, z = 2 }), "opening");
                    foreach (var f in To(235, 3)) yield return f;
                    DuelSkill(false, 1);
                    RequireDuel(previewAim && guest.Enemy?.Alive == true && DuelSkills.Ranks[1] == 1,
                        "cannot place star");
                    foreach (var f in CaptureDuel("13-eyja-aim")) yield return f;
                    DuelPoint(new Point { x = -2, z = -2 }, null);
                    foreach (var f in To(236, 4)) yield return f;
                    var visible = RulesDuelView.Convert(host.State, "A", null);
                    var enemy = Array.Find(visible.units, u => u.id == guest.PlayerId);
                    var star = Array.Find(visible.units, u => u.eyjaSummon149f);
                    RequireDuel(host.Self.Hp == 973 && guest.Enemy?.Hp == 973 && star?.hp == 504 &&
                        star.role == "costStar" && star.eyjaSlot159F == 1 && star.owner == guest.PlayerId &&
                        enemy != null && enemy.skillLv == null && enemy.skillCd == null && guest.State.Private.Accepted &&
                        DuelSkills.Cooldowns[1] > 0, "E damage, star, receipt or private ranks");
                    foreach (var f in To(260, 4)) yield return f;
                    RequireDuel(host.Self.Hp == 922 && guest.Enemy?.Hp == 922, "star projectile hit");
                    foreach (var f in CaptureDuel("14-eyja-star")) yield return f;
                    foreach (var f in To(376, 4)) yield return f;
                    RequireDuel(guest.State.Companions == null && host.State.Companions == null, "expired star");
                    foreach (var f in To(550, 4)) yield return f;
                    Deploy(-2);
                    foreach (var f in To(900, 5)) yield return f;
                    Deploy(-2);
                    foreach (var f in To(1010, 6)) yield return f;
                    DuelSkill(false, 0);
                    RequireDuel(DuelOrder(new BattleOrder { type = "skill", i = 0, p = new Point { x = -2, z = -2 } }),
                        "Q after learn");
                    foreach (var f in To(1011, 8)) yield return f;
                    RequireDuel(guest.State.Companions?.Length == 2 && guest.Self.Eyja.QRemaining > 6.9 &&
                        Math.Abs(guest.Self.Eyja.AutoRange - 11.7) < .001, "Q and E together");
                    foreach (var f in To(3400, 8)) yield return f;
                    DuelSkill(false, 3);
                    RequireDuel(DuelOrder(new BattleOrder { type = "moveTo", x = 2, z = 2 }), "second approach");
                    foreach (var f in To(6551, 10)) yield return f;
                    RequireDuel(guest.Self.Level == 6 && DuelSkills.CanLearn[2] && DuelSkills.PassiveRank == 1,
                        "natural R unlock");
                    DuelSkill(false, 2);
                    DuelSkill(false, 0);
                    RequireDuel(!previewAim, "Q must be instant");
                    Deploy(62);
                    foreach (var f in To(6552, 13)) yield return f;
                    string retained = Array.Find(guest.State.Companions ?? Array.Empty<DuelCompanion>(), u => u.Slot == 1)?.Id;
                    RequireDuel(retained != null && guest.State.Companions.Length == 2 && DuelSkills.CanCast[2] &&
                        host.State.Companions == null && host.Enemy == null, "two visible stars leaked into fog");
                    foreach (var f in CaptureDuel("15-eyja-pair")) yield return f;
                    DuelSkill(false, 2);
                    foreach (var f in To(6553, 14)) yield return f;
                    var r = guest.Self.Eyja;
                    RequireDuel(!previewAim && r.RRemaining > 9.9 && r.QRemaining == 0 && r.AutoRange == 18 &&
                        r.Range == 13 && !DuelSkills.CanCast[0] && guest.State.Companions?.Length == 1 &&
                        guest.State.Companions[0].Id == retained && guest.State.Private.ActionSequence == 12,
                        "R did not remove only Q");
                    DuelSkill(false, 0);
                    RequireDuel(!previewAim && notice.Contains("火山"), "Q during R");
                    notice = "";
                    foreach (var f in CaptureDuel("16-eyja-r")) yield return f;
                    foreach (var f in To(6692, 14)) yield return f;
                    RequireDuel(guest.State.Companions == null && guest.Self.Eyja.RRemaining > 0, "E cleanup during R");
                    foreach (var f in To(6754, 14)) yield return f;
                    RequireDuel(guest.Self.Eyja.RRemaining == 0 && guest.Self.Eyja.AutoRange == 13 &&
                        guest.State.Companions == null && host.ActionSequence == 12, "R cleanup");
                    Debug.Log("CSHARP_EYJA_PASS TCP orders=15 level=6 E=973 star=922 Q+E=2 R+E=1 ticks=6754");
                }
                finally { rulesDuel = host; }
            }
            OpenDuelSetup();
        }

        IEnumerable VerifyStarTarget(bool tower)
        {
            StartRulesDuel(DuelRole.Host, loopbackPort: 0);
            var host = rulesDuel;
            RequireDuel(host?.HasLanes == true, "star host " + notice);
            using (var guest = new RulesDuelSession(frontRules, frontCatalog, DuelRole.Guest, "127.0.0.1",
                loopbackPort: host.RoomPort, lanes: true))
            {
                foreach (var f in AwaitDuel(guest, () => host.Ready && guest.Ready, "star join")) yield return f;
                IEnumerable To(int tick, int orders)
                {
                    foreach (var f in AwaitDuel(guest, () => host.ReceivedOrders == orders, "star commands")) yield return f;
                    host.Advance(tick - (int)host.State.Tick);
                    foreach (var f in AwaitDuel(guest, () => guest.State.Tick == tick, "star " + tick)) yield return f;
                }
                int at = tower ? -22 : 12;
                RequireDuel(guest.Submit(new BattleOrder { type = "learn", i = 1 }) &&
                    guest.Submit(new BattleOrder { type = "moveTo", x = at, z = at }), "guest approach");
                if (!tower) RequireDuel(DuelOrder(new BattleOrder { type = "moveTo", x = -12, z = -12 }), "host approach");
                foreach (var f in To(tower ? 251 : 200, 2)) yield return f;
                int target = tower ? -31 : -2;
                RequireDuel(guest.Submit(new BattleOrder { type = "skill", i = 1, p = new Point { x = target, z = target } }),
                    "star placement");
                if (tower)
                {
                    foreach (var f in To(279, 3)) yield return f;
                    RequireDuel(guest.State.Companions?.Length == 1 && guest.Self.Alive &&
                        guest.Submit(new BattleOrder { type = "attack", target = "towerA0" }), "red tower dive");
                    foreach (var f in To(363, 4)) yield return f;
                    RequireDuel(!guest.Self.Alive && guest.State.Companions == null && host.State.Companions == null,
                        "star survived caster");
                    Debug.Log("CSHARP_STAR_DEATH_PASS TCP cast=251 ownerDeath=363 beforeExpiry=391");
                }
                else
                {
                    foreach (var f in To(201, 3)) yield return f;
                    var view = RulesDuelView.Convert(host.State, "A", null);
                    var star = Array.Find(view.units, u => u.eyjaSummon149f);
                    RequireDuel(host.Enemy == null && star != null && star.owner == null && star.hp == 504 &&
                        guest.State.Companions[0].Owner == guest.PlayerId && !DuelAttack(guest.PlayerId) &&
                        DuelAttack(star.id), "hidden caster or untargetable star");
                    foreach (var f in CaptureDuel("17-eyja-fog")) yield return f;
                    foreach (var f in To(265, 3)) yield return f;
                    RequireDuel(host.State.Companions?[0].Hp == 424 && guest.State.Companions?[0].Hp == 424 &&
                        host.State.Companions[0].Owner == guest.PlayerId, "star hit");
                    Debug.Log("CSHARP_STAR_FOG_PASS TCP hidden=201 hit=265 hp=504,424");
                }
            }
            OpenDuelSetup();
        }
    }
}
#endif
