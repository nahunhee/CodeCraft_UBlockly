using System;

namespace CodeCraft.Blocks
{
    /// <summary>Captures timing and safety limits from CodecraftSettings when a RunSession starts.</summary>
    public class RunOptions
    {
        public double BlockInterval { get; }

        public double BlockDuration { get; }

        public int InstructionBudget { get; }

        public int MaximumFlows { get; }
        public int MaximumClones { get; }

        public RunOptions(double blockInterval = 0, double blockDuration = 0, int instructionBudget = 512, int maximumFlows = 128, int maximumClones = 128)
        {
            if (double.IsNaN(blockInterval) || double.IsInfinity(blockInterval) || blockInterval < 0 || double.IsNaN(blockDuration) || double.IsInfinity(blockDuration) || blockDuration < 0)
                throw new ArgumentOutOfRangeException("Block timing must be finite and nonnegative");
            if (instructionBudget < 1 || maximumFlows < 1 || maximumClones < 1)
                throw new ArgumentOutOfRangeException("Execution limits must be positive");
            BlockInterval = blockInterval;
            BlockDuration = blockDuration;
            InstructionBudget = instructionBudget;
            MaximumFlows = maximumFlows;
            MaximumClones = maximumClones;
        }
    }
}
