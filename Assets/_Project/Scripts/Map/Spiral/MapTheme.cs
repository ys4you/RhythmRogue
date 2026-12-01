using UnityEngine;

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
        /// <summary>Drawn icons for one node type. Empty slots fall back to the generated icon.</summary>
        [System.Serializable]
        public class NodeIcons
        {
            public NodeType type;
            [Tooltip("Shown when the node can be picked. Pivot one pixel below the icon's bottom center.")]
            public Sprite reachable;
            [Tooltip("Shown when the node isn't on the player's path yet.")]
            public Sprite locked;
            [Tooltip("Shown after the node is cleared.")]
            public Sprite visited;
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

        [Header("Beat")]
        [Tooltip("Tempo the map pulses to. The map music has no beat grid, so set it by ear.")]
        [Min(1f)] public float bpm = 100f;

        [Header("Optional Drawn Sprites (empty = drawn in code)")]
        public NodeIcons[] nodeIcons;

        [Tooltip("Player figurine. Pivot on the bottom-left corner of the pixel it stands on.")]
        public Sprite playerSprite;

        /// <summary>The 8 colors as a MapPixelArt palette.</summary>
        public MapPixelArt.Palette Palette => new()
        {
            BgDeep = bgDeep, BgSurface = bgSurface, Shadow = shadow, BgLight = bgLight,
            RustOrange = rustOrange, AmberOrange = amberOrange, WarmGold = warmGold, OffWhite = offWhite,
        };

        /// <summary>The drawn icon for a node type and state, or null to use the generated one.</summary>
        public Sprite GetIcon(NodeType type, MapPixelArt.IconState state)
        {
            if (nodeIcons == null) return null;
            foreach (var set in nodeIcons)
            {
                if (set == null || set.type != type) continue;
                return state switch
                {
                    MapPixelArt.IconState.Reachable => set.reachable,
                    MapPixelArt.IconState.Visited => set.visited,
                    _ => set.locked,
                };
            }
            return null;
        }
    }
}
