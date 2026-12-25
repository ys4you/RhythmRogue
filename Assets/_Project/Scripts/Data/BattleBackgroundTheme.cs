using UnityEngine;

namespace RhythmRogue.Data
{
    /// <summary>How one battle background layer changes frames.</summary>
    public enum BackgroundAnimation
    {
        Static,
        BeatLoop,
        BeatFlash,
        TimeLoop,
        Flicker,
        Scroll,
    }

    /// <summary>
    /// One area's battle background: a stack of 384x216 layers drawn behind the fight, back to front.
    /// A layer's frames can also be a smaller crop, placed by its top-left pixel.
    /// Layers that move (a rotating sigil, a bobbing crowd, flames) are their own layer with a few
    /// frames, so animation is a frame swap and every pixel stays on the area's 8 colours. Drifting
    /// layers like clouds scroll smoothly instead. Parts that
    /// need their own scripts, like the Ritual Chamber's flickering fires, go in the optional prefab.
    /// A new area is a new asset, not new code. BattleBackground in the Battle layer builds it.
    /// </summary>
    [CreateAssetMenu(fileName = "NewBattleBackground", menuName = "RhythmRogue/Data/Battle Background", order = 46)]
    public class BattleBackgroundTheme : ScriptableObject
    {
        /// <summary>Canvas size of every layer, in pixels. Matches the game's native resolution.</summary>
        public const int Width = 384;

        /// <summary>Canvas size of every layer, in pixels. Matches the game's native resolution.</summary>
        public const int Height = 216;

        /// <summary>One full-screen layer and how it animates.</summary>
        [System.Serializable]
        public class Layer
        {
            [Tooltip("Shown in the hierarchy and used by the builder to find this layer again.")]
            public string name = "Layer";

            [Tooltip("The layer's frames in order. One frame for a static layer.")]
            public Sprite[] frames;

            [Tooltip("Static: first frame only. Beat Loop: one frame every few beats. Beat Flash: second frame " +
                     "right after each beat. Time Loop: fixed frame time, ignores the music. Flicker: steps one " +
                     "frame up or down at uneven times, frames ordered dimmest to brightest. Scroll: first frame " +
                     "drifts sideways and wraps around, so it must loop seamlessly from its right edge to its left.")]
            public BackgroundAnimation animation = BackgroundAnimation.Static;

            [Tooltip("Beat Loop: beats per frame. 1 steps every beat, 2 every other beat.")]
            [Min(1)] public int beatsPerFrame = 1;

            [Tooltip("Beat Flash and Flare On Beat: how long the flash shows after each beat, in beats.")]
            [Range(0.05f, 1f)] public float flashLength = 0.25f;

            [Tooltip("Time Loop: seconds per frame. Flicker: average seconds per step.")]
            [Min(0.01f)] public float frameSeconds = 0.15f;

            [Tooltip("Flicker: show the last frame right after each beat, a flare on the beat. The flicker " +
                     "itself then only uses the other frames.")]
            public bool flareOnBeat;

            [Tooltip("Scroll: speed in pixels per second. Positive moves left to right.")]
            public float scrollSpeed = 2f;

            [Tooltip("Where the frames' top-left corner sits on the 384x216 screen, in pixels. Lets a layer use " +
                     "frames smaller than the screen. Leave at 0, 0 for full-screen frames.")]
            public Vector2Int topLeft;
        }

        [Tooltip("Drawn back to front: the first layer is the furthest back.")]
        public Layer[] layers;

        [Tooltip("Optional hand-built background, spawned on the camera centre. Use it for parts that need " +
                 "their own scripts, like the Ritual Chamber's fires. It keeps its own sorting orders; the " +
                 "layers sit at -1000 and up, so they draw behind it.")]
        public GameObject prefab;

        [Tooltip("Camera clear colour. Screen shake shows it at the screen edge for a moment, so use the " +
                 "area's darkest colour to stay on palette.")]
        public Color edgeColor = new Color32(0x15, 0x0c, 0x21, 0xff);

        [Header("Characters")]
        [Tooltip("Where the player stands, in pixels on the 384x216 screen from the top-left: x is his centre, " +
                 "y is the row his feet are on. Leave at 0, 0 to stand him opposite the enemy.")]
        public Vector2Int playerFeet;

        [Tooltip("Where the enemy stands, same units as Player Feet. Leave at 0, 0 to keep the enemy where " +
                 "it is placed in the battle scene.")]
        public Vector2Int enemyFeet;

        /// <summary>True when this background sets its own player position.</summary>
        public bool HasPlayerFeet => playerFeet != Vector2Int.zero;

        /// <summary>True when this background sets its own enemy position.</summary>
        public bool HasEnemyFeet => enemyFeet != Vector2Int.zero;

        /// <summary>A palette colour and the colour one step lighter, for the spot light.</summary>
        [System.Serializable]
        public struct ColorStep
        {
            public Color from;
            public Color to;
        }

        [Header("Spot Light")]
        [Tooltip("For enemies with Spot Light on: each palette colour and the colour one step lighter. Inside the " +
                 "light behind the enemy, every background pixel swaps to its lighter colour; colours not listed " +
                 "stay as they are. Up to 16 steps. Leave empty and this area has no spot light.")]
        public ColorStep[] spotLightSteps;

        /// <summary>True when this area has a lighter-colour table for the spot light.</summary>
        public bool HasSpotLight => spotLightSteps != null && spotLightSteps.Length > 0;
    }
}
