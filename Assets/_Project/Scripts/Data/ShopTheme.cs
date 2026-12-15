using UnityEngine;
using RhythmRogue.Core.Audio;

namespace RhythmRogue.Data
{
    /// <summary>
    /// Everything that makes one area's shop look like that area: the painted scene, where the
    /// goods, the merchant and the leave sign stand on it, the area's colours for the shop UI and
    /// its music. Positions are in art pixels on the 384x216 scene, from the top left.
    /// Areas without a ShopTheme show the plain card shop.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopTheme", menuName = "RhythmRogue/Data/Shop Theme")]
    public class ShopTheme : ScriptableObject
    {
        /// <summary>Width of the shop scene in art pixels.</summary>
        public const int ArtWidth = 384;

        /// <summary>Height of the shop scene in art pixels.</summary>
        public const int ArtHeight = 216;

        [Header("Scene (384x216)")]
        [Tooltip("Everything behind the merchant: sky, village, wagon.")]
        public Sprite back;
        [Tooltip("The merchant, drawn between back and front. Empty = no merchant yet.")]
        public Sprite merchant;
        [Tooltip("Second idle frame, same size: he dips 1 pixel and the bell swings. Shown for the first half of " +
                 "every beat of the shop music. Empty = he stands still.")]
        public Sprite merchantBeat;
        [Tooltip("Top-left corner of the merchant sprite, in art pixels.")]
        public Vector2Int merchantPosition = new(178, 89);
        [Tooltip("Everything in front of the merchant: the table, lantern and foreground leaves.")]
        public Sprite front;

        [Header("Animation")]
        [Tooltip("Small animated layers drawn over the back, behind the merchant and the front: flickering flames and " +
                 "the like. Same settings as battle background layers; the beat comes from the shop's tempo below. " +
                 "Scroll layers aren't supported here and stay still.")]
        public BattleBackgroundTheme.Layer[] animatedLayers = new BattleBackgroundTheme.Layer[0];

        [Header("Music")]
        [Tooltip("The merchant's theme in this area. None = the area's map music keeps playing.")]
        public MusicTrack music = MusicTrack.None;
        [Tooltip("Tempo of the music above. The selected item bobs and the animated layers flash to it. " +
                 "Only used when music is set; otherwise the map's tempo is used.")]
        [Min(1f)] public float bpm = 87f;

        [Header("Layout (art pixels from the top left)")]
        [Tooltip("Centre x of each spot on the table, left to right. One per item on sale.")]
        public int[] goodsX = { 82, 142, 262 };
        [Tooltip("The table line the goods stand on.")]
        public int tableY = 141;
        [Tooltip("Top of the price tags hanging under the table edge.")]
        public int tagY = 145;
        [Tooltip("Centre x and top y of the LEAVE sign.")]
        public Vector2Int leaveSign = new(305, 118);
        [Tooltip("Top of the info panel shown under the selected item.")]
        public int panelY = 157;
        [Tooltip("Left and right limits for the info panel.")]
        public Vector2Int panelBounds = new(66, 330);

        [Header("Colours (from the area's 8)")]
        [Tooltip("Outlines, panel fill and text on light boxes.")]
        public Color ink = new Color32(0x42, 0x33, 0x3c, 0xff);
        [Tooltip("Panel border and the LEAVE board.")]
        public Color wood = new Color32(0x9a, 0x55, 0x52, 0xff);
        [Tooltip("Tags you can't afford, the board highlight and the 'need more' line.")]
        public Color woodLight = new Color32(0xcd, 0x87, 0x69, 0xff);
        [Tooltip("Item names, the effect line and the coin.")]
        public Color gold = new Color32(0xea, 0xc3, 0x78, 0xff);
        [Tooltip("Price tags and light text.")]
        public Color paper = new Color32(0xe0, 0xf0, 0xaf, 0xff);
        public Color common = new Color32(0xe0, 0xf0, 0xaf, 0xff);
        public Color uncommon = new Color32(0x79, 0xd8, 0x6d, 0xff);
        public Color rare = new Color32(0xea, 0xc3, 0x78, 0xff);

        [Header("Relic icons")]
        [Tooltip("Relic icons are drawn in the Sanctum's 8 colours. Each entry replaces one of them, darkest first: " +
                 "#150c21, #332232, #5a2d2a, #703c67, #b15b35, #eaa44a, #f0ce6e, #fcf8f4. Empty = icons unchanged.")]
        public Color[] relicIconColors = new Color[0];

        /// <summary>The colour for a relic rarity.</summary>
        public Color RarityColor(RelicRarity rarity) => rarity switch
        {
            RelicRarity.Uncommon => uncommon,
            RelicRarity.Rare => rare,
            _ => common
        };
    }
}
