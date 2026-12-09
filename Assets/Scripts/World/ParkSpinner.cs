using UnityEngine;

namespace Nexus
{
    /// <summary>Level 3 Amusement Park: turns a ride (carousel, ferris wheel, swing ride) around a local axis.
    /// keepUpright: child objects (ferris wheel cabins) that stay level while the ride turns.</summary>
    public class ParkSpinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 20f;
        public Transform[] keepUpright;

        void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);

        void LateUpdate()
        {
            if (keepUpright == null) return;
            foreach (var t in keepUpright) if (t != null) t.rotation = Quaternion.identity;
        }
    }
}
