using System.Collections.Generic;
using UnityEngine;

namespace RhythmRogue.Map
{
    /// <summary>
    /// Draws the spiral map's small sprites in code, in the area's 8 colors: node icons, pads,
    /// selection brackets, candle frames, candle glow, the player figurine and the arrow above it.
    ///
    /// Every sprite is built as a pixel map relative to an anchor pixel (y pointing down), and its
    /// pivot sits on that anchor's bottom-left corner. Placing the sprite at
    /// <see cref="SpiralLayout.PixelToWorld"/> of a map pixel therefore lines it up exactly with the
    /// map art. These are placeholders: any of them can be replaced with drawn art in the MapTheme.
    /// Sprites are cached; call <see cref="Release"/> when the map is torn down.
    /// </summary>
    public class MapPixelArt
    {
        /// <summary>The area's 8 colors, in the UIHelpers slot order.</summary>
        public struct Palette
        {
            public Color32 BgDeep, BgSurface, Shadow, BgLight, RustOrange, AmberOrange, WarmGold, OffWhite;
        }

        /// <summary>Which color set a node icon is drawn in.</summary>
        public enum IconState { Locked, Reachable, Visited }

        /// <summary>The Sanctum palette, used when no theme is assigned.</summary>
        public static Palette SanctumPalette => new()
        {
            BgDeep = new Color32(0x15, 0x0c, 0x21, 0xff),
            BgSurface = new Color32(0x33, 0x22, 0x32, 0xff),
            Shadow = new Color32(0x5a, 0x2d, 0x2a, 0xff),
            BgLight = new Color32(0x70, 0x3c, 0x67, 0xff),
            RustOrange = new Color32(0xb1, 0x5b, 0x35, 0xff),
            AmberOrange = new Color32(0xea, 0xa4, 0x4a, 0xff),
            WarmGold = new Color32(0xf0, 0xce, 0x6e, 0xff),
            OffWhite = new Color32(0xfc, 0xf8, 0xf4, 0xff),
        };

        // 11 x 11 node icons. '1' main color, '2' second color, '3' accent, 'o' darkest.
        private static readonly Dictionary<NodeType, string[]> IconRows = new()
        {
            { NodeType.Enemy, new[] { "1.........1", "o1.......1o", ".o1.....1o.", "..o1...1o..", "...o1.1o...", "....o1o....", "...3o1o3...", "..3.1o1.3..", ".3.1o.o1.3.", "3.33...33.3", "33.......33" } },
            { NodeType.Elite, new[] { "3.........3", "33.......33", ".331111133.", "..1111111..", ".111111111.", ".1oo111oo1.", ".1oo111oo1.", ".1111o1111.", "..1111111..", "..2.2.2.2..", "...22222..." } },
            { NodeType.Event, new[] { "...1111....", "..111111...", ".111..111..", ".11....11..", "......111..", ".....111...", "....111....", "....11.....", "...........", "....33.....", "....33....." } },
            { NodeType.Shop, new[] { "...3...3...", "....333....", "....121....", "...11111...", "..1111112..", ".111111122.", ".1111o1122.", ".111ooo122.", ".1111o1122.", "..1111122..", "...22222..." } },
            { NodeType.Rest, new[] { ".....3.....", "....33.....", "....331....", "...33113...", "...31113...", "..3311133..", "..3111113..", "...31113...", ".22.2.2.22.", "..2222222.." } },
        };

        private static readonly string[] PlayerRows = { "..111..", ".11112.", ".1ooo2.", ".o3o3o.", ".1ooo2.", "1111122", "1111122", ".11112.", ".11112.", "1111122", "1111122" };
        private static readonly string[] ArrowRows = { "11111", ".111.", "..1.." };

        // Candle: 3 flame rows, a wick and wax. Frames: unlit, spark, small flame, flame A, flame B.
        private static readonly string[][] CandleRows =
        {
            new[] { "...", "...", "...", ".k.", "wwg", "wwg", "wwg", "wwg" },
            new[] { "...", "...", ".a.", ".k.", "wwg", "wwg", "wwg", "wwg" },
            new[] { "...", ".a.", "aga", ".k.", "wwg", "wwg", "wwg", "wwg" },
            new[] { ".a.", "aga", "aga", ".k.", "wwg", "wwg", "wwg", "wwg" },
            new[] { ".g.", "aaa", "aga", ".k.", "wwg", "wwg", "wwg", "wwg" },
        };

