using System;
using System.Collections;
using System.Collections.Generic;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Supplies a custom handler with evaluated inputs, the current host and helpers for timed actions or
    /// nested bodies.
    /// </summary>
    public class BlockContext
    {
        public BlockNode Block { get; }

        public IReadOnlyDictionary<string, BlockValue> Inputs { get; }

        public IBlockHost Host { get; }

        public RunOptions Options { get; }
        public double Time => clock?.Invoke() ?? throw new InvalidOperationException("The block context does not provide an execution clock.");

        public T Target<T>()
            where T : class => Host.Target as T ?? throw new InvalidOperationException("The block host does not provide the requested target type");
        readonly Func<string, IEnumerator> body;
        readonly Func<double, IEnumerator> wait;
        readonly Func<double, double, IEnumerator> moveForward;
        readonly Func<double> clock;
        readonly Func<string, BlockValue> get;
        readonly Action<string, BlockValue> set;
        public BlockContext(
            BlockNode block,
            Dictionary<string, BlockValue> inputs,
            IBlockHost host,
            Func<string, IEnumerator> body,
            Func<double, IEnumerator> wait,
            Func<string, BlockValue> get,
            Action<string, BlockValue> set,
            RunOptions options = null,
            Func<double, double, IEnumerator> moveForward = null,
            Func<double> clock = null
        )
        {
            Block = block;
            Inputs = inputs;
            Host = host;
            this.body = body;
            this.wait = wait;
            this.moveForward = moveForward;
            this.clock = clock;
            this.get = get;
            this.set = set;
            Options = options ?? new RunOptions();
        }

        public IEnumerator Body(string input) => body(input);
        public IEnumerator Wait(double seconds) => wait(seconds);
        public IEnumerator MoveForward(double distance, double? duration = null)
        {
            double seconds = duration ?? Options.BlockDuration;
            if (double.IsNaN(distance) || double.IsInfinity(distance))
                throw new ArgumentOutOfRangeException(nameof(distance));
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(duration));
            if (moveForward == null)
                throw new InvalidOperationException("The block context does not provide movement.");
            return moveForward(distance, seconds);
        }
        public BlockValue Variable(string name) => get(name);
        public void SetVariable(string name, BlockValue value) => set(name, value);
    }
}
