using System.Collections.Generic;
using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// The Ring Line (one-city redesign, user idea 6 Dec): the city's ring railway runs around EVERY level, two cells
    /// outside the maze, in a channel kept free of the surrounding buildings (RealisticCity.BuildSkyline /
    /// BuildUndergroundBand skip OnRing cells). A lit train keeps circling it, on its way to the other districts.
    ///  - Neon City: elevated "L" line on steel pylons between the buildings.
    ///  - Skyline: a sky bridge track at deck level, pylons down into the clouds.
    ///  - Underground: a track on the tunnel floor.
    /// The minimap draws the ring and the train (TrainGrid). Purely visual: the player never walks on it.
    /// </summary>
    public class RingLine : MonoBehaviour
    {
        public const int Offset = 2;                       // ring cells: 2 cells outside the maze border
        public static readonly Color RingColor = Visuals.Hex("#FF9A3C");   // same orange as the City Map's rail lines

        public static RingLine Instance { get; private set; }
        /// <summary>Grid position (x, y as in the layout) of the train's front car, for the minimap.</summary>
        public static Vector2 TrainGrid { get; private set; }
        public static bool Active => Instance != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }

        LevelBuilder level;
        readonly List<Vector3> path = new List<Vector3>();   // closed loop, world space, at rail height
        float length, s;
        readonly List<Transform> cars = new List<Transform>();
        public float speed = 4.5f;
        const float CarLen = 1.35f, CarGap = 0.12f;

        /// <summary>True for cells on the ring (outside the maze). Needs a skyline band of at least 3 cells.</summary>
        public static bool OnRing(LevelBuilder l, Vector2Int c)
        {
            if (l == null || l.skylineBand < Offset + 1 || l.theme == LevelTheme.UndergroundTransit || l.theme == LevelTheme.AmusementPark || l.theme == LevelTheme.DataCore) return false;   // Level 3 IS the Ring Line
            int x0 = -Offset, y0 = -Offset, x1 = l.Width - 1 + Offset, y1 = l.Height - 1 + Offset;
            bool onX = (c.x == x0 || c.x == x1) && c.y >= y0 && c.y <= y1;
            bool onY = (c.y == y0 || c.y == y1) && c.x >= x0 && c.x <= x1;
            return onX || onY;
        }

        public static void Build(LevelBuilder l, Transform parent)
        {
            if (l.skylineBand < Offset + 1 || l.theme == LevelTheme.UndergroundTransit || l.theme == LevelTheme.AmusementPark || l.theme == LevelTheme.DataCore) return;   // the park has its own fence
            var go = new GameObject("RingLine");
            go.transform.SetParent(parent, false);
            var ring = go.AddComponent<RingLine>();
            ring.level = l;
            Instance = ring;
            ring.BuildTrack();
            ring.BuildTrain();
        }

        float DeckY => level.theme == LevelTheme.NeonDistrict ? 0.8f : 0f;

        void BuildTrack()
        {
            float cs = level.cellSize, y = DeckY;
            var a = level.CellToWorld(new Vector2Int(-Offset, -Offset));                                   // north-west
            var b = level.CellToWorld(new Vector2Int(level.Width - 1 + Offset, -Offset));                  // north-east
            var c = level.CellToWorld(new Vector2Int(level.Width - 1 + Offset, level.Height - 1 + Offset)); // south-east
            var d = level.CellToWorld(new Vector2Int(-Offset, level.Height - 1 + Offset));                 // south-west
            var corners = new[] { a, b, c, d };

            var deck = new MeshBuilder();
            var rails = new MeshBuilder();
            var ties = new MeshBuilder();
            var glow = new MeshBuilder();
            var pylons = new MeshBuilder();
            bool under = level.theme == LevelTheme.UndergroundTransit, sky = level.theme == LevelTheme.SkylineZone;
            float pylonDown = sky ? 9f : y;   // sky: down into the clouds

            for (int i = 0; i < 4; i++)
            {
                var p0 = corners[i] + Vector3.up * y;
                var p1 = corners[(i + 1) % 4] + Vector3.up * y;
                var dir = (p1 - p0).normalized;
                float len = (p1 - p0).magnitude;
                var mid = (p0 + p1) / 2f;
                var rot = Quaternion.LookRotation(dir);
                var across = Vector3.Cross(Vector3.up, dir);
                deck.Box(mid + Vector3.down * 0.07f, new Vector3(0.86f * cs, 0.14f, len + 0.86f * cs), rot);
                foreach (float o in new[] { -0.2f, 0.2f })
                    rails.Box(mid + across * o + Vector3.up * 0.05f, new Vector3(0.05f, 0.06f, len + 0.4f), rot);
                foreach (float o in new[] { -0.43f, 0.43f })
                    glow.Box(mid + across * o + Vector3.up * 0.02f, new Vector3(0.04f, 0.03f, len + 0.86f * cs), rot);
                for (float t = 0.25f; t < len; t += 0.5f)
                    ties.Box(p0 + dir * t + Vector3.up * 0.015f, new Vector3(0.6f, 0.03f, 0.1f), rot);
                if (!under)
                    for (float t = 1.5f; t < len - 0.5f; t += 3f)
                    {
                        var foot = p0 + dir * t;
                        float top = foot.y - 0.14f, bottom = sky ? -pylonDown : 0f;
                        pylons.Box(new Vector3(foot.x, (top + bottom) / 2f, foot.z), new Vector3(0.16f, top - bottom, 0.16f), rot);
                    }
            }
            Part("RingDeck", deck, Visuals.Lit(Visuals.Hex("#1C1F25"), 0.6f, 0.45f));
            Part("RingRails", rails, Visuals.Lit(Visuals.Hex("#C8D0DA"), 0.9f, 0.85f));
            Part("RingTies", ties, Visuals.Lit(Visuals.Hex("#34373D"), 0.2f, 0.3f));
            Part("RingGlow", glow, Visuals.GetMaterial(RingColor * 0.5f, RingColor, 2.6f));
            if (!under) Part("RingPylons", pylons, Visuals.Lit(Visuals.Hex("#2A2E35"), 0.7f, 0.5f));

            // the loop the train follows (clockwise seen from above, rail height)
            path.Clear();
            foreach (var p in corners) path.Add(p + Vector3.up * (y + 0.08f));
            length = 0f;
            for (int i = 0; i < 4; i++) length += (path[(i + 1) % 4] - path[i]).magnitude;
        }

        void Part(string name, MeshBuilder mb, Material m)
        {
            var go = Visuals.MeshPart(name, transform, mb.ToMesh(name), m, false);
            go.isStatic = true;
        }

        void BuildTrain()
        {
            var body = Visuals.Lit(Visuals.Hex("#B8C0CA"), 0.85f, 0.7f);
            var roof = Visuals.Lit(Visuals.Hex("#4A505A"), 0.7f, 0.5f);
            var windows = Visuals.GetMaterial(Visuals.Hex("#BFEFFF"), Visuals.Hex("#BFEFFF"), 1.6f);
            var stripe = Visuals.GetMaterial(RingColor, RingColor, 2.2f);
            var head = Visuals.GetMaterial(Color.white, Color.white, 4f);
            int n = 4;
            for (int i = 0; i < n; i++)
            {
                var car = new GameObject($"RingCar{i}").transform;
                car.SetParent(transform, false);
                Visuals.Shape(PrimitiveType.Cube, "Body", car, new Vector3(0f, 0.3f, 0f), new Vector3(0.62f, 0.44f, CarLen), body);
                Visuals.Shape(PrimitiveType.Cube, "Roof", car, new Vector3(0f, 0.54f, 0f), new Vector3(0.5f, 0.05f, CarLen * 0.94f), roof);
                foreach (float sx in new[] { -0.315f, 0.315f })
                {
                    Visuals.Shape(PrimitiveType.Cube, "Windows", car, new Vector3(sx, 0.36f, 0f), new Vector3(0.01f, 0.13f, CarLen * 0.86f), windows);
                    Visuals.Shape(PrimitiveType.Cube, "Stripe", car, new Vector3(sx, 0.2f, 0f), new Vector3(0.012f, 0.04f, CarLen * 0.98f), stripe);
                }
                if (i == 0)
                {
                    Visuals.Shape(PrimitiveType.Cube, "Headlights", car, new Vector3(0f, 0.22f, CarLen / 2f + 0.005f), new Vector3(0.42f, 0.06f, 0.01f), head);
                    var l = new GameObject("Headlight").AddComponent<Light>();
                    l.transform.SetParent(car, false);
                    l.transform.localPosition = new Vector3(0f, 0.35f, CarLen / 2f + 0.6f);
                    l.type = LightType.Point;
                    l.color = Visuals.Hex("#DDEFFF");
                    l.range = 3.5f;
                    l.intensity = 2.2f;
                    l.shadows = LightShadows.None;
                }
                foreach (var r in car.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cars.Add(car);
            }
            s = Random.value * length;
        }

        /// <summary>Point on the closed loop at distance d (wraps).</summary>
        Vector3 At(float d)
        {
            d = Mathf.Repeat(d, length);
            for (int i = 0; i < 4; i++)
            {
                var p0 = path[i];
                var p1 = path[(i + 1) % 4];
                float l = (p1 - p0).magnitude;
                if (d <= l) return Vector3.Lerp(p0, p1, d / l);
                d -= l;
            }
            return path[0];
        }

        void Update()
        {
            if (length <= 0f) return;
            s += speed * Time.deltaTime;
            for (int i = 0; i < cars.Count; i++)
            {
                float front = s - i * (CarLen + CarGap);
                // orientation from two points on the loop: cars turn smoothly round the corners
                var pf = At(front);
                var pb = At(front - CarLen);
                var mid = (pf + pb) / 2f;
                var dir = pf - pb;
                if (dir.sqrMagnitude < 0.0001f) continue;
                cars[i].position = mid;
                cars[i].rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
            var head = At(s);
            TrainGrid = new Vector2(head.x / level.cellSize, level.Height - 1 - head.z / level.cellSize);
        }
    }
}
