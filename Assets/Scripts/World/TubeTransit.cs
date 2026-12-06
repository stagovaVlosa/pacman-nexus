using System.Collections;
using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// The ride through a glass transit tube between two sections of a level (one-city redesign).
    /// Depart(): after a section is complete and the player pressed ENTER at the station, Pac-Man rises up the
    /// shaft, races along the tube above the roofs, the screen fades out with the next section's name and the
    /// scene reloads with the next layout (LevelSession keeps score, energy and lives).
    /// StartArrival(): at the start of section B / C, Pac-Man comes in along the arrival tube, drops down the
    /// shaft onto the start cell and the camera settles behind him. Bugs wait for the first key press as usual,
    /// so the player gets a calm moment to look around before moving.
    /// While Busy, GameManager.IsPlaying is false (no movement, no Bugs).
    /// </summary>
    public class TubeTransit : MonoBehaviour
    {
        public static bool Busy { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Busy = false;

        bool arriving;
        float black;
        string title, subtitle;
        float titleAlpha;
        GUIStyle sTitle, sSub;

        public static void Depart()
        {
            if (Busy || TubeStation.Departure == null || PlayerMovement.Instance == null) return;
            Busy = true;
            new GameObject("TubeTransit").AddComponent<TubeTransit>();
        }

        public static void StartArrival()
        {
            Busy = true;
            new GameObject("TubeTransit").AddComponent<TubeTransit>().arriving = true;
        }

        void Start() => StartCoroutine(arriving ? Arrive() : Ride());

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        IEnumerator Ride()
        {
            var st = TubeStation.Departure;
            var player = PlayerMovement.Instance.transform;
            var cam = Camera.main;
            var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
            if (follow != null) follow.enabled = false;
            var lb = LevelBuilder.Instance;
            var gm = GameManager.Instance;

            // what to show on the way out
            int next = lb.SectionIndex + 1;
            title = lb.SectionLabel(next);
            subtitle = $"{lb.CoresInSection(next)} NEXUS CORES AHEAD";
            if (st.vertical) { yield return ElevatorDown(st, player, cam, gm, lb, next); yield break; }

            Vector3 p0 = player.position, camP0 = cam.transform.position;
            Quaternion camR0 = cam.transform.rotation;
            float fov0 = cam.fieldOfView;
            Vector3 side = Vector3.Cross(Vector3.up, st.runDir).normalized;   // camera looks at the tube from the side

            // 1. up the shaft (camera swings round to a low side view of the tube)
            float t0 = Time.time, dur = 1.3f;
            while (Time.time - t0 < dur)
            {
                float t = Smooth((Time.time - t0) / dur);
                player.position = Vector3.Lerp(p0, st.Top, t * t);
                var look = player.position;
                var camTo = st.Base + Vector3.up * 3.2f - side * 7.5f - st.runDir * 2.5f;
                cam.transform.position = Vector3.Lerp(camP0, camTo, Smooth(t * 1.4f));
                cam.transform.rotation = Quaternion.Slerp(camR0, Quaternion.LookRotation(look - cam.transform.position), Smooth(t * 1.4f));
                yield return null;
            }

            // 2. along the tube, camera chasing behind and above, rings rushing past
            t0 = Time.time; dur = 2.4f;
            while (Time.time - t0 < dur)
            {
                float u = (Time.time - t0) / dur, t = u * u * (2f - u);
                player.position = Vector3.Lerp(st.Top, st.End - st.runDir * 6f, t);
                var want = player.position - st.runDir * 3.2f + Vector3.up * 1.1f - side * 0.6f;
                cam.transform.position = Vector3.Lerp(cam.transform.position, want, 1f - Mathf.Exp(-Time.deltaTime * 6f));
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation,
                    Quaternion.LookRotation(player.position + st.runDir * 3f - cam.transform.position), 1f - Mathf.Exp(-Time.deltaTime * 6f));
                cam.fieldOfView = Mathf.Lerp(fov0, 72f, Smooth(u * 2f));
                if (u > 0.55f) { black = Smooth((u - 0.55f) / 0.45f); titleAlpha = black; }
                yield return null;
            }
            black = 1f; titleAlpha = 1f;
            yield return new WaitForSeconds(0.6f);

            // 3. next section: same scene, next layout, keep what the player has
            LevelSession.Section = next;
            LevelSession.Carry = true;
            LevelSession.Score = gm.Score;
            LevelSession.Energy = gm.Energy;
            LevelSession.Lives = gm.Lives;
            Busy = false;
            GameManager.LoadScene(gameObject.scene.path);
        }

        IEnumerator Arrive()
        {
            black = 1f; titleAlpha = 1f;
            yield return null;
            while (PlayerMovement.Instance == null || Camera.main == null || TubeStation.Arrival == null) yield return null;
            var lb = LevelBuilder.Instance;
            var st = TubeStation.Arrival;
            var player = PlayerMovement.Instance.transform;
            var cam = Camera.main;
            var follow = cam.GetComponent<CameraFollow>();
            if (follow != null) follow.enabled = false;
            title = lb.SectionLabel(lb.SectionIndex);
            subtitle = $"{lb.CoreCount} NEXUS CORES";
            if (st.vertical) { yield return ElevatorArrive(st, player, cam, follow, lb); yield break; }

            Vector3 rest = player.position;
            Vector3 side = Vector3.Cross(Vector3.up, st.runDir).normalized;
            float fov0 = cam.fieldOfView;

            // 1. in along the tube (towards the shaft), fading in from black
            float t0 = Time.time, dur = 2.0f;
            Vector3 from = st.End - st.runDir * 6f;
            while (Time.time - t0 < dur)
            {
                float u = (Time.time - t0) / dur, t = 1f - (1f - u) * (1f - u);
                player.position = Vector3.Lerp(from, st.Top, t);
                cam.transform.position = player.position + st.runDir * 3.4f + Vector3.up * 1.2f - side * 0.6f;
                cam.transform.rotation = Quaternion.LookRotation(player.position - st.runDir * 2f - cam.transform.position);
                cam.fieldOfView = Mathf.Lerp(72f, 58f, u);
                black = 1f - Smooth(u / 0.45f);
                titleAlpha = u < 0.6f ? 1f : 1f - Smooth((u - 0.6f) / 0.4f);
                yield return null;
            }
            black = 0f;

            // 2. drop down the shaft, camera moves out to the side
            var camFrom = cam.transform.position;
            var rotFrom = cam.transform.rotation;
            var camTo = st.Base + Vector3.up * 3.4f - side * 7.5f - st.runDir * 2.5f;
            t0 = Time.time; dur = 1.2f;
            while (Time.time - t0 < dur)
            {
                float t = Smooth((Time.time - t0) / dur);
                player.position = Vector3.Lerp(st.Top, rest, t);
                cam.transform.position = Vector3.Lerp(camFrom, camTo, t);
                cam.transform.rotation = Quaternion.Slerp(rotFrom, Quaternion.LookRotation(player.position - cam.transform.position), t);
                yield return null;
            }
            player.position = rest;

            // 3. settle into the normal play camera
            camFrom = cam.transform.position; rotFrom = cam.transform.rotation;
            float fovFrom = cam.fieldOfView;
            float pitch = follow != null ? follow.viewPitch : 66f;
            var offset = follow != null ? follow.Offset : Quaternion.Euler(pitch, 0f, 0f) * new Vector3(0f, 0f, -9.5f);
            float toFov = follow != null ? follow.viewFov : fov0;
            t0 = Time.time; dur = 1.1f;
            while (Time.time - t0 < dur)
            {
                float t = Smooth((Time.time - t0) / dur);
                cam.transform.position = Vector3.Lerp(camFrom, rest + offset, t);
                cam.transform.rotation = Quaternion.Slerp(rotFrom, Quaternion.Euler(pitch, 0f, 0f), t);
                cam.fieldOfView = Mathf.Lerp(fovFrom, toFov, t);
                yield return null;
            }
            if (follow != null) follow.enabled = true;
            titleAlpha = 0f;
            Busy = false;

            var byteComp = FindFirstObjectByType<ByteCompanion>();
            if (byteComp != null)
                byteComp.Say(lb.SectionIndex == lb.SectionCount - 1
                    ? $"Last section! {lb.CoreCount} Nexus Cores, then restart the Generator."
                    : $"Section {lb.SectionLetter}: {lb.CoreCount} Nexus Cores. More Bugs here - stay sharp!", 6f);
            Destroy(gameObject, 0.1f);
        }

        /// <summary>Skyline elevator (floors go UP: lower deck -> middle deck -> upper road): Pac-Man rises up the glass
        /// shaft and out of sight towards the floor above, the camera tilting up after him.</summary>
        IEnumerator ElevatorDown(TubeStation st, Transform player, Camera cam, GameManager gm, LevelBuilder lb, int next)
        {
            Vector3 p0 = player.position, camP0 = cam.transform.position;
            Quaternion camR0 = cam.transform.rotation;
            var side = Vector3.right;
            // 1. camera swings down to a low side view of the shaft
            float t0 = Time.time, dur = 0.9f;
            var camTo = st.Base + Vector3.up * 0.9f - Vector3.forward * 6.2f + side * 1.2f;
            while (Time.time - t0 < dur)
            {
                float t = Smooth((Time.time - t0) / dur);
                cam.transform.position = Vector3.Lerp(camP0, camTo, t);
                cam.transform.rotation = Quaternion.Slerp(camR0, Quaternion.LookRotation(st.Base + Vector3.up * 1.2f - camTo), t);
                yield return null;
            }
            // 2. up the shaft and beyond, camera rising behind him, towards the light
            t0 = Time.time; dur = 2.4f;
            var top = st.Base + Vector3.up * (TubeStation.ElevUp + 4f);
            while (Time.time - t0 < dur)
            {
                float u = (Time.time - t0) / dur;
                player.position = Vector3.Lerp(p0, top, u * u);
                var want = player.position + Vector3.down * 0.6f - Vector3.forward * 5.8f + side * 1.2f;
                cam.transform.position = Vector3.Lerp(cam.transform.position, want, 1f - Mathf.Exp(-Time.deltaTime * 4f));
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation,
                    Quaternion.LookRotation(player.position + Vector3.up * 0.8f - cam.transform.position), 1f - Mathf.Exp(-Time.deltaTime * 6f));
                if (u > 0.5f) { black = Smooth((u - 0.5f) / 0.5f); titleAlpha = black; }
                yield return null;
            }
            black = 1f; titleAlpha = 1f;
            yield return new WaitForSeconds(0.6f);
            LevelSession.Section = next;
            LevelSession.Carry = true;
            LevelSession.Score = gm.Score;
            LevelSession.Energy = gm.Energy;
            LevelSession.Lives = gm.Lives;
            Busy = false;
            GameManager.LoadScene(gameObject.scene.path);
        }

        /// <summary>Skyline elevator arrival: Pac-Man comes UP the shaft from the floor below and stops on the start cell.</summary>
        IEnumerator ElevatorArrive(TubeStation st, Transform player, Camera cam, CameraFollow follow, LevelBuilder lb)
        {
            Vector3 rest = player.position;
            var side = Vector3.right;
            var camPos = st.Base + Vector3.up * 2.4f - Vector3.forward * 6.4f + side * 1.2f;
            var from = st.Base + Vector3.down * (TubeStation.ElevDown - 0.8f);
            float t0 = Time.time, dur = 2.2f;
            while (Time.time - t0 < dur)
            {
                float u = (Time.time - t0) / dur;
                player.position = Vector3.Lerp(from, rest, 1f - (1f - u) * (1f - u));
                cam.transform.position = camPos;
                cam.transform.rotation = Quaternion.LookRotation(player.position - cam.transform.position);
                black = 1f - Smooth(u / 0.4f);
                titleAlpha = u < 0.55f ? 1f : 1f - Smooth((u - 0.55f) / 0.45f);
                yield return null;
            }
            player.position = rest;
            black = 0f;
            // settle into the normal play camera
            var camFrom = cam.transform.position; var rotFrom = cam.transform.rotation;
            float fovFrom = cam.fieldOfView;
            float pitch = follow != null ? follow.viewPitch : 66f;
            var offset = follow != null ? follow.Offset : Quaternion.Euler(pitch, 0f, 0f) * new Vector3(0f, 0f, -9.5f);
            float toFov = follow != null ? follow.viewFov : fovFrom;
            t0 = Time.time; dur = 1.1f;
            while (Time.time - t0 < dur)
            {
                float t = Smooth((Time.time - t0) / dur);
                cam.transform.position = Vector3.Lerp(camFrom, rest + offset, t);
                cam.transform.rotation = Quaternion.Slerp(rotFrom, Quaternion.Euler(pitch, 0f, 0f), t);
                cam.fieldOfView = Mathf.Lerp(fovFrom, toFov, t);
                yield return null;
            }
            if (follow != null) follow.enabled = true;
            titleAlpha = 0f;
            Busy = false;
            var byteComp = FindFirstObjectByType<ByteCompanion>();
            if (byteComp != null)
                byteComp.Say(lb.SectionIndex == lb.SectionCount - 1
                    ? $"The elevated road! {lb.CoreCount} Nexus Cores, then restart the Generator in the centre."
                    : $"{lb.SectionLabel(lb.SectionIndex)}: {lb.CoreCount} Nexus Cores. Watch the Sentinels!", 6f);
            Destroy(gameObject, 0.1f);
        }

        void OnGUI()
        {
            if (black <= 0.001f && titleAlpha <= 0.001f) return;
            GUI.depth = -50;
            if (black > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, black);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            }
            if (titleAlpha > 0f && title != null)
            {
                float k = Mathf.Max(0.35f, Screen.height / 1080f);
                if (sTitle == null)
                {
                    var f = GameHUD.HudFont;
                    sTitle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                    sSub = new GUIStyle(sTitle) { fontStyle = FontStyle.Bold };
                    if (f != null) { sTitle.font = f; sSub.font = f; }
                }
                sTitle.fontSize = Mathf.RoundToInt(72 * k);
                sSub.fontSize = Mathf.RoundToInt(20 * k);
                sTitle.normal.textColor = Color.white;
                sSub.normal.textColor = Visuals.Cyan;
                GUI.color = new Color(1f, 1f, 1f, titleAlpha);
                float cy = Screen.height * 0.5f;
                GUI.Label(new Rect(0, cy - 70f * k, Screen.width, 90f * k), Spaced(title), sTitle);
                GUI.Label(new Rect(0, cy + 22f * k, Screen.width, 30f * k), Spaced(subtitle), sSub);
                var lbNow = LevelBuilder.Instance;
                string via = lbNow != null && lbNow.theme == LevelTheme.SkylineZone ? "E L E V A T O R" : "T R A N S I T   T U B E";
                GUI.Label(new Rect(0, cy + 56f * k, Screen.width, 24f * k), via, new GUIStyle(sSub) { fontSize = Mathf.RoundToInt(13 * k), normal = { textColor = new Color(1f, 1f, 1f, 0.6f) } });
            }
            GUI.color = Color.white;
        }

        static string Spaced(string s) => string.Join(" ", s.ToCharArray()).Replace("   ", "     ");
    }
}
