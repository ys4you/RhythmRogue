using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace RhythmRogue.Map
{
    /// <summary>
    /// The "Note hits" area transition, drawn on the CPU into a pixel buffer (a port of the browser
    /// demo in the vault). Exit: each note hit lifts two of the old area's colours off the picture,
    /// and 1 in 4 of those pixels fly up into the top of their lane, where they build a scrolling
    /// Bayer dither that flows down to the receptor. Swap: each lane turns into a pair of the new
    /// area's colours. Enter: each hit throws its lane's pair out onto the new map, where every pixel
    /// lands in its place. Only the two areas' 8 colours, the lane colours and the player's own
    /// colours are ever drawn.
    /// </summary>
    public sealed class NoteHitsEffect
    {
        /// <summary>Width of the exit picture: the battle's native resolution.</summary>
        public const int ExitWidth = 384;

        /// <summary>Height of the exit picture: the battle's native resolution.</summary>
        public const int ExitHeight = 216;

        /// <summary>Size of a receptor arrow in the exit picture, in pixels.</summary>
        public const int ArrowPixels = 15;

        private const int LaneWidth = 96;
        private const int ReceptorY = 198;
        private const float Scroll = 180f;          // Dither scroll speed, in exit pixels per second.
        private const int Band = 24;                // Flying pixels land in the top Band px of their lane.
        private const int Rows = ExitHeight + Band; // Lane rows built by landing pixels; later rows are always lit.
        private const float MinStreamLead = 0.5f;   // Shortest wait between a hit and its first landing pixel.
        private const float FlyShare = 0.25f;
        private const int FlightWindow = 48;
        private const float SwirlSeconds = 0.45f;
        private const float SwirlDelay = 0.25f;
        private const float Spin = Mathf.PI * 1.25f;
        private const float FlashSeconds = 0.15f;
        private const float ReceptorLinger = 0.3f;
        private const int ArrowSize = ArrowPixels;
        private const int Lut = 4096;
        private const double SliceMilliseconds = 4.0; // Most preparation work per frame, so it never stalls the screen.

        private static readonly int[,] ExitPairs = { { 1, 2 }, { 3, 4 }, { 5, 6 }, { 7, 0 } };
        private static readonly int[,] EnterPairs = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 } };

        // Same as HighwayBase's default lane colours: left, down, up, right.
        private static readonly Color32[] LaneColors =
        {
            new(255, 77, 77, 255), new(77, 204, 255, 255), new(77, 255, 77, 255), new(255, 255, 77, 255),
        };

        private static readonly float[] Bayer = BuildBayer();
        private static readonly bool[][] Arrows = BuildArrows();
        private static readonly float[] Cos = new float[Lut], Sin = new float[Lut];
        private static readonly float AngleToIndex = Lut / (2f * Mathf.PI);

        private readonly Color32[] _from, _to, _fromDim;
        private readonly Color32[] _palette = new Color32[8];
        private readonly float _beat, _streamStart;
        private readonly TransitionPicture _exitPicture;
        private readonly ExitLane[] _exitLanes = new ExitLane[4];
        private readonly Color32[] _exitBuffer = new Color32[ExitWidth * ExitHeight];

        private TransitionPicture _enterPicture;
        private EnterLane[] _enterLanes;
        private Color32[] _enterBuffer;
        private int[] _enterColumns;

        private Color32[] _buf;
        private int _w, _h;

        static NoteHitsEffect()
        {
            for (int i = 0; i < Lut; i++)
            {
                Cos[i] = Mathf.Cos(i / AngleToIndex);
                Sin[i] = Mathf.Sin(i / AngleToIndex);
            }
        }

        /// <summary>
        /// Prepares the exit from <paramref name="exitPicture"/> (in the old area's colours). Palettes are
        /// the areas' 8 colours from dark to light; slot 0 is each area's background colour.
        /// </summary>
        public NoteHitsEffect(Color32[] from, Color32[] to, TransitionPicture exitPicture, float beatSeconds)
        {
            _from = from;
            _to = to;
            _fromDim = Darker(from);
            _beat = Mathf.Max(0.1f, beatSeconds);
            _exitPicture = exitPicture;

            // The stream reaches the receptor on a beat, at least MinStreamLead after the hit.
            float toReceptor = ReceptorY / Scroll;
            int beats = Mathf.CeilToInt((toReceptor + MinStreamLead) / _beat);
            _streamStart = beats * _beat - toReceptor;

            EnterStart = 3f * Bar;
        }

        /// <summary>Plans the four exit lanes, one per frame. Done long before the first hit.</summary>
        public IEnumerator PrepareExit()
        {
            for (int k = 0; k < 4; k++)
            {
                _exitLanes[k] = BuildExitLane(k);
                yield return null;
            }
        }

        /// <summary>Seconds per beat.</summary>
        public float Beat => _beat;

        /// <summary>Seconds per bar of 4 beats.</summary>
        public float Bar => 4f * _beat;

        /// <summary>Until then the screen shows a still picture (the first note starts falling after it), so a hitch can't be seen.</summary>
        public float QuietUntil => ExitHit(0) - _beat;

        /// <summary>Centre of a lane's receptor in the exit picture (x right, y down). The battle's receptors glide here first.</summary>
        public static Vector2Int ExitReceptorPixel(int lane) => new(LaneCentre(lane), ReceptorY);

        /// <summary>Start of the swap bar, where the lanes take the new area's colours.</summary>
        public float SwapStart => 2f * Bar;

        /// <summary>Start of the enter bar. 3 bars in, later when the map was slow to load.</summary>
        public float EnterStart { get; set; }

        /// <summary>True once the new map's picture is in.</summary>
        public bool HasEnter => _enterLanes != null;

        /// <summary>When the last enter pixel has landed and the map can take over.</summary>
        public float EndTime => EnterHit(3) + SwirlDelay + SwirlSeconds;

        /// <summary>Time of the exit hit in <paramref name="lane"/> (0 left to 3 right).</summary>
        public float ExitHit(int lane) => Bar + lane * _beat;

        /// <summary>Time of the enter hit in <paramref name="lane"/> (0 left to 3 right).</summary>
        public float EnterHit(int lane) => EnterStart + lane * _beat;

        /// <summary>
        /// Takes the new map's picture (in the new area's colours) and prepares the enter over several
        /// frames, a few milliseconds each. <see cref="HasEnter"/> turns true when it is done.
        /// </summary>
        public IEnumerator PrepareEnter(TransitionPicture map)
        {
            var clock = Stopwatch.StartNew();
            int w = map.Width, h = map.Height, receptorY = EnterReceptorY(h);

            // Which lane throws each palette slot. Slot 0 is the background and never flies.
            var laneOfSlot = new int[8];
            for (int k = 0; k < 4; k++)
            {
                laneOfSlot[EnterPairs[k, 0]] = k;
                laneOfSlot[EnterPairs[k, 1]] = k;
            }

            var counts = new int[4];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int slot = map.Index[y * w + x];
                    if (slot != 0) counts[laneOfSlot[slot]]++;
                }
                if (clock.Elapsed.TotalMilliseconds > SliceMilliseconds) { yield return null; clock.Restart(); }
            }

            var lanes = new EnterLane[4];
            var filled = new int[4];
            for (int k = 0; k < 4; k++) lanes[k] = new EnterLane(counts[k], EnterLaneCentre(k, w), receptorY);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int slot = map.Index[y * w + x];
                    if (slot == 0) continue;

                    EnterLane lane = lanes[laneOfSlot[slot]];
                    int j = filled[laneOfSlot[slot]]++;
                    float dx = x - lane.TargetX, dy = y - lane.TargetY;
                    lane.X[j] = (short)x;
                    lane.Y[j] = (short)y;
                    lane.Slot[j] = (byte)slot;
                    lane.Radius[j] = Mathf.Sqrt(dx * dx + dy * dy);
                    lane.Angle[j] = Mathf.Atan2(dy, dx);
                    lane.Delay[j] = Hash01(j) * SwirlDelay;
                }
                if (clock.Elapsed.TotalMilliseconds > SliceMilliseconds) { yield return null; clock.Restart(); }
            }

            // The Bayer column of every map pixel, scaled so the dither cells match the exit's on screen.
            float s = ExitWidth / (float)w;
            var columns = new int[w];
            for (int x = 0; x < w; x++) columns[x] = Mathf.FloorToInt(x * s) & 7;

            _enterPicture = map;
            _enterBuffer = new Color32[w * h];
            _enterColumns = columns;
            _enterLanes = lanes;
        }

        /// <summary>
        /// Draws the frame at <paramref name="t"/> seconds after the start. Returns the pixels, rows from
        /// top to bottom, with their size and the colour for the screen around them.
        /// </summary>
        public Color32[] Render(float t, out int width, out int height, out Color32 border)
        {
            int bob = t >= 0f && Mod(t, _beat) < FlashSeconds ? 1 : 0;
            if (HasEnter && t >= EnterStart)
            {
                DrawEnter(t, bob);
                width = _enterPicture.Width;
                height = _enterPicture.Height;
                border = _to[0];
                return _enterBuffer;
            }

            DrawExit(t, bob);
            width = ExitWidth;
            height = ExitHeight;
            border = t >= ExitHit(3) ? _to[0] : _from[0];
            return _exitBuffer;
        }

        // ------------------------------------------------------------
        // Exit and swap
        // ------------------------------------------------------------

        private void DrawExit(float t, int bob)
        {
            Use(_exitBuffer, ExitWidth, ExitHeight);
            bool onSwap = t >= SwapStart;
            float tl = t - SwapStart;

            // From the first hit the picture steps down a shade; lifted colours leave holes.
            Color32 hole = t >= ExitHit(3) ? _to[0] : _from[0];
            Color32[] picturePalette = t >= ExitHit(0) ? _fromDim : _from;
            for (int i = 0; i < 8; i++) _palette[i] = IsLifted(i, t) ? hole : picturePalette[i];

            byte[] index = _exitPicture.Index;
            for (int i = 0; i < index.Length; i++) _buf[i] = _palette[index[i]];

            for (int k = 0; k < 4; k++)
                if (t >= ExitHit(k) && _exitLanes[k] != null) DrawHome(_exitLanes[k], t - ExitHit(k), picturePalette);

            for (int k = 0; k < 4; k++)
            {
                if (t < ExitHit(k) || _exitLanes[k] == null) continue;
                bool swapped = onSwap && tl >= k * _beat;
                Color32[] p = swapped ? _to : _from;
                int[,] pairs = swapped ? EnterPairs : ExitPairs;
                DrawLane(_exitLanes[k], t, t - ExitHit(k), p[pairs[k, 0]], p[pairs[k, 1]]);
            }

            for (int k = 0; k < 4; k++)
                if (t >= ExitHit(k) && _exitLanes[k] != null) DrawFlight(_exitLanes[k], t - ExitHit(k));

            if (onSwap)
            {
                for (int k = 0; k < 4; k++) DrawArrow(k, LaneCentre(k), ReceptorY, IsFlash(tl - k * _beat), _to[0], 1);
                DrawNote(0, t - (EnterHit(0) - _beat), LaneCentre(0), ReceptorY, 1, _to[0]);
            }
            else
            {
                // The receptors are there from the start: the battle's own receptors glided to these spots.
                for (int k = 0; k < 4; k++) DrawArrow(k, LaneCentre(k), ReceptorY, IsFlash(t - ExitHit(k)), _from[0], 1);
                for (int k = 0; k < 4; k++) DrawNote(k, t - (ExitHit(k) - _beat), LaneCentre(k), ReceptorY, 1, _from[0]);
            }

            DrawPlayer(_exitPicture, bob);
        }

        private bool IsLifted(int slot, float t)
        {
            for (int k = 0; k < 4; k++)
                if (t >= ExitHit(k) && (ExitPairs[k, 0] == slot || ExitPairs[k, 1] == slot)) return true;
            return false;
        }

        private static int LaneCentre(int lane) => LaneWidth / 2 + LaneWidth * lane;

        /// <summary>Pixels that haven't left yet are still part of the picture, under the lanes.</summary>
        private void DrawHome(ExitLane lane, float tr, Color32[] palette)
        {
            for (int j = 0; j < lane.Count; j++)
                if (tr < lane.Depart[j]) _buf[lane.HomeY[j] * _w + lane.HomeX[j]] = palette[lane.Slot[j]];
        }

        /// <summary>Pixels in flight, in full colour over the lanes. They leave fast and slow down as they land.</summary>
        private void DrawFlight(ExitLane lane, float tr)
        {
            for (int j = 0; j < lane.Count; j++)
            {
                float d = lane.Depart[j], a = lane.Arrive[j];
                if (tr < d || tr >= a) continue;

                float e = Ease((tr - d) / (a - d)), u = 1f - e;
                int x = (int)(u * u * lane.HomeX[j] + 2f * u * e * lane.ControlX[j] + e * e * lane.TargetX[j]);
                int y = (int)(u * u * lane.HomeY[j] + 2f * u * e * lane.ControlY[j] + e * e * lane.TargetY[j]);
                if (x >= 0 && y >= 0 && x < _w && y < _h) _buf[y * _w + x] = _from[lane.Slot[j]];
            }
        }

        /// <summary>The lane's dither, drawn only where pixels have landed. Rows past the built stretch are always lit.</summary>
        private void DrawLane(ExitLane lane, float t, float tr, Color32 a, Color32 b)
        {
            float phase = lane.Lane * 0.37f;
            for (int y = 0; y < ExitHeight; y++)
            {
                int ys = Mathf.FloorToInt(y - Scroll * t), r = lane.FirstRow - ys;
                if (r < 0) continue;

                float g = Tri(ys / 108f + phase);
                int row = (ys & 7) * 8, start = y * _w + lane.X0, cells = r < Rows ? r * LaneWidth : -1;
                for (int x = 0; x < LaneWidth; x++)
                {
                    if (cells >= 0 && lane.Land[cells + x] > tr) continue;
                    _buf[start + x] = g > Bayer[row + (x & 7)] ? b : a;
                }
            }
        }

        /// <summary>
        /// Plans one lane's exit. Every lane cell gets a landing time (its row reaches the top of the
        /// lane, plus a random moment within the top Band px), and 1 in 4 of the pair's pixels are
        /// matched to cells of their own colour, nearest to the top of the lane first.
        /// </summary>
        private ExitLane BuildExitLane(int k)
        {
            TransitionPicture picture = _exitPicture;
            float hit = ExitHit(k), phase = k * 0.37f;
            int x0 = k * LaneWidth, firstRow = Mathf.FloorToInt(-Scroll * (hit + _streamStart));
            int a = ExitPairs[k, 0], b = ExitPairs[k, 1];

            var land = new float[LaneWidth * Rows];
            var cells = new[] { new List<int>(), new List<int>() };
            for (int r = 0; r < Rows; r++)
            {
                int ys = firstRow - r, row = (ys & 7) * 8;
                float g = Tri(ys / 108f + phase);
                for (int x = 0; x < LaneWidth; x++)
                {
                    int i = r * LaneWidth + x;
                    land[i] = _streamStart + (r + Hash01(i * 4 + k) * Band) / Scroll;
                    cells[g > Bayer[row + (x & 7)] ? 1 : 0].Add(i);
                }
            }

            var pixels = new[] { new List<FlyingPixel>(), new List<FlyingPixel>() };
            for (int i = 0; i < picture.Index.Length; i++)
            {
                int slot = picture.Index[i];
                if (slot != a && slot != b) continue;

                int x = i % picture.Width, y = i / picture.Width;
                if (Hash01(x * 7919 + y * 104729) >= FlyShare) continue;

                float dx = x - x0 - LaneWidth / 2f;
                pixels[slot == a ? 0 : 1].Add(new FlyingPixel(x, y, (byte)slot, Mathf.Sqrt(dx * dx + y * y)));
            }

            var matches = new List<(FlyingPixel pixel, int cell)>();
            for (int s = 0; s < 2; s++)
            {
                List<FlyingPixel> ps = pixels[s];
                List<int> cs = cells[s];
                int n = ps.Count, c = cs.Count;
                if (n == 0 || c == 0) continue;

                ps.Sort((p, q) => p.Distance.CompareTo(q.Distance));
                cs.Sort((p, q) => land[p].CompareTo(land[q]));

                // In small windows the leftmost pixel takes the leftmost cell, so the paths don't cross.
                for (int w = 0; w < n; w += FlightWindow)
                {
                    int count = Mathf.Min(FlightWindow, n - w);
                    List<FlyingPixel> window = ps.GetRange(w, count);
                    var targets = new int[count];
                    for (int i = 0; i < count; i++) targets[i] = cs[(int)((long)(w + i) * c / n)];

                    window.Sort((p, q) => p.X.CompareTo(q.X));
                    System.Array.Sort(targets, (p, q) => (p % LaneWidth).CompareTo(q % LaneWidth));
                    for (int i = 0; i < count; i++) matches.Add((window[i], targets[i]));
                }
            }

            var lane = new ExitLane(k, x0, firstRow, land, matches.Count);
            for (int j = 0; j < matches.Count; j++)
            {
                (FlyingPixel p, int cell) = matches[j];
                int r = cell / LaneWidth;
                float tx = x0 + cell % LaneWidth;
                float ty = Mathf.Round(firstRow - r + Scroll * (hit + land[cell]));

                // A gentle arc: the Bezier control point sits off the straight line, the other way in every other lane.
                float bend = (k % 2 == 1 ? -1f : 1f) * (0.12f + 0.1f * Hash01(j * 3));

                lane.HomeX[j] = (short)p.X;
                lane.HomeY[j] = (short)p.Y;
                lane.Slot[j] = p.Slot;
                lane.TargetX[j] = tx;
                lane.TargetY[j] = ty;
                lane.ControlX[j] = (p.X + tx) / 2f - (ty - p.Y) * bend;
                lane.ControlY[j] = (p.Y + ty) / 2f + (tx - p.X) * bend;
                lane.Arrive[j] = land[cell];

                // They leave in a wave from the hit outward; pixels further out fly longer.
                lane.Depart[j] = 0.65f * (land[cell] - _streamStart) + 0.04f * Hash01(j * 3 + 1);
            }
            return lane;
        }

        // ------------------------------------------------------------
        // Enter
        // ------------------------------------------------------------

        private void DrawEnter(float t, int bob)
        {
            int w = _enterPicture.Width, h = _enterPicture.Height, laneW = w / 4;
            int cy = EnterReceptorY(h), scale = EnterScale(w);
            Use(_enterBuffer, w, h);

            // Hit lanes are cleared and redrawn from their pixels; the others are covered by a full dither.
            for (int k = 0; k < 4; k++)
                if (t >= EnterHit(k)) Fill(k * laneW, 0, k == 3 ? w : (k + 1) * laneW, h, _to[0]);

            for (int k = 0; k < 4; k++)
                if (t >= EnterHit(k)) DrawSwirl(_enterLanes[k], t - EnterHit(k), k % 2 == 1 ? -Spin : Spin);

            for (int k = 0; k < 4; k++)
                if (t < EnterHit(k)) DrawDither(k, k * laneW, k == 3 ? w : (k + 1) * laneW, h, _to[EnterPairs[k, 0]], _to[EnterPairs[k, 1]], t);

            for (int k = 0; k < 4; k++)
                if (t < EnterHit(k) + ReceptorLinger) DrawArrow(k, EnterLaneCentre(k, w), cy, IsFlash(t - EnterHit(k)), _to[0], scale);

            for (int k = 1; k < 4; k++) DrawNote(k, t - (EnterHit(k) - _beat), EnterLaneCentre(k, w), cy, scale, _to[0]);

            DrawPlayer(_enterPicture, bob);
        }

        private static int EnterLaneCentre(int lane, int width) => width / 8 + width / 4 * lane;
        private static int EnterReceptorY(int height) => Mathf.RoundToInt(height * ReceptorY / (float)ExitHeight);
        private static int EnterScale(int width) => Mathf.Max(1, Mathf.RoundToInt(width / 320f));

        /// <summary>A full lane of the new pair, scaled so its dither cells match the exit's on screen.</summary>
        private void DrawDither(int lane, int x0, int x1, int y1, Color32 a, Color32 b, float t)
        {
            float s = ExitWidth / (float)_w, scroll = t * Scroll, phase = lane * 0.37f;
            for (int y = 0; y < y1; y++)
            {
                int ys = Mathf.FloorToInt(y * s - scroll), row = (ys & 7) * 8, start = y * _w;
                float g = Tri(ys / 108f + phase);
                for (int x = x0; x < x1; x++) _buf[start + x] = g > Bayer[row + _enterColumns[x]] ? b : a;
            }
        }

        /// <summary>Pixels leave the receptor and swirl out to their place on the map, where they stay.</summary>
        private void DrawSwirl(EnterLane lane, float tr, float spin)
        {
            for (int j = 0; j < lane.Count; j++)
            {
                Color32 c = _to[lane.Slot[j]];
                float p = (tr - lane.Delay[j]) / SwirlSeconds;
                if (p <= 0f) continue;
                if (p >= 1f)
                {
                    _buf[lane.Y[j] * _w + lane.X[j]] = c;
                    continue;
                }

                float e = Ease(p), r = lane.Radius[j] * e;
                int ai = (int)((lane.Angle[j] - spin * (1f - e)) * AngleToIndex) & (Lut - 1);
                int x = (int)(lane.TargetX + r * Cos[ai]), y = (int)(lane.TargetY + r * Sin[ai]);
                if (x >= 0 && y >= 0 && x < _w && y < _h) _buf[y * _w + x] = c;
            }
        }

        // ------------------------------------------------------------
        // Shared drawing
        // ------------------------------------------------------------

        private void Use(Color32[] buffer, int width, int height)
        {
            _buf = buffer;
            _w = width;
            _h = height;
        }

        private void Fill(int x0, int y0, int x1, int y1, Color32 c)
        {
            x0 = Mathf.Max(0, x0);
            y0 = Mathf.Max(0, y0);
            x1 = Mathf.Min(_w, x1);
            y1 = Mathf.Min(_h, y1);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++) _buf[y * _w + x] = c;
        }

        /// <summary>A note falling to its receptor during the beat before its hit.</summary>
        private void DrawNote(int lane, float s, int cx, int receptorY, int scale, Color32 dark)
        {
            if (s < 0f || s >= _beat) return;
            int y = Mathf.RoundToInt(Mathf.Lerp(-(7 * scale + 1), receptorY, s / _beat));
            DrawArrow(lane, cx, y, true, dark, scale);
        }

        /// <summary>An FNF arrow with a dark rim. Lit fills it with the lane colour; unlit only its edge.</summary>
        private void DrawArrow(int lane, int cx, int cy, bool lit, Color32 dark, int scale)
        {
            bool[] m = Arrows[lane];
            int ox = cx - 7 * scale, oy = cy - 7 * scale;
            for (int y = -1; y <= ArrowSize; y++)
            {
                for (int x = -1; x <= ArrowSize; x++)
                {
                    bool inside = At(m, x, y);
                    bool near = !inside && (At(m, x - 1, y) || At(m, x + 1, y) || At(m, x, y - 1) || At(m, x, y + 1));
                    if (!inside && !near) continue;

                    bool edge = inside && !(At(m, x - 1, y) && At(m, x + 1, y) && At(m, x, y - 1) && At(m, x, y + 1));
                    Color32 c = near ? dark : (lit || edge ? LaneColors[lane] : dark);
                    Fill(ox + x * scale, oy + y * scale, ox + x * scale + scale, oy + y * scale + scale, c);
                }
            }
        }

        private static bool At(bool[] mask, int x, int y) =>
            x >= 0 && y >= 0 && x < ArrowSize && y < ArrowSize && mask[y * ArrowSize + x];

        /// <summary>The player in his own colours, on top of everything, bobbing on the beat.</summary>
        private void DrawPlayer(TransitionPicture picture, int bob)
        {
            CapturedPixel[] player = picture.Player;
            for (int i = 0; i < player.Length; i++)
            {
                int x = player[i].X, y = player[i].Y - bob;
                if (x >= 0 && y >= 0 && x < _w && y < _h) _buf[y * _w + x] = player[i].Color;
            }
        }

        private static bool IsFlash(float since) => since >= 0f && since < FlashSeconds;

        // ------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------

        /// <summary>
        /// One shade darker for each palette slot: the nearest colour (RGB distance) among the darker
        /// ones, so each colour steps down its own ramp. The darkest colour stays.
        /// </summary>
        private static Color32[] Darker(Color32[] palette)
        {
            var result = new Color32[palette.Length];
            for (int i = 0; i < palette.Length; i++)
            {
                float lum = Luminance(palette[i]);
                int best = i, bestDistance = int.MaxValue;
                for (int j = 0; j < palette.Length; j++)
                {
                    if (Luminance(palette[j]) >= lum) continue;
                    int dr = palette[i].r - palette[j].r, dg = palette[i].g - palette[j].g, db = palette[i].b - palette[j].b;
                    int distance = dr * dr + dg * dg + db * db;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = j;
                    }
                }
                result[i] = palette[best];
            }
            return result;
        }

        private static float Luminance(Color32 c) =>
            0.2126f * Mathf.GammaToLinearSpace(c.r / 255f) +
            0.7152f * Mathf.GammaToLinearSpace(c.g / 255f) +
            0.0722f * Mathf.GammaToLinearSpace(c.b / 255f);

        /// <summary>A fixed pseudo-random number from 0 to 1 for <paramref name="n"/> (the demo's hash, so both pick the same pixels).</summary>
        private static float Hash01(int n) => unchecked((uint)(n + 1) * 2654435761u) % 10000u / 10000f;

        private static float Tri(float v)
        {
            float f = v - Mathf.Floor(v);
            return f < 0.5f ? f * 2f : 2f - f * 2f;
        }

        private static float Ease(float p)
        {
            float q = 1f - Mathf.Clamp01(p);
            return 1f - q * q * q;
        }

        private static float Mod(float v, float m) => v - Mathf.Floor(v / m) * m;

        private static float[] BuildBayer()
        {
            int[] m =
            {
                0, 32, 8, 40, 2, 34, 10, 42, 48, 16, 56, 24, 50, 18, 58, 26,
                12, 44, 4, 36, 14, 46, 6, 38, 60, 28, 52, 20, 62, 30, 54, 22,
                3, 35, 11, 43, 1, 33, 9, 41, 51, 19, 59, 27, 49, 17, 57, 25,
                15, 47, 7, 39, 13, 45, 5, 37, 63, 31, 55, 23, 61, 29, 53, 21,
            };
            var result = new float[m.Length];
            for (int i = 0; i < m.Length; i++) result[i] = (m[i] + 0.5f) / 64f;
            return result;
        }

        /// <summary>15 x 15 arrow masks, built pointing up and turned per lane: left, down, up, right.</summary>
        private static bool[][] BuildArrows()
        {
            const int n = ArrowSize;
            var up = new bool[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    up[y * n + x] = y < 8 ? Mathf.Abs(x - 7) <= y : x >= 5 && x <= 9;

            bool[] Turn(System.Func<int, int, bool> source)
            {
                var mask = new bool[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++) mask[y * n + x] = source(x, y);
                return mask;
            }

            return new[]
            {
                Turn((x, y) => up[x * n + (n - 1 - y)]),
                Turn((x, y) => up[(n - 1 - y) * n + x]),
                up,
                Turn((x, y) => up[(n - 1 - x) * n + y]),
            };
        }

        private readonly struct FlyingPixel
        {
            public readonly int X, Y;
            public readonly byte Slot;
            public readonly float Distance;

            public FlyingPixel(int x, int y, byte slot, float distance)
            {
                X = x;
                Y = y;
                Slot = slot;
                Distance = distance;
            }
        }

        /// <summary>One lane's exit: cell landing times and its flying pixels.</summary>
        private sealed class ExitLane
        {
            public readonly int Lane, X0, FirstRow, Count;
            public readonly float[] Land;
            public readonly short[] HomeX, HomeY;
            public readonly byte[] Slot;
            public readonly float[] TargetX, TargetY, ControlX, ControlY, Depart, Arrive;

            public ExitLane(int lane, int x0, int firstRow, float[] land, int count)
            {
                Lane = lane;
                X0 = x0;
                FirstRow = firstRow;
                Land = land;
                Count = count;
                HomeX = new short[count];
                HomeY = new short[count];
                Slot = new byte[count];
                TargetX = new float[count];
                TargetY = new float[count];
                ControlX = new float[count];
                ControlY = new float[count];
                Depart = new float[count];
                Arrive = new float[count];
            }
        }

        /// <summary>One lane's enter: its map pixels in polar form around the receptor.</summary>
        private sealed class EnterLane
        {
            public readonly int Count;
            public readonly float TargetX, TargetY;
            public readonly short[] X, Y;
            public readonly byte[] Slot;
            public readonly float[] Radius, Angle, Delay;

            public EnterLane(int count, float targetX, float targetY)
            {
                Count = count;
                TargetX = targetX;
                TargetY = targetY;
                X = new short[count];
                Y = new short[count];
                Slot = new byte[count];
                Radius = new float[count];
                Angle = new float[count];
                Delay = new float[count];
            }
        }
    }
}
