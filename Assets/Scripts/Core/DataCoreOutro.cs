using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nexus
{
    /// <summary>
    /// The ending of the game (9 Dec, user: "the outro showing the light coming back, BYTE thanking Pac-Man, and then
    /// Pac-Man getting another message to restore a whole galaxy"). Starts when the reactor Generator of the final level
    /// (Data Core) is activated:
    ///  1. the reactor starts: cage rings spin up, flash, an energy beam shoots into the sky;
    ///  2. the camera follows the beam up and comes down over Nexus City at night: the light spreads out from the Nexus
    ///     spire, ring after ring, district after district (RealisticCity.BuildOutroCity);
    ///  3. back at the reactor: BYTE thanks Pac-Man;
    ///  4. an INCOMING TRANSMISSION from the Galactic Grid: a thousand worlds have gone dark - restore the galaxy;
    ///  5. up into space: a spiral galaxy with dark worlds in it, "NEXT MISSION: RESTORE THE GALAXY", "TO BE CONTINUED",
    ///     credits. ENTER = play again (Level 1 with the intro), ESC = quit.
    /// ENTER moves the dialogue on, ESC skips to the end screen. HUD, minimap and the pause menu stay hidden (Active).
    /// </summary>
    public class DataCoreOutro : MonoBehaviour
    {
        public static bool Active { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active = false;

        public static void Begin()
        {
            if (Active) return;
            Active = true;
            new GameObject("DataCoreOutro").AddComponent<DataCoreOutro>();
        }

        const string Level1Scene = "Assets/Scenes/Level1_NeonDistrict.unity";
        static readonly string[] Credits = { "VJOLA GALLAPENI", "VLOSA STAGOVA", "ENITA HALIMI" };

        static readonly string[] ThanksLines =
        {
            "You did it, Pac-Man... the reactor is running. Can you feel it? The whole city is breathing again.",
            "The Neon District, the Skyline, the old fun park... every light is back on.",
            "When I woke you up in that lab, I didn't know if anything could still be saved.",
            "Thank you, Pac-Man. From me... and from everyone in Nexus City."
        };

        static readonly string[] TransmissionLines =
        {
            "...signal received. Nexus City is back online. Impressive work, Pac-Man.",
            "This is the Galactic Grid. Nexus was not the only city that went dark.",
            "A thousand worlds have lost their light. Their cores are failing, one star system at a time.",
            "Only you can bring them back. Your next mission: restore the whole galaxy."
        };

        Camera cam;
        CameraFollow follow;
        Transform player;
        Vector3 reactor;
        float savedFar;

        // drawn by OnGUI
        float black, white, bars, glitch;
        string capTag, capLine; float capStart;
        string speaker, dialog; float dialogStart; bool transmission;
        string titleBig, titleSmall, titleTop; float titleStart = -1f, titleAlpha;
        bool showCredits, waitingForKey;
        bool advance, skip;
        GUIStyle sBig, sSmall, sTop, sCapTag, sCapLine, sName, sLine, sCredit, sPrompt;

        void OnDestroy() { Active = false; }

        void Start()
        {
            cam = Camera.main;
            if (cam != null)
            {
                follow = cam.GetComponent<CameraFollow>();
                if (follow != null) follow.enabled = false;
                savedFar = cam.farClipPlane;
            }
            if (PlayerMovement.Instance != null) player = PlayerMovement.Instance.transform;
            reactor = DataCorePower.ReactorCenter;
            IntroAudio.Init();
            StartCoroutine(Run());
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) advance = true;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (waitingForKey) Quit();
                else skip = true;
            }
            if (waitingForKey && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) PlayAgain();
            glitch = Mathf.Max(0f, glitch - Time.deltaTime * 1.5f);
        }

        // ------------------------------------------------------------------ camera helpers

        void Cm(Vector3 pos, Vector3 look, float fov)
        {
            if (cam == null) return;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            cam.fieldOfView = fov;
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);

        void Caption(string tag, string line) { capTag = tag; capLine = line; capStart = Time.time; }

        IEnumerator Shot(float seconds, System.Action<float> step)
        {
            float t0 = Time.time;
            while (Time.time - t0 < seconds && !skip)
            {
                step(Mathf.Clamp01((Time.time - t0) / seconds));
                yield return null;
            }
            if (!skip) step(1f);
        }

        IEnumerator Say(string who, string line, bool fromGrid, System.Action<float> camStep, float t0Shot, float shotLen)
        {
            speaker = who; dialog = line; dialogStart = Time.time; transmission = fromGrid;
            float minTime = 0.6f, autoTime = line.Length * 0.045f + 2.2f;
            advance = false;
            float start = Time.time;
            while (!skip)
            {
                float since = Time.time - start;
                camStep?.Invoke(Mathf.Clamp01((Time.time - t0Shot) / shotLen));
                if (fromGrid && Random.value < 0.015f) { glitch = 0.35f; IntroAudio.Glitch(0.15f); }
                if (advance && since > minTime)
                {
                    advance = false;
                    // first ENTER shows the whole line, the second goes on
                    if (Visible(line) < line.Length) dialogStart = -100f;
                    else break;
                }
                if (since > autoTime && Visible(line) >= line.Length) break;
                yield return null;
            }
            dialog = null;
        }

        int Visible(string line) => dialog == null ? 0 : Mathf.Min(line.Length, (int)((Time.time - dialogStart) * 45f));

        // ------------------------------------------------------------------ the ending

        IEnumerator Run()
        {
            bars = 0f;
            var gen = player != null ? player.position : reactor + new Vector3(0, 0, -3f);
            var camStart = cam != null ? cam.transform.position : gen + new Vector3(0, 8, -4);
            var lookStart = gen;

            // 1. the reactor starts
            IntroAudio.Riser(0.6f);
            Caption("NEXUS REACTOR", "Starting up...");
            yield return Shot(3.2f, t =>
            {
                bars = Mathf.Lerp(0f, 1f, Smooth(Mathf.Clamp01(t * 2f)));
                DataCorePower.Ignition = Mathf.Lerp(0f, 0.6f, t);
                float a = (200f + 40f * t) * Mathf.Deg2Rad;
                var orbit = reactor + new Vector3(Mathf.Sin(a) * 7.5f, 3.2f, Mathf.Cos(a) * 7.5f);
                float k = Smooth(Mathf.Clamp01(t * 1.6f));
                Cm(Vector3.Lerp(camStart, orbit, k), Vector3.Lerp(lookStart, reactor + Vector3.up * 2.2f, k), 50f);
                if (Random.value < 0.04f) glitch = 0.2f;
            });
            bars = 1f;
            IntroAudio.Impact(1f);
            white = 1f;
            DataCorePower.Ignition = 1f;
            Caption("NEXUS REACTOR  //  ONLINE", "Power is flowing to every district.");
            yield return Shot(2.4f, t =>
            {
                white = Mathf.Max(0f, 1f - t * 2.5f);
                float a = (240f + 25f * t) * Mathf.Deg2Rad;
                Cm(reactor + new Vector3(Mathf.Sin(a) * 7.5f, 3.2f - t, Mathf.Cos(a) * 7.5f), reactor + Vector3.up * (2.2f + 2f * t), 50f + 6f * t);
            });
            white = 0f;

            // 2. follow the beam up into the sky
            IntroAudio.Whoosh(0.6f);
            yield return Shot(2.6f, t =>
            {
                float k = t * t;
                float a = 265f * Mathf.Deg2Rad;
                Cm(reactor + new Vector3(Mathf.Sin(a) * (6f - 3f * k), 2.5f + 45f * k, Mathf.Cos(a) * (6f - 3f * k)),
                   reactor + Vector3.up * (6f + 70f * k), 55f);
                white = Mathf.Clamp01((t - 0.7f) / 0.3f);
            });
            white = 1f;
            if (skip) goto End;

            // 3. Nexus City: the light comes back from the centre
            {
                var origin = new Vector3(3000f, 0f, 3000f);
                const int Rings = 7;
                const float Radius = 70f;
                var cityRoot = RealisticCity.BuildOutroCity(origin, Rings, Radius, out var ringMats, out var spireBeam);
                var bases = new List<(Material, Color)>[Rings];
                for (int k = 0; k < Rings; k++)
                {
                    bases[k] = new List<(Material, Color)>();
                    foreach (var m in ringMats[k])
                    {
                        bases[k].Add((m, m.GetColor("_EmissionColor")));
                        m.SetColor("_EmissionColor", Color.black);
                    }
                }
                bool fog = RenderSettings.fog; var fogCol = RenderSettings.fogColor; float fogDen = RenderSettings.fogDensity;
                var bg = cam != null ? cam.backgroundColor : Color.black;
                var amb = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
                RenderSettings.fogColor = Visuals.Hex("#0A0E1C");
                RenderSettings.fogDensity = 0.0045f;
                RenderSettings.ambientSkyColor = Visuals.Hex("#2A3456");
                RenderSettings.ambientEquatorColor = Visuals.Hex("#1A2036");
                RenderSettings.ambientGroundColor = Visuals.Hex("#0A0C12");
                if (cam != null) { cam.backgroundColor = Visuals.Hex("#0A0E1C"); cam.farClipPlane = 1500f; }

                Caption("NEXUS CITY", "The light is coming back.");
                float shot = 11f;
                bool[] lit = new bool[Rings];
                yield return Shot(shot, t =>
                {
                    float s = t * shot;
                    white = Mathf.Max(0f, 1f - s * 1.5f);
                    float a = (160f + 35f * t) * Mathf.Deg2Rad;
                    float dist = Mathf.Lerp(105f, 72f, Smooth(t)), h = Mathf.Lerp(62f, 38f, Smooth(t));
                    Cm(origin + new Vector3(Mathf.Sin(a) * dist, h, Mathf.Cos(a) * dist), origin + Vector3.up * Mathf.Lerp(16f, 6f, t), 52f);
                    spireBeam.SetFloat("_Intensity", Mathf.Clamp01((s - 0.6f) / 0.8f) * (4f + Mathf.Sin(Time.time * 25f) * 0.3f));
                    for (int k = 0; k < Rings; k++)
                    {
                        float on = Mathf.Clamp01((s - 1.8f - k * 0.85f) / 0.7f);
                        if (on > 0f && !lit[k]) { lit[k] = true; IntroAudio.Thump(0.25f + 0.05f * k); }
                        foreach (var (m, e) in bases[k])
                        {
                            bool flick = on > 0f && on < 0.6f && Mathf.Repeat(on * 9f + k, 1f) < 0.35f;
                            m.SetColor("_EmissionColor", flick ? Color.black : e * (on * 1.8f));
                        }
                    }
                    if (s > 3.2f && capTag == "NEXUS CITY") Caption("NEXUS CITY  //  RESTORED", "Neon District · Skyline Zone · Amusement Park · Data Core");
                });
                for (int k = 0; k < Rings; k++) foreach (var (m, e) in bases[k]) m.SetColor("_EmissionColor", e);
                white = 0f;
                // fade out of the city
                yield return Shot(0.5f, t => black = t);
                Destroy(cityRoot.gameObject);
                RenderSettings.fog = fog; RenderSettings.fogColor = fogCol; RenderSettings.fogDensity = fogDen;
                (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = amb;
                if (cam != null) { cam.backgroundColor = bg; cam.farClipPlane = savedFar; }
            }
            if (skip) goto End;

            // 4. BYTE thanks Pac-Man (back at the reactor, the beam still blazing)
            capTag = capLine = null;
            {
                var pac = player != null ? player.position : reactor + new Vector3(0, 0.5f, -3f);
                System.Action<float> close = t =>
                {
                    float k = Smooth(t);
                    Cm(pac + new Vector3(Mathf.Lerp(3.2f, 2.5f, k), Mathf.Lerp(1.5f, 1.3f, k), Mathf.Lerp(-3.0f, -2.3f, k)),
                       pac + new Vector3(-0.4f, 0.25f, 0.9f), 46f);
                };
                close(0f);
                yield return Shot(0.6f, t => black = 1f - t);
                black = 0f;
                float t0 = Time.time;
                foreach (var line in ThanksLines)
                {
                    yield return Say("BYTE", line, false, close, t0, 22f);
                    if (skip) break;
                }
                if (skip) goto End;

                // 5. the transmission
                IntroAudio.Glitch(0.5f);
                glitch = 1f;
                Caption("INCOMING TRANSMISSION", "ORIGIN: GALACTIC GRID  //  UNKNOWN SECTOR");
                var holo = BuildHologram(pac + new Vector3(-0.2f, 2.1f, 0.6f));
                var camPos = cam != null ? cam.transform.position : pac;
                System.Action<float> up = t =>
                {
                    float k = Smooth(t);
                    Cm(camPos + new Vector3(0.5f * k, 1.1f * k, -1.8f * k), pac + new Vector3(-0.3f, 0.9f + k * 0.3f, 0.8f), 50f);
                    if (holo != null)
                    {
                        holo.Rotate(Vector3.up, 25f * Time.deltaTime, Space.World);
                        holo.localScale = Vector3.one * Mathf.Min(1f, holo.localScale.x + Time.deltaTime * 1.5f);
                    }
                };
                yield return Shot(1.2f, t => { up(t * 0.1f); if (Random.value < 0.2f) glitch = 0.6f; });
                t0 = Time.time;
                foreach (var line in TransmissionLines)
                {
                    yield return Say("GALACTIC GRID", line, true, up, t0, 26f);
                    if (skip) break;
                }
                if (skip) goto End;
                capTag = capLine = null;
                yield return Say("BYTE", "A whole galaxy...? Well, you're not going alone, Pac-Man. I'm coming with you!", false, up, t0, 26f);
                if (skip) goto End;
            }

            // 6. up into space
            IntroAudio.Riser(0.5f);
            yield return Shot(1.4f, t => white = t);

        End:
            skip = false;
            dialog = null; capTag = capLine = null;
            yield return SpaceEnding();
        }

        IEnumerator SpaceEnding()
        {
            var origin = new Vector3(-3000f, 2000f, -3000f);
            var root = BuildGalaxy(origin, out var galaxyCenter);
            RenderSettings.fog = false;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.005f, 0.006f, 0.015f); cam.farClipPlane = 2000f; }
            bars = 1f;
            black = 0f;
            float shot = 0f;
            System.Action<float> drift = t =>
            {
                Cm(origin + new Vector3(0f, 0f, -40f + 60f * Smooth(Mathf.Clamp01(t))), galaxyCenter + Vector3.up * -10f, 55f);
                if (root != null) root.Find("GalaxyDisk")?.Rotate(Vector3.up, 1.5f * Time.deltaTime, Space.Self);
            };
            float t0 = Time.time;
            void Step() { shot = (Time.time - t0) / 40f; drift(shot); }

            float w0 = Time.time;
            while (Time.time - w0 < 1.2f) { white = 1f - (Time.time - w0) / 1.2f; Step(); yield return null; }
            white = 0f;
            IntroAudio.Impact(0.7f);
            yield return Title("NEXUS CITY RESTORED", "ALL FOUR DISTRICTS ONLINE", "", 4f, Step);
            IntroAudio.Riser(0.4f);
            yield return Title("RESTORE THE GALAXY", "A THOUSAND WORLDS ARE WAITING IN THE DARK", "NEXT MISSION", 5f, Step);
            yield return Title("TO BE CONTINUED...", "", "", 3.5f, Step);
            showCredits = true;
            titleStart = Time.time;
            waitingForKey = true;
            advance = false;
            while (true) { Step(); yield return null; }
        }

        IEnumerator Title(string big, string small, string top, float seconds, System.Action step)
        {
            titleBig = big; titleSmall = small; titleTop = top; titleStart = Time.time;
            float t0 = Time.time;
            advance = false;
            while (Time.time - t0 < seconds)
            {
                float t = Time.time - t0;
                titleAlpha = Mathf.Clamp01(t / 0.6f) * Mathf.Clamp01((seconds - t) / 0.6f);
                step();
                if (advance && t > 0.8f) { advance = false; break; }
                yield return null;
            }
            titleAlpha = 0f; titleBig = null;
        }

        void PlayAgain()
        {
            waitingForKey = false;
            LevelSession.Section = 0;
            LevelSession.Carry = false;
            IntroSequence.AllowIntroAgain();
            GameManager.LoadScene(Level1Scene);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ space: stars and a spiral galaxy

        Transform BuildGalaxy(Vector3 origin, out Vector3 center)
        {
            var root = new GameObject("Galaxy").transform;
            root.position = origin;
            center = origin + new Vector3(0f, 25f, 260f);
            var camPos = origin + new Vector3(0, 0, -20f);
            var rng = new System.Random(2027);
            float R() => (float)rng.NextDouble();
            var dot = Visuals.GradientTexture(true);

            var white = new StarMesh(); var blue = new StarMesh(); var pink = new StarMesh(); var gold = new StarMesh(); var red = new StarMesh();
            // far stars all around
            for (int i = 0; i < 1400; i++)
            {
                var d = new Vector3(R() * 2f - 1f, R() * 2f - 1f, R() * 2f - 1f);
                if (d.sqrMagnitude < 0.01f) continue;
                var p = origin + d.normalized * (500f + R() * 300f);
                (R() < 0.75f ? white : R() < 0.5f ? blue : gold).Add(p, 0.6f + R() * 1.8f, camPos);
            }
            // the spiral galaxy (disk tilted towards the camera)
            var disk = new GameObject("GalaxyDisk").transform;
            disk.SetParent(root, false);
            disk.position = center;
            disk.rotation = Quaternion.Euler(-62f, 0f, 18f);
            var dWhite = new StarMesh(); var dBlue = new StarMesh(); var dPink = new StarMesh(); var dGold = new StarMesh(); var dRed = new StarMesh();
            for (int i = 0; i < 5200; i++)
            {
                int arm = i % 3;
                float r = Mathf.Pow(R(), 0.7f) * 120f;
                float a = r * 0.045f + arm * Mathf.PI * 2f / 3f + (R() - 0.5f) * (0.9f - r / 200f);
                var p = new Vector3(Mathf.Cos(a) * r, (R() - 0.5f) * (10f - r * 0.06f), Mathf.Sin(a) * r);
                p += new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 8f;
                float size = 0.7f + R() * 1.6f;
                var mesh = r < 25f ? (R() < 0.6f ? dGold : dWhite) : R() < 0.55f ? dBlue : R() < 0.5f ? dWhite : dPink;
                mesh.Add(p, size, null);
            }
            // the worlds that went dark: dim red points along the arms
            for (int i = 0; i < 60; i++)
            {
                int arm = i % 3;
                float r = 35f + R() * 80f;
                float a = r * 0.045f + arm * Mathf.PI * 2f / 3f;
                dRed.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), 2.4f, null);
            }
            white.Finish(root, "Stars", Visuals.Glow(Color.white, 2.2f, 0f, dot, true));
            blue.Finish(root, "StarsBlue", Visuals.Glow(Visuals.Hex("#8FC0FF"), 2.2f, 0f, dot, true));
            gold.Finish(root, "StarsGold", Visuals.Glow(Visuals.Hex("#FFD58F"), 2.2f, 0f, dot, true));
            dWhite.Finish(disk, "DiskWhite", Visuals.Glow(Visuals.Hex("#E8F0FF"), 1.8f, 0f, dot, true), true);
            dBlue.Finish(disk, "DiskBlue", Visuals.Glow(Visuals.Hex("#6FA8FF"), 2f, 0f, dot, true), true);
            dPink.Finish(disk, "DiskPink", Visuals.Glow(Visuals.Hex("#FF7FD8"), 2f, 0f, dot, true), true);
            dGold.Finish(disk, "DiskCore", Visuals.Glow(Visuals.Hex("#FFD38A"), 2.4f, 0f, dot, true), true);
            dRed.Finish(disk, "DarkWorlds", Visuals.Glow(Visuals.Hex("#FF2A2A"), 1.6f, 0f, dot, true), true);
            red.Finish(root, "Unused", Visuals.Glow(Color.red, 1f, 0f, dot, true));
            // the bright core of the galaxy
            var bulge = new StarMesh();
            bulge.Add(Vector3.zero, 70f, null);
            bulge.Finish(disk, "Bulge", Visuals.Glow(Visuals.Hex("#FFE2B0"), 1.4f, 0f, dot, true), true);
            return root;
        }

        /// <summary>The Galactic Grid's message: a small violet hologram of the galaxy that unfolds above Pac-Man and BYTE.</summary>
        Transform BuildHologram(Vector3 pos)
        {
            var root = new GameObject("GalaxyHologram").transform;
            root.position = pos;
            root.localScale = Vector3.one * 0.05f;
            var tilt = new GameObject("Disk").transform;
            tilt.SetParent(root, false);
            tilt.localRotation = Quaternion.Euler(-25f, 0f, 10f);
            var rng = new System.Random(77);
            float R() => (float)rng.NextDouble();
            var dot = Visuals.GradientTexture(true);
            var arms = new StarMesh(); var core = new StarMesh(); var dead = new StarMesh();
            for (int i = 0; i < 900; i++)
            {
                int arm = i % 3;
                float r = Mathf.Pow(R(), 0.7f) * 1.2f;
                float a = r * 4.5f + arm * Mathf.PI * 2f / 3f + (R() - 0.5f) * 0.6f;
                var p = new Vector3(Mathf.Cos(a) * r, (R() - 0.5f) * 0.05f, Mathf.Sin(a) * r);
                (r < 0.25f ? core : arms).Add(p, 0.025f + R() * 0.03f, null);
            }
            for (int i = 0; i < 18; i++) { float r = 0.4f + R() * 0.8f; float a = r * 4.5f + (i % 3) * Mathf.PI * 2f / 3f; dead.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), 0.07f, null); }
            core.Add(Vector3.zero, 0.7f, null);
            arms.Finish(tilt, "HoloArms", Visuals.Glow(Visuals.Hex("#B36BFF"), 2.4f, 0f, dot, true), true);
            core.Finish(tilt, "HoloCore", Visuals.Glow(Visuals.Hex("#E0C0FF"), 1.8f, 0f, dot, true), true);
            dead.Finish(tilt, "HoloDark", Visuals.Glow(Visuals.Hex("#FF2A4A"), 2.2f, 0f, dot, true), true);
            var beam = Visuals.Shape(PrimitiveType.Cylinder, "HoloBeam", root, Vector3.down * 0.8f, new Vector3(0.35f, 0.8f, 0.35f),
                Visuals.Glow(Visuals.Hex("#9A5CFF"), 0.3f, 0f, Visuals.GradientTexture(false), true));
            beam.transform.localRotation = Quaternion.Euler(180f, 0, 0);
            var l = new GameObject("HoloLight").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.type = LightType.Point; l.color = Visuals.Hex("#A060FF"); l.range = 5f; l.intensity = 3f;
            return root;
        }

        /// <summary>Quads for stars: billboards turned to 'camPos', or flat in the local XZ plane (galaxy disk) when null.</summary>
        class StarMesh
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> tri = new List<int>();

            public void Add(Vector3 p, float size, Vector3? camPos)
            {
                Vector3 right, up;
                if (camPos.HasValue)
                {
                    var f = (camPos.Value - p).normalized;
                    right = Vector3.Cross(Vector3.up, f).normalized;
                    if (right.sqrMagnitude < 0.01f) right = Vector3.right;
                    up = Vector3.Cross(f, right);
                }
                else { right = Vector3.right; up = Vector3.forward; }
                right *= size * 0.5f; up *= size * 0.5f;
                int i = v.Count;
                v.Add(p - right - up); v.Add(p + right - up); v.Add(p + right + up); v.Add(p - right + up);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2);
            }

            public void Finish(Transform parent, string name, Material m, bool local = false)
            {
                if (v.Count == 0) return;
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                if (!local) go.transform.position = Vector3.zero;
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
                mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        // ------------------------------------------------------------------ drawing

        void Styles()
        {
            if (sBig != null) return;
            var font = GameHUD.HudFont;
            GUIStyle S(int size, FontStyle st, TextAnchor a, Color c)
            {
                var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = st, alignment = a, wordWrap = true, richText = false };
                s.normal.textColor = c;
                if (font != null) s.font = font;
                return s;
            }
            float k = Screen.height / 1080f;
            sBig = S(Mathf.RoundToInt(78 * k), FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            sSmall = S(Mathf.RoundToInt(24 * k), FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.8f, 0.9f, 1f));
            sTop = S(Mathf.RoundToInt(22 * k), FontStyle.Bold, TextAnchor.MiddleCenter, Visuals.Hex("#FFCA28"));
            sCapTag = S(Mathf.RoundToInt(20 * k), FontStyle.Bold, TextAnchor.MiddleLeft, Visuals.Hex("#5FE6FF"));
            sCapLine = S(Mathf.RoundToInt(24 * k), FontStyle.Normal, TextAnchor.MiddleLeft, Color.white);
            sName = S(Mathf.RoundToInt(19 * k), FontStyle.Bold, TextAnchor.MiddleLeft, Visuals.Cyan);
            sLine = S(Mathf.RoundToInt(25 * k), FontStyle.Normal, TextAnchor.UpperLeft, Color.white);
            sCredit = S(Mathf.RoundToInt(26 * k), FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 1f));
            sPrompt = S(Mathf.RoundToInt(20 * k), FontStyle.Bold, TextAnchor.MiddleCenter, Visuals.Hex("#FFCA28"));
        }

        static void Box(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }

        void Label(Rect r, string text, GUIStyle s, float alpha)
        {
            var c = s.normal.textColor;
            var shadow = new GUIStyle(s); shadow.normal.textColor = new Color(0, 0, 0, 0.75f * alpha);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, shadow);
            var st = new GUIStyle(s); st.normal.textColor = new Color(c.r, c.g, c.b, c.a * alpha);
            GUI.Label(r, text, st);
        }

        void OnGUI()
        {
            Styles();
            GUI.depth = -10;
            float W = Screen.width, H = Screen.height;

            // letterbox
            float bh = H * 0.1f * bars;
            if (bh > 0.5f) { Box(new Rect(0, 0, W, bh), Color.black); Box(new Rect(0, H - bh, W, bh), Color.black); }

            // caption (bottom left)
            if (!string.IsNullOrEmpty(capTag) && dialog == null)
            {
                float a = Mathf.Clamp01((Time.time - capStart) / 0.5f);
                float x = W * 0.07f, y = H * 0.8f;
                Box(new Rect(x - 14, y + 4, 4, H * 0.075f), new Color(0.37f, 0.9f, 1f, a));
                Label(new Rect(x, y, W * 0.8f, H * 0.04f), capTag, sCapTag, a);
                if (!string.IsNullOrEmpty(capLine)) Label(new Rect(x, y + H * 0.038f, W * 0.8f, H * 0.045f), capLine, sCapLine, a);
            }

            // dialogue box
            if (dialog != null)
            {
                float bw = Mathf.Min(W * 0.62f, 1200f), bhh = H * 0.15f;
                var r = new Rect((W - bw) / 2f, H * 0.72f, bw, bhh);
                var frame = transmission ? Visuals.Hex("#B36BFF") : Visuals.Cyan;
                Box(r, new Color(0.02f, 0.03f, 0.06f, 0.86f));
                Box(new Rect(r.x, r.y, 4, r.height), frame);
                Box(new Rect(r.x, r.y, r.width, 1), new Color(frame.r, frame.g, frame.b, 0.6f));
                var name = new GUIStyle(sName); name.normal.textColor = frame;
                string who = transmission ? speaker + "  ·  INCOMING TRANSMISSION" : speaker;
                GUI.Label(new Rect(r.x + 24, r.y + 10, r.width - 48, H * 0.035f), who, name);
                int n = Visible(dialog);
                GUI.Label(new Rect(r.x + 24, r.y + H * 0.045f, r.width - 48, r.height - H * 0.05f), dialog.Substring(0, n), sLine);
                if (n >= dialog.Length && Mathf.Repeat(Time.time, 1f) < 0.6f)
                    GUI.Label(new Rect(r.xMax - 120, r.yMax - 32, 100, 24), "ENTER  >", sPrompt);
            }

            // titles in space
            if (titleBig != null && titleAlpha > 0f)
            {
                if (!string.IsNullOrEmpty(titleTop)) Label(new Rect(0, H * 0.33f, W, H * 0.05f), Spaced(titleTop), sTop, titleAlpha);
                Label(new Rect(0, H * 0.38f, W, H * 0.12f), titleBig, sBig, titleAlpha);
                if (!string.IsNullOrEmpty(titleSmall)) Label(new Rect(0, H * 0.5f, W, H * 0.05f), Spaced(titleSmall), sSmall, titleAlpha);
            }
            if (showCredits)
            {
                float a = Mathf.Clamp01((Time.time - titleStart) / 1.2f);
                Box(new Rect(0, H * 0.22f, W, H * 0.58f), new Color(0f, 0f, 0.02f, 0.55f * a));
                Label(new Rect(0, H * 0.26f, W, H * 0.05f), Spaced("PAC-MAN: NEXUS"), sTop, a);
                Label(new Rect(0, H * 0.31f, W, H * 0.09f), "THE LOST CITY", sBig, a);
                Label(new Rect(0, H * 0.45f, W, H * 0.04f), Spaced("A GAME BY"), sSmall, a * 0.8f);
                for (int i = 0; i < Credits.Length; i++)
                    Label(new Rect(0, H * (0.49f + i * 0.045f), W, H * 0.045f), Credits[i], sCredit, a);
                if (GameManager.Instance != null)
                    Label(new Rect(0, H * 0.65f, W, H * 0.04f), $"FINAL SCORE   {GameManager.Instance.Score:N0}", sSmall, a);
                if (Mathf.Repeat(Time.time, 1.2f) < 0.8f)
                    Label(new Rect(0, H * 0.74f, W, H * 0.04f), "PRESS ENTER TO PLAY AGAIN   ·   ESC TO QUIT", sPrompt, a);
            }

            // transmission glitch: torn colour bars across the screen
            if (glitch > 0.02f)
                for (int i = 0; i < 6; i++)
                {
                    if (Random.value > glitch) continue;
                    float y = Random.value * H, h = Random.Range(2f, 18f);
                    Box(new Rect(0, y, W, h), Random.value < 0.5f ? new Color(0.7f, 0.3f, 1f, 0.25f * glitch) : new Color(0.2f, 0.9f, 1f, 0.2f * glitch));
                }

            if (white > 0f) Box(new Rect(0, 0, W, H), new Color(1f, 1f, 1f, white));
            if (black > 0f) Box(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, black));
        }

        static string Spaced(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in s) { sb.Append(ch); if (ch != ' ') sb.Append(' '); else sb.Append("  "); }
            return sb.ToString().TrimEnd();
        }
    }
}
