using UnityEngine;
using RhythmRogue.Core.Audio;

namespace RhythmRogue.Map
{
    /// <summary>
    /// Everything that makes one area's spiral map look like that area: the painted map, the
    /// animated altar, the area's 8 colors, the map tempo and optional hand-drawn sprites.
    /// Layout and logic are shared by every area, so a new area is a new MapTheme asset, not new
    /// code. Any sprite left empty is drawn in code from the palette (see MapPixelArt).
    /// </summary>
    [CreateAssetMenu(fileName = "NewMapTheme", menuName = "RhythmRogue/Data/Map Theme", order = 45)]
    public class MapTheme : ScriptableObject
    {
        /// <summary>
        /// The grey key icon for one node type. MapPixelArt fills its greys with the area's colors
        /// (see <see cref="iconColors"/>) for each node state. Empty slots fall back to the generated icon.
        /// </summary>
        [System.Serializable]
        public class NodeIcons
        {
            public NodeType type;
            [Tooltip("Grey key icon. Import with Pivot Bottom Center, Read/Write on and no compression.")]
            public Sprite sprite;
        }

        /// <summary>
        /// Which palette color fills each grey of the key icons. The keys use 8 fixed greys, black to
        /// white, one per role, so every area can color the same icons with its own palette.
        /// </summary>
        [System.Serializable]
        public class IconColors
        {
            [Tooltip("Grey 0 (black)")] public MapPixelArt.PaletteSlot outline = MapPixelArt.PaletteSlot.BgDeep;
            [Tooltip("Grey 36")] public MapPixelArt.PaletteSlot deep = MapPixelArt.PaletteSlot.BgSurface;
            [Tooltip("Grey 73")] public MapPixelArt.PaletteSlot dark = MapPixelArt.PaletteSlot.Shadow;
            [Tooltip("Grey 109")] public MapPixelArt.PaletteSlot muted = MapPixelArt.PaletteSlot.BgLight;
            [Tooltip("Grey 146")] public MapPixelArt.PaletteSlot mid = MapPixelArt.PaletteSlot.RustOrange;
            [Tooltip("Grey 182")] public MapPixelArt.PaletteSlot light = MapPixelArt.PaletteSlot.AmberOrange;
            [Tooltip("Grey 219")] public MapPixelArt.PaletteSlot highlight = MapPixelArt.PaletteSlot.WarmGold;
            [Tooltip("Grey 255 (white)")] public MapPixelArt.PaletteSlot peak = MapPixelArt.PaletteSlot.OffWhite;

            /// <summary>The slots in key order, from black (index 0) to white (index 7).</summary>
            public MapPixelArt.PaletteSlot[] ToArray() => new[] { outline, deep, dark, muted, mid, light, highlight, peak };
        }

        [Header("Map Art")]
        [Tooltip("The painted spiral, 772 x 456 px, centered on the map root.")]
        public Sprite mapSprite;

        [Tooltip("Altar animation frames, in order. Build Spiral Map slices these from the altar sheet.")]
        public Sprite[] altarFrames;

        [Tooltip("Altar center offset from the map center, in pixels (y down).")]
        public Vector2Int altarOffset = new(0, 4);

        [Tooltip("How many altar frames play per beat. 4 frames at 4 per beat loops once every beat.")]
        [Min(1)] public int altarFramesPerBeat = 4;

        [Header("Palette (exactly 8 colors)")]
        public Color bgDeep = new Color32(0x15, 0x0c, 0x21, 0xff);
        public Color bgSurface = new Color32(0x33, 0x22, 0x32, 0xff);
        public Color shadow = new Color32(0x5a, 0x2d, 0x2a, 0xff);
        public Color bgLight = new Color32(0x70, 0x3c, 0x67, 0xff);
        public Color rustOrange = new Color32(0xb1, 0x5b, 0x35, 0xff);
        public Color amberOrange = new Color32(0xea, 0xa4, 0x4a, 0xff);
        public Color warmGold = new Color32(0xf0, 0xce, 0x6e, 0xff);
        public Color offWhite = new Color32(0xfc, 0xf8, 0xf4, 0xff);

        [Header("Music")]
        [Tooltip("Music for this area's map and the screens between fights (rest, shop, events, rewards).")]
        public MusicTrack music = MusicTrack.MapShamanic;

        [Tooltip("Tempo the map pulses to. Set it to the music's BPM.")]
        [Min(1f)] public float bpm = 100f;

        [Header("Optional Drawn Sprites (empty = drawn in code)")]
        public NodeIcons[] nodeIcons;

        [Header("Node Icon Colors")]
        [Tooltip("Which of the 8 colors fills each grey of the key icons, from black (Outline) to white (Peak).")]
        public IconColors iconColors = new();

        /// <summary>The 8 colors as a MapPixelArt palette.</summary>
        public MapPixelArt.Palette Palette => new()
        {
            BgDeep = bgDeep, BgSurface = bgSurface, Shadow = shadow, BgLight = bgLight,
            RustOrange = rustOrange, AmberOrange = amberOrange, WarmGold = warmGold, OffWhite = offWhite,
        };

        /// <summary>The drawn icon for a node type, or null to use the generated one.</summary>
        public Sprite GetIcon(NodeType type)
        {
            if (nodeIcons == null) return null;
            foreach (var set in nodeIcons)
                if (set != null && set.type == type) return set.sprite;
            return null;
        }
    }
}
