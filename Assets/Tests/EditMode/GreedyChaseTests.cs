// PBT 10 - Fantazmat inteligjente: EditMode tests
// Window > General > Test Runner > EditMode > Run All
// Maps: H = Bug start, P = Pac-Man (target), # = wall.
using Nexus.Chase;
using NUnit.Framework;
using UnityEngine;

public class GreedyChaseTests
{
    static ChaseResult Chase(string layout, DistanceMetric metric)
    {
        var map = new GridMap(layout);
        Assert.IsTrue(map.TryFind('H', out var h), "map needs H");
        Assert.IsTrue(map.TryFind('P', out var p), "map needs P");
        return ChaseSimulator.Run(map.IsWalkable, h, p, metric);
    }

    static void AssertNeverThroughWalls(string layout, ChaseResult r)
    {
        var map = new GridMap(layout);
        Assert.IsFalse(r.InvalidMove);
        for (int i = 0; i < r.Path.Count; i++)
        {
            Assert.IsTrue(map.IsWalkable(r.Path[i]), $"cell {r.Path[i]} is a wall");
            if (i > 0)
            {
                var d = r.Path[i] - r.Path[i - 1];
                Assert.AreEqual(1, Mathf.Abs(d.x) + Mathf.Abs(d.y), "one orthogonal cell per step");
            }
        }
    }

    // ---------- 1. Free road ----------
    const string FreeRoad =
        "#########\n" +
        "#H......#\n" +
        "#.......#\n" +
        "#.......#\n" +
        "#......P#\n" +
        "#########";

    [TestCase(DistanceMetric.Euclidean)]
    [TestCase(DistanceMetric.Manhattan)]
    public void FreeRoad_CatchesOnShortestPath(DistanceMetric m)
    {
        var r = Chase(FreeRoad, m);
        Assert.AreEqual(ChaseOutcome.Caught, r.Outcome);
        Assert.AreEqual(9, r.ShortestPath);
        Assert.AreEqual(9, r.Steps);
        AssertNeverThroughWalls(FreeRoad, r);
    }

    // ---------- 2. Wall between the characters ----------
    const string WallBetween =
        "###########\n" +
        "#.........#\n" +
        "#....#....#\n" +
        "#H...#...P#\n" +
        "#....#....#\n" +
        "###########";

    [TestCase(DistanceMetric.Euclidean)]
    [TestCase(DistanceMetric.Manhattan)]
    public void WallBetween_GoesAroundNotThrough(DistanceMetric m)
    {
        var r = Chase(WallBetween, m);
        Assert.AreEqual(ChaseOutcome.Caught, r.Outcome);
        Assert.AreEqual(12, r.Steps);
        AssertNeverThroughWalls(WallBetween, r);
    }

    // ---------- 3. Dead end ----------
    const string DeadEnd =
        "#############\n" +
        "#...........#\n" +
        "#.#########.#\n" +
        "#H.......#P.#\n" +
        "#.########..#\n" +
        "#...........#\n" +
        "#############";

    [TestCase(DistanceMetric.Euclidean)]
    [TestCase(DistanceMetric.Manhattan)]
    public void DeadEnd_TurnsBackOnlyWhenNoOtherMove(DistanceMetric m)
    {
        var r = Chase(DeadEnd, m);
        Assert.AreEqual(ChaseOutcome.Caught, r.Outcome);
        Assert.AreEqual(1, r.Reversals, "exactly one U-turn, at the end of the corridor");
        Assert.AreEqual(29, r.Steps);         // shortest is 13: greedy enters the dead end first
        Assert.AreEqual(13, r.ShortestPath);
        AssertNeverThroughWalls(DeadEnd, r);
    }

    // ---------- 4. Same position ----------
    [TestCase(DistanceMetric.Euclidean)]
    [TestCase(DistanceMetric.Manhattan)]
    public void SamePosition_CaughtWithZeroSteps(DistanceMetric m)
    {
        var map = new GridMap(FreeRoad);
        var c = new Vector2Int(3, 2);
        var d = GreedyChase.ChooseMove(map.IsWalkable, c, c, Vector2Int.zero, m);
        Assert.IsTrue(d.Caught);
        Assert.AreEqual(Vector2Int.zero, d.Direction);
        Assert.AreEqual(0, ChaseSimulator.Run(map.IsWalkable, c, c, m).Steps);
    }

