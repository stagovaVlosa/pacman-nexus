using UnityEngine;

namespace Nexus
{
    /// <summary>Level 3 Amusement Park: turns a ride (carousel, ferris wheel, swing ride, teacups) around a local axis.
    /// needsPower: stands still until the park has power again (ParkPower), then speeds up.
    /// keepUpright: child objects (ferris wheel cabins) that stay level while the ride turns.</summary>
    public class ParkSpinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 20f;
        public bool needsPower = true;
        public Transform[] keepUpright;

        void Update()
        {
            float k = needsPower ? ParkPower.Ramp : 1f;
            if (k > 0f) transform.Rotate(axis, degreesPerSecond * k * Time.deltaTime, Space.Self);
        }

        void LateUpdate()
        {
            if (keepUpright == null) return;
            foreach (var t in keepUpright) if (t != null) t.rotation = Quaternion.identity;
        }
    }
}
