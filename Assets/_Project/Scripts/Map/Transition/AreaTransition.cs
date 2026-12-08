using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RhythmRogue.Core;
using RhythmRogue.Data;
using RhythmRogue.Util;
using GameAudio = RhythmRogue.Core.Audio.AudioSettings;

namespace RhythmRogue.Map
{
    /// <summary>
    /// Plays the "Note hits" transition between two areas and hands over to the new area's map. It
    /// takes a picture of the current scene, then loads the map scene behind its overlay during the
    /// still opening bar (so the loading hitch can't be seen), takes a picture of the new map on its
    /// whole-map view, and plays exit, swap and enter on the new area's map tempo, with a blip per hit. When it ends, the map camera steps in to the player as on a new
    /// run. It outlives the scene change; start it with <see cref="Play"/>.
    /// </summary>
    public sealed class AreaTransition : MonoBehaviour
    {
        private const int OverlaySortingOrder = 9000; // Above every screen, under the fade (9999) and the CRT overlay (10000).
        private const double LeadSeconds = 0.1;
        private const float MapTimeoutSeconds = 15f;
        private const float SquareVolume = 0.35f, TriangleVolume = 0.45f;
        private static readonly int[] BlipNotes = { 72, 76, 79, 84 };

        private static AreaTransition s_instance;

        private NoteHitsEffect _effect;
        private AsyncOperation _load;
        private double _startReal, _startDsp;
        private bool _running;
        private float _sfxGain = 1f;
        private Image _border;
        private RawImage _screen;
        private Texture2D _texture;
        private readonly List<AudioClip> _clips = new();

        /// <summary>True while a transition is on screen. The map ignores node picks meanwhile.</summary>
        public static bool IsPlaying => s_instance != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_instance = null;

        /// <summary>
        /// Plays the transition from <paramref name="from"/> to <paramref name="to"/>, starting from a
        /// picture of <paramref name="exit"/>, and ends on the map scene. The run must already point at
        /// the new area (RunState.EnterNextArea). Falls back to the plain fade to the map when an area
        /// has no map theme (its 8 colours) or there is no camera.
        /// </summary>
        public static void Play(Area from, Area to, TransitionCaptureSource exit)
        {
            if (s_instance != null) return;

            if (from == null || to == null || from.mapTheme == null || to.mapTheme == null || exit == null || exit.Camera == null)
            {
                GameLog.Warn("[AreaTransition] An area has no map theme or there is no camera; using the plain fade to the map.");
                GoToMapPlain();
                return;
            }

            var go = new GameObject("AreaTransition");
            DontDestroyOnLoad(go);
            s_instance = go.AddComponent<AreaTransition>();
            s_instance.StartCoroutine(s_instance.Run(from, to, exit));
        }

        private float Now => (float)(Time.realtimeSinceStartupAsDouble - _startReal);

        private IEnumerator Run(Area from, Area to, TransitionCaptureSource exit)
        {
            Color32[] fromPalette = PaletteOf(from.mapTheme), toPalette = PaletteOf(to.mapTheme);
            float beat = 60f / Mathf.Max(1f, to.mapTheme.bpm);
            _sfxGain = GameAudio.ToLinearGain(GameAudio.MasterVolume) * GameAudio.ToLinearGain(GameAudio.SfxVolume);

            TransitionPicture exitPicture = null;
            yield return TransitionCapture.Capture(exit, fromPalette, p => exitPicture = p);
            if (exitPicture == null)
            {
                GameLog.Warn("[AreaTransition] Could not take the exit picture; using the plain fade to the map.");
                GoToMapPlain();
                Destroy(gameObject);
                yield break;
            }

            _effect = new NoteHitsEffect(fromPalette, toPalette, exitPicture, beat);
            CreateOverlay();

            _startReal = Time.realtimeSinceStartupAsDouble + LeadSeconds;
            _startDsp = UnityEngine.AudioSettings.dspTime + LeadSeconds;
            for (int k = 0; k < 4; k++)
            {
                ScheduleBlip(_effect.ExitHit(k), BlipNotes[k], true);
                ScheduleBlip(_effect.SwapStart + k * beat, BlipNotes[k] - 12, false);
            }
            _running = true;

            // The map scene comes in right away, while the overlay still shows a still picture, so its
            // loading hitch can't be seen. It waits behind the overlay on its whole-map view.
            SpiralMapCamera.HoldWholeMap = true;
            _load = SceneManager.LoadSceneAsync(SceneTransitionManager.MAP_SCENE);
            if (_load == null)
            {
                GameLog.Error("[AreaTransition] Could not load the map scene.");
                Destroy(gameObject);
                yield break;
            }

            yield return _effect.PrepareExit();
            while (!_load.isDone) yield return null;

            // Wait until the map camera sits on the whole map, then take the new map's picture.
            float giveUp = Now + MapTimeoutSeconds;
            SpiralMapCamera mapCamera = FindFirstObjectByType<SpiralMapCamera>();
            while (mapCamera == null || !mapCamera.IsShowingWholeMap)
            {
                if (Now > giveUp)
                {
                    GameLog.Warn("[AreaTransition] The map camera never showed the whole map; ending the transition early.");
                    Destroy(gameObject);
                    yield break;
                }
                yield return null;
                mapCamera = FindFirstObjectByType<SpiralMapCamera>();
            }
            yield return null;

            var view = FindFirstObjectByType<SpiralMapView>();
            var mapSource = new TransitionCaptureSource
            {
                Camera = mapCamera.GetComponent<Camera>(),
                Size = mapCamera.WholeMapResolution,
                PixelsPerUnit = SpiralLayout.PixelsPerUnit,
            };
            if (view != null && view.PlayerMarker != null) mapSource.Player.AddRange(view.PlayerMarker.GetComponentsInChildren<Renderer>());

            TransitionPicture mapPicture = null;
            yield return TransitionCapture.Capture(mapSource, toPalette, p => mapPicture = p);
            if (mapPicture == null)
            {
                GameLog.Warn("[AreaTransition] Could not take the map picture; ending the transition early.");
                Destroy(gameObject);
                yield break;
            }
            yield return _effect.PrepareEnter(mapPicture);

            // Clear the preparation garbage now, while nothing moves yet, rather than during the effect.
            if (Now < _effect.QuietUntil) System.GC.Collect();

            // The enter starts on the next free bar line: 3 bars in, later when loading was slow.
            float enterStart = 3f * _effect.Bar;
            while (enterStart < Now + 0.05f) enterStart += _effect.Bar;
            _effect.EnterStart = enterStart;
            for (int k = 0; k < 4; k++) ScheduleBlip(_effect.EnterHit(k), BlipNotes[k] - 2, true);

            while (Now < _effect.EndTime) yield return null;
            Destroy(gameObject);
        }

