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
    ///  - Level complete: the power comes back in a wave from the carousel, every light goes steady, the rides start,
    ///    and Pac-Man rides up the glass tube.
    /// Also fades the carousel roof while Pac-Man is under it.
    /// </summary>
    public class ParkPower : MonoBehaviour
    {
        public enum Mode { Steady, Flicker, Dying }

        public static bool Powered { get; private set; }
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
        public static void Clear() { Powered = false; lights.Clear(); mats.Clear(); }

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

        static float Factor(Mode m, float seed, float t)
        {
            switch (m)
            {
                case Mode.Steady:
                    return 0.7f + 0.12f * Mathf.PerlinNoise(seed, t * 0.6f);
                case Mode.Flicker:
                    // on most of the time, then a burst of fast flicker
                    if (Mathf.PerlinNoise(seed, t * 0.8f) < 0.42f)
                        return Mathf.PerlinNoise(seed * 3.1f, t * 22f) > 0.5f ? 0.85f : 0.04f;
                    return 0.85f;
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
                float f = on ? 1f : Factor(e.mode, e.seed, t);
                e.light.intensity = e.baseI * f;
                e.light.enabled = f > 0.03f;
            }
            for (int i = 0; i < mats.Count; i++)
            {
                var e = mats[i];
                if (e.mat == null) continue;
                bool on = Powered && (e.pos == default || FlatDist(e.pos) < wave) && t - poweredAt > 0.3f;
                e.mat.SetColor("_EmissionColor", e.baseE * (on ? 1.15f : Factor(e.mode, e.seed, t)));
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

            // roof see-through while Pac-Man is under it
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

            // finale: Pac-Man rides up the glass tube
            if (completeAt >= 0f && player != null)
            {
                float k = Mathf.Clamp01((t - completeAt - 1.2f) / 4f);
                if (k <= 0f) riseFrom = player.transform.position.y;
                else
                {
                    var p = player.transform.position;
                    p.x = Mathf.Lerp(p.x, center.x, k); p.z = Mathf.Lerp(p.z, center.z, k);
                    p.y = Mathf.Lerp(riseFrom, riseTo, k * k * (3f - 2f * k));
                    player.transform.position = p;
                }
            }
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