        private static readonly Vector2Int[] Neighbours = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        private readonly Palette _palette;
        private readonly Dictionary<string, Sprite> _cache = new();
        private readonly List<Object> _created = new();
        private Sprite[] _candleFrames;

        public MapPixelArt(Palette palette) => _palette = palette;

        /// <summary>The colors these sprites are drawn in.</summary>
        public Palette Colors => _palette;

        /// <summary>Candle frames: 0 unlit, 1 spark, 2 small flame, 3 and 4 the flicker pair.</summary>
        public Sprite[] CandleFrames
        {
            get
            {
                if (_candleFrames != null) return _candleFrames;
                var colors = new Dictionary<char, Color32>
                {
                    ['k'] = _palette.BgDeep, ['a'] = _palette.AmberOrange, ['g'] = _palette.WarmGold, ['w'] = _palette.OffWhite,
                };
                _candleFrames = new Sprite[CandleRows.Length];
                for (int i = 0; i < CandleRows.Length; i++)
                {
                    var map = FromRows(CandleRows[i], colors, -1, -CandleRows[i].Length);
                    Outline(map, _palette.BgDeep);
                    _candleFrames[i] = ToSprite(map, $"Candle_{i}");
                }
                return _candleFrames;
            }
        }

        /// <summary>Node icon for a type and state, or null for the boss (the altar is its icon).</summary>
        public Sprite Icon(NodeType type, IconState state)
        {
            if (!IconRows.TryGetValue(type, out string[] rows)) return null;
            return Cached($"Icon_{type}_{state}", () =>
            {
                var colors = state switch
                {
                    IconState.Reachable => new Dictionary<char, Color32> { ['1'] = _palette.OffWhite, ['2'] = _palette.WarmGold, ['3'] = _palette.AmberOrange, ['o'] = _palette.BgDeep },
                    IconState.Visited => new Dictionary<char, Color32> { ['1'] = _palette.RustOrange, ['2'] = _palette.Shadow, ['3'] = _palette.Shadow, ['o'] = _palette.BgDeep },
                    _ => new Dictionary<char, Color32> { ['1'] = _palette.BgLight, ['2'] = _palette.Shadow, ['3'] = _palette.Shadow, ['o'] = _palette.BgDeep },
                };
                var map = FromRows(rows, colors, -(rows[0].Length / 2), -rows.Length);
                Outline(map, _palette.BgDeep);
                return map;
            });
        }

        /// <summary>The floor pad under a node; its rim color shows the node's state.</summary>
        public Sprite Pad(SpiralNodeView.State state)
        {
            Color32 rim = state switch
            {
                SpiralNodeView.State.Reachable => _palette.AmberOrange,
                SpiralNodeView.State.Visited => _palette.RustOrange,
                SpiralNodeView.State.Current => _palette.WarmGold,
                _ => _palette.Shadow,
            };
            return Cached($"Pad_{state}", () =>
            {
                var map = new Dictionary<Vector2Int, Color32>();
                const int rx = 7, ry = 3;
                for (int y = -ry - 1; y <= ry + 1; y++)
                    for (int x = -rx - 1; x <= rx + 1; x++)
                    {
                        if (!InEllipse(x, y, rx, ry)) continue;
                        bool edge = !InEllipse(x + 1, y, rx, ry) || !InEllipse(x - 1, y, rx, ry) ||
                                    !InEllipse(x, y + 1, rx, ry) || !InEllipse(x, y - 1, rx, ry);
                        map[new Vector2Int(x, y)] = edge ? rim : _palette.BgDeep;
                    }
                return map;
            });
        }

        /// <summary>
        /// White corner brackets around a box, tinted by the SpriteRenderer. Corners sit at
        /// x = -halfWidth and +halfWidth, y = top and bottom (pixels from the anchor, y down).
        /// </summary>
        public Sprite Brackets(int halfWidth, int top, int bottom)
        {
            return Cached($"Brackets_{halfWidth}_{top}_{bottom}", () =>
            {
                var map = new Dictionary<Vector2Int, Color32>();
                var white = new Color32(255, 255, 255, 255);
                foreach (int sx in new[] { -1, 1 })
                    foreach (int sy in new[] { -1, 1 })
                    {
                        int cx = sx * halfWidth, cy = sy < 0 ? top : bottom;
                        for (int k = 0; k < 3; k++)
                        {
                            map[new Vector2Int(cx - sx * k, cy)] = white;
                            map[new Vector2Int(cx, cy - sy * k)] = white;
                        }
                    }
                return map;
            });
        }

