using System;
using System.IO;
using AshRules;
using Newtonsoft.Json;
using UnityEngine;

namespace AshLan
{
    public sealed partial class NativeRoom
    {
        // A guest never receives the full two-seat state or the replay stream.
        internal void PublishDuel(DuelMatch duel, int sequence, bool accepted)
        {
            if (!trainingDuel || !Host || !Playing) throw new InvalidOperationException("Not a running C# duel host");
            foreach (var target in recipients)
            {
                if (target.team != "E") throw new InvalidDataException("Unexpected C# duel audience");
                var frame = duel.TrainingView(target.team);
                frame.Private.ActionSequence = sequence;
                frame.Private.Accepted = accepted;
                PublishView(target, JsonConvert.SerializeObject(frame));
            }
        }
    }

    internal enum DuelRole { Local, Host, Guest }

    // The room owns seat identity, reliable input, reconnection and frame transport.
    // The local/hot-seat controller and the TCP host use the same authority.
    internal sealed class RulesDuelSession : IDisposable
    {
        readonly RuleCatalog catalog;
        readonly string[] blue;
        readonly NativeRoom room;
        DuelMatch authority;
        readonly bool saveInputs;
        DuelRecording recorder;
        string error, redId;
        int actionSequence;
        bool accepted;
        bool disconnected, awaitingSnapshot;
        float disconnectedAt;
        readonly float openedAt;

        internal DuelRole Role { get; }
        internal bool HasLanes { get; }
        internal int RoomPort => room?.RoomPort ?? -1;
        internal string Team { get; private set; }
        internal string PlayerId => room?.PlayerId ?? (Team == "A" ? "local" : "duel-red");
        internal bool HasAuthority => authority != null;
        internal bool Paused => disconnected || awaitingSnapshot || room?.Reconnecting == true;
        internal DuelSnapshot State { get; private set; }
        internal bool Ready => State != null && !Paused;
        internal DuelUnit Self => State == null ? null : Array.Find(State.Units, u => u.Id == PlayerId);
        internal DuelUnit Enemy => State == null ? null : Array.Find(State.Units, u => u.Team != Team);
        internal int ReceivedOrders { get; private set; }
        internal int ActionSequence => actionSequence;
        internal DuelLoadoutSnapshot Loadout => State?.Private?.Loadout;
        internal bool CanSave => recorder != null && authority?.ElapsedTicks > 0;
        internal string SaveInputs(string version, string config) =>
            CanSave ? recorder.Finish(authority, version, config) : throw new InvalidOperationException("没有可保存的对局");

