using System.Collections;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Implemented by targets that support the built-in movement blocks. RunSession waits for the returned
    /// coroutine before advancing that flow.
    /// </summary>
    public interface IBlockMotion
    {
        IEnumerator MoveForward(double distance, CodecraftActionContext context);
        IEnumerator RotateY(double degrees, CodecraftActionContext context);
        IEnumerator SetPositionX(double position, CodecraftActionContext context);
    }
}