        private void LateUpdate()
        {
            if (!_running) return;
            Color32[] pixels = _effect.Render(Now, out int width, out int height, out Color32 border);
            Show(pixels, width, height, border);
        }

        private void OnDestroy()
        {
            if (s_instance == this) s_instance = null;
            SpiralMapCamera.HoldWholeMap = false;
            if (_texture != null) Destroy(_texture);
            foreach (AudioClip clip in _clips)
                if (clip != null) Destroy(clip);
        }

        // ------------------------------------------------------------
        // Overlay
        // ------------------------------------------------------------

        /// <summary>A full-screen canvas: a border in the current background colour, with the effect in the middle at a whole-number scale.</summary>
        private void CreateOverlay()
        {
            var canvasGO = new GameObject("Overlay", typeof(RectTransform));
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = OverlaySortingOrder;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            canvasGO.AddComponent<GraphicRaycaster>(); // Blocks clicks to the screens underneath.

            _border = NewChild<Image>(canvasGO.transform, "Border");
            var borderRect = _border.rectTransform;
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.offsetMin = Vector2.zero;
            borderRect.offsetMax = Vector2.zero;
            _border.raycastTarget = true;

            _screen = NewChild<RawImage>(canvasGO.transform, "Screen");
            var screenRect = _screen.rectTransform;
            screenRect.anchorMin = screenRect.anchorMax = new Vector2(0.5f, 0.5f);
            screenRect.pivot = new Vector2(0.5f, 0.5f);
            screenRect.anchoredPosition = Vector2.zero;
            _screen.uvRect = new Rect(0f, 1f, 1f, -1f); // The effect's rows run top to bottom; textures run bottom to top.
            _screen.raycastTarget = false;
        }

        private static T NewChild<T>(Transform parent, string name) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(parent, false);
            return go.GetComponent<T>();
        }

        private void Show(Color32[] pixels, int width, int height, Color32 border)
        {
            if (_texture == null || _texture.width != width || _texture.height != height)
            {
                if (_texture != null) Destroy(_texture);
                _texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
                _screen.texture = _texture;
            }

            _texture.SetPixels32(pixels);
            _texture.Apply(false);

            int scale = Mathf.Max(1, Mathf.Min(Screen.width / width, Screen.height / height));
            _screen.rectTransform.sizeDelta = new Vector2(width * scale, height * scale);
            _border.color = border;
        }

        // ------------------------------------------------------------
        // Sound
        // ------------------------------------------------------------

        /// <summary>Plays a short square or triangle blip at <paramref name="at"/> seconds on the audio clock.</summary>
        private void ScheduleBlip(float at, int midiNote, bool square)
        {
            AudioClip clip = MakeBlip(midiNote, square);
            _clips.Add(clip);
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.clip = clip;
            source.volume = (square ? SquareVolume : TriangleVolume) * _sfxGain;
            source.PlayScheduled(_startDsp + at);
        }

        private static AudioClip MakeBlip(int midiNote, bool square)
        {
            int rate = UnityEngine.AudioSettings.outputSampleRate;
            int length = Mathf.Max(1, Mathf.RoundToInt(rate * (square ? 0.14f : 0.2f)));
            float frequency = 440f * Mathf.Pow(2f, (midiNote - 69) / 12f);
            float attack = 0.005f * rate;

            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float phase = i * frequency / rate % 1f;
                float wave = square ? (phase < 0.5f ? 1f : -1f) : 1f - 4f * Mathf.Abs(phase - 0.5f);
                float envelope = Mathf.Min(1f, i / attack) * (1f - i / (float)length);
                data[i] = wave * envelope * 0.5f;
            }

            AudioClip clip = AudioClip.Create($"TransitionBlip{midiNote}", length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------

        /// <summary>A map theme's 8 colours in slot order, dark to light; slot 0 is the area's background.</summary>
        private static Color32[] PaletteOf(MapTheme theme) => new Color32[]
        {
            theme.bgDeep, theme.bgSurface, theme.shadow, theme.bgLight,
            theme.rustOrange, theme.amberOrange, theme.warmGold, theme.offWhite,
        };

        private static void GoToMapPlain()
        {
            var tm = SceneTransitionManager.Instance;
            if (tm != null) tm.GoToMap();
            else SceneManager.LoadScene(SceneTransitionManager.MAP_SCENE);
        }
    }
}
