using UnityEngine;

namespace AshLan
{
    public sealed class ArenaArt : MonoBehaviour
    {
        // Visual size relative to the export. Gameplay ranges are independent.
        public const float TowerSpanMultiplier=1.35f;
        public string mapId;
        public SpriteRenderer ground;
        public Transform structures;

        public SpriteRenderer Structure(string id)
        {
            var marker=structures.Find(id);
            return marker==null?null:marker.GetComponent<SpriteRenderer>();
        }
    }
}
