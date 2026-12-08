using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RhythmRogue.Util;

namespace RhythmRogue.Map
{
    /// <summary>What a transition takes a picture of: a camera's view, what to leave out, and which renderers are the player.</summary>
    public sealed class TransitionCaptureSource
    {
        /// <summary>The camera whose view is captured. It isn't changed: a temporary copy takes the picture.</summary>
        public Camera Camera;

        /// <summary>Picture size in art pixels, centred on the camera.</summary>
        public Vector2Int Size;

        /// <summary>The art's pixels per unit.</summary>
        public float PixelsPerUnit = 32f;

        /// <summary>Renderers left out of the picture, like lanes, notes and effects.</summary>
        public List<Renderer> Hidden = new();

        /// <summary>The player's renderers. The player keeps his own colours and is drawn on top.</summary>
        public List<Renderer> Player = new();
    }

    /// <summary>One pixel of the player, in his own colour. Named apart from SpiralMapView.PlayerPixel.</summary>
    public readonly struct CapturedPixel
    {
        public readonly int X, Y;
        public readonly Color32 Color;

        public CapturedPixel(int x, int y, Color32 color)
        {
            X = x;
            Y = y;
            Color = color;
        }
    }

    /// <summary>A captured picture in an area's 8 colours (a palette slot per pixel, rows top to bottom), plus the player's pixels.</summary>
    public sealed class TransitionPicture
    {
        public int Width { get; }
        public int Height { get; }
        public byte[] Index { get; }
        public CapturedPixel[] Player { get; }

        public TransitionPicture(int width, int height, byte[] index, CapturedPixel[] player)
        {
            Width = width;
            Height = height;
            Index = index;
            Player = player;
        }
    }

    /// <summary>
    /// Takes transition pictures with a temporary camera that renders into a texture, so the screen
    /// never flickers. It renders twice: once without the player (the picture, snapped to the
    /// area's 8 colours) and once with him (the difference is the player).
    /// </summary>
    public static class TransitionCapture
    {
        /// <summary>Layer left-out renderers move to for the two capture frames. Unused in the project; the main cameras still draw it.</summary>
        private const int HiddenLayer = 31;

        /// <summary>Summed RGB difference above which a pixel counts as the player.</summary>
        private const int PlayerThreshold = 24;

        /// <summary>Most snapping work per frame, so a big picture never stalls the screen.</summary>
        private const double SliceMilliseconds = 4.0;

        /// <summary>Takes the picture over two frames, snaps it over a few more, and hands it to <paramref name="done"/> (null when it failed).</summary>
        public static IEnumerator Capture(TransitionCaptureSource source, Color32[] palette, Action<TransitionPicture> done)
        {
            if (source == null || source.Camera == null || source.Size.x <= 0 || source.Size.y <= 0)
            {
                done(null);
                yield break;
            }

            int w = source.Size.x, h = source.Size.y;
            var cameraGO = new GameObject("TransitionCaptureCamera");
            var cam = cameraGO.AddComponent<Camera>();
            cam.CopyFrom(source.Camera);
            cam.orthographic = true;
            cam.orthographicSize = h / 2f / source.PixelsPerUnit;
            cam.cullingMask = source.Camera.cullingMask & ~(1 << HiddenLayer);

            cameraGO.transform.SetPositionAndRotation(Snapped(source.Camera, source.PixelsPerUnit), source.Camera.transform.rotation);

            var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Point };
            target.Create();
            cam.targetTexture = target;
            var readback = new Texture2D(w, h, TextureFormat.RGBA32, false, false);

            var moved = new List<(GameObject go, int layer)>();
            Color32[] without = null, with = null;
            try
            {
                Hide(source.Hidden, moved);
                int playerFrom = moved.Count;
                Hide(source.Player, moved);

                yield return new WaitForEndOfFrame();
                without = Read(target, readback);

                Restore(moved, playerFrom);
                yield return new WaitForEndOfFrame();
                with = Read(target, readback);
            }
            finally
            {
                Restore(moved, 0);
                cam.targetTexture = null;
                UnityEngine.Object.Destroy(cameraGO);
                target.Release();
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(readback);
            }

            yield return Build(without, with, w, h, palette, done);
        }

