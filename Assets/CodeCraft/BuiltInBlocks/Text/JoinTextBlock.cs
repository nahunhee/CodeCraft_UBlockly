using System.Linq;
using Execution = CodeCraft.Blocks.RunSession.BuiltInExecution;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Concatenates the evaluated input values in socket order and returns a text BlockValue.
    /// </summary>
    /// <seealso cref="BuiltInBlock"/>
    internal class JoinTextBlock : BuiltInBlock
    {
        public override string Id => "join";

        protected override BlockValue ReadValue(Execution context)
            => new BlockValue(string.Concat(context.Inputs.Values.Select(value => value.ToString())));
    }
}
