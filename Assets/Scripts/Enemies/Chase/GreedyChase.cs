// PBT 10 - Fantazmat inteligjente
// Greedy (local) chase rule: at every cell the Bug looks at the allowed
// neighbour cells and moves to the one closest to the target.
using System;
using UnityEngine;

namespace Nexus.Chase
{
    public struct ChaseDecision
    {
        public Vector2Int Direction;  // (0,0) when Caught or Blocked
        public bool Caught;           // Bug is already on the target cell
        public bool Blocked;          // no walkable neighbour at all
        public bool Reversed;         // dead end: the only move was going back
        public bool Tie;              // 2+ candidates had the same best key
        public int CandidateCount;    // allowed moves considered
        public int Key;               // distance key of the chosen cell
    }

    public static class GreedyChase
    {
        public static readonly Vector2Int Up = new Vector2Int(0, -1);
        public static readonly Vector2Int Left = new Vector2Int(-1, 0);
        public static readonly Vector2Int Down = new Vector2Int(0, 1);
        public static readonly Vector2Int Right = new Vector2Int(1, 0);

        /// <summary>Fixed tie-break order (same as the arcade game): Up, Left, Down, Right.</summary>
        public static readonly Vector2Int[] Priority = { Up, Left, Down, Right };

        /// <summary>
        /// Chooses the next direction.
        /// Rules:
        ///  1. Only walkable neighbour cells are candidates (never through walls).
        ///  2. The Bug does not turn back (reverse of currentDir) unless it is the
        ///     only possible move (dead end).
        ///  3. Pick the candidate with the smallest distance key to the target.
        ///  4. Ties: the first direction in Priority wins.
        /// currentDir = (0,0) means "standing still" (start, respawn): all 4 allowed.
        /// </summary>
        public static ChaseDecision ChooseMove(
            Func<Vector2Int, bool> isWalkable,
            Vector2Int bug,
            Vector2Int target,
            Vector2Int currentDir,
            DistanceMetric metric)
        {
            var decision = new ChaseDecision();
            if (bug == target)
            {
                decision.Caught = true;
                return decision;
            }

            bool moving = currentDir != Vector2Int.zero;
            Vector2Int reverse = -currentDir;
            int bestKey = int.MaxValue;
            Vector2Int best = Vector2Int.zero;
            int candidates = 0;
            bool tie = false;

            for (int i = 0; i < Priority.Length; i++)
            {
                Vector2Int dir = Priority[i];
                if (moving && dir == reverse) continue;
                if (!isWalkable(bug + dir)) continue;

                candidates++;
                int key = DistanceMetrics.Key(bug + dir, target, metric);
                if (key < bestKey)
                {
                    bestKey = key;
                    best = dir;
                    tie = false;
                }
                else if (key == bestKey)
                {
                    tie = true; // earlier direction keeps priority
                }
            }

            if (candidates == 0)
            {
                if (moving && isWalkable(bug + reverse))
                {
                    decision.Direction = reverse;
                    decision.Reversed = true;
                    decision.CandidateCount = 1;
                    decision.Key = DistanceMetrics.Key(bug + reverse, target, metric);
                    return decision;
                }
                decision.Blocked = true;
                return decision;
            }

            decision.Direction = best;
            decision.CandidateCount = candidates;
            decision.Tie = tie;
            decision.Key = bestKey;
            return decision;
        }
    }
}
