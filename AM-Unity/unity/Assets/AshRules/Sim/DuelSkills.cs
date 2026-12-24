namespace AshRules
{
    /// <summary>Only the owner receives ability points, ranks and cooldowns.</summary>
    public sealed class DuelSkillSnapshot
    {
        public int Points, PassiveRank, Face;
        public int[] Ranks;
        public double[] Cooldowns, ManaCosts;
        public bool[] CanLearn, CanCast;
        public double SwordProgress;
    }

    public sealed partial class DuelMatch
    {
        sealed partial class Actor
        {
            internal readonly int[] Ranks = new int[3];
            internal readonly double[] Cooldowns = new double[3];
            internal int Points = 1, Face = 1, PassiveRank;
            internal double? SlowFraction;
        }

        bool CanLearn(Actor p, int slot)
        {
            if (ended || p == null || p.Points <= 0 || slot < 0 || slot > 3) return false;
            int rank = slot == 3 ? p.PassiveRank : p.Ranks[slot];
            return slot == 2 ? rank < 3 && p.Level >= 6 + 5 * rank : rank < 5 && p.Level >= 1 + 2 * rank;
        }

        // The old Q-only training entry points intentionally accept Chen
        // only. Both heroes use LearnSkill and CastSkill via ApplyInput.
        public bool LearnQ(string seatId) => Player(seatId)?.Hero == "chen" && LearnSkill(seatId, 0);

        public bool LearnSkill(string seatId, int slot)
        {
            var p = Player(seatId);
            if (!CanLearn(p, slot)) return false;
            p.Points--;
            if (slot == 3)
            {
                double before = p.MaxHp;
                p.PassiveRank++;
                p.SetStats();
                p.Hp += p.MaxHp - before;
                if (lanes != null) Sync(p);
            }
            else p.Ranks[slot]++;
            return true;
        }

        bool CanCast(Actor p, int slot)
        {
            if (ended || !p.Alive || p.Stun > 0 || p.Cast != null || slot < 0 || slot > 2 || p.Ranks[slot] == 0)
                return false;
            if (p.Hero == "eyja") return p.Mp >= eyja.Mana[slot] && p.Cooldowns[slot] <= 0 && (slot != 0 || p.RBuff <= 0);
            return p.Cooldowns[slot] <= Epsilon && p.Mp >= chen.Spells[slot].Mana && (slot != 2 || p.Stacks >= chen.Max);
        }

        DuelSkillSnapshot SkillView(Actor p) => new DuelSkillSnapshot {
            Points = p.Points, PassiveRank = p.PassiveRank, Face = p.Face,
            Ranks = (int[])p.Ranks.Clone(), Cooldowns = (double[])p.Cooldowns.Clone(),
            CanLearn = new[] { CanLearn(p, 0), CanLearn(p, 1), CanLearn(p, 2), CanLearn(p, 3) },
            ManaCosts = p.Hero == "chen"
                ? new[] { chen.Spells[0].Mana, chen.Spells[1].Mana, chen.Spells[2].Mana }
                : (double[])eyja.Mana.Clone(),
            CanCast = new[] { CanCast(p, 0), CanCast(p, 1), CanCast(p, 2) },
            SwordProgress = p.StackProgress
        };

        public bool CastQ(string seatId, double x, double z) =>
            Player(seatId)?.Hero == "chen" && CastSkill(seatId, 0, x, z);

        public bool CastSkill(string seatId, int slot, double? x = null, double? z = null)
        {
            var p = Player(seatId);
            if (p == null) return false;
            // As for summoners, a rejected order only preserves a living actor's chase.
            if (!p.Alive) { StopChase(p); return false; }
            if (!CanCast(p, slot) || x.HasValue != z.HasValue ||
                x.HasValue && (!Finite(x.Value) || !Finite(z.Value))) return false;
            return p.Hero == "eyja" ? CastEyja(p, slot, x, z) : CastChen(p, slot, x, z);
        }
    }
}
