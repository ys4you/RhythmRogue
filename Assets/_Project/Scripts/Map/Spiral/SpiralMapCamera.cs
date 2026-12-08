using UnityEngine;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RhythmRogue.Map
{
    /// <summary>
    /// Map camera. Follows the player and frames the nodes they can pick next, zooming only in the
    /// Pixel Perfect Camera's whole-number steps so the pixel art never blurs. Zoom changes one
    /// step at a time for a retro feel. Z (or gamepad Y) toggles a view of the whole map, and a new
    /// run starts on the whole map before stepping in to the player.
    ///
    /// Each zoom level is a reference resolution for the Pixel Perfect Camera: the camera shows at
    /// least that many map pixels. Without a Pixel Perfect Camera it sets the orthographic size.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class SpiralMapCamera : MonoBehaviour
    {
        [SerializeField] private SpiralMapView _view;

        [Tooltip("Reference resolutions from closest to widest. The widest should show the whole 772 x 456 map.")]
        [SerializeField] private Vector2Int[] _zoomLevels =
        {
            new(384, 216), new(480, 270), new(640, 360), new(960, 540),
        };

        [Tooltip("Space kept around the player and their choices, in pixels.")]
        [SerializeField] private Vector2Int _margin = new(40, 32);

        [Tooltip("How quickly the camera catches up with its target. Higher is snappier.")]
        [SerializeField] private float _followSpeed = 5f;

        [Tooltip("Seconds between zoom steps.")]
        [SerializeField] private float _zoomStepSeconds = 0.08f;

        [Tooltip("How long a new run shows the whole map before stepping in, in seconds.")]
        [SerializeField] private float _introSeconds = 1f;

        private Camera _camera;
        private PixelPerfectCamera _pixelPerfect;
        private int _level = -1;
        private float _nextZoomStep;
        private float _introEnd = -1f;
        private bool _overview;
        private bool _started;

        /// <summary>Show the whole map, or go back to following the player.</summary>
        public void SetOverview(bool on) => _overview = on;

        /// <summary>While true the camera stays on the whole map. The area transition holds it there until it hands over.</summary>
        public static bool HoldWholeMap { get; set; }

        /// <summary>True once the camera sits on its widest zoom level.</summary>
        public bool IsShowingWholeMap => _started && _zoomLevels != null && _level == _zoomLevels.Length - 1;

        /// <summary>Map pixels the widest zoom level shows.</summary>
        public Vector2Int WholeMapResolution =>
            _zoomLevels != null && _zoomLevels.Length > 0 ? _zoomLevels[_zoomLevels.Length - 1] : new Vector2Int(960, 540);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => HoldWholeMap = false;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _pixelPerfect = GetComponent<PixelPerfectCamera>();
        }

        private void LateUpdate()
        {
            if (_view == null || !_view.IsBuilt || _zoomLevels == null || _zoomLevels.Length == 0) return;

            bool firstFrame = !_started;
            if (firstFrame)
            {
                _started = true;
                if (_view.IsNewRun) _introEnd = Time.unscaledTime + _introSeconds;
            }

            ReadToggle();
            bool wide = _overview || HoldWholeMap || Time.unscaledTime < _introEnd;
            Vector2 center = wide ? MapCenter : FocusCenter(out _);
            int targetLevel = wide ? _zoomLevels.Length - 1 : FitLevel();

            StepZoom(targetLevel, firstFrame);
            MoveTo(ClampToMap(center), firstFrame);
        }

        private static Vector2 MapCenter => new(SpiralLayout.MapWidth / 2f, SpiralLayout.MapHeight / 2f);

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

        private int FitLevel()
        {
            FocusCenter(out Vector2 size);
            for (int i = 0; i < _zoomLevels.Length; i++)
                if (_zoomLevels[i].x >= size.x && _zoomLevels[i].y >= size.y) return i;
            return _zoomLevels.Length - 1;
        }

        private void StepZoom(int target, bool snap)
        {
            if (_level < 0 || snap)
            {
                _level = target;
                ApplyZoom();
                return;
            }
            if (_level == target || Time.unscaledTime < _nextZoomStep) return;
            _level += target > _level ? 1 : -1;
            _nextZoomStep = Time.unscaledTime + _zoomStepSeconds;
            ApplyZoom();
        }

        private void ApplyZoom()
        {
            Vector2Int res = _zoomLevels[_level];
            if (_pixelPerfect != null)
            {
                _pixelPerfect.refResolutionX = res.x;
                _pixelPerfect.refResolutionY = res.y;
            }
            else
            {
                _camera.orthographicSize = res.y / 2f / SpiralLayout.PixelsPerUnit;
            }
        }

        /// <summary>Keep the view inside the map art; center it when the view is wider than the map.</summary>
        private Vector2 ClampToMap(Vector2 center)
        {
            float halfHeight = _camera.orthographicSize * SpiralLayout.PixelsPerUnit;
            float halfWidth = halfHeight * _camera.aspect;
            center.x = halfWidth * 2f >= SpiralLayout.MapWidth
                ? SpiralLayout.MapWidth / 2f
                : Mathf.Clamp(center.x, halfWidth, SpiralLayout.MapWidth - halfWidth);
            center.y = halfHeight * 2f >= SpiralLayout.MapHeight
                ? SpiralLayout.MapHeight / 2f
                : Mathf.Clamp(center.y, halfHeight, SpiralLayout.MapHeight - halfHeight);
            return center;
        }

        private void MoveTo(Vector2 centerPixel, bool snap)
        {
            Vector3 world = _view.transform.TransformPoint(SpiralLayout.PointToWorld(centerPixel));
            world.z = transform.position.z;
            float k = snap ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * _followSpeed);
            transform.position = Vector3.Lerp(transform.position, world, k);
        }

        private void ReadToggle()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.zKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame))
                _overview = !_overview;
#endif
        }
    }
}
