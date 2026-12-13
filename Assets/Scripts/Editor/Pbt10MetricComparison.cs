// PBT 10 - Fantazmat inteligjente
// Menu: Nexus > PBT10 > Compare Distance Metrics
// Runs the greedy chase with Euclidean and Manhattan on the real Level 1 sections
// (A, B, C), from every Bug start (H, B, S, 1-9) and from every free cell, toward
// Pac-Man's start (P). Writes Docs/PBT10_Comparison.csv and prints a summary.
using System.IO;
using System.Text;
using Nexus.Chase;
using UnityEditor;
using UnityEngine;

namespace Nexus.EditorTools
{
    public static class Pbt10MetricComparison
    {
        static readonly string[] Layouts =
        {
            "Assets/Levels/Level1_SectionA.txt",
            "Assets/Levels/Level1_SectionB.txt",
            "Assets/Levels/Level1_SectionC.txt",
        };
        const string CsvPath = "Docs/PBT10_Comparison.csv";

        [MenuItem("Nexus/PBT10/Compare Distance Metrics")]
        public static void Run()
        {
            var csv = new StringBuilder("map,start_symbol,start_x,start_y,metric,outcome,steps,shortest,ties,dead_end_turns,invalid_move\n");
            var summary = new StringBuilder("[PBT10] Greedy chase, Euclidean vs Manhattan, target = P (static)\n");
            var metrics = (DistanceMetric[])System.Enum.GetValues(typeof(DistanceMetric));

            foreach (var path in Layouts)
            {
                var text = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if (text == null) { summary.AppendLine("  missing " + path); continue; }
                var map = new GridMap(text.text);
                string name = Path.GetFileNameWithoutExtension(path);
                if (!map.TryFind('P', out var target)) { summary.AppendLine($"  {name}: no P"); continue; }
                summary.AppendLine($"  {name} {map.Width}x{map.Height}, P {target}");

                // 1) Bug starts from the layout
                foreach (char s in "HBS123456789")
                    foreach (var start in map.FindAll(s))
                        foreach (var m in metrics)
                        {
                            var r = ChaseSimulator.Run(map.IsWalkable, start, target, m);
                            csv.AppendLine(Row(name, s, start, r));
                            summary.AppendLine($"    {s} {start} {m,-9}: {r.Outcome,-8} steps {r.Steps,3} (shortest {r.ShortestPath}) ties {r.Ties}");
                        }

                // 2) Every free cell as a start
                foreach (var m in metrics)
                {
                    int total = 0, caught = 0, stuck = 0, extra = 0, optimal = 0, ties = 0, invalid = 0;
                    for (int y = 0; y < map.Height; y++)
                        for (int x = 0; x < map.Width; x++)
                        {
                            var c = new Vector2Int(x, y);
                            if (!map.IsWalkable(c) || c == target) continue;
                            var r = ChaseSimulator.Run(map.IsWalkable, c, target, m);
                            total++;
                            ties += r.Ties;
                            if (r.InvalidMove) invalid++;
                            if (r.Outcome == ChaseOutcome.Caught)
                            {
                                caught++;
                                extra += r.Steps - r.ShortestPath;
                                if (r.Steps == r.ShortestPath) optimal++;
                            }
                            else stuck++;
                            csv.AppendLine(Row(name, '*', c, r));
                        }
                    summary.AppendLine($"    ALL {m,-9}: {total} starts, caught {caught}, stuck {stuck}, optimal {optimal}, " +
                                       $"avg extra steps {(caught > 0 ? (float)extra / caught : 0):0.00}, ties/chase {(total > 0 ? (float)ties / total : 0):0.00}, invalid moves {invalid}");
                }
            }

            Directory.CreateDirectory("Docs");
            File.WriteAllText(CsvPath, csv.ToString());
            Debug.Log(summary + $"  CSV: {CsvPath}");
        }

        static string Row(string map, char s, Vector2Int c, ChaseResult r) =>
            $"{map},{s},{c.x},{c.y},{r.Metric},{r.Outcome},{r.Steps},{r.ShortestPath},{r.Ties},{r.Reversals},{r.InvalidMove}";
    }
}
