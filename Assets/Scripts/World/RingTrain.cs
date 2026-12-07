using System.Collections.Generic;
using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// Level 3 THE RING LINE (7 Dec): real trains on the main loop track that circles the city. Touching one costs a
    /// life (like a Bug; the Energy Shield absorbs it). Crossing the track becomes a timing challenge: watch the
    /// headlights and the minimap. The loop is the rectangle around all track cells of the layout ('=' and '|').
    /// Bugs are not affected. Trains run all the time (also before Pac-Man moves), but only hurt while playing.
    /// </summary>
    public class RingTrain : MonoBehaviour
    {
        public static readonly List<RingTrain> All = new List<RingTrain>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        /// <summary>Grid position of the front car (minimap).</summary>
        public Vector2 HeadGrid { get; private set; }

        LevelBuilder level;
        readonly List<Vector3> path = new List<Vector3>();
        float length, s;
        readonly List<Transform> cars = new List<Transform>();
        public float speed = 3.4f;               // cells per second (Pac-Man ~4)
        const float CarLen = 1.3f, CarGap = 0.12f;
        const int Cars = 3;

        /// <summary>Builds the trains when the level has a closed loop of track (Level 3).</summary>
        public static void BuildAll(LevelBuilder l, Transform parent, int count = 2)
        {
            if (l.TrackCells.Count < 8) return;
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            foreach (var c in l.TrackCells)
            {
                x0 = Mathf.Min(x0, c.x); y0 = Mathf.Min(y0, c.y); x1 = Mathf.Max(x1, c.x); y1 = Mathf.Max(y1, c.y);
            }
            // only a real loop: all four corners must be track
            foreach (var corner in new[] { new Vector2Int(x0, y0), new Vector2Int(x1, y0), new Vector2Int(x1, y1), new Vector2Int(x0, y1) })
                if (!l.TrackCells.Contains(corner)) return;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"RingTrain{i}");
                go.transform.SetParent(parent, false);
                var t = go.AddComponent<RingTrain>();
                t.level = l;
                foreach (var g in new[] { new Vector2Int(x0, y0), new Vector2Int(x1, y0), new Vector2Int(x1, y1), new Vector2Int(x0, y1) })
                    t.path.Add(l.CellToWorld(g) + Vector3.up * 0.06f);
                for (int k = 0; k < 4; k++) t.length += (t.path[(k + 1) % 4] - t.path[k]).magnitude;
                t.s = t.length * (0.25f + i / (float)count);   // spread out, never at the start station first
                t.BuildCars();
                All.Add(t);
            }
        }

        void OnDestroy() => All.Remove(this);

        void BuildCars()
        {
            var body = Visuals.Lit(Visuals.Hex("#B8C0CA"), 0.85f, 0.7f);
            var roof = Visuals.Lit(Visuals.Hex("#4A505A"), 0.7f, 0.5f);
            var windows = Visuals.GetMaterial(Visuals.Hex("#BFEFFF"), Visuals.Hex("#BFEFFF"), 1.8f);
            var stripe = Visuals.GetMaterial(RingLine.RingColor, RingLine.RingColor, 2.6f);
            var head = Visuals.GetMaterial(Color.white, Color.white, 5f);
            var tail = Visuals.GetMaterial(Visuals.CorruptedRed, Visuals.CorruptedRed, 3f);
            for (int i = 0; i < Cars; i++)
            {
                var car = new GameObject($"Car{i}").transform;
                car.SetParent(transform, false);
                Visuals.Shape(PrimitiveType.Cube, "Body", car, new Vector3(0f, 0.3f, 0f), new Vector3(0.66f, 0.46f, CarLen), body);
                Visuals.Shape(PrimitiveType.Cube, "Roof", car, new Vector3(0f, 0.55f, 0f), new Vector3(0.52f, 0.05f, CarLen * 0.94f), roof);
                Visuals.Shape(PrimitiveType.Cube, "RoofStripe", car, new Vector3(0f, 0.58f, 0f), new Vector3(0.1f, 0.02f, CarLen * 0.9f), stripe);
                foreach (float sx in new[] { -0.335f, 0.335f })
                {
                    Visuals.Shape(PrimitiveType.Cube, "Windows", car, new Vector3(sx, 0.37f, 0f), new Vector3(0.01f, 0.13f, CarLen * 0.86f), windows);
                    Visuals.Shape(PrimitiveType.Cube, "Stripe", car, new Vector3(sx, 0.2f, 0f), new Vector3(0.012f, 0.05f, CarLen * 0.98f), stripe);
                }
                if (i == 0)
                {
                    Visuals.Shape(PrimitiveType.Cube, "Headlights", car, new Vector3(0f, 0.24f, CarLen / 2f + 0.005f), new Vector3(0.46f, 0.07f, 0.01f), head);
                    var l = new GameObject("Headlight").AddComponent<Light>();
                    l.transform.SetParent(car, false);
                    l.transform.localPosition = new Vector3(0f, 0.4f, CarLen / 2f + 0.9f);
                    l.type = LightType.Point;
                    l.color = Visuals.Hex("#DDEFFF");
                    l.range = 4f;
                    l.intensity = 3f;
                    l.shadows = LightShadows.None;
                }
                if (i == Cars - 1)
                    Visuals.Shape(PrimitiveType.Cube, "TailLights", car, new Vector3(0f, 0.24f, -CarLen / 2f - 0.005f), new Vector3(0.46f, 0.06f, 0.01f), tail);
                foreach (var r in car.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cars.Add(car);
            }
        }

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
            if (length <= 0f || PauseMenu.Paused) return;
            s += speed * level.cellSize * Time.deltaTime;
            var player = PlayerMovement.Instance;
            var gm = GameManager.Instance;
            bool canHit = player != null && gm != null && gm.IsPlaying;
            var pp = player != null ? player.transform.position : Vector3.zero;
            for (int i = 0; i < cars.Count; i++)
            {
                float front = s - i * (CarLen + CarGap);
                var pf = At(front);
                var pb = At(front - CarLen);
                var dir = pf - pb;
                if (dir.sqrMagnitude < 0.0001f) continue;
                cars[i].position = (pf + pb) / 2f;
                cars[i].rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                if (canHit && DistXZ(pp, pb, pf) < 0.55f)
                {
                    var lives = player.GetComponent<PlayerLives>();
                    if (lives != null) lives.TrainHit();
                    canHit = false;
                }
            }
            var h = At(s);
            HeadGrid = new Vector2(h.x / level.cellSize, level.Height - 1 - h.z / level.cellSize);
        }

        static float DistXZ(Vector3 p, Vector3 a, Vector3 b)
        {
            var p2 = new Vector2(p.x, p.z); var a2 = new Vector2(a.x, a.z); var b2 = new Vector2(b.x, b.z);
            var ab = b2 - a2;
            float t = Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return (a2 + ab * t - p2).magnitude;
        }
    }
}
