using System;
using UnityEngine;
using Newtonsoft.Json;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Collects generated registration callbacks and installs their handlers into each panel's
    /// ExecutionRegistry.
    /// </summary>
    public static class BlockExtensionRegistration
    {
        public static event Action<ExecutionRegistry> Register;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Register = null;
        }

        public static void Install(ExecutionRegistry registry) => Register?.Invoke(registry);
    }
}
