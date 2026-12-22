using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// Still pictures of the maps (Resources/MapShots/&lt;map id&gt;.jpg, 960 x 540, taken in the game without characters or HUD)
    /// shown behind the title, options and settings. Each one is loaded once. NEUTRAL is the "random" picture.
    /// </summary>
    public static class MapBackdrop
    {
        public const string Neutral = "NEUTRAL";
        const string Folder = "MapShots/";

        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        /// <summary>The picture of a map, the neutral one for an empty or unknown id, null when there is none at all.</summary>
        public static Sprite Get(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) mapId = Neutral;
            if (_cache.TryGetValue(mapId, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>(Folder + mapId);
            Sprite sprite = tex != null ? Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f)) : null;
            if (sprite == null && mapId != Neutral) sprite = Get(Neutral);
            _cache[mapId] = sprite;
            return sprite;
        }
    }
}
