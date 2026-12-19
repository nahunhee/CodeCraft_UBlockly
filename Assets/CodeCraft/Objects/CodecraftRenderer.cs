using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>
    /// Applies per-object colors and copies renderer properties to clones without modifying shared
    /// materials.
    /// </summary>
    internal class CodecraftRenderer
    {
        Renderer renderer;
        MaterialPropertyBlock original;
        MaterialPropertyBlock properties;

        internal bool SetColor(GameObject target, Color color)
        {
            if (!renderer)
            {
                renderer = target.GetComponentInChildren<Renderer>();
                if (!renderer) return false;
                // Remember whether the original color came from an override or the shared material.
                original = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(original);
                properties = new MaterialPropertyBlock();
            }
            renderer.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_Color", color);
            renderer.SetPropertyBlock(properties);
            return true;
        }

        internal void RestoreColor()
        {
            if (renderer) renderer.SetPropertyBlock(original.isEmpty ? null : original);
            renderer = null;
        }

        // Instantiate does not copy a MaterialPropertyBlock assigned at runtime.
        internal static void CopyProperties(GameObject source, GameObject clone)
        {
            var sourceRenderers = source.GetComponentsInChildren<Renderer>(true);
            var cloneRenderers = clone.GetComponentsInChildren<Renderer>(true);
            var properties = new MaterialPropertyBlock();
            for (int i = 0; i < Mathf.Min(sourceRenderers.Length, cloneRenderers.Length); i++)
            {
                sourceRenderers[i].GetPropertyBlock(properties);
                if (!properties.isEmpty) cloneRenderers[i].SetPropertyBlock(properties);
                int materials = Mathf.Min(sourceRenderers[i].sharedMaterials.Length, cloneRenderers[i].sharedMaterials.Length);
                for (int material = 0; material < materials; material++)
                {
                    sourceRenderers[i].GetPropertyBlock(properties, material);
                    if (!properties.isEmpty) cloneRenderers[i].SetPropertyBlock(properties, material);
                }
            }
        }
    }
}
