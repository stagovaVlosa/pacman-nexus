using UnityEngine;

namespace Nexus
{
    /// <summary>Level 3 Amusement Park: moves the roller coaster cars along the closed track
    /// (slow on the hill tops, fast at the bottom). Purely visual.</summary>
    public class ParkCoaster : MonoBehaviour
    {
        Vector3[] path;
        float[] cum;
        Transform[] cars;
        float total, s, topY, spacing;

        public void Init(Vector3[] closedPath, Transform[] carObjects, float carSpacing)
        {
            path = closedPath; cars = carObjects; spacing = carSpacing;
            cum = new float[path.Length + 1];
            topY = float.MinValue;
            for (int i = 0; i < path.Length; i++)
            {
                cum[i + 1] = cum[i] + Vector3.Distance(path[i], path[(i + 1) % path.Length]);
                topY = Mathf.Max(topY, path[i].y);
            }
            total = cum[path.Length];
            Place();
        }

        void Update()
        {
            if (path == null || total <= 0f) return;
            float y = Sample(s, out _).y;
            float v = 2f + 2.6f * Mathf.Sqrt(Mathf.Max(0f, topY - y));
            s = Mathf.Repeat(s + v * Time.deltaTime, total);
            Place();
        }

        void Place()
        {
            for (int i = 0; i < cars.Length; i++)
            {
                if (cars[i] == null) continue;
                var p = Sample(s - i * spacing, out var tan);
                cars[i].SetPositionAndRotation(p, Quaternion.LookRotation(tan, Vector3.up));
            }
        }

        Vector3 Sample(float d, out Vector3 tan)
        {
            d = Mathf.Repeat(d, total);
            int lo = 0, hi = path.Length - 1;
            while (lo < hi) { int mid = (lo + hi + 1) / 2; if (cum[mid] <= d) lo = mid; else hi = mid - 1; }
            var a = path[lo]; var b = path[(lo + 1) % path.Length];
            float seg = cum[lo + 1] - cum[lo];
            tan = (b - a).sqrMagnitude > 1e-8f ? (b - a).normalized : Vector3.forward;
            return Vector3.Lerp(a, b, seg > 0f ? (d - cum[lo]) / seg : 0f);
        }
    }
}
