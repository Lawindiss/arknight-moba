using UnityEngine;

namespace AshLan
{
    // One outstanding direction, never a backlog. In a locally stepped match a
    // press and release between two ticks must reach opposite sides of the tick.
    internal struct MovementInput
    {
        Vector2 previous, stepped;
        float repeatAt;
        bool awaitingFirstTick;
        public bool ReleasePending { get; private set; }

        // Re-send the latest held axis on the first post-windup frame,
        // without restoring an older direction or disturbing release tracking.
        public void RefreshHeldDirection() => repeatAt = 0;

        public bool Read(Vector2 direction, float now, bool localTicks, bool cancel)
        {
            if (cancel)
            {
                bool stop = previous != Vector2.zero || ReleasePending;
                this = default;
                return stop;
            }
            bool changed = (direction - previous).sqrMagnitude > .0001f;
            if (!changed && (direction == Vector2.zero || now < repeatAt)) return false;

            if (direction != Vector2.zero)
            {
                // Releasing the opposite key before the next tick must still
                // produce one reverse step. A repeat or the trailing axis of
                // a released diagonal must not add an extra step.
                if (previous == Vector2.zero) stepped = Vector2.zero;
                awaitingFirstTick = localTicks && (stepped == Vector2.zero || Vector2.Dot(stepped,direction) < 0);
                ReleasePending = false;
            }
            else if (awaitingFirstTick)
            {
                previous = Vector2.zero;
                ReleasePending = true;
                return false;
            }
            previous = direction;
            repeatAt = now + .1f;
            return true;
        }

        public bool AfterTick()
        {
            stepped = previous;
            awaitingFirstTick = false;
            bool stop = ReleasePending;
            ReleasePending = false;
            return stop;
        }
    }
}
