using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Binds arguments and evaluates function bodies with the caller's target, returning the result to a
    /// statement or expression.
    /// </summary>
    public partial class RunSession
    {
        IEnumerator Call(BlockNode b, Dictionary<string, BlockValue> inputs, Scope scope, Fiber f, Action<BlockValue> receive)
        {
            string name = b.Field("NAME");
            var function = gameFunctions.FirstOrDefault(entry => entry.Definition.id == b.procedureId)
                ?? gameFunctions.FirstOrDefault(entry => entry.Name == name);
            if (function == null)
                throw new InvalidOperationException("Unknown function: " + name);
            var definition = function.Definition;
            if (!validatedGameFunctions.Contains(definition))
            {
                ValidateControlScopes(function.Document, new[] { definition });
                validatedGameFunctions.Add(definition);
            }
            if (scope.depth >= 128)
                throw new InvalidOperationException("Function call depth exceeded");
            var call = new Scope { document = function.Document, arguments = new Dictionary<string, BlockValue>(), depth = scope.depth + 1 };
            for (int i = 0; i < definition.parameters.Count; i++)
            {
                int slot = i < definition.parameterIds.Count ? b.parameterIds.IndexOf(definition.parameterIds[i]) : -1;
                if (slot < 0) slot = b.parameters.IndexOf(definition.parameters[i]);
                if (slot < 0 && b.parameterIds.Count == 0 && i < b.parameters.Count) slot = i;
                call.arguments[definition.parameters[i]] = slot >= 0 && inputs.TryGetValue("ARG" + slot, out var value)
                    ? value : BlockValue.Number(0);
            }
            yield return Sequence(definition.Link("DO"), call, f);
            receive(call.result);
        }
    }
}
