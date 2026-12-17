using UnityEngine;
using UnityEngine.Rendering;

namespace Nexus
{
    /// <summary>
    /// BYTE: small floating cyan hologram robot that follows PC Man from slightly behind and above.
    /// Built from simple primitives with emissive cyan materials (flickers like a hologram).
    /// Says one short line at the start, when all Nexus Cores are collected and at Level Complete
    /// (shown in a dialogue panel above the energy bar).
    /// </summary>
    public class ByteCompanion : MonoBehaviour
    {
        // FPS: no GUILayout here, so skip IMGUI's extra Layout pass
        void Awake() => useGUILayout = false;

        public Transform target;
        [Tooltip("Distance behind PC Man (opposite his facing direction)")]
        public float behind = 0.7f;
        [Tooltip("Sideways offset so BYTE does not hide PC Man")]
        public float side = 0.5f;
        [Tooltip("Height above PC Man")]
        public float above = 0.75f;
        public float smoothTime = 0.3f;
        public float lineTime = 4f;

        Vector3 velocity;
        Transform model, ring, eye;
        Material coreMat, ringMat, shellMat;
        Light glow;
        float t, seed;

        string line;
        float lineStart, lineUntil;
        GUIStyle nameStyle, textStyle;
        // 3-day plan 2.5: a line that has only just appeared is not replaced at once - the next one waits its turn
        readonly System.Collections.Generic.Queue<(string text, float seconds)> pending = new System.Collections.Generic.Queue<(string, float)>();
        const float MinShowTime = 1.8f;
        static Texture2D byteIcon;

        public static ByteCompanion Create(Transform player)
        {
            var go = new GameObject("BYTE");
            var b = go.AddComponent<ByteCompanion>();
            b.target = player;
            b.seed = Random.value * 100f;
            b.Build();
            go.transform.position = b.FollowPoint();
            return b;
        }

        void Build()
        {
            var holo = Visuals.Cyan;
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);

            // GDD 3.2: small rounded-rectangle hologram with ONE big digital eye.
            // Semi-transparent cyan body, dark screen face, glowing frame, big eye, antenna, hover ring.
            shellMat = Visuals.Glass(holo, 0.42f, holo * 0.7f);
            Visuals.Shape(PrimitiveType.Cube, "Body", model, Vector3.zero, new Vector3(0.46f, 0.34f, 0.28f), shellMat);
            Visuals.Shape(PrimitiveType.Sphere, "EarL", model, new Vector3(-0.25f, 0f, 0f), new Vector3(0.08f, 0.16f, 0.16f), shellMat);
            Visuals.Shape(PrimitiveType.Sphere, "EarR", model, new Vector3(0.25f, 0f, 0f), new Vector3(0.08f, 0.16f, 0.16f), shellMat);

            var screen = Visuals.Lit(Visuals.Hex("#031820"), 0f, 0.9f, Visuals.Hex("#00313D"), 1f);
            Visuals.Shape(PrimitiveType.Cube, "Screen", model, new Vector3(0f, 0f, 0.142f), new Vector3(0.38f, 0.26f, 0.01f), screen);

            coreMat = Visuals.Glow(holo, 2.5f, 0f);
            // Glowing frame around the screen
            Visuals.Shape(PrimitiveType.Cube, "FrameTop", model, new Vector3(0f, 0.14f, 0.15f), new Vector3(0.40f, 0.018f, 0.012f), coreMat);
            Visuals.Shape(PrimitiveType.Cube, "FrameBottom", model, new Vector3(0f, -0.14f, 0.15f), new Vector3(0.40f, 0.018f, 0.012f), coreMat);
            Visuals.Shape(PrimitiveType.Cube, "FrameLeft", model, new Vector3(-0.2f, 0f, 0.15f), new Vector3(0.018f, 0.28f, 0.012f), coreMat);
            Visuals.Shape(PrimitiveType.Cube, "FrameRight", model, new Vector3(0.2f, 0f, 0.15f), new Vector3(0.018f, 0.28f, 0.012f), coreMat);

            // One big digital eye (a disc facing forward) with a white pupil
            eye = new GameObject("Eye").transform;
            eye.SetParent(model, false);
            eye.localPosition = new Vector3(0f, 0.01f, 0.152f);
            var iris = Visuals.Shape(PrimitiveType.Cylinder, "Iris", eye, Vector3.zero, new Vector3(0.15f, 0.004f, 0.15f), coreMat);
            iris.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var pupil = Visuals.Shape(PrimitiveType.Cylinder, "Pupil", eye, new Vector3(0f, 0f, 0.003f), new Vector3(0.06f, 0.004f, 0.06f),
                Visuals.Glow(Color.white, 2.5f, 0f));
            pupil.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Visuals.Shape(PrimitiveType.Cylinder, "Antenna", model, new Vector3(0.08f, 0.24f, 0f), new Vector3(0.015f, 0.07f, 0.015f), coreMat);
            Visuals.Shape(PrimitiveType.Sphere, "AntennaTip", model, new Vector3(0.08f, 0.32f, 0f), Vector3.one * 0.05f, coreMat);

