using System;
using System.Collections;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>Identifies the runtime event that RunSession uses to select matching entry blocks.</summary>
    internal enum BlockTrigger { None, RunStarted, SignalReceived, InputPressed, ObjectClicked, Cloned }

    /// <summary>
    /// Flags the loop and function contexts RunSession checks before allowing control statements inside a
    /// body.
    /// </summary>
    [Flags]
    internal enum ControlScope { None = 0, Loop = 1, Function = 2 }

    /// <summary>
    /// Base class for standard handlers. StandardBlockCatalog binds each ID and RunSession calls Execute
    /// for statements or Evaluate for values.
    /// </summary>
    internal abstract class BuiltInBlock
    {
        public abstract string Id { get; }
        public virtual BlockTrigger Trigger => BlockTrigger.None;
        public virtual ControlScope BodyScope => ControlScope.None;
        public virtual ControlScope RequiredScope => ControlScope.None;
        public virtual bool EvaluateInputsFirst => true;
        public virtual bool Matches(BlockNode block, Predicate<string> matchesInput) => true;

        public virtual IEnumerator Execute(Execution context)
        {
            ExecuteAction(context);
            return null;
        }

        protected virtual void ExecuteAction(Execution context)
            => throw new InvalidOperationException("No action handler: " + context.Block.type);

        public virtual IEnumerator Evaluate(Execution context, Action<BlockValue> receive)
        {
            receive(ReadValue(context));
            return null;
        }

        protected virtual BlockValue ReadValue(Execution context)
            => throw new InvalidOperationException("No value handler: " + context.Block.type);
    }
}
