using System;

namespace AshRules
{
    // The caller may cap work per rendered frame. Unprocessed ticks stay in the clock.
    public sealed class FixedStepClock
    {
        public const int TickMilliseconds = 50;
        const long Interval = TickMilliseconds * TimeSpan.TicksPerMillisecond;
        long pending;

        public int Advance(TimeSpan elapsed, int maxSteps)
        {
            if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
            if (maxSteps < 1) throw new ArgumentOutOfRangeException(nameof(maxSteps));
            pending = checked(pending + elapsed.Ticks);
            int count = (int)Math.Min(pending / Interval, maxSteps);
            pending -= count * Interval;
            return count;
        }
    }
}
