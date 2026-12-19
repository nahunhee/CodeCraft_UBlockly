using System;
using System.Collections;

namespace CodeCraft.Blocks
{
    /// <summary>
    /// Schedules timed waits and serializes position changes on each actor before calling IBlockMotion.
    /// </summary>
    public partial class RunSession : IDisposable
    {
        IEnumerator WaitFor(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0)
                throw new InvalidOperationException("Invalid delay");
            yield return new Delay{until = Clock + seconds};
        }

        IEnumerator MoveTarget(Fiber f, double amount, double duration, bool setPositionX = false)
        {
            var actor = f.actor;
            var host = actor.host;
            var request = actor.positionQueue.AddLast(f.id);
            try
            {
                while (actor.positionOwner != 0 || actor.positionQueue.First != request)
                    yield return null;
                actor.positionOwner = f.id;
                actor.positionQueue.Remove(request);
                var motion = host.Motion;
                if (motion == null) yield break;
                var context = new CodecraftActionContext(duration, () => Clock, host);
                yield return setPositionX
                    ? motion.SetPositionX(amount, context)
                    : motion.MoveForward(amount, context);
            }
            finally
            {
                if (request.List != null)
                    actor.positionQueue.Remove(request);
                if (actor.positionOwner == f.id)
                    actor.positionOwner = 0;
            }
        }
    }
}
