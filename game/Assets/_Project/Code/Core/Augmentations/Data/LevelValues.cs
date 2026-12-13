using System;
using System.Collections.Generic;

namespace CanapRena.Core.Augmentations
{
    [Serializable]
    public struct NamedValue
    {
        public string key;
        public float value;
    }

    /// <summary>Values of one level (GDD §4.5 values[level]: name -> value).</summary>
    [Serializable]
    public sealed class LevelValues
    {
        public List<NamedValue> entries = new List<NamedValue>();

        public bool TryGet(string key, out float value)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (string.Equals(entries[i].key, key, StringComparison.Ordinal))
                {
                    value = entries[i].value;
                    return true;
                }
            }
            value = 0f;
            return false;
        }
    }
}
