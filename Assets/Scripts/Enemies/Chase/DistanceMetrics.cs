// PBT 10 - Fantazmat inteligjente
// Distance functions used by the greedy chase of the Bugs.
// Grid convention for the whole Chase module: x = column, y = row,
// row 0 = first line of the level layout file, so "Up" is (0, -1).
using UnityEngine;

namespace Nexus.Chase
{
    public enum DistanceMetric
    {
        Euclidean,
        Manhattan
    }

    public static class DistanceMetrics
    {
        /// <summary>Real distance between two cells (for display / logs).</summary>
        public static float Distance(Vector2Int a, Vector2Int b, DistanceMetric metric)
        {
            int dx = a.x - b.x;
            int dy = a.y - b.y;
            if (metric == DistanceMetric.Manhattan)
                return Mathf.Abs(dx) + Mathf.Abs(dy);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Integer comparison key with the same ordering as Distance().
        /// Euclidean uses the squared distance (sqrt is monotonic, so the
        /// order is identical and we avoid float ties / rounding).
        /// </summary>
        public static int Key(Vector2Int a, Vector2Int b, DistanceMetric metric)
        {
            int dx = a.x - b.x;
            int dy = a.y - b.y;
            if (metric == DistanceMetric.Manhattan)
                return Mathf.Abs(dx) + Mathf.Abs(dy);
            return dx * dx + dy * dy;
        }
    }
}
