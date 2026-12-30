using System;

namespace AshLan
{
    // Consumed by the local delta decoder, the native guest and replay presentation.
    // Only the authoritative player's seat receives an offer. Null or empty token
    // always means that there is nothing to choose, even if round is zero.
    [Serializable] public sealed class HexSeat254
    {
        public int round, guardUses, survivorStacks;
        public string token, projectileId, mirrorId, rejection;
        public string[] selected, cards, activeCards;
        public float[] readyAt;
        public float foxUntil, shopMultiplier;
    }

    [Serializable] public sealed class HexField254
    {
        public string id, kind, cardId, owner, team;
        public float x,z,r,start,end,active,endX,endZ;
    }

    public partial class Unit
    {
        public HexSeat254 hex254;
        public bool hexKnight206, hexMirror206;
    }

    public partial class Snapshot
    {
        public bool hexMode;
        public HexField254[] hexFields206;
    }
}