        /// <summary>
        /// Dithered candle light on the floor, centered on the candle flame next to a node. Pass the
        /// node pixel's x and y parity so the dither lines up with the map's own checker pattern.
        /// Every other pixel stays clear, so the floor texture still shows through.
        /// </summary>
        public Sprite Glow(bool big, int parityX, int parityY)
        {
            return Cached($"Glow_{big}_{parityX}_{parityY}", () =>
            {
                var map = new Dictionary<Vector2Int, Color32>();
                float inner = big ? 6f : 5f, outer = big ? 11f : 9f;
                for (int y = -16; y <= 10; y++)
                    for (int x = -12; x <= 30; x++)
                    {
                        float d = Mathf.Sqrt(Mathf.Pow((x - 9) / SpiralLayout.Stretch, 2f) + Mathf.Pow(y + 3, 2f));
                        int ax = x + parityX, ay = y + parityY;
                        if (d < inner)
                            map[new Vector2Int(x, y)] = (ax & 1) == 0 && (ay & 1) == 0 ? _palette.RustOrange : _palette.BgLight;
                        else if (d < outer && ((ax + ay) & 1) == 0)
                            map[new Vector2Int(x, y)] = _palette.BgLight;
                    }
                return map;
            });
        }

        /// <summary>The player figurine, standing on its anchor pixel.</summary>
        public Sprite Player => Cached("Player", () =>
        {
            var colors = new Dictionary<char, Color32> { ['1'] = _palette.OffWhite, ['2'] = _palette.WarmGold, ['3'] = _palette.AmberOrange, ['o'] = _palette.BgDeep };
            var map = FromRows(PlayerRows, colors, -(PlayerRows[0].Length / 2), -PlayerRows.Length);
            Outline(map, _palette.BgDeep);
            return map;
        });

        /// <summary>The "you are here" arrow; its tip sits on the anchor pixel.</summary>
        public Sprite Arrow => Cached("Arrow", () =>
        {
            var colors = new Dictionary<char, Color32> { ['1'] = _palette.OffWhite };
            var map = FromRows(ArrowRows, colors, -(ArrowRows[0].Length / 2), -ArrowRows.Length);
            Outline(map, _palette.BgDeep);
            return map;
        });

        /// <summary>Destroy every texture and sprite made by this instance.</summary>
        public void Release()
        {
            foreach (var obj in _created)
                if (obj != null) Object.Destroy(obj);
            _created.Clear();
            _cache.Clear();
            _candleFrames = null;
        }

        private Sprite Cached(string key, System.Func<Dictionary<Vector2Int, Color32>> build)
        {
            if (_cache.TryGetValue(key, out Sprite sprite)) return sprite;
            sprite = ToSprite(build(), key);
            _cache[key] = sprite;
            return sprite;
        }

        private Sprite ToSprite(Dictionary<Vector2Int, Color32> pixels, string name)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var p in pixels.Keys)
            {
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            }
            int w = maxX - minX + 1, h = maxY - minY + 1;

            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
            };
            var data = new Color32[w * h];
            foreach (var kv in pixels)
                data[(maxY - kv.Key.y) * w + (kv.Key.x - minX)] = kv.Value;
            texture.SetPixels32(data);
            texture.Apply(false, true);

            // Pivot on the bottom-left corner of the anchor pixel (0, 0), which is texel (-minX, maxY).
            var pivot = new Vector2(-minX / (float)w, maxY / (float)h);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), pivot, SpiralLayout.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            _created.Add(texture);
            _created.Add(sprite);
            return sprite;
        }

        private static Dictionary<Vector2Int, Color32> FromRows(string[] rows, Dictionary<char, Color32> colors, int offsetX, int offsetY)
        {
            var map = new Dictionary<Vector2Int, Color32>();
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] != '.' && colors.TryGetValue(rows[y][x], out Color32 c))
                        map[new Vector2Int(offsetX + x, offsetY + y)] = c;
            return map;
        }

        private static void Outline(Dictionary<Vector2Int, Color32> map, Color32 color)
        {
            foreach (var p in new List<Vector2Int>(map.Keys))
                foreach (var d in Neighbours)
                    if (!map.ContainsKey(p + d)) map[p + d] = color;
        }

        private static bool InEllipse(int x, int y, float rx, float ry) => (x / rx) * (x / rx) + (y / ry) * (y / ry) <= 1f;
    }
}
