// PBT 10 - Fantazmat inteligjente
// Step-by-step simulation of the greedy chase toward a target that does not
// move. Used by the EditMode tests and the "Nexus > PBT10" comparison tool.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nexus.Chase
{
    public enum ChaseOutcome
    {
        Caught,    // reached the target
        Stuck,     // repeated a (cell, direction) state: an endless loop
        Blocked,   // no move possible at all
        MaxSteps   // safety limit reached
    }

    public class ChaseResult
    {
        public DistanceMetric Metric;
        public ChaseOutcome Outcome;
        public int Steps;
        public int Ties;
        public int Reversals;
        public int ShortestPath = -1;    // BFS reference, -1 = unreachable
        public bool InvalidMove;         // must always stay false
        public List<Vector2Int> Path = new List<Vector2Int>();

        /// <summary>Steps / shortest path (1.0 = perfect). -1 when not caught.</summary>
        public float Efficiency =>
            Outcome == ChaseOutcome.Caught && Steps > 0 && ShortestPath > 0
                ? (float)ShortestPath / Steps : (Outcome == ChaseOutcome.Caught ? 1f : -1f);
    }

    public static class ChaseSimulator
    {
        public static ChaseResult Run(
            Func<Vector2Int, bool> isWalkable,
            Vector2Int start,
            Vector2Int target,
            DistanceMetric metric,
            int maxSteps = 500)
        {
            var result = new ChaseResult { Metric = metric };
            result.ShortestPath = ShortestPathLength(isWalkable, start, target, 10000);

            var seen = new HashSet<(Vector2Int, Vector2Int)>();
            Vector2Int pos = start;
            Vector2Int dir = Vector2Int.zero;
            result.Path.Add(pos);

            while (true)
            {
                var d = GreedyChase.ChooseMove(isWalkable, pos, target, dir, metric);
                if (d.Caught) { result.Outcome = ChaseOutcome.Caught; break; }
                if (d.Blocked) { result.Outcome = ChaseOutcome.Blocked; break; }
                if (result.Steps >= maxSteps) { result.Outcome = ChaseOutcome.MaxSteps; break; }

                // Target is static, so the rule is deterministic: the same
                // (cell, incoming direction) twice means an endless loop.
                if (!seen.Add((pos, dir))) { result.Outcome = ChaseOutcome.Stuck; break; }

                if (d.Tie) result.Ties++;
                if (d.Reversed) result.Reversals++;

                pos += d.Direction;
                dir = d.Direction;
                if (!isWalkable(pos)) result.InvalidMove = true;
                result.Steps++;
                result.Path.Add(pos);
            }
            return result;
        }

        /// <summary>BFS shortest path length (reference value, not used by the Bugs).</summary>
        public static int ShortestPathLength(Func<Vector2Int, bool> isWalkable, Vector2Int from, Vector2Int to, int limit)
        {
            if (from == to) return 0;
            var dist = new Dictionary<Vector2Int, int> { [from] = 0 };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            while (queue.Count > 0 && dist.Count < limit)
            {
                var c = queue.Dequeue();
                foreach (var dir in GreedyChase.Priority)
                {
                    var n = c + dir;
                    if (dist.ContainsKey(n) || !isWalkable(n)) continue;
                    dist[n] = dist[c] + 1;
                    if (n == to) return dist[n];
                    queue.Enqueue(n);
                }
            }
            return -1;
        }
    }
}
