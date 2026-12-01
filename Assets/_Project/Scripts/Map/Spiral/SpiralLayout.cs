using System.Collections.Generic;
using UnityEngine;

namespace RhythmRogue.Map
{
    /// <summary>
    /// The spiral map's geometry, matching the painted map art pixel for pixel.
    ///
    /// Works in map pixels: origin at the top-left of the 772 x 456 map image, y pointing down.
    /// The track winds clockwise and inward from the bottom (90 degrees) to the altar in the
    /// center. The non-boss layers are spread evenly along the whole track, so any layer count
    /// fits, and a layer's nodes sit in lanes across the track (column 0 is the outer lane).
    /// <see cref="PixelToWorld"/> turns a map pixel into a local position under the map root,
    /// which is where the map sprite is centered.
    /// </summary>
    public static class SpiralLayout
    {
        public const int MapWidth = 772;
        public const int MapHeight = 456;
        public const int PixelsPerUnit = 32;

        /// <summary>Spiral center in map pixels.</summary>
        public static readonly Vector2 Center = new(386f, 232f);

        /// <summary>Pixel of the boss (altar) node.</summary>
        public static readonly Vector2Int BossPixel = new(386, 234);

        /// <summary>Sideways stretch for the tilted table look.</summary>
        public const float Stretch = 1.75f;

        /// <summary>Track center radius at the start of the track (the bottom).</summary>
        public const float StartRadius = 186f;

        /// <summary>How far the track moves inward per full turn.</summary>
        public const float RadiusPerTurn = 52f;

        /// <summary>Angle of the first layer in degrees (90 is straight down).</summary>
        public const float StartAngle = 90f;

        /// <summary>Angle of the last layer before the boss, in degrees.</summary>
        public const float EndAngle = 850f;

        /// <summary>Radius where the player waits before picking the first node.</summary>
        public const float EntranceRadius = 212f;

        /// <summary>Track half width; nodes and paths always stay inside it.</summary>
        public const float TrackHalfWidth = 21f;

        private static readonly float[][] LaneOffsets =
        {
            new[] { 0f },
            new[] { 7f, -7f },
            new[] { 13f, 0f, -13f },
        };

        /// <summary>Pixel where the player stands at the start of a run.</summary>
        public static Vector2Int EntrancePixel => Round(PointOnTrack(StartAngle, EntranceRadius - StartRadius));

        /// <summary>Track center radius at an angle along the track.</summary>
        public static float TrackRadius(float angle) => StartRadius - (angle - StartAngle) / 360f * RadiusPerTurn;

        /// <summary>Map pixel (fractional) at an angle along the track and a lane offset across it.</summary>
        public static Vector2 PointOnTrack(float angle, float lane)
        {
            float r = TrackRadius(angle) + lane;
            float t = angle * Mathf.Deg2Rad;
            return new Vector2(Center.x + Stretch * r * Mathf.Cos(t), Center.y + r * Mathf.Sin(t));
        }

        /// <summary>Angle along the track for a layer, with the non-boss layers spread evenly.</summary>
        public static float LayerAngle(int layer, int nonBossLayerCount)
        {
            if (nonBossLayerCount <= 1) return StartAngle;
            return Mathf.Lerp(StartAngle, EndAngle, layer / (float)(nonBossLayerCount - 1));
        }

        /// <summary>Lane offset for a column. Layers wider than 3 put the extra nodes in the inner lane.</summary>
        public static float LaneOffset(int column, int nodesInLayer)
        {
            float[] lanes = LaneOffsets[Mathf.Clamp(nodesInLayer, 1, 3) - 1];
            return lanes[Mathf.Clamp(column, 0, lanes.Length - 1)];
        }

        /// <summary>Map pixel where a node sits.</summary>
        public static Vector2Int NodePixel(MapNode node, MapData map)
        {
            if (node.Type == NodeType.Boss) return BossPixel;
            int nonBoss = Mathf.Max(1, map.LayerCount - 1);
            float angle = LayerAngle(node.Layer, nonBoss);
            float lane = LaneOffset(node.Column, map.Layers[node.Layer].Count);
            return Round(PointOnTrack(angle, lane));
        }

        /// <summary>
        /// Every pixel of the path between two connected nodes, from the first node's pixel to the
        /// second's. It follows the track's curve and drifts between lanes halfway, so it never
        /// leaves the track. Paths to the boss run straight down the corridor to the altar.
        /// </summary>
        public static List<Vector2Int> PathPixels(MapNode from, MapNode to, MapData map)
        {
            Vector2Int a = NodePixel(from, map);
            Vector2Int b = NodePixel(to, map);
            if (from.Type == NodeType.Boss || to.Type == NodeType.Boss) return Line(a, b);

            int nonBoss = Mathf.Max(1, map.LayerCount - 1);
            float angleA = LayerAngle(from.Layer, nonBoss);
            float angleB = LayerAngle(to.Layer, nonBoss);
            float laneA = LaneOffset(from.Column, map.Layers[from.Layer].Count);
            float laneB = LaneOffset(to.Column, map.Layers[to.Layer].Count);

            var result = new List<Vector2Int> { a };
            int samples = Mathf.Max(8, Mathf.CeilToInt(Mathf.Abs(angleB - angleA) * 4f));
            for (int i = 1; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector2Int p = i == samples
                    ? b
                    : Round(PointOnTrack(Mathf.Lerp(angleA, angleB, t), Mathf.Lerp(laneA, laneB, Mathf.SmoothStep(0f, 1f, t))));
                AppendLine(result, p);
            }
            return result;
        }

        /// <summary>Pixels of a straight line, both ends included.</summary>
        public static List<Vector2Int> Line(Vector2Int a, Vector2Int b)
        {
            var result = new List<Vector2Int> { a };
            AppendLine(result, b);
            return result;
        }

        /// <summary>Local position under the map root of a map pixel's bottom-left corner.</summary>
        public static Vector3 PixelToWorld(Vector2Int pixel) =>
            new((pixel.x - MapWidth / 2f) / PixelsPerUnit, (MapHeight / 2f - pixel.y - 1f) / PixelsPerUnit, 0f);

        /// <summary>Local position under the map root of a fractional map point (no corner offset).</summary>
        public static Vector3 PointToWorld(Vector2 point) =>
            new((point.x - MapWidth / 2f) / PixelsPerUnit, (MapHeight / 2f - point.y) / PixelsPerUnit, 0f);

        /// <summary>Fractional map point under a local position under the map root.</summary>
        public static Vector2 WorldToPoint(Vector2 local) =>
            new(local.x * PixelsPerUnit + MapWidth / 2f, MapHeight / 2f - local.y * PixelsPerUnit);

        /// <summary>Round a fractional map point to the pixel it falls in.</summary>
        public static Vector2Int Round(Vector2 point) => new(Mathf.FloorToInt(point.x + 0.5f), Mathf.FloorToInt(point.y + 0.5f));

        /// <summary>Append a Bresenham line from the list's last pixel to <paramref name="to"/>, without repeating the start.</summary>
        private static void AppendLine(List<Vector2Int> list, Vector2Int to)
        {
            Vector2Int from = list[list.Count - 1];
            int dx = Mathf.Abs(to.x - from.x), dy = -Mathf.Abs(to.y - from.y);
            int sx = from.x < to.x ? 1 : -1, sy = from.y < to.y ? 1 : -1;
            int err = dx + dy;
            int x = from.x, y = from.y;
            while (x != to.x || y != to.y)
            {
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x += sx; }
                if (e2 <= dx) { err += dx; y += sy; }
                list.Add(new Vector2Int(x, y));
            }
        }
    }
}
