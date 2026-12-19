namespace CodeCraft.Blocks
{
    /// <summary>
    /// Implemented by each original or clone binding. RunSession uses it to reach the current target,
    /// motion, speech, color and cloning operations.
    /// </summary>
    public interface IBlockHost
    {
        object Target { get; }
        IBlockMotion Motion { get; }
        void SetColor(string color);
        void Say(string text);
        IBlockHost CreateClone();
        void RemoveClone();
    }
}
