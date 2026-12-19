namespace CodeCraft.CustomBlocks
{
    /// <summary>
    /// Implemented by objects that can launch a projectile. Both Fire handlers use this contract so each
    /// target controls the actual shot.
    /// </summary>
    public interface IBlockFire
    {
        void Fire();
        void Fire(float speed);
    }
}
