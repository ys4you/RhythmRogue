using System.Collections.Generic;
using UnityEngine;
using RhythmRogue.Util;

namespace RhythmRogue.Data
{
    /// <summary>
    /// Shows relic icons in an area's colours. Icons are drawn in 8 grey keys (the same greys as the map
    /// node icons) and an area's <see cref="Area.relicIconColors"/> table fills each one. A hand-made icon on the relic
    /// for that area (<see cref="RelicData.IconOverrideFor"/>) wins over the recolour.
    /// Each icon is recoloured once per area and cached.
    /// </summary>
    public static class RelicIcons
    {
        /// <summary>The 8 grey keys relic icons are drawn in, black to white (the order of every area's table).</summary>
        public static readonly Color32[] KeyGreys =
        {
            new(0, 0, 0, 0xff), new(36, 36, 36, 0xff), new(73, 73, 73, 0xff), new(109, 109, 109, 0xff),
            new(146, 146, 146, 0xff), new(182, 182, 182, 0xff), new(219, 219, 219, 0xff), new(255, 255, 255, 0xff),
        };

        /// <summary>Fallback fill when there is no area or the area has no table: the Sanctum colours, so an icon never shows grey.</summary>
        public static readonly Color32[] DefaultColors =
        {
            new(0x15, 0x0c, 0x21, 0xff), new(0x33, 0x22, 0x32, 0xff), new(0x5a, 0x2d, 0x2a, 0xff), new(0x70, 0x3c, 0x67, 0xff),
            new(0xb1, 0x5b, 0x35, 0xff), new(0xea, 0xa4, 0x4a, 0xff), new(0xf0, 0xce, 0x6e, 0xff), new(0xfc, 0xf8, 0xf4, 0xff),
        };

        private static readonly Dictionary<(Sprite, Area), Sprite> Painted = new();

        /// <summary>
        /// The relic's icon in the area's colours: the relic's hand-made icon for that area if it has one,
        /// else its icon filled with the area's table. A null area or an area without a table uses <see cref="DefaultColors"/>.
        /// </summary>
        public static Sprite For(RelicData relic, Area area)
        {
            if (relic == null) return null;
            Sprite manual = relic.IconOverrideFor(area);
            return manual != null ? manual : Paint(relic.ResolvedIcon, area);
        }

        /// <summary>
        /// A cached copy of <paramref name="source"/> with each grey key filled with the area's colour.
        /// Needs Read/Write on the source texture; without it the plain sprite is returned with a warning.
        /// The copy stays readable so screens can measure its pixels.
        /// </summary>
        public static Sprite Paint(Sprite source, Area area)
        {
            if (source == null) return null;
            Color[] table = area != null ? area.relicIconColors : null;
            bool hasTable = table != null && table.Length == KeyGreys.Length;

            // Static cache outlives scenes; a sprite destroyed with its texture compares equal to null.
            if (Painted.TryGetValue((source, area), out Sprite cached) && cached != null) return cached;

            if (!source.texture.isReadable)
            {
                GameLog.Warn($"[RelicIcons] Turn on Read/Write for '{source.name}' to fill its grey keys.");
                return source;
            }

            Rect r = source.textureRect;
            int w = (int)r.width, h = (int)r.height;
            Color[] src = source.texture.GetPixels((int)r.x, (int)r.y, w, h);
            var result = new Color32[src.Length];

            for (int i = 0; i < src.Length; i++)
            {
                Color32 c = src[i];
                int k = c.a == 0 ? -1 : NearestKey(c);
                if (k >= 0)
                {
                    Color32 to = hasTable ? (Color32)table[k] : DefaultColors[k];
                    c = new Color32(to.r, to.g, to.b, c.a);
                }
                result[i] = c;
            }

            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = $"{source.name}_{(area != null ? area.name : "default")}" };
            texture.SetPixels32(result);
            texture.Apply(false, false);

            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
            sprite.name = texture.name;
            Painted[(source, area)] = sprite;
            return sprite;
        }

        /// <summary>The index of the grey key closest to <paramref name="c"/>, or -1 if none is close (not a key).</summary>
        private static int NearestKey(Color32 c)
        {
            int best = -1, bestDist = 24;
            for (int k = 0; k < KeyGreys.Length; k++)
            {
                Color32 s = KeyGreys[k];
                int d = Mathf.Abs(c.r - s.r) + Mathf.Abs(c.g - s.g) + Mathf.Abs(c.b - s.b);
                if (d < bestDist) { best = k; bestDist = d; }
            }
            return best;
        }
    }
}
