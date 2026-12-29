#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using AshRules;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static bool OwnWaveOnly(RulesDuelSession player)
        {
            var units = player.State.Lane.Units;
            return units.Length == 8 && !Array.Exists(units, u => u.Kind == "minion" && u.Team != player.Team);
        }

        void VerifyLostMinion()
        {
            // The first blue minion dies to the wave at tick 472. Start a
            // ranged A one tick earlier so the target dies before the 100 ms release.
            foreach (bool refund in new[] { false, true })
            {
                using var match = DuelMatch.WithLanes(frontRules, new DuelSeat("local","chen"),
                    new DuelSeat("guest","eyja"), 123, new SummonerSpells("flash","heal"), new SummonerSpells("flash","heal"));
                var log = match.StartInputRecording();
                void Send(long tick, DuelInput input, bool expected)
                {
                    while (match.ElapsedTicks < tick) match.Step();
                    input.Tick = tick;
                    input.Player = "guest";
                    input.Accepted = match.ApplyInput(input);
                    RequireDuel(input.Accepted == expected, "lost minion at " + tick);
                    log.Append(input);
                }
                var march = new DuelInput { Type = "moveTo", X = 5, Z = 5 };
                Send(110,march,true);
                Send(141,march,true);
                Send(471,new DuelInput { Type = "cursorAttack", Target = "m1", RefundLostTarget = refund },true);
                var guest = Array.Find(match.TrainingView("E").Units, u => u.Id=="guest");
                RequireDuel(Math.Abs(guest.AttackLaunch-guest.AttackStart-.1)<1e-7, "ranged windup duration");
                Send(478,new DuelInput { Type = "cursorAttack", Target = "m2", RefundLostTarget = refund },refund);
                for (int i=0; i<30; i++) match.Step();
                string config = DuelConfigDigest();
                string json = log.Finish(match,Application.version,config);
                using var view = DuelRecording.Open(frontRules,json,Application.version,config);
                view.Advance((int)view.Duration);
                RequireDuel(view.Verified, "lost minion replay");
            }
            Debug.Log("DUEL_ATTACK_PASS 100 ms, lost minion, retarget and recording");
        }

        IEnumerable VerifyLaneDuel()
        {
            VerifyLostMinion();
            OpenDuelSetup();
            RequireDuel(!duelHasLanes, "changed default training mode");
            duelHasLanes = true;
            StartRulesDuel(DuelRole.Local);
            RequireDuel(rulesDuel?.Ready == true && rulesDuel.HasLanes, "local lane setup " + notice);
            rulesDuel.Advance(141);
            RequireDuel(OwnWaveOnly(rulesDuel) && !DuelAttack("m5"), "blue wave vision");
            DuelSummon(0);
            DuelSwitch();
            RequireDuel(!DuelAiming && rulesDuel.Team == "E" && OwnWaveOnly(rulesDuel) &&
                !DuelAttack("m1") && !DuelAttack("m5"), "red wave vision");
            OpenDuelSetup();
            foreach (var f in VerifyLanePush()) yield return f;
            foreach (var f in VerifyLaneGuest()) yield return f;
            foreach (var f in VerifyDuelSkills()) yield return f;
            foreach (var f in VerifyEyjaSkills()) yield return f;
            foreach (var f in VerifyStarTarget(false)) yield return f;
            foreach (var f in VerifyStarTarget(true)) yield return f;
            ResumeRulesTraining();
            OpenDuelSetup();
            RequireDuel(!duelHasLanes && rulesDuel == null, "training mode leaked across sessions");
        }

        IEnumerable VerifyLaneGuest()
        {
            StartRulesDuel(DuelRole.Host, loopbackPort: 0);
            var host = rulesDuel;
            RequireDuel(host?.HasLanes == true, "lane host startup " + notice);
            using (var other = new RulesDuelSession(frontRules, frontCatalog, DuelRole.Guest, "127.0.0.1", loopbackPort: host.RoomPort))
            {
                bool rejected = false;
                float deadline = Time.realtimeSinceStartup + 10;
                while (!rejected && Time.realtimeSinceStartup < deadline)
                {
                    host.Pump();
                    try { other.Pump(); }
                    catch (System.IO.InvalidDataException e) when (e.Message.Contains("模式不匹配")) { rejected = true; }
                    yield return null;
                }
                RequireDuel(rejected && !host.Ready, "different modes joined the same room");
            }

            using (var guest = new RulesDuelSession(frontRules, frontCatalog, DuelRole.Guest, "127.0.0.1",
                loopbackPort: host.RoomPort, lanes: true))
            {
                foreach (var f in AwaitDuel(guest, () => host.Ready && guest.Ready, "lane join")) yield return f;
                RequireDuel(guest.State.Lane.Units.Length == 4 && guest.Enemy == null && host.Enemy == null, "initial lane views");
                host.Advance(110);
                foreach (var f in AwaitDuel(guest, () => guest.State.Tick == 110, "lane opening")) yield return f;
                var march = new BattleOrder { type = "moveTo", x = 5, z = 5 };
                RequireDuel(guest.Submit(march), "red march");
                foreach (var f in AwaitDuel(guest, () => host.ReceivedOrders == 1, "red march")) yield return f;
                host.Advance(31);
                foreach (var f in AwaitDuel(guest, () => guest.State.Tick == 141, "lane spawn")) yield return f;
                RequireDuel(OwnWaveOnly(host) && OwnWaveOnly(guest), "first wave crossed fog");
                // Queue an unseen opponent and a friendly unit before the next
                // legal move. Only the move may count as accepted on the host.
                RequireDuel(guest.Submit(new BattleOrder { type = "attack", target = "m1" }) &&
                    guest.Submit(new BattleOrder { type = "attack", target = "m5" }) && guest.Submit(march), "send orders");
                foreach (var f in AwaitDuel(guest, () => host.ReceivedOrders >= 2, "lane rejections")) yield return f;
                host.Advance(238);
                foreach (var f in AwaitDuel(guest, () => guest.State.Tick == 379, "minion reveal")) yield return f;
                RequireDuel(host.ReceivedOrders == 2 && Array.Exists(guest.State.Lane.Units, u => u.Id == "m1") &&
                    guest.Submit(new BattleOrder { type = "attack", target = "m1" }), "visible red target");
                foreach (var f in AwaitDuel(guest, () => host.ReceivedOrders == 3, "ranged attack")) yield return f;
                host.Advance(2);
                foreach (var f in AwaitDuel(guest, () => guest.State.Tick == 381, "red projectile")) yield return f;
                RequireDuel(Array.Exists(guest.State.Projectiles, p => p.From == guest.PlayerId && p.To == "m1"),
                    "missing ranged minion shot");
                host.Advance(107);
                foreach (var f in AwaitDuel(guest, () => guest.State.Tick == 488, "first kill XP")) yield return f;
                int before = guest.Self.Gold;
                RequireDuel(guest.Self.Xp > 0 && guest.Self.Cs == 0 &&
                    guest.Submit(new BattleOrder { type = "attack", target = "m2" }), "unowned death awarded CS");
                foreach (var f in AwaitDuel(guest, () => host.ReceivedOrders == 4, "last hit")) yield return f;
                host.Advance(38);
                foreach (var f in AwaitDuel(guest, () => guest.State.Tick == 526, "red reward")) yield return f;
                RequireDuel(guest.Self.Cs == 1 && guest.Self.Gold > before && host.Self.Cs == 0 &&
                    Array.Exists(guest.State.Events, e => e.Type == "lastHit") &&
                    !Array.Exists(host.State.Events, e => e.Type == "gold" || e.Type == "lastHit"), "last hit or reward privacy");
            }
            OpenDuelSetup();
        }

        IEnumerable VerifyLanePush()
        {
            StartRulesDuel(DuelRole.Local);
            var player = rulesDuel;
            RequireDuel(player?.HasLanes == true && player.State.Lane.Units.Length == 4 &&
                !DuelAttack("baseE") && !DuelAttack("towerA0") && !DuelAttack("m5"), "initial lane targets");
            DuelSkill(false);
            player.Advance(1);
            RequireDuel(player.Self.QLearned && RestockLanePlayer(player), "push loadout");
            player.Advance(209);
            double reach = (double)frontRules.GetHero("chen")["range"];
            int deaths = 0;
            bool cast = false, tower = false, baseHit = false;
            while (!player.State.Ended && player.State.Tick < 12000)
            {
                if (player.Self.Deaths != deaths)
                {
                    deaths = player.Self.Deaths;
                    RequireDuel(RestockLanePlayer(player), "respawn shop");
                }
                var order = MarchOrder(player.State, player.Self, reach);
                if (order != null)
                {
                    bool ok = order.type == "attack" ? DuelAttack(order.target) : DuelOrder(order);
                    RequireDuel(ok, "push order " + order.type + " at " + player.State.Tick);
                }
                player.Advance(6);
                var lane = player.State.Lane;
                var core = Array.Find(lane.Units, u => u.Id == "baseE");
                tower |= !Array.Find(lane.Units, u => u.Id == "towerE0").Alive;
                baseHit |= core.Hp < core.MaxHp;
                RequireDuel(tower || core.Protected && !baseHit, "core lost protection before tower fell");
                if (!cast && player.Self.QCooldown > 0)
                {
                    cast = true;
                    SyncRulesDuel();
                    battlefield.RecenterCamera();
                    var visible = RulesDuelView.Convert(player.State, player.Team, null);
                    RequireDuel(Array.Exists(visible.units, u => u.kind == "minion" && u.team == "E"), "no visible enemy minions");
                    foreach (var frame in CaptureDuel("05-lane")) yield return frame;
                }
                if (player.State.Tick % 300 == 0) yield return null;
            }
            SyncRulesDuel();
            battlefield.RecenterCamera();
            long final = player.State.Tick;
            RequireDuel(player.State.Ended && player.State.Lane.Winner == "A" && cast && tower && baseHit &&
                player.Self.Cs > 0 && deaths > 0 && !Array.Find(player.State.Lane.Units, u => u.Id == "baseE").Alive,
                "push ended without objectives at " + final);
            player.Advance(30);
            RequireDuel(player.State.Tick == final && !player.Submit(new BattleOrder { type = "moveTo" }), "game continued after victory");
            foreach (var frame in CaptureDuel("06-finish")) yield return frame;
            Debug.Log($"C# lane finish at tick {final}, CS {player.Self.Cs}, deaths {deaths}");
            OpenDuelSetup();
        }

        static bool RestockLanePlayer(RulesDuelSession player)
        {
            if (!player.HasAuthority) return false;
            if (player.Loadout.Items.Length == 6) return true;
            if (player.Self.Gold >= 350 && !player.Submit(new BattleOrder { type = "buy", id = "arena_1036" })) return false;
            while (player.Self.Gold >= 250 && player.Loadout.Items.Length < 6)
                if (!player.Submit(new BattleOrder { type = "buy", id = "arena_1042" })) return false;
            return true;
        }

        // This player only reads its own projected view. Walk behind the front
        // line, farm, cast Q and push exposed structures with allied minions.
        static BattleOrder MarchOrder(DuelSnapshot view, DuelUnit me, double reach)
        {
            if (!me.Alive || me.AttackPhase == "windup") return null;
            var units = view.Lane.Units;
            var tower = Array.Find(units, u => u.Team != me.Team && u.Kind == "tower");
            var fort = tower.Alive ? tower : Array.Find(units, u => u.Team != me.Team && u.Kind == "base");
            var current = Array.Find(units, u => u.Id == me.ChaseTarget);
            static double Distance(double dx, double dz) => Math.Sqrt(dx * dx + dz * dz);
            static float Round(double n) => (float)Math.Floor(n + .5);
            double ToMe(DuelLaneUnit u) => Distance(u.X - me.X, u.Z - me.Z);
            double ToFort(DuelLaneUnit u) => Distance(u.X - fort.X, u.Z - fort.Z);
            BattleOrder Attack(DuelLaneUnit u) => current.Id == u.Id ? null :
                new BattleOrder { type = "attack", target = u.Id };
            double front = -3, nearest = double.PositiveInfinity;
            bool cover = false;
            DuelLaneUnit foe = default;
            foreach (var u in units)
            {
                if (!u.Alive || u.Kind != "minion") continue;
                if (u.Team == me.Team)
                {
                    front = Math.Max(front, (u.X + u.Z) * .5);
                    if (ToFort(u) <= fort.Range) cover = true;
                }
                else if (ToMe(u) < nearest) { nearest = ToMe(u); foe = u; }
            }
            if (nearest < 8.8 && me.QCooldown <= 1e-8 && me.Mp >= 40)
                return new BattleOrder { type = "skill", i = 0, p = new Point { x = Round(foe.X), z = Round(foe.Z) } };
            double d = ToMe(fort);
            if (!fort.TargetingMe || me.Hp >= 500 || d >= fort.Range)
            {
                if (current.Kind == "minion" && (cover || ToFort(current) > fort.Range + 1)) return null;
                if (cover || d <= reach + 1 && me.Hp > 500 || d <= 25 && fort.Hp < 700 && me.Hp > 450)
                    return Attack(fort);
                if (foe.Id != null && (cover || ToFort(foe) > fort.Range + 2)) return Attack(foe);
            }
            float at = Round(Math.Min(tower.Alive ? 17 : 46, Math.Max(front - 2.5, -3)));
            if (current.Id == null && (me.DestinationX.HasValue && Math.Abs(me.DestinationX.Value - at) < 4 ||
                Distance(me.X - at, me.Z - at) <= 4.5)) return null;
            return new BattleOrder { type = "moveTo", x = at, z = at };
        }
    }
}
#endif
