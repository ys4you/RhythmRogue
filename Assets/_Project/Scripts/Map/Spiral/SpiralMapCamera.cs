using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RhythmRogue.Map
{
    /// <summary>
    /// Map camera. Follows the player and frames the nodes they can pick next, until the player takes
    /// over to plan a route: drag, WASD or the right stick pans; the scroll wheel, Q / E, - / = or
    /// LB / RB zoom. Selecting a node, hopping, or Z (gamepad Y) goes back to following the player;
    /// Z toggles the whole map when already following. A new run shows the whole map first, then
    /// flies in to the player.
    ///
    /// Zoom always comes to rest on a whole number of screen pixels per map pixel, so the pixel art
    /// stays even, and glides smoothly between those steps. The camera sets its own orthographic
    /// size, so it switches off a Pixel Perfect Camera on the same object.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Camera))]
    public class SpiralMapCamera : MonoBehaviour
    {
        private enum Mode { Follow, Free, Overview }

        [SerializeField] private SpiralMapView _view;

        [Header("Zoom")]
        [Tooltip("Fewest map pixel rows on screen when zoomed all the way in. 180 is 6x at 1080p.")]
        [SerializeField] private int _closestRows = 180;

        [Tooltip("Fewest map pixel rows on screen while following the player. 216 is 5x at 1080p.")]
        [SerializeField] private int _followRows = 216;

        [Tooltip("Seconds one zoom step takes when the player zooms.")]
        [SerializeField] private float _zoomSeconds = 0.2f;

        [Tooltip("Shortest time between zoom steps while scrolling, so a touchpad can't race through them.")]
        [SerializeField] private float _scrollStepSeconds = 0.05f;

        [Header("Follow")]
        [Tooltip("Space kept around the player and their choices, in pixels.")]
        [SerializeField] private Vector2Int _margin = new(40, 32);

        [Tooltip("How quickly the camera catches up with the player and their choices. Higher is snappier.")]
        [SerializeField] private float _followSpeed = 5f;

        [Tooltip("How long a new run shows the whole map before flying in, in seconds.")]
        [SerializeField] private float _introSeconds = 1f;

        [Header("Pan")]
        [Tooltip("Screen pixels the mouse must move before a press turns into a drag.")]
        [SerializeField] private float _dragThreshold = 8f;

        [Tooltip("Pan speed for keys and the right stick, in screen heights per second.")]
        [SerializeField] private float _panSpeed = 1f;

        private Camera _camera;
        private Mode _mode = Mode.Follow;
        private bool _started;
        private float _introEnd = -1f;
        private float _nextScrollStep;

        // The view: the map pixel at the middle of the screen, and screen pixels per map pixel.
        private Vector2 _center;
        private float _zoom = 1f;

        // Zoom glide. The anchor is the map pixel kept under the cursor while it runs.
        private float _fromZoom = 1f, _toZoom = 1f;
        private float _zoomTime = 1f, _zoomDuration;
        private Vector2? _zoomAnchor;

        // Mouse drag.
        private bool _pressed;
        private Vector2 _pressScreen;
        private Vector2 _grab;

        /// <summary>While true the camera stays on the whole map. The area transition holds it there until it hands over.</summary>
        public static bool HoldWholeMap { get; set; }

        /// <summary>True while the player drags the map with the mouse.</summary>
        public bool IsDragging { get; private set; }

        /// <summary>True on the frame the left mouse button comes up after a press on the map that never became a drag.</summary>
        public bool ClickedThisFrame { get; private set; }

        /// <summary>True once the camera has settled on the whole map.</summary>
        public bool IsShowingWholeMap =>
            _started && _zoom == WideZoom && (_center - MapCenter).sqrMagnitude < 0.01f;

        /// <summary>Map pixels the whole-map view shows.</summary>
        public Vector2Int WholeMapResolution =>
            new(Mathf.RoundToInt(Cam.pixelWidth / (float)WideZoom), Mathf.RoundToInt(Cam.pixelHeight / (float)WideZoom));

        /// <summary>Show the whole map, or go back to following the player.</summary>
        public void SetOverview(bool on) => SetMode(on ? Mode.Overview : Mode.Follow);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => HoldWholeMap = false;

        private Camera Cam => _camera != null ? _camera : _camera = GetComponent<Camera>();
        private bool Following => HoldWholeMap || _mode != Mode.Free;
        private bool Locked => HoldWholeMap || AreaTransition.IsPlaying;
        private static Vector2 MapCenter => new(SpiralLayout.MapWidth / 2f, SpiralLayout.MapHeight / 2f);

        /// <summary>Widest whole-number zoom that still shows the whole map.</summary>
        private int WideZoom => Mathf.Max(1, Mathf.Min(Cam.pixelWidth / SpiralLayout.MapWidth, Cam.pixelHeight / SpiralLayout.MapHeight));

        /// <summary>Closest zoom the player can pick.</summary>
        private int ClosestZoom => Mathf.Max(WideZoom, Cam.pixelHeight / Mathf.Max(1, _closestRows));

        /// <summary>Closest zoom the camera uses on its own while following.</summary>
        private int FollowZoom => Mathf.Clamp(Cam.pixelHeight / Mathf.Max(1, _followRows), WideZoom, ClosestZoom);

        private void Awake() => _camera = GetComponent<Camera>();

        private void Start()
        {
            // Turned off here rather than in Awake, so it runs after the Pixel Perfect Camera's own Awake.
            var pixelPerfect = GetComponent<PixelPerfectCamera>();
            if (pixelPerfect != null) pixelPerfect.enabled = false;
            Cam.rect = new Rect(0f, 0f, 1f, 1f);

            if (_view != null) _view.OnNodeSelected += HandleNodeSelected;
        }

        private void OnDestroy()
        {
            if (_view != null) _view.OnNodeSelected -= HandleNodeSelected;
        }

        private void Update()
        {
            ClickedThisFrame = false;
            if (!_started || Locked)
            {
                _pressed = false;
                IsDragging = false;
                return;
            }
            ReadMouse();
            ReadKeys();
        }

        private void LateUpdate()
        {
            if (_view == null || !_view.IsBuilt) return;

            bool snap = !_started || HoldWholeMap;
            if (!_started)
            {
                _started = true;
                if (_view.IsNewRun)
                {
                    _mode = Mode.Overview;
                    _introEnd = Time.unscaledTime + _introSeconds;
                }
            }
            else if ((_introEnd > 0f && Time.unscaledTime >= _introEnd) || (_view.IsHopping && _mode != Mode.Follow))
            {
                SetMode(Mode.Follow);
            }

            if (Following)
            {
                bool whole = HoldWholeMap || _mode == Mode.Overview;
                int zoom = whole ? WideZoom : FitZoom();
                Vector2 target = ClampToMap(whole ? MapCenter : FocusCenter(out _), zoom);

                // A cubic ease-out over 3 / speed seconds starts as fast as the exponential follow
                // below, so the zoom and the move arrive together.
                if (snap) ZoomTo(zoom, 0f, null);
                else if (zoom != _toZoom) ZoomTo(zoom, 3f / Mathf.Max(0.01f, _followSpeed), null);

                float k = snap ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * _followSpeed);
                _center = Vector2.Lerp(_center, target, k);
            }

            StepZoom();
            if (!Following) _center = ClampToMap(_center, _zoom);
            Apply();
        }

        // ------------------------------------------------------------
        // Input
        // ------------------------------------------------------------

        private void ReadMouse()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 screen = mouse.position.ReadValue();
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (mouse.leftButton.wasPressedThisFrame && !overUI)
            {
                _pressed = true;
                _pressScreen = screen;
                _grab = ScreenToMap(screen);
            }

            if (_pressed)
            {
                if (!IsDragging && (screen - _pressScreen).sqrMagnitude > _dragThreshold * _dragThreshold)
                {
                    IsDragging = true;
                    SetMode(Mode.Free);
                }

                // Keep the map pixel grabbed at the press under the cursor.
                if (IsDragging) _center += _grab - ScreenToMap(screen);

                if (!mouse.leftButton.isPressed)
                {
                    ClickedThisFrame = !IsDragging;
                    _pressed = false;
                    IsDragging = false;
                }
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f && !overUI && Time.unscaledTime >= _nextScrollStep)
            {
                _nextScrollStep = Time.unscaledTime + _scrollStepSeconds;
                ZoomStep(scroll > 0f ? 1 : -1, ScreenToMap(screen));
            }
#endif
        }

        private void ReadKeys()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            if ((kb != null && kb.zKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame))
                SetMode(_mode == Mode.Follow ? Mode.Overview : Mode.Follow);

            int zoom = 0;
            if (kb != null)
            {
                if (kb.eKey.wasPressedThisFrame || kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) zoom++;
                if (kb.qKey.wasPressedThisFrame || kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) zoom--;
            }
            if (pad != null)
            {
                if (pad.rightShoulder.wasPressedThisFrame) zoom++;
                if (pad.leftShoulder.wasPressedThisFrame) zoom--;
            }
            if (zoom != 0) ZoomStep(zoom, null);

            // Map pixels point down, so up on the keys or stick is negative y.
            Vector2 pan = Vector2.zero;
            if (kb != null)
            {
                if (kb.aKey.isPressed) pan.x -= 1f;
                if (kb.dKey.isPressed) pan.x += 1f;
                if (kb.wKey.isPressed) pan.y -= 1f;
                if (kb.sKey.isPressed) pan.y += 1f;
            }
            if (pad != null)
            {
                Vector2 stick = pad.rightStick.ReadValue();
                pan += new Vector2(stick.x, -stick.y);
            }
            if (pan.sqrMagnitude > 0.01f)
            {
                SetMode(Mode.Free);
                float pixelsPerSecond = _panSpeed * Cam.pixelHeight / _zoom;
                _center += Vector2.ClampMagnitude(pan, 1f) * (pixelsPerSecond * Time.unscaledDeltaTime);
            }
