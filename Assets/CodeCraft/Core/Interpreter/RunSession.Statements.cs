using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Walks a statement stack and dispatches each instruction to its built-in handler or registered
    /// custom action.
    /// </summary>
    public partial class RunSession
    {
        IEnumerator Sequence(string id, Scope scope, Fiber fiber, BlockNode hat = null)
        {
            if (hat != null) Logged?.Invoke(fiber, hat, null, null);
            while (id != null && !scope.returning && scope.flow == null)
            {
                var block = scope.document.Get(id);
                id = block.Link("$next");
                if (block.disabled)
                    continue;
                if (fiber.nextStatementTime > Clock)
                    yield return new Delay { until = fiber.nextStatementTime };
                Mark(fiber, block);
                yield return null;

                var implementation = catalog[block.type].Implementation;
                var inputs = new Dictionary<string, BlockValue>();
                if (implementation?.EvaluateInputsFirst != false)
                    foreach (var input in scope.document.Inputs(block, catalog).Where(input => input.kind == SocketKind.Value))
                        yield return Input(block, input.name, scope, fiber, value => inputs[input.name] = value);

                if (fiber.nextStatementTime > Clock)
                    yield return new Delay { until = fiber.nextStatementTime };
                fiber.current = block;
                double began = Clock;
                if (implementation != null)
                {
                    var execution = new BuiltInExecution(this, scope, fiber, block, inputs);
                    var routine = implementation.Execute(execution);
                    if (implementation.EvaluateInputsFirst)
                        Logged?.Invoke(fiber, block, inputs, null);
                    if (routine != null) yield return routine;
                    if (execution.EndsSequence) yield break;
                }
                else
                {
                    Logged?.Invoke(fiber, block, inputs, null);
                    if (registry.AsyncActions.TryGetValue(block.type, out var asyncAction))
                        yield return asyncAction(Context(block, inputs, scope, fiber));
                    else if (registry.Actions.TryGetValue(block.type, out var action))
                        action(block, inputs, fiber.actor.host);
                    else
                        throw new InvalidOperationException("No action handler: " + block.type);
                }

                if (Clock < began + Options.BlockDuration)
                {
                    fiber.current = block;
                    yield return new Delay { until = began + Options.BlockDuration };
                }

                fiber.nextStatementTime = Clock + Options.BlockInterval;
                completedStatements++;
                if (stepping)
                {
                    fiber.current = block;
                    Paused = true;
                    yield return null;
                }

                fiber.current = null;
            }
        }
    }
}
