using RhythmRogue.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace RhythmRogue.Intro
{
    /// <summary>
    /// Camera for the arcade intro: walks a smooth path through the hall at full resolution, holds in
    /// front of the player's cabinet, then pushes in until its screen fills the view. The game image on
    /// that screen is 384x216 with sharp pixels, so its pixels grow until they match the game exactly.
    /// The live CRT overlay stays hidden for the whole intro, because the cabinet screen already shows the menu with
    /// the CRT baked in. The overlay comes back by itself when the menu scene starts, so it is never drawn twice.
    /// In play mode, R restarts and Tab switches to a 384x216 render of the hall for comparison.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ArcadeIntroCamera : MonoBehaviour
    {
        /// <summary>A point on the walk and the direction the camera looks there.</summary>
        [System.Serializable]
        public struct PathKey
        {
            public Vector3 position;
            public Vector3 lookDirection;
            [Tooltip("Seconds from the previous key to this one. Ignored on the first key.")]
            public float duration;

            public PathKey(Vector3 position, Vector3 lookDirection, float duration)
            {
                this.position = position;
                this.lookDirection = lookDirection;
                this.duration = duration;
            }
        }

        [Header("Path")]
        [SerializeField] private PathKey[] keys = new PathKey[0];
        [SerializeField] private float startDelay = 0.5f;
        [SerializeField] private float holdTime = 0.8f;
        [SerializeField] private float pushTime = 1.8f;

        [Header("Push-in")]
        [Tooltip("Sits on the screen surface. Its forward axis must point out of the screen.")]
        [SerializeField] private Transform screen;
        [SerializeField] private float screenHeight = 0.3375f;
        [Tooltip("Part of the view height the screen fills when the push-in ends. 1 fills the view exactly, so the cabinet's picture, CRT included, lines up with the game.")]
        [SerializeField] private float screenFill = 1f;
        [Tooltip("Faded out during the push-in, so the last frame shows the game's own colours.")]
        [SerializeField] private Volume postEffects;

        [Header("Walk")]
        [SerializeField] private float bobHeight = 0.02f;
        [SerializeField] private float stepsPerSecond = 1.8f;

        [Header("Resolution")]
        [Tooltip("Renders the hall at 384x216 instead of full resolution. For comparison only.")]
        [SerializeField] private bool lowRes;
        [SerializeField] private Vector2Int lowResSize = new Vector2Int(384, 216);

        private Camera cam;
        private UniversalAdditionalCameraData cameraData;
        private AntialiasingMode walkAntialiasing;
        private RenderTexture lowResTarget;
        private GameObject lowResView;
        private float time;

        /// <summary>Total length of the intro in seconds, from the start delay to the end of the push-in.</summary>
        public float Duration => PushStart + pushTime;

        /// <summary>How far the push-in is, eased: 0 before it starts, 1 when the screen fills the view.</summary>
        public float PushProgress => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - PushStart) / pushTime));

        /// <summary>True once the push-in has ended and the camera is inside the machine.</summary>
        public bool IsFinished => time >= Duration;

        private float PushStart => startDelay + WalkDuration + holdTime;

        private float WalkDuration
        {
            get
            {
                float total = 0f;
                for (int i = 1; i < keys.Length; i++) total += keys[i].duration;
                return total;
            }
        }

        /// <summary>Sets the path, the screen to push into and the post effects to fade. Used by the blockout builder.</summary>
        public void Configure(PathKey[] newKeys, Transform newScreen, float newScreenHeight, Volume newPostEffects)
        {
            keys = newKeys;
            screen = newScreen;
            screenHeight = newScreenHeight;
            postEffects = newPostEffects;
        }

        /// <summary>Places the camera at a moment of the intro. Also works in edit mode, for previews.</summary>
        public void PreviewAt(float seconds) => Evaluate(seconds);

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cameraData = cam.GetUniversalAdditionalCameraData();
            walkAntialiasing = cameraData.antialiasing;
            ApplyResolution();
        }

        private void Start()
        {
            CRTOverlay crt = CRTOverlay.Instance;
            if (crt != null) crt.SetSuppressed(true);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R)) time = 0f;
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                lowRes = !lowRes;
                ApplyResolution();
            }
            time += Time.deltaTime;
            Evaluate(time);

            // Smoothing would soften the game's pixel edges on the screen, so it stops when the push-in starts.
            cameraData.antialiasing = time < PushStart ? walkAntialiasing : AntialiasingMode.None;
        }

        private void OnDestroy()
        {
            if (lowResTarget != null) lowResTarget.Release();
        }


        private void Evaluate(float t)
        {
            if (keys == null || keys.Length < 2) return;
            if (cam == null) cam = GetComponent<Camera>();

            float walk = WalkDuration;
            float walkTime = Mathf.Clamp(t - startDelay, 0f, walk);
            float progress = walk > 0f ? walkTime / walk : 1f;
            SamplePath(Mathf.SmoothStep(0f, 1f, progress) * walk, out Vector3 position, out Vector3 look);

            float bob = Mathf.Abs(Mathf.Sin(walkTime * stepsPerSecond * Mathf.PI)) * bobHeight * Mathf.Sin(progress * Mathf.PI);
            position.y += bob;
            Quaternion rotation = Quaternion.LookRotation(look, Vector3.up);

            float push = 0f;
            if (t > PushStart && screen != null)
            {
                push = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - PushStart) / pushTime));
                float fillDistance = screenHeight * 0.5f / (Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * screenFill);
                Vector3 end = screen.position + screen.forward * fillDistance;
                position = Vector3.Lerp(position, end, push);
                rotation = Quaternion.Slerp(rotation, Quaternion.LookRotation(-screen.forward, Vector3.up), push);
            }
            if (postEffects != null) postEffects.weight = 1f - push;
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Samples a Catmull-Rom curve through the keys, for both position and look direction.</summary>
        private void SamplePath(float t, out Vector3 position, out Vector3 look)
        {
            int last = keys.Length - 1;
            int segment = last - 1;
            float u = 1f;
            float start = 0f;
            for (int k = 1; k <= last; k++)
            {
                float d = keys[k].duration;
                if (t <= start + d || k == last)
                {
                    segment = k - 1;
                    u = d > 0f ? Mathf.Clamp01((t - start) / d) : 1f;
                    break;
                }
                start += d;
            }

            PathKey a = keys[Mathf.Max(segment - 1, 0)];
            PathKey b = keys[segment];
            PathKey c = keys[segment + 1];
            PathKey e = keys[Mathf.Min(segment + 2, last)];
            position = CatmullRom(a.position, b.position, c.position, e.position, u);
            look = CatmullRom(a.lookDirection.normalized, b.lookDirection.normalized, c.lookDirection.normalized, e.lookDirection.normalized, u);
            if (look.sqrMagnitude < 0.0001f) look = c.lookDirection;
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        /// <summary>
        /// Renders into a small point-filtered texture shown full screen, or straight to the screen.
        /// A culling-free camera clears the screen behind the low-res image.
        /// </summary>
        private void ApplyResolution()
        {
            if (lowRes && lowResTarget == null)
            {
                lowResTarget = new RenderTexture(lowResSize.x, lowResSize.y, 24) { filterMode = FilterMode.Point, name = "IntroLowRes" };
                lowResView = new GameObject("LowResView", typeof(Canvas));
                lowResView.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

                var image = new GameObject("Image", typeof(RawImage));
                image.transform.SetParent(lowResView.transform, false);
                RawImage raw = image.GetComponent<RawImage>();
                raw.texture = lowResTarget;
                RectTransform rect = raw.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                Camera clear = new GameObject("ClearCamera", typeof(Camera)).GetComponent<Camera>();
                clear.transform.SetParent(lowResView.transform, false);
                clear.cullingMask = 0;
                clear.clearFlags = CameraClearFlags.SolidColor;
                clear.backgroundColor = Color.black;
                clear.depth = cam.depth - 1f;
            }
            cam.targetTexture = lowRes ? lowResTarget : null;
            if (lowResView != null) lowResView.SetActive(lowRes);
        }
    }
}
