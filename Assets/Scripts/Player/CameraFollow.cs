using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// Angled camera that smoothly follows PC Man. Never rotates.
    /// ~63° down and far enough to see at least 5-6 cells in every direction, and it leads a little
    /// in the direction PC Man is moving (look-ahead) so you see where you are going.
    /// BuildingFader makes buildings in front of PC Man see-through.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        [Range(30f, 89f)] public float viewPitch = 66f;   // degrees down from horizontal
        public float viewDistance = 9.5f;
        public float viewFov = 50f;
        public float smoothTime = 0.18f;
        [Tooltip("How far (world units) the camera leads in the movement direction")]
        public float leadDistance = 1.2f;
        public float lookAheadTime = 0.45f;

        Vector3 velocity, lead, leadVelocity, shakeOffset;
        /// <summary>Screen shake strength in world units (3-day plan 3.3: the ground shaking before the fall). 0 = off.</summary>
        public static float Shake;

        public Vector3 Offset => Quaternion.Euler(viewPitch, 0f, 0f) * new Vector3(0f, 0f, -viewDistance);

        void Start()
        {
            Shake = 0f;   // a new scene never starts shaking
            transform.rotation = Quaternion.Euler(viewPitch, 0f, 0f);
            if (TryGetComponent(out Camera cam)) cam.fieldOfView = viewFov;
            if (target == null && PlayerMovement.Instance != null) target = PlayerMovement.Instance.transform;
            if (target != null) transform.position = target.position + Offset;
        }

        void LateUpdate()
        {
            if (target == null)
            {
                if (PlayerMovement.Instance == null) return;
                target = PlayerMovement.Instance.transform;
            }

            // Lead toward the movement direction (grid y grows toward the camera, so world z = -y)
            var player = PlayerMovement.Instance;
            if (player != null && player.IsMoving)
            {
                var d = player.Direction;
                var wantLead = new Vector3(d.x, 0f, -d.y) * leadDistance;
                lead = Vector3.SmoothDamp(lead, wantLead, ref leadVelocity, lookAheadTime);
            }

            var basePos = Vector3.SmoothDamp(transform.position - shakeOffset, target.position + lead + Offset, ref velocity, smoothTime);
            shakeOffset = Shake > 0f ? Random.insideUnitSphere * Shake : Vector3.zero;
            transform.position = basePos + shakeOffset;
        }
    }
}
