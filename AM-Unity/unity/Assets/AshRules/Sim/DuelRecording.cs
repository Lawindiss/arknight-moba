using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace AshRules
{
    // Only rule inputs belong here. Network messages, nicknames, tickets,
    // addresses, camera actions and client-supplied state are never stored.
    public struct DuelInput
    {
        public long Tick;
        public string Player, Type, Target;
        public int Slot;
        [JsonIgnore] public double? X, Z;
        public bool Accepted;
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool ResumeMove;
        // Old recordings must replay their original cooldown and rejected inputs.
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool RefundLostTarget;

        // Mono and CoreCLR do not always choose the same round-trip decimal.
        // Use exact binary64 coordinates, including signed zero, across runtimes.
        public string XBits { get => Encode(X); set => X = Decode(value); }
        public string ZBits { get => Encode(Z); set => Z = Decode(value); }
        static string Encode(double? value) => value.HasValue
            ? BitConverter.DoubleToInt64Bits(value.Value).ToString("x16", CultureInfo.InvariantCulture) : null;
        static double? Decode(string value)
        {
            if (value == null) return null;
            if (value.Length != 16 || !long.TryParse(value, NumberStyles.AllowHexSpecifier,
                    CultureInfo.InvariantCulture, out var bits)) throw new InvalidDataException("录像坐标格式无效");
            return BitConverter.Int64BitsToDouble(bits);
        }
    }

    public sealed partial class DuelMatch
    {
        // Set once by playback, before tick zero. No network order can
        // change combat timing during a match.
        internal bool LegacyAttackTiming { get; set; }
        internal bool LegacyAttackMovement { get; set; }
        public long ElapsedTicks => tick;
        public bool Complete => ended;

        // Authority and playback enter the very same methods. UI item
        // restrictions are applied before a command enters the training log.
        public bool ApplyInput(DuelInput input)
        {
            if (input.Tick != tick || ended || disposed) return false;
            string id = input.Player;
            switch (input.Type)
            {
                case "move": return input.X.HasValue && input.Z.HasValue && Move(id, input.X.Value, input.Z.Value);
                case "moveTo": return input.X.HasValue && input.Z.HasValue && MoveTo(id, input.X.Value, input.Z.Value);
                case "attack": return Attack(id, input.Target, true);
                case "cursorAttack": return CursorAttack(id, input.Target, input.ResumeMove, input.RefundLostTarget);
                case "learn": return LearnSkill(id, input.Slot);
                case "skill": return CastSkill(id, input.Slot, input.X, input.Z);
                case "buy": return !string.IsNullOrEmpty(input.Target) && Buy(id, input.Target);
                case "sell": return !string.IsNullOrEmpty(input.Target) && Sell(id, input.Target);
                case "summon": return Summon(id, input.Slot, input.X, input.Z);
                default: return false;
            }
        }

        // The digest covers field names and all numeric bits. Reflection order
        // and floating point text formatting are not part of the game rules.
        sealed class ResultProperties : DefaultContractResolver
        {
            protected override IList<JsonProperty> CreateProperties(Type type, MemberSerialization mode)
            {
                var properties = new List<JsonProperty>(base.CreateProperties(type, mode));
                properties.Sort((a, b) => string.CompareOrdinal(a.PropertyName, b.PropertyName));
                return properties;
            }
        }

        sealed class ResultWriter : JsonTextWriter
        {
            public ResultWriter(TextWriter writer) : base(writer) { CloseOutput = false; }
            public override void WriteValue(double value) => base.WriteValue(BitConverter.DoubleToInt64Bits(value));
            public override void WriteValue(double? value)
            {
                if (value.HasValue) WriteValue(value.Value);
                else WriteNull();
            }
        }

        static readonly ResultProperties DigestOrder = new ResultProperties();

        internal long FirstEventTick(string type) => events.Find(e => e.Type == type)?.Tick ?? 0;

        internal string ResultDigest()
        {
            // Stream the unfiltered authority events and both final team
            // states. Do not allocate a second JSON copy of the entire match.
            using var hash = SHA256.Create();
            using var stream = new CryptoStream(Stream.Null, hash, CryptoStreamMode.Write);
            using var output = new StreamWriter(stream, new UTF8Encoding(false), 8192, true);
            using var writer = new ResultWriter(output);
            var serializer = new JsonSerializer { ContractResolver = DigestOrder };
            writer.WriteStartArray();
            serializer.Serialize(writer, TrainingView("A"));
            serializer.Serialize(writer, TrainingView("E"));
            serializer.Serialize(writer, events);
            writer.WriteEndArray();
            writer.Flush();
            stream.FlushFinalBlock();
            return BitConverter.ToString(hash.Hash).Replace("-", "").ToLowerInvariant();
        }

        public DuelRecording StartInputRecording()
        {
            if (tick != 0 || events.Count != 0 || disposed) throw new InvalidOperationException("Record at deployment");
            return new DuelRecording {
                Format = DuelRecording.Tag, Map = MapId, Seed = Seed, Lanes = lanes != null,
                BlueId = players[0].Id, Blue = players[0].Hero, RedId = players[1].Id, Red = players[1].Hero,
                BlueSpells = new List<string>(players[0].Summoners.Ids).ToArray(),
                RedSpells = new List<string>(players[1].Summoners.Ids).ToArray(), Inputs = new List<DuelInput>()
            };
        }
    }

    /// <summary>Optional local or host input log for the fixed two-seat training modes.</summary>
    public sealed class DuelRecording
    {
        // Version 4 shortens windup and allows movement on release. Version 3
        // still needs its original clock to reproduce the recorded event digest.
        internal const string Tag = "ash-duel-input/5";
        internal const string ImmediateStepTag = "ash-duel-input/4";
        internal const string LegacyTag = "ash-duel-input/3";
        public const int MaxBytes = 16 * 1024 * 1024;
        const int MaxTicks = 144000, MaxInputs = 60000;
        public string Format, Version, Config, Map, BlueId, RedId, Blue, Red, Result;
        public string[] BlueSpells, RedSpells;
        public bool Lanes;
        public uint Seed;
        public long Duration, FirstDefeat, FirstTower;
        public List<DuelInput> Inputs;
        [JsonIgnore] public bool Overflow { get; private set; }

        public void Append(DuelInput command)
        {
            if (Overflow) return;
            if (Inputs.Count >= MaxInputs || command.Tick > MaxTicks)
            {
                Overflow = true;
                Inputs.Clear();
                return;
            }
            Inputs.Add(command);
        }

        public string Finish(DuelMatch authority, string version, string config)
        {
            Duration = authority.ElapsedTicks;
            if (Overflow || Duration > MaxTicks)
                throw new InvalidDataException("录像超出两小时或六万条指令的上限");
            Version = version;
            Config = config;
            FirstDefeat = authority.FirstEventTick("heroKill36");
            FirstTower = authority.FirstEventTick("towerDestroyed");
            Result = authority.ResultDigest();
            Validate(version, config);
            string json = JsonConvert.SerializeObject(this, Formatting.None);
            if (Encoding.UTF8.GetByteCount(json) > MaxBytes) throw new InvalidDataException("录像过大");
            return json;
        }

        static bool ValidCoordinate(double? value) => !value.HasValue ||
            !double.IsInfinity(value.Value) && !double.IsNaN(value.Value);

        static bool ValidName(string id) => !string.IsNullOrEmpty(id) && id.Length <= 64;

        void Validate(string version, string config)
        {
            if ((Format != Tag && Format != ImmediateStepTag && Format != LegacyTag) ||
                Version != version || Config != config || string.IsNullOrEmpty(version) ||
                string.IsNullOrEmpty(config) || Map != DuelMatch.MapId || Blue != "chen" || Red != "eyja" ||
                BlueId != "local" || !ValidName(RedId) || BlueId == RedId || BlueSpells?.Length != 2 ||
                RedSpells?.Length != 2 || Result?.Length != 64 || Duration <= 0 || Duration > MaxTicks ||
                FirstDefeat < 0 || FirstDefeat > Duration || FirstTower < 0 || FirstTower > Duration ||
                Inputs == null || Inputs.Count > MaxInputs)
                throw new InvalidDataException("录像无效，或与当前游戏版本及配置不符");
            long prior = 0;
            foreach (var input in Inputs)
            {
                if (input.Tick < prior || input.Tick > Duration || input.Player != BlueId && input.Player != RedId ||
                    !ValidName(input.Type) || input.Target?.Length > 64 ||
                    !ValidCoordinate(input.X) || !ValidCoordinate(input.Z))
                    throw new InvalidDataException("录像的指令顺序、席位或参数无效");
                prior = input.Tick;
            }
        }

        public static DuelPlayback Open(RuleCatalog catalog, string json, string version, string config)
        {
            if (string.IsNullOrEmpty(json) || Encoding.UTF8.GetByteCount(json) > MaxBytes)
                throw new InvalidDataException("录像为空或过大");
            var data = JsonConvert.DeserializeObject<DuelRecording>(json, new JsonSerializerSettings {
                MaxDepth = 6, TypeNameHandling = TypeNameHandling.None, CheckAdditionalContent = true,
                MetadataPropertyHandling = MetadataPropertyHandling.Ignore, MissingMemberHandling = MissingMemberHandling.Error
            }) ?? throw new InvalidDataException("录像读取失败");
            data.Validate(version, config);
            return new DuelPlayback(catalog, data);
        }
    }

    /// <summary>Replays inputs in arrival order, including multiple commands at the same simulation tick.</summary>
    public sealed class DuelPlayback : IDisposable
    {
        readonly RuleCatalog catalog;
        readonly DuelRecording data;
        DuelMatch match;
        int cursor;

        internal DuelPlayback(RuleCatalog catalog, DuelRecording recording)
        {
            this.catalog = catalog;
            data = recording;
            try { Rewind(); } catch { Dispose(); throw; }
        }

        public long Tick => match.ElapsedTicks;
        public long Duration => data.Duration;
        public long FirstDefeat => data.FirstDefeat;
        public long FirstTower => data.FirstTower;
        public int Commands => data.Inputs.Count;
        public bool Verified { get; private set; }
        public DuelSnapshot View(string team) => match.TrainingView(team);

        public void Rewind()
        {
            match?.Dispose();
            cursor = 0;
            Verified = false;
            var a = new DuelSeat(data.BlueId, data.Blue);
            var e = new DuelSeat(data.RedId, data.Red);
            var blue = new SummonerSpells(data.BlueSpells[0], data.BlueSpells[1]);
            var red = new SummonerSpells(data.RedSpells[0], data.RedSpells[1]);
            match = data.Lanes ? DuelMatch.WithLanes(catalog, a, e, data.Seed, blue, red)
                : new DuelMatch(catalog, a, e, data.Seed, blue, red);
            match.LegacyAttackTiming = data.Format == DuelRecording.LegacyTag;
            match.LegacyAttackMovement = data.Format != DuelRecording.Tag;
            CommandsAtTick();
        }

        void CommandsAtTick()
        {
            while (cursor < data.Inputs.Count && data.Inputs[cursor].Tick == Tick)
            {
                var input = data.Inputs[cursor++];
                if (match.ApplyInput(input) != input.Accepted)
                    throw new InvalidDataException($"第 {Tick} 步指令 {cursor} 的执行结果与录像不符");
            }
        }

        public void Advance(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            for (int i = 0; i < count && Tick < Duration; i++)
            {
                if (match.Complete) throw new InvalidDataException($"第 {Tick} 步提前结束");
                match.Step();
                CommandsAtTick();
            }
            if (Tick == Duration && !Verified)
            {
                if (cursor != Commands || match.ResultDigest() != data.Result ||
                    data.FirstDefeat != match.FirstEventTick("heroKill36") ||
                    data.FirstTower != match.FirstEventTick("towerDestroyed"))
                    throw new InvalidDataException($"录像的事件或双方结果在第 {Tick} 步校验失败");
                Verified = true;
            }
        }

        public void Dispose() => match?.Dispose();
    }
}
