using UnityEngine;
using RhythmRogue.Core;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// Draws an area's battle background behind the fight, built in code from a
    /// <see cref="BattleBackgroundTheme"/>: its optional prefab plus its layers. Everything sits on the
    /// camera centre, snapped to the pixel grid, far behind the lanes and characters. Beat layers read
    /// the Conductor's song position, so they never drift and follow tempo changes; time layers loop on
    /// their own clock.
    /// </summary>
    [DisallowMultipleComponent]
    public class BattleBackground : MonoBehaviour
    {
        /// <summary>Sorting order of the back layer. Far behind the lane backdrop (-1), characters (0) and receptors (1).</summary>
        public const int BaseSortingOrder = -1000;

        private const float PixelsPerUnit = 32f;

        private BattleBackgroundTheme.Layer[] _layers;
        private SpriteRenderer[] _renderers;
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

        /// <summary>Spawns the theme's prefab, then one sprite child per layer, back to front. Layers without frames are skipped.</summary>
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

            for (int i = 0; i < _layers.Length; i++)
            {
                BattleBackgroundTheme.Layer layer = _layers[i];
                if (layer == null || layer.frames == null || layer.frames.Length == 0 || layer.frames[0] == null)
                {
                    GameLog.Warn($"[BattleBackground] {theme.name}: layer {i} has no frames, skipped.");
                    continue;
                }

                var go = new GameObject(layer.name);
                go.transform.SetParent(transform, false);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = layer.frames[0];
                sr.sortingOrder = BaseSortingOrder + i;
                _renderers[i] = sr;
            }
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            float beats = _conductor != null && _conductor.IsPlaying ? Mathf.Max(0f, _conductor.SongPositionInBeats) : 0f;

            for (int i = 0; i < _renderers.Length; i++)
            {
                SpriteRenderer sr = _renderers[i];
                if (sr == null || _layers[i].frames.Length < 2) continue;

                Sprite frame = _layers[i].frames[FrameIndex(_layers[i], beats, _clock)];
                if (frame != null && sr.sprite != frame) sr.sprite = frame;
            }
        }

        /// <summary>The frame a layer shows at this song position (in beats) and clock time (in seconds).</summary>
        private static int FrameIndex(BattleBackgroundTheme.Layer layer, float beats, float seconds)
        {
            int count = layer.frames.Length;
            switch (layer.animation)
            {
                case BackgroundAnimation.BeatLoop:
                    return Mathf.FloorToInt(beats / Mathf.Max(1, layer.beatsPerFrame)) % count;
                case BackgroundAnimation.BeatFlash:
                    return beats > 0f && beats - Mathf.Floor(beats) < layer.flashLength ? 1 : 0;
                case BackgroundAnimation.TimeLoop:
                    return Mathf.FloorToInt(seconds / Mathf.Max(0.01f, layer.frameSeconds)) % count;
                default:
                    return 0;
            }
        }

        /// <summary>The camera's centre rounded to the pixel grid, so the layers line up with the Pixel Perfect Camera.</summary>
        private static Vector3 SnappedCentre(Camera cam)
        {
            Vector3 p = cam != null ? cam.transform.position : Vector3.zero;
            return new Vector3(Mathf.Round(p.x * PixelsPerUnit) / PixelsPerUnit, Mathf.Round(p.y * PixelsPerUnit) / PixelsPerUnit, 0f);
        }
    }
}
