using System;
using System.Collections;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Passes the scheduler's clock and duration to IBlockMotion implementations so their coroutines
    /// follow pause and step commands.
    /// </summary>
    public class CodecraftActionContext
    {
        readonly Func<double> clock;
        public double Time => clock();
        public double Duration { get; }

        public object Owner { get; }

        public CodecraftActionContext(double duration, Func<double> clock, object owner)
        {
            if (double.IsNaN(duration) || double.IsInfinity(duration) || duration < 0)
                throw new ArgumentOutOfRangeException(nameof(duration));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Duration = duration;
            Owner = owner;
        }

        public IEnumerator Wait(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            double until = Time + seconds;
            while (Time < until)
                yield return null;
        }
    }
}
