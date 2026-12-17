using System.Collections.Generic;
using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// Level 3 Amusement Park (10 Dec): the abandoned park's power.
    ///  - Before the Generator: lamps and bulbs run on dying emergency power - some steady but dim, some flickering,
    ///    some almost dead; the rides stand still (ParkSpinner.needsPower, ParkCoaster).
    ///  - The carousel in the middle holds the Generator; a glass tube rises from it through the torn roof.
    ///    Its rings turn from red to cyan once every Nexus Core is collected.
    ///  - Level complete: the power comes back in a wave from the carousel, every light goes steady, the rides start.
    ///  - 3-day plan 3.3 (17 Dec): then the twist - the power drains away into the ground (rumble, lights die, camera
    ///    shake, BYTE warns), a green glowing shaft opens in the carousel floor, PC Man falls in, the screen fades to
    ///    green-black and the Data Core (Level 4) loads by itself. Replaces the old ride UP the glass tube.
    /// Also fades the carousel roof while PC Man is under it.
    /// </summary>
    public class ParkPower : MonoBehaviour
    {
        public enum Mode { Steady, Flicker, Dying }

        public static bool Powered { get; private set; }
        /// <summary>True from the moment the power starts draining until Level 4 loads (HUD hides REGION RESTORED).</summary>
        public static bool Descending { get; private set; }
        /// <summary>0 -> 1 over a few seconds after the power comes back (rides speed up with it).</summary>
        public static float Ramp => Powered ? Mathf.Clamp01((Time.time - poweredAt) / 4f) : 0f;
        static float poweredAt;

        struct LightEntry { public Light light; public float baseI; public Mode mode; public float seed; }
        struct MatEntry { public Material mat; public Color baseE; public Mode mode; public float seed; public Vector3 pos; }
        static readonly List<LightEntry> lights = new List<LightEntry>();
        static readonly List<MatEntry> mats = new List<MatEntry>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Clear(); }

        /// <summary>Called before the park is built.</summary>
        public static void Clear() { Powered = false; Descending = false; lights.Clear(); mats.Clear(); }

        public static void AddLight(Light l, Mode mode, float seed)
        {
            if (l != null) lights.Add(new LightEntry { light = l, baseI = l.intensity, mode = mode, seed = seed });
        }

        /// <summary>An emissive material that follows the power (all renderers using it flicker together).</summary>
        public static void AddMaterial(Material m, Mode mode, float seed, Vector3 pos = default)
        {
            if (m != null) mats.Add(new MatEntry { mat = m, baseE = m.GetColor("_EmissionColor"), mode = mode, seed = seed, pos = pos });
        }

        // ---- the finale (set up by RealisticCity.Park)
        public Vector3 center;
        public Renderer rings;
        public Material ringLocked, ringOpen;
        public Light tubeGlow;
        public Material[] roofMats;
        public float riseTo = 13f;

        bool opened, roofTransparent;
        float openT = 1f, roofAlpha = 1f, completeAt = -1f, riseFrom;
        // descent timeline (seconds after the level is complete)
        const float TDrain = 2.8f, THole = 4.0f, TFall = 4.8f, FallTime = 2.6f, TFade = 6.4f, TLoad = 8.0f;
        int step;   // 0 waiting, 1 draining, 2 hole open, 3 falling, 4 loading
        Transform hole, holeGlow;
        Light holeLight;
        CameraFollow camFollow;
        Vector3 camFrom, camTo;
        static Texture2D fadeTex;

        /// <summary>1 while the park has power, then dying out (with flicker) once the drain starts.</summary>
        float Drain(float t)
        {
            if (completeAt < 0f) return 1f;
            float tc = t - completeAt - TDrain;
            if (tc <= 0f) return 1f;
            float k = Mathf.Lerp(1f, 0.1f, Mathf.Clamp01(tc / 2.6f));
            return k * (Mathf.PerlinNoise(t * 9f, 0.37f) > 0.32f ? 1f : 0.25f);
        }

        static float Factor(Mode m, float seed, float t)
        {
            switch (m)
            {
                case Mode.Steady:
                    return 0.88f + 0.1f * Mathf.PerlinNoise(seed, t * 0.6f);
                case Mode.Flicker:
                    // on most of the time, then a burst of fast flicker
                    if (Mathf.PerlinNoise(seed, t * 0.8f) < 0.38f)
                        return Mathf.PerlinNoise(seed * 3.1f, t * 22f) > 0.5f ? 0.95f : 0.05f;
                    return 0.95f;
                default:
                    // almost dead: dark, with short weak flashes
                    return Mathf.PerlinNoise(seed, t * 0.7f) > 0.66f && Mathf.PerlinNoise(seed + 7.3f, t * 17f) > 0.45f ? 0.5f : 0.02f;
            }
        }

        void Update()
        {
            float t = Time.time;
            var gm = GameManager.Instance;

            // power wave from the carousel after the level is complete
            if (!Powered && gm != null && gm.LevelComplete)
            {
                Powered = true;
                poweredAt = t;
                completeAt = t;
            }
            float wave = Powered ? (t - poweredAt) * 22f : -1f;   // radius in units

            for (int i = 0; i < lights.Count; i++)
            {
                var e = lights[i];
                if (e.light == null) continue;
                bool on = Powered && FlatDist(e.light.transform.position) < wave;
                float f = (on ? 1f : Factor(e.mode, e.seed, t)) * Drain(t);
                e.light.intensity = e.baseI * f;
                e.light.enabled = f > 0.03f;
            }
            for (int i = 0; i < mats.Count; i++)
            {
                var e = mats[i];
                if (e.mat == null) continue;
                bool on = Powered && (e.pos == default || FlatDist(e.pos) < wave) && t - poweredAt > 0.3f;
                e.mat.SetColor("_EmissionColor", e.baseE * ((on ? 1.15f : Factor(e.mode, e.seed, t)) * Drain(t)));
            }

            // tube: red -> cyan when every core is collected
            if (!opened && gm != null && gm.AllCoresCollected)
            {
                opened = true;
                openT = 0f;
                if (rings != null) rings.sharedMaterial = ringOpen;
                if (GameHUD.Instance != null) GameHUD.Instance.ShowMessage("THE CAROUSEL TUBE IS OPEN  -  GO TO THE CAROUSEL", 3.5f);
            }
            if (tubeGlow != null)
            {
                if (opened && openT < 1f) openT = Mathf.Min(1f, openT + Time.deltaTime / 0.9f);
                bool off = opened && openT < 0.6f && Mathf.Repeat(openT * 10f, 1f) < 0.4f;
                tubeGlow.intensity = opened && !off ? 3.5f * openT : 0f;
            }

            // roof see-through while PC Man is under it
            var player = PlayerMovement.Instance;
            bool under = player != null && FlatDist(player.transform.position) < 2.9f;
            roofAlpha = Mathf.MoveTowards(roofAlpha, under ? 0.18f : 1f, Time.deltaTime * 3f);
            bool seeThrough = roofAlpha < 0.999f;
            if (roofMats != null)
                foreach (var m in roofMats)
                {
                    if (m == null) continue;
                    if (seeThrough != roofTransparent) { if (seeThrough) Visuals.MakeTransparent(m); else SetOpaque(m); }
                    var c = m.GetColor("_BaseColor"); c.a = roofAlpha;
                    m.SetColor("_BaseColor", c);
                }
            roofTransparent = seeThrough;

            // finale (3-day plan 3.3): the power drains into the ground and PC Man falls into the Data Core
            if (completeAt >= 0f) Descent(t - completeAt, player);
        }

        void Descent(float tc, PlayerMovement player)
        {
            if (step == 0 && tc >= TDrain)
            {
                step = 1;
                Descending = true;
                if (AudioManager.Instance != null) AudioManager.Instance.Play("sfx_rumble", 1f);
                foreach (var b in FindObjectsByType<ByteCompanion>(FindObjectsSortMode.None))
                    b.Say("Wait! The power is draining into the ground... something is under the park! Hold on, PC Man!", 6f);
                if (rings != null)
                {
                    // own material (ringOpen comes from the shared material cache - never recolour that one)
                    var leak = new Color(0.45f, 1f, 0.35f);
                    rings.sharedMaterial = Visuals.Lit(leak * 0.6f, 0f, 0.5f, leak, 3.2f);
                }
            }
            if (step >= 1)
            {
                // the ground shakes harder and harder until PC Man is gone
                CameraFollow.Shake = step < 4 ? Mathf.Lerp(0.03f, 0.16f, Mathf.Clamp01((tc - TDrain) / 3.5f)) : 0f;
            }
            if (step == 1 && tc >= THole)
            {
                step = 2;
                var gen = FindFirstObjectByType<Generator>();
                if (gen != null) gen.gameObject.SetActive(false);   // the Generator pedestal sinks away with the floor
                var dark = Visuals.Lit(new Color(0.004f, 0.012f, 0.008f), 0f, 0.1f);
                hole = Visuals.Shape(PrimitiveType.Cylinder, "DescentShaft", null, new Vector3(center.x, 0.04f, center.z), new Vector3(0.01f, 0.005f, 0.01f), dark).transform;
                var glowMat = Visuals.Glow(new Color(0.4f, 1f, 0.3f), 3.2f, 0.4f);
                holeGlow = Visuals.Shape(PrimitiveType.Cylinder, "DescentShaftGlow", null, new Vector3(center.x, 0.03f, center.z), new Vector3(0.01f, 0.004f, 0.01f), glowMat).transform;
                var lgo = new GameObject("DescentLight");
                lgo.transform.position = new Vector3(center.x, -0.6f, center.z);
                holeLight = lgo.AddComponent<Light>();
                holeLight.type = LightType.Point; holeLight.color = new Color(0.45f, 1f, 0.35f); holeLight.range = 7f; holeLight.intensity = 0f;
            }
            if (step >= 2 && hole != null)
            {
                float o = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((tc - THole) / 0.8f));
                hole.localScale = new Vector3(2.3f * o + 0.01f, 0.005f, 2.3f * o + 0.01f);
                float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 9f);
                holeGlow.localScale = new Vector3((2.75f * o + 0.01f) * pulse, 0.004f, (2.75f * o + 0.01f) * pulse);
                holeLight.intensity = 6f * o * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 6f, 0.1f));
            }
            if (step == 2 && tc >= TFall)
            {
                step = 3;
                if (player != null)
                {
                    riseFrom = player.transform.position.y;
                    // no x-ray outline while he falls: the floor must hide him (the Silhouette shows him through walls)
                    foreach (var tr in player.GetComponentsInChildren<Transform>(true))
                        if (tr.name == "Silhouette") tr.gameObject.SetActive(false);
                }
                // the camera stops following (it would dive below the carousel with him) and creeps toward the shaft,
                // so PC Man visibly drops into the dark hole and is gone
                camFollow = FindFirstObjectByType<CameraFollow>();
                if (camFollow != null)
                {
                    camFollow.enabled = false;
                    camFrom = camFollow.transform.position;
                    camTo = new Vector3(center.x, 0.5f, center.z) + camFollow.Offset * 0.55f;
                }
                if (AudioManager.Instance != null) AudioManager.Instance.Play("sfx_fall", 1f);
            }
            if (step >= 3 && player != null)
            {
                // PC Man slides to the middle of the shaft and drops, faster and faster, spinning
                float k = Mathf.Clamp01((tc - TFall) / FallTime);
                var p = player.transform.position;
                float c = Mathf.Clamp01(k * 3f);
                p.x = Mathf.Lerp(p.x, center.x, c); p.z = Mathf.Lerp(p.z, center.z, c);
                p.y = riseFrom - 7f * k * k;
                player.transform.position = p;
                player.transform.Rotate(0f, 540f * k * Time.deltaTime, 0f, Space.World);
                if (camFollow != null)
                {
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((tc - TFall) / (FallTime + 0.8f)));
                    float shake = 0.12f * (1f - e);
                    camFollow.transform.position = Vector3.Lerp(camFrom, camTo, e) + Random.insideUnitSphere * shake;
                }
            }
            if (step == 3 && tc >= TLoad)
            {
                step = 4;
                CameraFollow.Shake = 0f;
                var lb = LevelBuilder.Instance;
                if (lb != null && !string.IsNullOrEmpty(lb.nextScenePath)) GameManager.LoadScene(lb.nextScenePath);
            }
        }

        void OnGUI()
        {
            if (completeAt < 0f || step < 3) return;
            float a = Mathf.Clamp01((Time.time - completeAt - TFade) / 1.2f);
            if (a <= 0f) return;
            if (fadeTex == null) { fadeTex = new Texture2D(1, 1); fadeTex.SetPixel(0, 0, Color.white); fadeTex.Apply(); }
            var old = GUI.color;
            GUI.color = new Color(0.008f, 0.03f, 0.016f, a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), fadeTex);
            var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(30 * GameHUD.UiScale) };
            if (GameHUD.HudFont != null) st.font = GameHUD.HudFont;
            st.normal.textColor = new Color(0.55f, 1f, 0.45f, a * (0.75f + 0.25f * Mathf.Sin(Time.time * 6f)));
            GUI.Label(new Rect(0, Screen.height * 0.45f, Screen.width, 50f * GameHUD.UiScale), "D E S C E N D I N G", st);
            st.fontSize = Mathf.RoundToInt(16 * GameHUD.UiScale);
            st.normal.textColor = new Color(0.8f, 0.9f, 0.8f, a * 0.8f);
            GUI.Label(new Rect(0, Screen.height * 0.45f + 48f * GameHUD.UiScale, Screen.width, 30f * GameHUD.UiScale), "BELOW THE PARK  ·  THE OLD BIO-LAB  ·  DATA CORE", st);
            GUI.color = old;
        }

        /// <summary>Back to a normal opaque URP Lit material (opaque roofs sort correctly; see-through only while needed).</summary>
        static void SetOpaque(Material m)
        {
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Opaque");
            m.renderQueue = -1;
            m.SetShaderPassEnabled("DepthOnly", true);
        }

        float FlatDist(Vector3 p) { p.y = 0f; var c = center; c.y = 0f; return Vector3.Distance(p, c); }
    }
}
