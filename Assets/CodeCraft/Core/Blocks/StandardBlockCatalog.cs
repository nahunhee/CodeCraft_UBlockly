using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Matches the standard JSON definitions to BuiltInBlock handlers by ID when BlockPackAsset creates
    /// the catalog.
    /// </summary>
    public static class StandardBlockCatalog
    {
        static readonly IReadOnlyDictionary<string, BuiltInBlock> implementations = new BuiltInBlock[]
        {
            new WhenRunStartsBlock(),
            new WhenSignalReceivedBlock(),
            new WhenInputPressedBlock(),
            new WhenObjectClickedBlock(),
            new BroadcastBlock(),
            new WhenClonedBlock(),
            new CreateCloneBlock(),
            new ElapsedTimeBlock(),
            new MoveForwardBlock(),
            new GlideForwardBlock(),
            new SetPositionXBlock(),
            new RotateYBlock(),
            new SetColorBlock(),
            new RepeatBlock(),
            new WhileBlock(),
            new IfBlock(),
            new WaitBlock(),
            new BreakBlock(),
            new ContinueBlock(),
            new StopFlowBlock(),
            new RepeatUntilBlock(),
            new StopAllFlowsBlock(),
            new NumberBlock(),
            new ArithmeticBlock(),
            new RandomIntegerBlock(),
            new MathFunctionBlock(),
            new MathConstantBlock(),
            new ToNumberBlock(),
            new CompareBlock(),
            new BooleanBlock(),
            new LogicBlock(),
            new NotBlock(),
            new TextBlock(),
            new JoinTextBlock(),
            new SayBlock(),
            new SayForSecondsBlock(),
            new TextLengthBlock(),
            new TextContainsBlock(),
            new TextCaseBlock(),
            new ToTextBlock(),
            new ClearSpeechBlock(),
            new GetVariableBlock(),
            new SetVariableBlock(),
            new ChangeVariableBlock(),
            new AddToListBlock(),
            new GetListItemBlock(),
            new ListLengthBlock(),
            new DeleteListItemBlock(),
            new SetListItemBlock(),
            new InsertListItemBlock(),
            new FindListItemBlock(),
            new CopyListBlock(),
            new SortListBlock(),
            new ListRangeBlock(),
            new ListIsEmptyBlock(),
            new DefineFunctionBlock(),
            new CallFunctionBlock(),
            new FunctionResultBlock(),
            new ArgumentBlock(),
            new ReturnBlock()
        }.ToDictionary(block => block.Id, StringComparer.Ordinal);

        public static BlockCatalog Create(IEnumerable<BlockDefinition> definitions)
        {
            var catalog = new BlockCatalog();
            foreach (var definition in definitions)
            {
                if (string.IsNullOrWhiteSpace(definition?.type) || !implementations.TryGetValue(definition.type, out var implementation))
                    throw new InvalidOperationException("No built-in implementation for block ID: " + (definition?.type ?? "<empty>"));
                definition.Implementation = implementation;
                catalog.Register(definition);
            }

            return catalog;
        }
    }
}
