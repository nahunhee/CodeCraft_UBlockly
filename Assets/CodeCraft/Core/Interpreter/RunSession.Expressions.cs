using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Evaluates connected value blocks and literal inputs, then passes their results to the consuming
    /// block.
    /// </summary>
    public partial class RunSession
    {
        BlockContext Context(BlockNode block, Dictionary<string, BlockValue> inputs, Scope scope, Fiber fiber)
            => new BlockContext(block, inputs, fiber.actor.host, name => Sequence(block.Link(name), scope, fiber),
                WaitFor, game.Get, game.Set, Options,
                (distance, duration) => MoveTarget(fiber, distance, duration), () => Clock);

        IEnumerator Input(BlockNode block, string name, Scope scope, Fiber fiber, Action<BlockValue> receive)
        {
            fiber.current = block;
            string link = block.Link(name);
            if (link != null)
            {
                yield return Evaluate(scope.document.Get(link), scope, fiber, receive);
                yield break;
            }

            var input = scope.document.Inputs(block, catalog).FirstOrDefault(candidate => candidate.name == name);
            receive(BlockValue.Literal(block.Field(name), input?.check ?? "Any"));
        }

        IEnumerator Evaluate(BlockNode block, Scope scope, Fiber fiber, Action<BlockValue> receive)
        {
            Mark(fiber, block);
            yield return null;

            var implementation = catalog[block.type].Implementation;
            var inputs = new Dictionary<string, BlockValue>();
            if (implementation?.EvaluateInputsFirst != false)
                foreach (var input in scope.document.Inputs(block, catalog).Where(input => input.kind == SocketKind.Value))
                    yield return Input(block, input.name, scope, fiber, value => inputs[input.name] = value);

            void Report(BlockValue value)
            {
                Logged?.Invoke(fiber, block, inputs, value);
                receive(value);
            }

            fiber.current = block;
            if (implementation != null)
            {
                var routine = implementation.Evaluate(new BuiltInExecution(this, scope, fiber, block, inputs), Report);
                if (routine != null) yield return routine;
            }
            else if (registry.ContextValues.TryGetValue(block.type, out var contextHandler))
                Report(contextHandler(Context(block, inputs, scope, fiber)));
            else if (registry.Values.TryGetValue(block.type, out var handler))
                Report(handler(block, inputs, fiber.actor.host));
            else
                throw new InvalidOperationException("No value handler: " + block.type);
        }
    }
}
