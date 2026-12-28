using UnityEngine;

namespace AshLan
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class OperatorArt : MonoBehaviour
    {
        public const float DefaultSpan=7.5f;
        public const float BodyHeight=5.75f;

        // Idle, move, attack, Q, E, R, defeat and the eighth source pose.
        public AnimationClip[] motions;
    }
}
