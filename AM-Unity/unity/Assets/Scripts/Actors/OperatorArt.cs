using UnityEngine;

namespace AshLan
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class OperatorArt : MonoBehaviour
    {
        // Idle, move, attack, Q, E, R, defeat and the eighth source pose.
        public AnimationClip[] motions;
    }
}