        internal RulesDuelSession(RuleCatalog catalog, MatchCatalog roster, DuelRole role, string address,
            string[] blueSpells = null, string[] redSpells = null, int loopbackPort = -1, bool lanes = false,
            bool record = false)
        {
            this.catalog = catalog;
            blue = blueSpells == null ? new[] { "flash", "heal" } : (string[])blueSpells.Clone();
            var red = redSpells == null ? new[] { "flash", "heal" } : (string[])redSpells.Clone();
            if (!DuelPractice.Pair(blue) || !DuelPractice.Pair(red))
                throw new ArgumentException("双方需各选两个不同的可用技能");
            Role = role;
            HasLanes = lanes;
            saveInputs = record && role != DuelRole.Guest;
            Team = role == DuelRole.Guest ? "E" : "A";
            openedAt = Time.realtimeSinceStartup;
            if (role == DuelRole.Local)
            {
                StartAuthority("duel-red", red);
                return;
            }

            if (role == DuelRole.Guest && string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("请输入房主地址");
            var options = new MatchOptions { map = DuelMatch.MapId, team = Team, hero = Team == "A" ? "chen" : "eyja",
                summons = Team == "A" ? blue : red };
            room = new NativeRoom(options, roster, role == DuelRole.Host, address?.Trim(), trainingDuel: true,
                loopbackOnly: loopbackPort >= 0, loopbackPort: loopbackPort, laneDuel: HasLanes);
            room.Received = Receive;
            room.LostSeat = _ =>
            {
                // A result is final for the player who already received it.
                // Keep the host socket available to recover a missed last frame.
                if (State?.Ended == true) return;
                disconnected = true;
                disconnectedAt = Time.realtimeSinceStartup;
            };
            room.RestoredSeat = _ => { disconnected = false; Publish(); };
        }

        void StartAuthority(string opponentId, string[] red)
        {
            if (!DuelPractice.Pair(red)) throw new InvalidDataException("红方技能选择无效");
            redId = opponentId;
            var first = new DuelSeat("local", "chen");
            var second = new DuelSeat(opponentId, "eyja");
            var a = new SummonerSpells(blue[0], blue[1]);
            var e = new SummonerSpells(red[0], red[1]);
            authority = HasLanes ? DuelMatch.WithLanes(catalog, first, second, 123, a, e)
                : new DuelMatch(catalog, first, second, 123, a, e);
            if (saveInputs) recorder = authority.StartInputRecording();
            State = authority.TrainingView(Team);
        }

        internal void Pump()
        {
            if (room == null || Role == DuelRole.Guest && State?.Ended == true) return;
            room.Pump();
            if (error != null) throw new InvalidDataException(error);
            if (disconnected && Time.realtimeSinceStartup - disconnectedAt > 35)
                throw new TimeoutException("对方已离开训练房");
            if (Role == DuelRole.Guest && State == null && Time.realtimeSinceStartup - openedAt > 20)
                throw new TimeoutException("等待 C# 训练房超时，请核对房主地址与版本");
            if (Role != DuelRole.Host || room.Playing || !room.CanStart) return;
            var seats = room.Seats;
            if (seats.Length != 2) return;
            var guest = Array.Find(seats, s => s.team == "E" && s.hero == "eyja");
            if (guest == null) throw new InvalidDataException("需要红方艾雅法拉席位");
            StartAuthority(guest.id, guest.summons);
            room.StartMatch(room.TrainingProtocol);
            Publish();
        }

        void Receive(RoomMessage message)
        {
            if (Role == DuelRole.Host)
            {
                // NativeRoom replaces the payload's player with the socket's seat.
                if (message.type != "order" || !Ready || State.Ended || message.player != redId || message.order == null) return;
                bool result = Apply(redId, message.order);
                if (result) ReceivedOrders++;
                if (Extended(message.order))
                {
                    actionSequence++;
                    accepted = result;
                }
                return;
            }

            switch (message.type)
            {
                case "welcome":
                    if (message.map != DuelMatch.MapId) error = "房主地图与机关直道不匹配";
                    else if (!room.Playing) room.Ready();
                    else awaitingSnapshot = true;
                    break;
                case "start":
                    if (message.map != DuelMatch.MapId || message.view != room.TrainingProtocol)
                        error = "训练模式不匹配，请确认房主使用相同版本与兵线设置";
                    else awaitingSnapshot = true;
                    break;
                case "snapshot":
                    if (!room.Playing || !message.packedSnapshots || error != null) return;
                    var frame = JsonConvert.DeserializeObject<DuelSnapshot>(message.view,
                        new JsonSerializerSettings { MaxDepth = 12, TypeNameHandling = TypeNameHandling.None });
                    if (!Valid(frame)) { error = "无效的 C# 训练快照"; return; }
                    if (State != null && frame.Tick < State.Tick) return;
                    State = frame;
                    awaitingSnapshot = false;
                    break;
                case "error": error = message.error ?? "加入训练房失败"; break;
            }
        }

        bool Valid(DuelSnapshot frame)
        {
            if (frame == null || frame.Tick < 0 || frame.Units == null || frame.Units.Length < 1 ||
                frame.Units.Length > 2 || frame.Events == null || frame.Events.Length > 240 ||
                frame.Projectiles == null || frame.Projectiles.Length > (HasLanes ? 16 : 6) ||
                frame.Vision == null || frame.Vision.Length > (HasLanes ? 174 : 5) ||
                frame.Private?.Skills == null || !ValidCompanions(frame) ||
                HasLanes != (frame.Lane != null) || HasLanes && !ValidLane(frame) ||
                !(Math.Abs(frame.TimeSeconds - frame.Tick * .05) < 1e-6)) return false;
            int mine = 0;
            foreach (var u in frame.Units)
            {
                if (u == null || !(Math.Abs(u.X) < 128 && Math.Abs(u.Z) < 128 && u.Hp >= 0 && u.Hp <= u.MaxHp))
                    return false;
                if (u.Cast != null && (u.Hero != "chen" || u.Cast.Slot < 0 || u.Cast.Slot > 2 ||
                    !(Math.Abs(u.Cast.Dx) <= 1.001 && Math.Abs(u.Cast.Dz) <= 1.001 &&
                      u.CastRemaining >= 0 && u.CastRemaining <= u.CastDuration + .00001 && u.CastDuration < 60)))
                    return false;
                if (u.Id == PlayerId && u.Team == "E" && u.Hero == "eyja")
                {
                    var buff = u.Eyja;
                    if (buff == null || !(buff.QRemaining >= 0 && buff.QRemaining <= 7 &&
                        buff.RRemaining >= 0 && buff.RRemaining <= 10 && buff.AutoRange > 0 && buff.AutoRange <= 90 &&
                        buff.Range > 0 && buff.Range <= 90) || buff.QRemaining > 0 && buff.RRemaining > 0) return false;
                    mine++;
                }
                else if (u.Id != "local" || u.Team != "A" || u.Hero != "chen" || u.Eyja != null) return false;
            }
            var seat = frame.Private;
            if (seat != null)
            {
                var skills = seat.Skills;
                if (skills != null && (skills.Ranks?.Length != 3 || skills.Cooldowns?.Length != 3 ||
                    skills.CanLearn?.Length != 4 || skills.CanCast?.Length != 3 || skills.ManaCosts?.Length != 3 ||
                    Array.Exists(skills.Ranks, level => level < 0 || level > 5) || skills.Ranks[2] > 3 ||
                    Array.Exists(skills.Cooldowns, cd => !(cd >= 0 && cd <= 600)) ||
                    Array.Exists(skills.ManaCosts, mana => !(mana >= 0 && mana <= 1000)) ||
                    skills.PassiveRank < 0 || skills.PassiveRank > 5 || skills.Points < 0 || skills.Points > 30))
                    return false;
                var loadout = seat.Loadout;
                if (seat.Player != PlayerId || seat.ActionSequence < 0 ||
                    seat.VisibleEnemyShield.HasValue != (frame.Units.Length == 2) || loadout?.Items == null ||
                    loadout.Items.Length > 6 || Array.Exists(loadout.Items, id => !DuelPractice.Item(id)) ||
                    !DuelPractice.Pair(loadout.Summons) || loadout.SummonCooldowns?.Length != 2 ||
                    Array.Exists(loadout.SummonCooldowns, cd => !(cd >= 0 && cd <= 90)) ||
                    loadout.Gold < 0 || !(loadout.Shield >= 0 && loadout.Shield < 100000)) return false;
            }
            return mine == 1 && !Array.Exists(frame.Events, e => e == null) &&
                !Array.Exists(frame.Projectiles, q => q == null);
        }

        bool ValidCompanions(DuelSnapshot frame)
        {
            // The only summoner in this mode is the red guest. A slot can
            // have at most one live star, and replacement retires its old id.
            var stars = frame.Companions;
            if (stars == null) return true;
            if (stars.Length > 2) return false;
            const string prefix = "eyjaCompanion";
            foreach (var star in stars)
            {
                if (star == null || star.Slot < 0 || star.Slot > 1 || star.Team != "E" || star.Owner != PlayerId ||
                    string.IsNullOrEmpty(star.Id) || star.Id.Length > 64 || !star.Id.StartsWith(prefix, StringComparison.Ordinal) ||
                    star.Id.Length == prefix.Length || !(Math.Abs(star.X) < 128 && Math.Abs(star.Z) < 128 &&
                    star.Hp > 0 && star.Hp <= star.MaxHp && star.MaxHp < 100000 &&
                    star.Range > 0 && star.Range < 128 && star.Speed >= 0 && star.Speed < 100 &&
                    star.Stun >= 0 && star.Stun < 100 && star.Expires >= frame.TimeSeconds - .00001 &&
                    star.Expires <= frame.TimeSeconds + 7.00001)) return false;
                for (int i = prefix.Length; i < star.Id.Length; i++)
                    if (star.Id[i] < '0' || star.Id[i] > '9') return false;
            }
            return stars.Length != 2 || stars[0].Slot != stars[1].Slot && stars[0].Id != stars[1].Id;
        }

        bool ValidLane(DuelSnapshot frame)
        {
            var lane = frame.Lane;
            if (frame.Private == null || lane.Units == null || lane.Units.Length < 4 || lane.Units.Length > 172 ||
                !(lane.NextWave > 0 && lane.NextWave <= 26) || frame.Ended != (lane.Winner != null) ||
                lane.Winner != null && lane.Winner != "A" && lane.Winner != "E") return false;
            var ids = new System.Collections.Generic.HashSet<string> { PlayerId, "local" };
            foreach (var u in lane.Units)
            {
                if (string.IsNullOrEmpty(u.Id) || u.Id.Length > 64 || !ids.Add(u.Id) ||
                    u.Kind == "base" && u.Id != "base" + u.Team ||
                    u.Kind == "tower" && u.Id != "tower" + u.Team + "0" ||
                    u.Kind == "minion" && (!u.Alive || u.Id[0] != 'm') ||
                    u.Alive != (u.Hp > 0) || u.Kind == "base" && u.Alive != (lane.Winner == null || lane.Winner == u.Team) ||
                    u.Team != "A" && u.Team != "E" ||
                    u.Kind != "minion" && u.Kind != "tower" && u.Kind != "base" ||
                    u.Kind == "minion" && u.Role != "melee" && u.Role != "ranged" && u.Role != "siege" ||
                    !(Math.Abs(u.X) < 128 && Math.Abs(u.Z) < 128 && u.Hp >= 0 && u.Hp <= u.MaxHp &&
                      u.MaxHp > 0 && u.MaxHp < 100000 && u.Stun >= 0 && u.Stun < 100 &&
                      u.Range > 0 && u.Range < 128 && u.Speed >= 0 && u.Speed < 100)) return false;
            }
            return ids.Contains("baseA") && ids.Contains("baseE") && ids.Contains("towerA0") && ids.Contains("towerE0");
        }

        static bool Extended(BattleOrder order) => order.type == "buy" || order.type == "sell" ||
            order.type == "summon" || order.type == "learn" || order.type == "skill";

        internal bool Submit(BattleOrder order)
        {
            if (!Ready || State.Ended || order == null) return false;
            if (Extended(order) && Loadout == null) return false;
            if (Role == DuelRole.Guest)
            {
                room.Order(order);
                return true;
            }
            if (!Apply(PlayerId, order)) return false;
            State = authority.TrainingView(Team);
            return true;
        }

        bool Apply(string id, BattleOrder order)
        {
            if (authority == null || order == null) return false;
            var input = new DuelInput { Player = id, Type = order.type, Tick = authority.ElapsedTicks, Slot = order.i };
            switch (input.Type)
            {
                case "move": case "moveTo":
                    input.X = order.x; input.Z = order.z; break;
                case "attack":
                    if (order.target?.Length > 64) return false;
                    if (order.action == "cursorAttack")
                    {
                        input.Type = "cursorAttack";
                        input.ResumeMove = order.resumeMove;
                        input.RefundLostTarget = true;
                    }
                    input.Target = order.target; break;
                case "learn": break;
                case "skill": case "summon":
                    input.X = order.p?.x; input.Z = order.p?.z; break;
                case "buy": case "sell":
                    if (!DuelPractice.Item(order.id)) return false;
                    input.Target = order.id; break;
                default: return false;
            }
            input.Accepted = authority.ApplyInput(input);
            recorder?.Append(input);
            return input.Accepted;
        }

        internal void SwitchSeat()
        {
            if (Role != DuelRole.Local || !Ready || State.Ended) return;
            Apply(PlayerId, new BattleOrder { type = "move" });
            Team = Team == "A" ? "E" : "A";
            State = authority.TrainingView(Team);
        }

        // Catch-up frames may contain multiple fixed ticks. Send only the latest
        // view after those ticks, with the same event history as a single tick.
        internal void Advance(int steps)
        {
            if (authority == null || !Ready || State.Ended || steps <= 0) return;
            for (int i = 0; i < steps; i++) authority.Step();
            Publish();
        }

        void Publish()
        {
            State = authority.TrainingView(Team);
            room?.PublishDuel(authority, actionSequence, accepted);
        }

        public void Dispose()
        {
            room?.Dispose();
            authority?.Dispose();
            authority = null;
            State = null;
        }
    }
}