            // Hover ring under the body
            var mb = new MeshBuilder();
            mb.Tube(MeshBuilder.Circle(0.2f, 48, new Vector3(0f, -0.26f, 0f), MeshBuilder.Flat), 0.012f, 6, true);
            ringMat = Visuals.Glow(holo, 2f, 0f);
            ring = Visuals.MeshPart("Ring", model, mb.ToMesh("Byte_Ring"), ringMat).transform;

            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;

            glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.type = LightType.Point;
            glow.color = holo;
            glow.range = 2.2f;
            glow.intensity = 1.5f;
            glow.shadows = LightShadows.None;
        }

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.OnAllCoresCollected += SayReturn;
            gm.OnLevelComplete += SayComplete;
            Say($"Find the {gm.CoresRequired} Nexus Cores", lineTime);
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.OnAllCoresCollected -= SayReturn;
            gm.OnLevelComplete -= SayComplete;
        }

        static bool IsSky => LevelBuilder.Instance != null && LevelBuilder.Instance.theme == LevelTheme.SkylineZone;
        void SayReturn() => Say(GameManager.Instance.HasNextSection ? (IsSky ? "The elevator is open. Head there!" : "The tube station is open. Head there!") : "Return to the Generator", lineTime + 1f);
        void SayComplete() => Say(GameManager.Instance.HasNextSection
            ? (IsSky ? "Floor clear! Press ENTER to take the elevator up." : "Section clear! Press ENTER when you are ready to ride the tube.")
            : $"Generator online. {(LevelBuilder.Instance != null ? LevelBuilder.Instance.levelName : GameManager.Instance.levelName)} restored!", float.PositiveInfinity);

        /// <summary>Shows a line in the dialogue panel for 'seconds' (Infinity = until the scene ends).</summary>
        public void Say(string text, float seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (Talking && text == line) { lineUntil = Mathf.Max(lineUntil, Time.time + seconds); return; }   // same line again: keep it, no flicker
            if (Talking && Time.time - lineStart < MinShowTime)
            {
                if (pending.Count < 3) pending.Enqueue((text, seconds));
                return;
            }
            Show(text, seconds);
        }

        void Show(string text, float seconds)
        {
            line = text;
            lineStart = Time.time;
            lineUntil = Time.time + seconds;
            Voice?.Invoke(text);
        }

        /// <summary>Raised when a new line starts (the voice player listens to this).</summary>
        public static event System.Action<string> Voice;

        void Update()
        {
            // the next waiting line starts once the current one has been readable long enough
            if (pending.Count > 0 && (!Talking || Time.time - lineStart >= MinShowTime))
            {
                var (text, seconds) = pending.Dequeue();
                Show(text, seconds);
            }
        }

        bool Talking => line != null && Time.time < lineUntil;

        /// <summary>Behind PC Man (opposite the way he faces), a bit to the side and above.</summary>
        Vector3 FollowPoint()
        {
            var fwd = target.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            var right = Vector3.Cross(Vector3.up, fwd);
            return target.position - fwd * behind + right * side + Vector3.up * above;
        }

        void LateUpdate()
        {
            if (target == null) return;
            // 21 Nov (user): BYTE following PC Man during play was confusing. Realistic look: BYTE is only a voice
            // in the dialogue box while playing (the model stays hidden).
            bool hidden = RealisticCity.Active && !IntroSequence.Active && !DataCoreOutro.Active;   // the ending shows BYTE next to PC Man
            if (model.gameObject.activeSelf == hidden) model.gameObject.SetActive(!hidden);
            if (glow.enabled == hidden) glow.enabled = !hidden;
            if (hidden) return;
            float dt = Time.deltaTime;
            t += dt;

            var goal = FollowPoint();
            // Far away (PC Man respawned): jump there instead of flying across the city
            if ((transform.position - goal).sqrMagnitude > 16f)
            {
                transform.position = goal;
                velocity = Vector3.zero;
            }
            transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime);

            // Gentle bob, face the same way as PC Man, spin the ring
            model.localPosition = new Vector3(0f, Mathf.Sin(t * 2.2f) * 0.05f, 0f);
            // Face the camera so the player always sees BYTE's eye
            var cam = Camera.main;
            if (cam != null)
            {
                var look = cam.transform.position - transform.position;
                look.y *= 0.4f;
                if (look.sqrMagnitude > 0.01f)
                    model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(look), dt * 6f);
            }
            ring.localRotation = Quaternion.Euler(0f, t * 140f, 0f);
            // Blink every few seconds
            float blink = Mathf.Repeat(t + seed, 3.7f) < 0.12f ? 0.15f : 1f;
            eye.localScale = new Vector3(1f, blink, 1f);

            // Hologram flicker; brighter while talking
            float f = 0.8f + Mathf.PerlinNoise(t * 7f, seed) * 0.3f;
            if (Random.value < 0.02f) f *= 0.3f;
            float boost = Talking ? 1.4f : 1f;
            coreMat.SetFloat("_Intensity", 2.5f * f * boost);
            ringMat.SetFloat("_Intensity", 2f * f * boost);
            glow.intensity = 1.2f * f * boost;
        }

        void OnGUI()
        {
            if (!Talking || IntroSequence.Active || DataCoreOutro.Active) return;
            if (nameStyle == null)
            {
                nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
                nameStyle.normal.textColor = Visuals.Cyan;
                textStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.UpperLeft, wordWrap = true, richText = true };
                textStyle.normal.textColor = Color.white;
                if (GameHUD.HudFont != null) { nameStyle.font = GameHUD.HudFont; textStyle.font = GameHUD.HudFont; }
            }
            if (byteIcon == null) byteIcon = MakeIcon(64);

            // 3-day plan 2.5: BYTE talks at the top centre (free of the HUD and the minimap, close to where the eye
            // already is), large text, slides in, border pulses when a line starts. Designed for 1080p, scaled.
            float age = Time.time - lineStart;
            float alpha = Mathf.Clamp01(age / 0.25f);
            if (!float.IsInfinity(lineUntil)) alpha = Mathf.Min(alpha, Mathf.Clamp01((lineUntil - Time.time) / 0.4f));
            float slide = (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.3f))) * -28f;

            var savedMatrix = GUI.matrix;
            float k = GameHUD.UiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            float vw = Screen.width / k;
            const float w = 860f, pad = 18f, iconS = 46f;
            float textW = w - pad * 3f - iconS;
            float textH = Mathf.Max(34f, textStyle.CalcHeight(new GUIContent(line), textW));
            var r = new Rect((vw - w) / 2f, 26f + slide, w, textH + 46f);

            var old = GUI.color;
            // backdrop: darker and a bit larger than other panels so it reads over bright scenes
            GUI.color = new Color(0.01f, 0.02f, 0.035f, 0.86f * alpha);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            // cyan frame: bright pulse for the first second, then a steady thin line
            float pulse = age < 1.2f ? 0.55f + 0.45f * Mathf.Cos(age * 10f) : 0.45f;
            var cy = Visuals.Cyan;
            GUI.color = new Color(cy.r, cy.g, cy.b, pulse * alpha);
            float t = age < 1.2f ? 3f : 2f;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
            // soft glow under the box while the line is new
            if (age < 1.2f)
            {
                GUI.color = new Color(cy.r, cy.g, cy.b, 0.12f * (1f - age / 1.2f) * alpha);
                GUI.DrawTexture(new Rect(r.x - 8f, r.y - 8f, r.width + 16f, r.height + 16f), Texture2D.whiteTexture);
            }
            // icon + name + text
            GUI.color = new Color(1f, 1f, 1f, alpha * (0.85f + 0.15f * Mathf.Sin(Time.time * 5f)));
            GUI.DrawTexture(new Rect(r.x + pad, r.y + 14f, iconS, iconS), byteIcon);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            float tx = r.x + pad * 2f + iconS;
            GUI.Label(new Rect(tx, r.y + 10f, 200f, 22f), "B Y T E", nameStyle);
            GUI.Label(new Rect(tx, r.y + 32f, textW, textH + 6f), line, textStyle);
            GUI.color = old;
            GUI.matrix = savedMatrix;
        }

        /// <summary>BYTE's face for the dialogue box: a cyan ring with a round eye (drawn once in code).</summary>
        static Texture2D MakeIcon(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var cy = Visuals.Cyan;
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.09f);
                    float fill = d < 0.78f ? 0.22f : 0f;
                    float ex = (x - c) / c, ey = (y - c * 1.05f) / c;
                    float eye = Mathf.Clamp01(1f - (Mathf.Sqrt(ex * ex + ey * ey) - 0.26f) / 0.06f);
                    float a = Mathf.Max(ring, Mathf.Max(fill, eye));
                    var col = eye > 0.01f ? Color.Lerp(cy, Color.white, 0.6f) : cy;
                    tex.SetPixel(x, y, new Color(col.r, col.g, col.b, a));
                }
            tex.Apply();
            return tex;
        }
    }
}
