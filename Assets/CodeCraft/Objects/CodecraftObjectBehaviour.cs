using System;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Base component for targets that notify the panel of clicks or customize how resetting and cloning
    /// work.
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class CodecraftObjectBehaviour : MonoBehaviour
    {
        public event Action Clicked;
        public void NotifyClicked() => Clicked?.Invoke();

        public virtual void ResetState() { }

        public virtual GameObject CreateClone()
        {
            var clone = Instantiate(gameObject, transform.parent);
            clone.name = name + " (Clone)";
            CodecraftRenderer.CopyProperties(gameObject, clone);
            return clone;
        }
    }
}
