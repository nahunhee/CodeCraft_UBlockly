using System;
using System.Threading;
using UnityEngine;

namespace CodeCraft.Blocks.UI
{
    /// <summary>Maps a category or block type to an optional color override resolved by BlockTheme.</summary>
    [Serializable]
    public class ThemeColorRule
    {
        public string key;
        public bool enabled = true;
        public Color color = Color.white;
        public ThemeColorRule(string key, Color color)
        {
            this.key = key;
            this.color = color;
        }
    }
}