        /// <summary>World position of the centre of a picture pixel (x right, y down) in a picture of <paramref name="size"/> taken from <paramref name="camera"/>.</summary>
        public static Vector3 PixelToWorld(Camera camera, Vector2Int size, float pixelsPerUnit, Vector2Int pixel)
        {
            Vector3 centre = Snapped(camera, pixelsPerUnit);
            return new Vector3(
                centre.x + (pixel.x + 0.5f - size.x / 2f) / pixelsPerUnit,
                centre.y + (size.y / 2f - pixel.y - 0.5f) / pixelsPerUnit,
                centre.z);
        }

        /// <summary>The camera's position snapped to the pixel grid, so every texel lands on one art pixel.</summary>
        private static Vector3 Snapped(Camera camera, float pixelsPerUnit)
        {
            Vector3 position = camera.transform.position;
            position.x = Mathf.Round(position.x * pixelsPerUnit) / pixelsPerUnit;
            position.y = Mathf.Round(position.y * pixelsPerUnit) / pixelsPerUnit;
            return position;
        }

        private static void Hide(List<Renderer> renderers, List<(GameObject go, int layer)> moved)
        {
            if (renderers == null) return;
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                moved.Add((r.gameObject, r.gameObject.layer));
                r.gameObject.layer = HiddenLayer;
            }
        }

        /// <summary>Puts moved objects back on their own layer, newest first, from index <paramref name="from"/> on.</summary>
        private static void Restore(List<(GameObject go, int layer)> moved, int from)
        {
            for (int i = moved.Count - 1; i >= from; i--)
            {
                if (moved[i].go != null) moved[i].go.layer = moved[i].layer;
                moved.RemoveAt(i);
            }
        }

        private static Color32[] Read(RenderTexture target, Texture2D readback)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            RenderTexture.active = previous;
            return readback.GetPixels32();
        }

        /// <summary>
        /// Snaps the picture to the palette (rows flipped to top first) and collects the pixels where
        /// the player shows, a few milliseconds per frame.
        /// </summary>
        private static IEnumerator Build(Color32[] without, Color32[] with, int w, int h, Color32[] palette, Action<TransitionPicture> done)
        {
            if (without == null || with == null)
            {
                done(null);
                yield break;
            }

            bool fixGamma = NeedsGammaFix(without, palette);
            var index = new byte[w * h];
            var player = new List<CapturedPixel>();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w;
                for (int x = 0; x < w; x++)
                {
                    Color32 a = Fix(without[row + x], fixGamma), b = Fix(with[row + x], fixGamma);
                    index[y * w + x] = Nearest(a, palette);
                    if (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) > PlayerThreshold)
                        player.Add(new CapturedPixel(x, y, b));
                }

                if (clock.Elapsed.TotalMilliseconds > SliceMilliseconds)
                {
                    yield return null;
                    clock.Restart();
                }
            }
            done(new TransitionPicture(w, h, index, player.ToArray()));
        }

        /// <summary>
        /// True when the read-back colours look linear rather than sRGB (they match the palette better
        /// once converted). A guard against colour-space differences between platforms.
        /// </summary>
        private static bool NeedsGammaFix(Color32[] pixels, Color32[] palette)
        {
            long raw = 0, fixedUp = 0;
            for (int i = 0; i < pixels.Length; i += 13)
            {
                raw += Distance(pixels[i], palette[Nearest(pixels[i], palette)]);
                Color32 f = Fix(pixels[i], true);
                fixedUp += Distance(f, palette[Nearest(f, palette)]);
            }
            if (fixedUp < raw) GameLog.Info("[TransitionCapture] Read-back colours were linear; converting to sRGB.");
            return fixedUp < raw;
        }

        private static Color32 Fix(Color32 c, bool fixGamma)
        {
            if (!fixGamma) return c;
            return new Color32(ToGamma(c.r), ToGamma(c.g), ToGamma(c.b), c.a);
        }

        private static byte ToGamma(byte v) => (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.LinearToGammaSpace(v / 255f) * 255f), 0, 255);

        private static byte Nearest(Color32 c, Color32[] palette)
        {
            int best = 0, bestDistance = int.MaxValue;
            for (int i = 0; i < palette.Length; i++)
            {
                int d = Distance(c, palette[i]);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return (byte)best;
        }

        private static int Distance(Color32 a, Color32 b)
        {
            int dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
            return dr * dr + dg * dg + db * db;
        }
    }
}