    // ---------- Rules ----------
    [Test]
    public void Distances_AreCorrect()
    {
        var a = new Vector2Int(0, 0);
        var b = new Vector2Int(3, 4);
        Assert.AreEqual(5f, DistanceMetrics.Distance(a, b, DistanceMetric.Euclidean), 1e-5f);
        Assert.AreEqual(7f, DistanceMetrics.Distance(a, b, DistanceMetric.Manhattan));
        Assert.AreEqual(25, DistanceMetrics.Key(a, b, DistanceMetric.Euclidean));
        Assert.AreEqual(7, DistanceMetrics.Key(a, b, DistanceMetric.Manhattan));
    }

    [Test]
    public void Tie_IsBrokenUpLeftDownRight()
    {
        // From (1,1) toward (3,3): Down and Right are both at Manhattan 3 -> Down wins.
        var map = new GridMap(FreeRoad);
        var d = GreedyChase.ChooseMove(map.IsWalkable, new Vector2Int(1, 1), new Vector2Int(3, 3),
                                       Vector2Int.zero, DistanceMetric.Manhattan);
        Assert.IsTrue(d.Tie);
        Assert.AreEqual(GreedyChase.Down, d.Direction);
    }

    [Test]
    public void NeverReverses_WhenAnotherMoveExists()
    {
        // Moving Right, target behind on the left: must not turn back in an open room.
        var map = new GridMap(FreeRoad);
        var d = GreedyChase.ChooseMove(map.IsWalkable, new Vector2Int(4, 2), new Vector2Int(1, 2),
                                       GreedyChase.Right, DistanceMetric.Euclidean);
        Assert.AreNotEqual(GreedyChase.Left, d.Direction);
        Assert.IsFalse(d.Reversed);
    }

    [Test]
    public void FullyWalledCell_IsBlocked()
    {
        var map = new GridMap("###\n#H#\n###\n#P#");
        var d = GreedyChase.ChooseMove(map.IsWalkable, new Vector2Int(1, 1), new Vector2Int(1, 3),
                                       Vector2Int.zero, DistanceMetric.Manhattan);
        Assert.IsTrue(d.Blocked);
    }

    // ---------- Comparison / limits of local chase ----------
    const string EuclidWins =
        "#########\n" +
        "#.H.....#\n" +
        "#.#.#P#.#\n" +
        "#.#.#.#.#\n" +
        "#.#.#.#.#\n" +
        "#...#...#\n" +
        "#########";

    [Test]
    public void EuclideanCatches_ManhattanLoops_SameMap()
    {
        var e = Chase(EuclidWins, DistanceMetric.Euclidean);
        var m = Chase(EuclidWins, DistanceMetric.Manhattan);
        Assert.AreEqual(ChaseOutcome.Caught, e.Outcome);
        Assert.AreEqual(4, e.Steps);
        Assert.AreEqual(ChaseOutcome.Stuck, m.Outcome, "Manhattan tie -> Down -> endless loop");
    }

    const string ManhattanWins =
        "#########\n" +
        "#H......#\n" +
        "#.#.#.#.#\n" +
        "#.#.#P#.#\n" +
        "#.#.#.#.#\n" +
        "#...#...#\n" +
        "#########";

    [Test]
    public void ManhattanCatches_EuclideanLoops_SameMap()
    {
        Assert.AreEqual(ChaseOutcome.Stuck, Chase(ManhattanWins, DistanceMetric.Euclidean).Outcome);
        Assert.AreEqual(ChaseOutcome.Caught, Chase(ManhattanWins, DistanceMetric.Manhattan).Outcome);
    }

    const string BothLoop =
        "#########\n" +
        "#.H.....#\n" +
        "#.#.#.#.#\n" +
        "#.#.#P#.#\n" +
        "#.#.#.#.#\n" +
        "#...#...#\n" +
        "#########";

    [TestCase(DistanceMetric.Euclidean)]
    [TestCase(DistanceMetric.Manhattan)]
    public void LocalChase_CanLoopForever_EvenWhenTargetIsReachable(DistanceMetric m)
    {
        var r = Chase(BothLoop, m);
        Assert.AreEqual(5, r.ShortestPath, "target is reachable");
        Assert.AreEqual(ChaseOutcome.Stuck, r.Outcome);
        AssertNeverThroughWalls(BothLoop, r);
    }
}
