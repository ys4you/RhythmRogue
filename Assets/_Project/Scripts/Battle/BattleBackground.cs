using UnityEngine;
using RhythmRogue.Core;
using RhythmRogue.Data;
using RhythmRogue.Util;
using RhythmRogue.Util.Random;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// Draws an area's battle background behind the fight, built in code from a
    /// <see cref="BattleBackgroundTheme"/>: its optional prefab plus its layers. Everything sits on the
    /// camera centre, snapped to the pixel grid, far behind the lanes and characters. Beat layers read
    /// the Conductor's song position, so they never drift and follow tempo changes; time layers loop on
    /// their own clock. Flicker layers step at uneven times and can flare on the beat; scroll layers
    /// drift smoothly and wrap around with a copy filling the gap.
    /// </summary>
    [DisallowMultipleComponent]
    public class BattleBackground : MonoBehaviour
    {
        /// <summary>Sorting order of the back layer. Far behind the lane backdrop (-1), characters (0) and receptors (1).</summary>
        public const int BaseSortingOrder = -1000;

        private const float PixelsPerUnit = 32f;
        private const int FlickerSeed = 0x464C4B;

        private BattleBackgroundTheme.Layer[] _layers;
        private SpriteRenderer[] _renderers;
        private Vector3[] _homes;
        private int[] _flickerFrames;
        private float[] _flickerTimers;
        // Cosmetic only: its own stream, so it never shifts the run seed's streams.
        private readonly ISeededRandom _flickerRandom = new SeededRandom(FlickerSeed);
        private IConductor _conductor;
        private float _clock;

        /// <summary>Builds the background for <paramref name="theme"/>. Returns null when there is nothing to draw.</summary>
        public static BattleBackground Create(BattleBackgroundTheme theme, IConductor conductor)
        {
            bool hasLayers = theme != null && theme.layers != null && theme.layers.Length > 0;
            if (!hasLayers && (theme == null || theme.prefab == null)) return null;

            Camera cam = Camera.main;
            if (cam != null) cam.backgroundColor = theme.edgeColor;

            var root = new GameObject($"BattleBackground_{theme.name}");
            root.transform.position = SnappedCentre(cam);

            var view = root.AddComponent<BattleBackground>();
            view.Build(theme, conductor);
            return view;
        }

        /// <summary>
        /// Spawns the theme's prefab, then one sprite child per layer, back to front. Layers without frames
        /// are skipped. A scroll layer gets a second copy one screen width to its left.
        /// </summary>
        private void Build(BattleBackgroundTheme theme, IConductor conductor)
        {
            if (theme.prefab != null)
            {
                GameObject instance = Instantiate(theme.prefab, transform, false);
                instance.name = theme.prefab.name;
            }

            _conductor = conductor;
            _layers = theme.layers ?? new BattleBackgroundTheme.Layer[0];
            _renderers = new SpriteRenderer[_layers.Length];
            _homes = new Vector3[_layers.Length];
            _flickerFrames = new int[_layers.Length];
            _flickerTimers = new float[_layers.Length];

            for (int i = 0; i < _layers.Length; i++)
            {
                BattleBackgroundTheme.Layer layer = _layers[i];
                if (layer == null || layer.frames == null || layer.frames.Length == 0 || layer.frames[0] == null)
                {
                    GameLog.Warn($"[BattleBackground] {theme.name}: layer {i} has no frames, skipped.");
                    continue;
                }

                SpriteRenderer sr = CreateRenderer(layer.name, transform, layer.frames[0], BaseSortingOrder + i);
                _renderers[i] = sr;
                _homes[i] = Home(layer);
                sr.transform.localPosition = _homes[i];

                if (layer.animation == BackgroundAnimation.Scroll)
                {
                    SpriteRenderer copy = CreateRenderer($"{layer.name}_Wrap", sr.transform, layer.frames[0], sr.sortingOrder);
                    copy.transform.localPosition = new Vector3(-BattleBackgroundTheme.Width / PixelsPerUnit, 0f, 0f);
                }
            }
        }

        /// <summary>Creates a child sprite renderer at the given sorting order.</summary>
        private static SpriteRenderer CreateRenderer(string name, Transform parent, Sprite sprite, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            float beats = _conductor != null && _conductor.IsPlaying ? Mathf.Max(0f, _conductor.SongPositionInBeats) : 0f;

            for (int i = 0; i < _renderers.Length; i++)
            {
                SpriteRenderer sr = _renderers[i];
                if (sr == null) continue;

                BattleBackgroundTheme.Layer layer = _layers[i];
                if (layer.animation == BackgroundAnimation.Scroll)
                {
                    sr.transform.localPosition = _homes[i] + ScrollOffset(layer, _clock);
                    continue;
                }
                if (layer.frames.Length < 2) continue;

                int index = layer.animation == BackgroundAnimation.Flicker ? FlickerIndex(i, beats) : FrameIndex(layer, beats, _clock);
                Sprite frame = layer.frames[index];
                if (frame != null && sr.sprite != frame) sr.sprite = frame;
            }
        }

        /// <summary>
        /// The frame a flicker layer shows: one step up or down at uneven times, like a flame growing and
        /// shrinking. With Flare On Beat the last frame is saved for the flare right after each beat.
        /// </summary>
        private int FlickerIndex(int i, float beats)
        {
            BattleBackgroundTheme.Layer layer = _layers[i];
            int last = layer.frames.Length - 1;
            if (layer.flareOnBeat && IsFlashing(layer, beats)) return last;

            _flickerTimers[i] -= Time.deltaTime;
            if (_flickerTimers[i] <= 0f)
            {
                _flickerTimers[i] = layer.frameSeconds * _flickerRandom.Range(0.5f, 1.5f);
                int top = layer.flareOnBeat ? last - 1 : last;
                int step = _flickerRandom.Chance(0.5f) ? -1 : 1;
                _flickerFrames[i] = Mathf.Clamp(_flickerFrames[i] + step, 0, top);
            }
            return _flickerFrames[i];
        }

        /// <summary>
        /// Where a scroll layer sits at this clock time, wrapped every screen width. It moves smoothly between
        /// pixels (the battle camera draws at screen resolution), so drifting clouds glide instead of stepping.
        /// </summary>
        private static Vector3 ScrollOffset(BattleBackgroundTheme.Layer layer, float seconds)
        {
            float pixels = Mathf.Repeat(seconds * layer.scrollSpeed, BattleBackgroundTheme.Width);
            return new Vector3(pixels / PixelsPerUnit, 0f, 0f);
        }

        /// <summary>
        /// Where a layer sits so its frames' top-left corner lands exactly on <c>topLeft</c>. Uses the sprite's
        /// own pivot, so the frame lines up with the pixel grid whatever pivot Unity gave it.
        /// </summary>
        private static Vector3 Home(BattleBackgroundTheme.Layer layer)
        {
            Sprite frame = layer.frames[0];
            float x = layer.topLeft.x + frame.pivot.x - BattleBackgroundTheme.Width * 0.5f;
            float y = BattleBackgroundTheme.Height * 0.5f - layer.topLeft.y - (frame.rect.height - frame.pivot.y);
            return new Vector3(x / PixelsPerUnit, y / PixelsPerUnit, 0f);
        }

        /// <summary>True right after a beat, for the layer's flash length.</summary>
        private static bool IsFlashing(BattleBackgroundTheme.Layer layer, float beats) =>
            beats > 0f && beats - Mathf.Floor(beats) < layer.flashLength;

        /// <summary>The frame a layer shows at this song position (in beats) and clock time (in seconds).</summary>
        private static int FrameIndex(BattleBackgroundTheme.Layer layer, float beats, float seconds)
        {
            int count = layer.frames.Length;
            switch (layer.animation)
            {
                case BackgroundAnimation.BeatLoop:
                    return Mathf.FloorToInt(beats / Mathf.Max(1, layer.beatsPerFrame)) % count;
                case BackgroundAnimation.BeatFlash:
                    return IsFlashing(layer, beats) ? 1 : 0;
                case BackgroundAnimation.TimeLoop:
                    return Mathf.FloorToInt(seconds / Mathf.Max(0.01f, layer.frameSeconds)) % count;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// World position of a pixel on the 384x216 background, counted from its top-left corner: the
        /// pixel's left edge and bottom edge. Matches where the layers are drawn, so characters can
        /// stand on the art.
        /// </summary>
        public static Vector3 ScreenPixelToWorld(Vector2Int pixel)
        {
            float x = pixel.x - BattleBackgroundTheme.Width * 0.5f;
            float y = BattleBackgroundTheme.Height * 0.5f - pixel.y - 1f;
            return SnappedCentre(Camera.main) + new Vector3(x / PixelsPerUnit, y / PixelsPerUnit, 0f);
        }

        /// <summary>The camera's centre rounded to the pixel grid, so the layers line up with the Pixel Perfect Camera.</summary>
        private static Vector3 SnappedCentre(Camera cam)
        {
            Vector3 p = cam != null ? cam.transform.position : Vector3.zero;
            return new Vector3(Mathf.Round(p.x * PixelsPerUnit) / PixelsPerUnit, Mathf.Round(p.y * PixelsPerUnit) / PixelsPerUnit, 0f);
        }
    }
}