#endif
        }

        /// <summary>Selecting a node hands the camera back: it follows the player and their choices again.</summary>
        private void HandleNodeSelected(MapNode node) => SetMode(Mode.Follow);

        private void SetMode(Mode mode)
        {
            _mode = mode;
            _introEnd = -1f;
            _zoomAnchor = null;
        }

        // ------------------------------------------------------------
        // View
        // ------------------------------------------------------------

        /// <summary>One zoom step in (+1) or out (-1), keeping <paramref name="anchor"/> under the cursor.</summary>
        private void ZoomStep(int direction, Vector2? anchor)
        {
            SetMode(Mode.Free);
            float target = Mathf.Clamp(_toZoom + direction, WideZoom, ClosestZoom);
            if (target != _toZoom) ZoomTo(target, _zoomSeconds, anchor);
        }

        private void ZoomTo(float zoom, float seconds, Vector2? anchor)
        {
            _fromZoom = _zoom;
            _toZoom = zoom;
            _zoomAnchor = anchor;
            _zoomDuration = seconds;
            _zoomTime = 0f;
            if (seconds > 0f) return;
            _zoomTime = 1f;
            _zoom = zoom;
        }

        /// <summary>Advance the zoom glide: a cubic ease-out, interpolated in log space so every step feels the same size.</summary>
        private void StepZoom()
        {
            if (_zoomTime >= 1f) return;
            _zoomTime = Mathf.Min(1f, _zoomTime + Time.unscaledDeltaTime / _zoomDuration);
            float t = 1f - Mathf.Pow(1f - _zoomTime, 3f);
            float zoom = _zoomTime >= 1f ? _toZoom : Mathf.Exp(Mathf.Lerp(Mathf.Log(_fromZoom), Mathf.Log(_toZoom), t));

            // Scale the anchor's distance from the middle by the zoom change, so it stays put on screen.
            if (_zoomAnchor.HasValue) _center = _zoomAnchor.Value + (_center - _zoomAnchor.Value) * (_zoom / zoom);
            _zoom = zoom;
        }

        private void Apply()
        {
            Cam.orthographicSize = Cam.pixelHeight / (2f * _zoom * SpiralLayout.PixelsPerUnit);
            Vector3 world = _view.transform.TransformPoint(SpiralLayout.PointToWorld(_center));
            world.z = transform.position.z;
            transform.position = world;
        }

        private Vector2 ScreenToMap(Vector2 screen)
        {
            Vector3 world = Cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -transform.position.z));
            return SpiralLayout.WorldToPoint(_view.transform.InverseTransformPoint(world));
        }

        private Vector2 FocusCenter(out Vector2 size)
        {
            var points = _view.FocusPixels;
            Vector2 min = points[0], max = points[0];
            foreach (var p in points)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            size = max - min + 2f * (Vector2)_margin;
            return (min + max) * 0.5f;
        }

        /// <summary>Closest follow zoom that still shows the player and their choices.</summary>
        private int FitZoom()
        {
            FocusCenter(out Vector2 size);
            for (int zoom = FollowZoom; zoom > WideZoom; zoom--)
                if (Cam.pixelWidth / (float)zoom >= size.x && Cam.pixelHeight / (float)zoom >= size.y) return zoom;
            return WideZoom;
        }

        /// <summary>Keep the view inside the map art; center it when the view is wider than the map.</summary>
        private Vector2 ClampToMap(Vector2 center, float zoom)
        {
            float halfWidth = Cam.pixelWidth / zoom * 0.5f;
            float halfHeight = Cam.pixelHeight / zoom * 0.5f;
            center.x = halfWidth * 2f >= SpiralLayout.MapWidth
                ? SpiralLayout.MapWidth / 2f
                : Mathf.Clamp(center.x, halfWidth, SpiralLayout.MapWidth - halfWidth);
            center.y = halfHeight * 2f >= SpiralLayout.MapHeight
                ? SpiralLayout.MapHeight / 2f
                : Mathf.Clamp(center.y, halfHeight, SpiralLayout.MapHeight - halfHeight);
            return center;
        }
    }
}
