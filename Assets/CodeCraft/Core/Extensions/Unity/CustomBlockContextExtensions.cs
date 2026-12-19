using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Adds TargetObject to BlockContext so custom handlers can access the original GameObject or the
    /// clone running the current flow.
    /// </summary>
    public static class CustomBlockContextExtensions
    {
        public static GameObject TargetObject(this BlockContext context)
            => context.Target<GameObject>();
    }
}
