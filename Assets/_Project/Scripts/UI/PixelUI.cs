using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RhythmRogue.UI
{
    /// <summary>
    /// Builds UI on the 384x216 art grid of a 1920x1080 canvas, so one art pixel is 5 canvas units.
    /// Positions and sizes are in art pixels from the top left of the parent. Boxes, glyphs and text
    /// come out as crisp pixel art in any of the area's colours, without needing sprites on disk.
    /// </summary>
    public static class PixelUI
    {
        /// <summary>Canvas units per art pixel (1920 / 384).</summary>
        public const float Scale = 5f;

        /// <summary>m5x7 at this size draws one font pixel per art pixel.</summary>
        public const int BodySize = 80;

        /// <summary>m6x11plus at this size draws one font pixel per art pixel.</summary>
        public const int TitleSize = 90;

        private const float SpritePixelsPerUnit = 20f; // 1 texture pixel = 5 canvas units at the default 100 reference PPU

        private static readonly Dictionary<(Color32, Color32), Sprite> BoxSprites = new();
        private static readonly Dictionary<string, Sprite> GlyphSprites = new();

        /// <summary>An empty RectTransform at (x, y) art pixels from the parent's top left.</summary>
        public static RectTransform Place(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            Move(rt, x, y);
            rt.sizeDelta = new Vector2(w * Scale, h * Scale);
            return rt;
        }

        /// <summary>Move a placed element to (x, y) art pixels from its parent's top left.</summary>
        public static void Move(RectTransform rt, float x, float y) => rt.anchoredPosition = new Vector2(x * Scale, -y * Scale);

        /// <summary>Resize a placed element, in art pixels.</summary>
        public static void Resize(RectTransform rt, float w, float h) => rt.sizeDelta = new Vector2(w * Scale, h * Scale);

        /// <summary>A sprite stretched over an art-pixel rectangle.</summary>
        public static Image Picture(RectTransform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            Image img = Place(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A solid rectangle.</summary>
        public static Image Rect(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            Image img = Place(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>A filled box with a 1 px outline and its corner pixels left out, so it reads as rounded.</summary>
        public static Image Box(RectTransform parent, string name, float x, float y, float w, float h, Color fill, Color outline)
        {
            Image img = Place(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = BoxSprite(fill, outline);
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// A small pixel glyph from text rows, top row first. Each character is looked up in
        /// <paramref name="keys"/> and painted with the colour at the same index; any other character is clear.
        /// </summary>
        public static Image Glyph(RectTransform parent, string name, float x, float y, string[] rows, string keys, params Color[] colors)
        {
            Image img = Place(parent, name, x, y, rows[0].Length, rows.Length).gameObject.AddComponent<Image>();
            img.sprite = GlyphSprite(rows, keys, colors);
            img.raycastTarget = false;
            return img;
        }

        /// <summary>One line of text whose capital letters start at <paramref name="capTop"/> art pixels.</summary>
        public static Text Label(RectTransform parent, string name, string text, float x, float capTop, bool title, Color color)
        {
            Font font = FontFor(title);
            int size = title ? TitleSize : BodySize;
            RectTransform rt = Place(parent, name, x, 0f, Mathf.Ceil(Measure(text, title)) + 1f, title ? 16f : 12f);
            rt.anchoredPosition = new Vector2(x * Scale, -(capTop * Scale - CapOffset(title)));

            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.UpperLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        /// <summary>Width of a line of text in art pixels, including the spacing after the last letter.</summary>
        public static float Measure(string text, bool title)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            Font font = FontFor(title);
            int size = title ? TitleSize : BodySize;
            font.RequestCharactersInTexture(text, size);
            int advance = 0;
            foreach (char c in text)
                if (font.GetCharacterInfo(c, out CharacterInfo info, size)) advance += info.advance;
            return advance / Scale;
        }

        /// <summary>Split text into lines no wider than <paramref name="maxWidth"/> art pixels, breaking at spaces.</summary>
        public static List<string> Wrap(string text, float maxWidth, bool title)
        {
            var lines = new List<string>();
            string current = "";
            foreach (string word in (text ?? "").Split(' '))
            {
                string next = current.Length == 0 ? word : current + " " + word;
                if (current.Length > 0 && Measure(next, title) > maxWidth)
                {
                    lines.Add(current);
                    current = word;
                }
                else current = next;
            }
            if (current.Length > 0) lines.Add(current);
            return lines;
        }

        private static Font FontFor(bool title) => title ? UIHelpers.GetTitleFont() : UIHelpers.GetBodyFont();

        // Legacy Text puts the first baseline one font ascent below the top of its rect, so the capitals
        // start (ascent - cap height) below it. Ascent as a share of the font size, from the font files
        // (m5x7: 682/1024, m6x11plus: 960/1152). Tune these if text sits a pixel too high or low.
        private const float BodyAscent = 0.666f;
        private const float TitleAscent = 0.8333f;

        private static float CapOffset(bool title) =>
            title ? TitleSize * TitleAscent - 11 * Scale : BodySize * BodyAscent - 7 * Scale;

        private static Sprite BoxSprite(Color fill, Color outline)
        {
            var key = ((Color32)fill, (Color32)outline);
            if (BoxSprites.TryGetValue(key, out Sprite sprite)) return sprite;

            Color32 f = fill, o = outline, clear = new(0, 0, 0, 0);
            var texture = NewTexture(3, 3, "PixelBox");
            texture.SetPixels32(new[] { clear, o, clear, o, f, o, clear, o, clear });
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f),
                SpritePixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(1, 1, 1, 1));
            BoxSprites[key] = sprite;
            return sprite;
        }

        private static Sprite GlyphSprite(string[] rows, string keys, Color[] colors)
        {
            string key = string.Join("/", rows) + "|" + keys;
            foreach (Color c in colors) key += "|" + ColorUtility.ToHtmlStringRGBA(c);
            if (GlyphSprites.TryGetValue(key, out Sprite sprite)) return sprite;

            int w = rows[0].Length, h = rows.Length;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int k = x < rows[y].Length ? keys.IndexOf(rows[y][x]) : -1;
                    pixels[(h - 1 - y) * w + x] = k >= 0 && k < colors.Length ? (Color32)colors[k] : new Color32(0, 0, 0, 0);
                }

            var texture = NewTexture(w, h, "PixelGlyph");
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), SpritePixelsPerUnit);
            GlyphSprites[key] = sprite;
            return sprite;
        }

        private static Texture2D NewTexture(int w, int h, string name) =>
            new(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
    }
}
