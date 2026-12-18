using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nexus
{
    /// <summary>
    /// cinematic opening (21 Nov), used with the realistic look (LevelBuilder.realisticLook).
    /// Same story as before, told like a racing-game intro: fast cinematic cuts, clean white typography,
    /// letterbox, glitch transitions, synthesised sound (IntroAudio).
    ///  1. Cold open: shots of the real Neon District (aerial, street dolly, crane), the city blacks out,
    ///     a Hunter in the dark, SYSTEM FAILURE.
    ///  2. Lab: macro shots of PC Man in his pod while the terminal reboots him, ONLINE hit, pod opens,
    ///     low hero shot, BYTE's three lines, PC Man launches up.
    ///  3. Title slam: the city's lights switch on in a wave from PC Man, PC MAN / NEXUS logo hit.
    ///  4. Know your enemy: "rival" cards, one Bug at a time (live 3D model, class, powers, stats, weakness),
    ///     then the classified Bugs of later districts.
    ///  5. Select district: five city cards (playable / locked / signal lost). ENTER starts, camera swoops down.
    /// ENTER = next / skip ahead, ESC = jump to the district select.
    /// </summary>
    public partial class IntroSequence
    {
        bool cinematicMode;
        float glitch;
        float bars = 1f;
        string capTag, capLine; float capStart = -10f;
        string centerText; float centerStart; Color centerColor = Color.white;
        float titleStart = -1f, titleFade = 1f;
        string titleMain = "PC MAN", titleSecond = "NEXUS", titleThird = "T H E     L O S T     C I T Y";
        int rosterIndex = -1; float rosterStart;
        // 3-day plan 3.1: interactive info hub (tabs GAMEPLAY / BUGS / POWER-UPS / INSPIRATION, START button)
        bool hubActive, hubStart;
        int hubTab = 1, hubBug;
        float hubTabAt;
        static readonly string[] HubTabs = { "GAMEPLAY", "BUGS", "POWER-UPS", "INSPIRATION" };
        float menuAlpha, menuStart, shakeAt = -10f, selectAt = -10f;
        int selected;
        string bDialog; float bDialogStart;
        Transform showroom;
        readonly List<Transform> showBugs = new List<Transform>();
        Texture2D noiseTex, gradTex;
        Texture2D[] cardImages;
        GUIStyle bTag, bLine, bCenter, bTitle, bNexus, bSub, bSmall, bSmallR, bSmallC, bCardNum, bCardName, bCardText,
                 bChip, bBugName, bBugText, bStat, bPowName, bBigNum, bHeaderBig, bName, bDialogText, bClassified;

        static readonly Vector3 ShowOrigin = new Vector3(-70f, 0f, 170f);

        static readonly string[] CinematicByteLines =
        {
            "Whoa... you're awake! I'm BYTE, the city's maintenance assistant.",
            "The city AI shut everything down. Five districts, five Generators - all offline.",
            "Find the Nexus Cores, restart the Generators... and bring the light back!"
        };

        struct BugInfo
        {
            public BugType type;
            public string name, cls, first, desc, p1, p1d, p2, p2d;
            public int speed, aggression, detection;
        }

        static readonly BugInfo[] Bugs =
        {
            new BugInfo { type = BugType.Chaser, name = "HUNTER", cls = "CHASER", first = "NEON DISTRICT",
                desc = "Locks on when you come within 10 blocks and takes the shortest route to you.",
                speed = 7, aggression = 9, detection = 8,
                p1 = "TRACKING", p1d = "Always finds the shortest path to you", p2 = "RELENTLESS", p2d = "Never drops a chase while you are in range" },
            new BugInfo { type = BugType.Patroller, name = "PATROLLER", cls = "ROUTE GUARD", first = "NEON DISTRICT",
                desc = "Sweeps the same long avenue back and forth. Learn its timing and slip past.",
                speed = 7, aggression = 4, detection = 3,
                p1 = "FIXED ROUTE", p1d = "Moves between the same two points", p2 = "AVENUE LOCK", p2d = "Cuts off the long main streets" },
            new BugInfo { type = BugType.Blocker, name = "BLOCKER", cls = "AREA GUARD", first = "NEON DISTRICT",
                desc = "Holds a corner of the district. Step into its zone and it charges.",
                speed = 6, aggression = 6, detection = 4,
                p1 = "TERRITORY", p1d = "Charges when you get within 3 blocks", p2 = "CHARGE", p2d = "Speeds up while it chases you" },
            new BugInfo { type = BugType.Sentinel, name = "SENTINEL", cls = "CORE GUARD", first = "SKYLINE ZONE",
                desc = "Patrols a wide loop around one Nexus Core and strikes anyone who comes for it.",
                speed = 6, aggression = 7, detection = 5,
                p1 = "CORE WATCH", p1d = "Sweeps a wide area around its Nexus Core", p2 = "AMBUSH", p2d = "Attacks within 3 blocks" },
        };

        static readonly string[] DistrictNames = { "NEON DISTRICT", "SKYLINE ZONE", "AMUSEMENT PARK", "DATA CORE", "" };
        static readonly string[] DistrictDesc = { "Rain-soaked streets under a dead skyline.", "Sky bridges high above the clouds.", "A hedge maze of rides and lights.", "An overgrown bio-lab around the poisoned reactor.", "" };
        static readonly string[] DistrictThreats = { "HUNTER · PATROLLER · BLOCKER", "HUNTER · PATROLLER · SENTINEL", "HUNTER · SENTINEL · BLOCKER", "HUNTER · SENTINEL · LASER GATES", "" };

        // ================================================================ flow

        IEnumerator CinematicRun()
        {
            IntroAudio.Init();
            StartCoroutine(DroneTo(0.5f, 4f));
            black = 1f; bars = 1f;
            if (!skip) yield return ColdOpen();
            if (!skip) yield return LabWake();
            if (!skip) yield return TitleSlam();
            if (!skip) yield return Roster();
            skip = false;
            yield return Districts();
            yield return CinematicSwoop();
        }

        IEnumerator DroneTo(float v, float seconds)
        {
            float from = IntroAudio.DroneLevel, t0 = Time.time;
            while (Time.time - t0 < seconds)
            {
                IntroAudio.DroneVolume(Mathf.Lerp(from, v, (Time.time - t0) / seconds));
                yield return null;
            }
            IntroAudio.DroneVolume(v);
        }

        struct Cam { public Vector3 p, l; public float fov, roll; }
        static Cam Cm(Vector3 p, Vector3 l, float fov, float roll = 0f) => new Cam { p = p, l = l, fov = fov, roll = roll };

        IEnumerator Shot(float dur, System.Func<float, Cam> f, System.Action<float> each = null, bool whoosh = true)
        {
            if (whoosh) { IntroAudio.Whoosh(); glitch = Mathf.Max(glitch, 0.35f); }
            float t0 = Time.time;
            while (!skip)
            {
                float t = Mathf.Clamp01((Time.time - t0) / dur);
                var c = f(t);
                cam.transform.position = c.p;
                var dir = c.l - c.p;
                if (dir.sqrMagnitude > 1e-6f) cam.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, c.roll);
                cam.fieldOfView = c.fov;
                each?.Invoke(t);
                if (t >= 1f) break;
                if (advance) { advance = false; break; }   // ENTER: next shot
                yield return null;
            }
        }

        /// <summary>Grid position (fractional cells, y = grid row) to world, at height h.</summary>
        Vector3 G(float x, float y, float h) => new Vector3(x * level.cellSize, h, (level.Height - 1 - y) * level.cellSize);

        void Caption(string tag, string line) { capTag = tag; capLine = line; capStart = Time.time; }

        // ---------------------------------------------------------------- level 2+ card (21 Nov)

        /// <summary>
        /// Start of Level 2+ with the realistic look: a short cinematic cinematic of the new district with BYTE's story
        /// lines as captions (aerial approach, bridge dolly, the offline Generator, the new Bug), the district name slam,
        /// then the district cards (previous districts RESTORED) and the swoop into play.
        /// </summary>
        IEnumerator CinematicLevelCard()
        {
            IntroAudio.Init();
            StartCoroutine(DroneTo(0.45f, 3f));
            black = 1f; bars = 1f;
            var lines = CardLinesFor(level.levelNumber);
            System.Func<int, string> L = i => i < lines.Length ? lines[i] : null;
            var center = CityCenter();
            float size = level.Width * level.cellSize;
            int n = level.levelNumber;

            // 1. aerial approach over the clouds
            Caption($"DISTRICT {n:00}  ·  {level.levelName.ToUpper()}", L(0));
            yield return Shot(4.4f, t => Cm(Vector3.Lerp(center + new Vector3(-30f, 8f, -36f), center + new Vector3(-13f, 6.5f, -19f), Smooth(t)),
                center + Vector3.up * 1.2f, 42f), t => black = Mathf.Max(0f, 1f - t * 3f), false);
            black = 0f;
            if (skip) goto Menu;

            // 2. low dolly along a sky bridge
            bool trainLevel = n == 3 && level.TrackCells.Count > 0;
            Caption(trainLevel ? "TRAIN LINES" : n == 3 ? "HEDGE MAZE" : n == 4 ? "CATWALKS OVER THE PIT" : "SKY BRIDGES", L(1));
            if (trainLevel)
            {
                // low dolly along the longest clear stretch of east-west track (no parked train in the way)
                LongestBridge(out float trow, out int tx0, out int tlen, true);
                float trun = Mathf.Max(2f, Mathf.Min(12f, tlen - 7f));
                yield return Shot(4f, t => { float x = tx0 + 1f + trun * t; return Cm(G(x, trow, 0.9f), G(x + 5f, trow, 0.35f), 54f, 1.5f); });
            }
            else
            {
                // along the longest straight bridge of this layout (the floors have different sizes)
                LongestBridge(out float row, out int bx0, out int blen);
                float run = Mathf.Max(2f, Mathf.Min(10f, blen - 7f));
                yield return Shot(4f, t => { float x = bx0 + 1f + run * t; return Cm(G(x, row, 1.0f), G(x + 5f, row, 0.45f), 54f, 1.5f); });
            }
            if (skip) goto Menu;

            // 3. the offline Generator
            Caption(level.HasNextSection ? "GLASS ELEVATOR  //  UP TO THE ELEVATED ROAD" : n == 4 ? "NEXUS REACTOR  //  POISONED" : "CENTRAL GENERATOR  //  OFFLINE", L(2));
            var gp = n == 4 ? DataCorePower.ReactorCenter + Vector3.up * 1.4f : level.CellToWorld(level.GeneratorCell);
            float gr = n == 4 ? 8.5f : 6f;
            yield return Shot(4f, t => { float a = (120f + 50f * t) * Mathf.Deg2Rad; return Cm(gp + new Vector3(Mathf.Sin(a) * gr, 3.4f, Mathf.Cos(a) * gr), gp + Vector3.up * 0.6f, 40f); });
            if (skip) goto Menu;

            // 4. the new Bug (Level 4: the locked laser gates)
            if (n == 4 && level.RoomCount > 1)
            {
                Caption("SECTOR PORTALS  ·  LOCKDOWN", L(3));
                var gate = level.CellToWorld(level.RoomGates[1][0]);
                yield return Shot(4f, t =>
                {
                    float a = (110f + 40f * t) * Mathf.Deg2Rad;
                    return Cm(gate + new Vector3(Mathf.Sin(a) * 3.4f, 1.5f + 0.4f * t, Mathf.Cos(a) * 3.4f), gate + Vector3.up * 0.8f, 42f);
                });
                if (skip) goto Menu;
                goto Slam;
            }
            BugAI sentinel = null;
            foreach (var b in BugAI.All) if (b != null && b.type == BugType.Sentinel) { sentinel = b; break; }
            Caption("NEW THREAT  ·  SENTINEL", L(3));
            if (sentinel != null)
            {
                var sp = sentinel.transform.position;
                yield return Shot(4f, t =>
                {
                    float a = (200f + 50f * t) * Mathf.Deg2Rad;
                    return Cm(sp + new Vector3(Mathf.Sin(a) * 2.8f, 0.8f + 0.3f * t, Mathf.Cos(a) * 2.8f), sp + Vector3.up * 0.1f, 34f);
                });
            }
            if (skip) goto Menu;

            // district name slam
        Slam:
            capTag = capLine = null;
            titleMain = level.levelName.ToUpper();
            titleSecond = $"DISTRICT {n:00}";
            titleThird = Sp("RESTORE THE GENERATOR");
            {
                float angle = 230f;
                IntroAudio.Riser(0.5f);
                float t0 = Time.time;
                while (Time.time - t0 < 1.6f && !skip) { angle += Time.deltaTime * 8f; OrbitCam(center, size, angle, 0.85f); yield return null; }
                IntroAudio.Impact(0.95f);
                flash = 1f; glitch = 0.3f;
                titleStart = Time.time; titleFade = 1f;
                t0 = Time.time; advance = false;
                while (Time.time - t0 < 3f && !skip)
                {
                    angle += Time.deltaTime * 5f;
                    OrbitCam(center, size, angle, 0.78f);
                    if (advance && Time.time - t0 > 0.8f) break;
                    yield return null;
                }
                advance = false;
                float f0 = Time.time;
                while (Time.time - f0 < 0.35f) { titleFade = 1f - (Time.time - f0) / 0.35f; yield return null; }
                titleStart = -1f;
            }

        Menu:
            skip = false;
            capTag = capLine = null;
            yield return Districts();
            yield return CinematicSwoop();
        }

        /// <summary>Longest horizontal run of walkable cells; row is centred between two lanes when the bridge is 2 wide.</summary>
        void LongestBridge(out float row, out int x0, out int len, bool tracksOnly = false)
        {
            row = 13.5f; x0 = 2; len = 0;
            for (int y = 1; y < level.Height - 1; y++)
            {
                int start = -1;
                for (int x = 0; x <= level.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    bool w = x < level.Width && level.IsWalkable(cell) && (!tracksOnly || level.TrackCells.Contains(cell));
                    if (w && start < 0) start = x;
                    if (!w && start >= 0)
                    {
                        int l = x - start;
                        if (l > len) { len = l; x0 = start; row = y; }
                        start = -1;
                    }
                }
            }
            bool wide = !tracksOnly;
            for (int x = x0; x < x0 + len; x++) if (!level.IsWalkable(new Vector2Int(x, (int)row + 1))) { wide = false; break; }
            if (wide) row += 0.5f;
        }

        // ---------------------------------------------------------------- 1. cold open

        IEnumerator ColdOpen()
        {
            RenderSettings.fogDensity = 0.022f;
            RealisticCity.SetCityPower(1f);

            // 1. aerial drift over the lit city
            Caption("NEXUS CITY  ·  23:47", null);
            yield return Shot(2.8f, t => Cm(Vector3.Lerp(G(2f, 36f, 13f), G(9f, 29f, 10.5f), Smooth(t)), Vector3.Lerp(G(16f, 14f, 0f), G(18f, 12f, 0f), t), 40f),
                t => black = Mathf.Max(0f, 1f - t * 2.5f), false);
            black = 0f;

            // 2. street-level dolly along the Gran Via
            Caption("GRAN VIA", null);
            yield return Shot(1.7f, t => { float x = 3f + 7f * t; return Cm(G(x, 12.5f, 0.95f), G(x + 5f, 12f, 0.4f), 56f, 2f); });

            // 3. crane up a long street toward the towers; the lights start to stutter
            Caption("NEON DISTRICT", null);
            yield return Shot(1.9f, t => { float s = Smooth(t); return Cm(G(16f, 10.5f, 0.35f + 2.6f * s), G(16f, 0f, 1.2f + 1.8f * s), 44f); },
                t => { if (t > 0.6f) RealisticCity.SetCityPower(Random.value < 0.35f ? 0.25f : 1f); });

            // 4. blackout from above
            Caption("SECTOR 01  //  POWER FAILURE", "THE CITY OF NEXUS WENT DARK.");
            bool g1 = false, g2 = false;
            yield return Shot(2.9f, t =>
            {
                var c = G(16f, 16f, 0f);
                float a = (20f + 40f * t) * Mathf.Deg2Rad;
                return Cm(c + new Vector3(Mathf.Sin(a) * 5f, 15f - 2f * t, -Mathf.Cos(a) * 5f), c, 48f);
            }, t =>
            {
                float k = t < 0.75f ? (Random.value < 0.45f ? Mathf.Lerp(1f, 0.2f, t) : 0.08f) : 0.06f;
                RealisticCity.SetCityPower(k);
                if (!g1 && t > 0.25f) { g1 = true; IntroAudio.Glitch(); glitch = 0.7f; }
                if (!g2 && t > 0.6f) { g2 = true; IntroAudio.Glitch(); glitch = 0.9f; }
            });
            RealisticCity.SetCityPower(0.06f);

            // 5. a Hunter in the dark
            BugAI hunter = null;
            foreach (var b in BugAI.All) if (b != null && b.type == BugType.Chaser) { hunter = b; break; }
            if (hunter == null && BugAI.All.Count > 0) hunter = BugAI.All[0];
            Caption("THE BUGS TOOK THE STREETS", "ITS AI SHUT DOWN EVERY DISTRICT, ONE BY ONE.");
            if (hunter != null)
            {
                var hp = hunter.transform.position;
                yield return Shot(2.7f, t =>
                {
                    float a = (200f + 50f * t) * Mathf.Deg2Rad;
                    return Cm(hp + new Vector3(Mathf.Sin(a) * 2.8f, 0.7f + 0.35f * t, Mathf.Cos(a) * 2.8f), hp + Vector3.up * 0.1f, 34f);
                });
            }

            // 6. fast tilted run down the dark avenue
            Caption(null, null);
            yield return Shot(1.4f, t => Cm(G(21.5f, 2f + 9f * t, 1.6f - 0.8f * t), G(21.5f, 12f + 9f * t, 0.3f), 62f, Mathf.Lerp(10f, -4f, t)));

            // SYSTEM FAILURE
            if (!skip)
            {
                centerText = "S Y S T E M   F A I L U R E"; centerColor = Visuals.CorruptedRed; centerStart = Time.time;
                IntroAudio.Impact(0.8f); IntroAudio.Glitch(0.5f); glitch = 1f;
                float t0 = Time.time;
                while (Time.time - t0 < 1.5f && !skip) { black = Mathf.Clamp01((Time.time - t0) / 0.5f) * 0.85f; if (Random.value < 0.08f) glitch = 0.8f; yield return null; }
            }
            black = 1f;
            capTag = capLine = null;

            // story line on black
            if (!skip)
            {
                centerText = "DEEP BELOW THE NEON DISTRICT, SOMETHING WAKES UP..."; centerColor = Color.white; centerStart = Time.time;
                float t0 = Time.time, beat = 0f;
                advance = false;
                while (Time.time - t0 < 2.8f && !skip && !advance)
                {
                    if (Time.time > beat) { IntroAudio.Thump(0.55f); beat = Time.time + 0.9f; }
                    yield return null;
                }
                advance = false;
            }
            centerText = null;
        }

        // ---------------------------------------------------------------- 2. the lab

        IEnumerator LabWake()
        {
            BuildLab();
            player.position = Lab(0f, 0.75f, 0f);
            player.rotation = Quaternion.LookRotation(Vector3.back);
            player.localScale = startScale * 0.7f;
            RenderSettings.fogDensity = 0.012f;
            SetLabLights(0f);

            // macro slide across the pod while the terminal reboots him; heartbeat
            terminalStart = Time.time;
            float beat = 0f;
            yield return Shot(4.8f, t => Cm(Vector3.Lerp(Lab(1.15f, 1.05f, -1.3f), Lab(-1.0f, 0.95f, -1.35f), Smooth(t)), Lab(0f, 0.8f, 0f), 24f), t =>
            {
                black = 1f - Mathf.Clamp01(t * 3f);
                float flick = t < 0.5f ? (Random.value < 0.3f ? 1f : 0.1f) : 1f;
                SetLabLights(Mathf.Clamp01(t * 1.5f) * flick);
                terminalCount = Mathf.Min(TerminalLines.Length, Mathf.FloorToInt((Time.time - terminalStart) / 1.0f) + 1);
                PulsePod(t);
                if (Time.time > beat) { IntroAudio.Thump(0.6f); beat = Time.time + 0.95f; }
            }, false);
            black = 0f; SetLabLights(1f);
            if (skip) yield break;

            // ONLINE: extreme close-up, hit
            flash = 1f; glitch = 0.5f;
            IntroAudio.Impact(0.75f);
            if (podLight != null) { podLight.color = Visuals.NeonYellow; podLight.intensity = 6f; }
            yield return Shot(1.5f, t => Cm(Vector3.Lerp(Lab(0.2f, 0.86f, -0.98f), Lab(0.06f, 0.82f, -0.8f), t), Lab(0f, 0.78f, 0f), 19f, Mathf.Lerp(-3f, 0f, t)), null, false);
            terminalCount = 0;

            // the pod opens, he floats out: low hero angle
            var glassFrom = podGlass.position;
            var pFrom = player.position;
            var pTo = Lab(0f, 0.85f, -1.2f);
            IntroAudio.Whoosh(0.4f);
            yield return Shot(2.6f, t => Cm(Vector3.Lerp(Lab(0.75f, 0.22f, -3.1f), Lab(0.45f, 0.3f, -2.5f), t), player.position + Vector3.up * 0.1f, 36f), t =>
            {
                podGlass.position = glassFrom + Vector3.up * (2.2f * Smooth(Mathf.Clamp01(t * 1.6f)));
                float k = Smooth(Mathf.Clamp01((t - 0.3f) / 0.7f));
                player.position = Vector3.Lerp(pFrom, pTo, k) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.3f;
                player.localScale = Vector3.Lerp(startScale * 0.7f, startScale, Smooth(Mathf.Clamp01(t * 2f)));
                if (podLight != null) podLight.intensity = Mathf.Lerp(6f, 2f, t);
            }, false);
            if (skip) yield break;

            // BYTE
            if (byteGo != null) byteGo.SetActive(true);
            flash = 0.5f; IntroAudio.Glitch(0.25f);
            for (int i = 0; i < CinematicByteLines.Length && !skip; i++)
            {
                bDialog = CinematicByteLines[i]; bDialogStart = Time.time;
                float t0 = Time.time, dur = 2.6f + bDialog.Length * 0.035f;
                advance = false;
                while (Time.time - t0 < dur && !skip)
                {
                    if (advance)
                    {
                        advance = false;
                        if (VisibleChars(bDialog, bDialogStart) < bDialog.Length) bDialogStart = -100f;
                        else break;
                    }
                    float a = (Time.time - t0) * 4f + i * 12f;
                    var p = Lab(1.6f, 1.45f, -4.2f) + new Vector3(-Mathf.Sin(a * Mathf.Deg2Rad) * 1.6f, 0f, 0f);
                    SetCamera(p, Lab(-0.15f, 0.9f, -1.0f), 34f);
                    player.position = pTo + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.06f;
                    yield return null;
                }
            }
            bDialog = null;
            if (skip) yield break;

            // launch: he shoots up through the lab ceiling
            IntroAudio.Whoosh(0.7f);
            yield return Shot(0.85f, t => Cm(Lab(0.25f, 0.3f, -2.1f), player.position, 40f + 22f * t), t => player.position = pTo + Vector3.up * (t * t * 4.5f), false);
            flash = 1f;
        }

        // ---------------------------------------------------------------- 3. title slam

        void OrbitCam(Vector3 center, float size, float angleDeg, float dist)
        {
            float a = angleDeg * Mathf.Deg2Rad, r = size * 0.85f * dist;
            var pos = center + new Vector3(Mathf.Sin(a) * r, size * 0.62f * dist, Mathf.Cos(a) * r);
            SetCamera(pos, center + Vector3.up * 1.5f, 50f);
        }

        void PrepareCityView()
        {
            player.position = startPos; player.rotation = startRot; player.localScale = startScale;
            if (lab != null) lab.gameObject.SetActive(false);
            if (byteGo != null) byteGo.SetActive(true);
            DestroyShowroom();
            RenderSettings.fog = true;
            RenderSettings.fogDensity = 0.009f;
            terminalCount = 0; bDialog = null; capTag = capLine = null; centerText = null; rosterIndex = -1;
        }

        IEnumerator TitleSlam()
        {
            PrepareCityView();
            RealisticCity.SetCityPower(0.05f, startPos, 0f);
            var center = CityCenter();
            float size = level.Width * level.cellSize, angle = 210f;
            IntroAudio.Riser(0.6f);
            float t0 = Time.time;
            while (Time.time - t0 < 2.4f && !skip)
            {
                float t = (Time.time - t0) / 2.4f;
                black = Mathf.Max(0f, 1f - t * 4f);
                angle += Time.deltaTime * 8f;
                OrbitCam(center, size, angle, Mathf.Lerp(0.95f, 0.78f, t));
                RealisticCity.SetCityPower(Mathf.Lerp(0.05f, 1f, t * t), startPos, t * t * size * 1.4f);
                yield return null;
            }
            black = 0f;
            RealisticCity.SetCityPower(1f);
            if (skip) yield break;

            IntroAudio.Impact(1f);
            flash = 1f; glitch = 0.35f;
            titleStart = Time.time; titleFade = 1f;
            t0 = Time.time; advance = false;
            while (Time.time - t0 < 3.6f && !skip)
            {
                angle += Time.deltaTime * 5f;
                OrbitCam(center, size, angle, 0.78f);
                if (advance && Time.time - t0 > 0.8f) break;
                yield return null;
            }
            advance = false;
            float f0 = Time.time;
            while (Time.time - f0 < 0.35f)
            {
                titleFade = 1f - (Time.time - f0) / 0.35f;
                angle += Time.deltaTime * 5f;
                OrbitCam(center, size, angle, 0.78f);
                yield return null;
            }
            titleStart = -1f;
        }

        // ---------------------------------------------------------------- 4. know your enemy

        void BuildShowroom()
        {
            DestroyShowroom();
            showroom = new GameObject("BugShowroom").transform;
            showroom.position = ShowOrigin;
            var floorMat = Visuals.Lit(Visuals.Hex("#050608"), 0.3f, 0.45f);
            Visuals.Shape(PrimitiveType.Cube, "Floor", showroom, new Vector3(9f, -0.05f, 0f), new Vector3(60f, 0.1f, 30f), floorMat);
            Visuals.Shape(PrimitiveType.Cube, "Backdrop", showroom, new Vector3(9f, 4f, 4.5f), new Vector3(60f, 9f, 0.2f), Visuals.Lit(Color.black, 0f, 0f));
            showBugs.Clear();
            for (int i = 0; i < Bugs.Length; i++)
            {
                var c = BugAI.ColorFor(Bugs[i].type);
                var root = new GameObject("Bug_" + Bugs[i].name).transform;
                root.SetParent(showroom, false);
                root.localPosition = new Vector3(i * 6f, 0.62f, 0f);
                var body = new GameObject("Body").transform;
                body.SetParent(root, false);
                BugModel.Create(body, 0.42f, c);
                var rim = new GameObject("Rim").AddComponent<Light>();
                rim.transform.SetParent(root, false);
                rim.transform.localPosition = new Vector3(-0.7f, 1.1f, 1.2f);
                rim.type = LightType.Point; rim.color = c; rim.range = 4f; rim.intensity = 7f; rim.shadows = LightShadows.None;
                var key = new GameObject("Key").AddComponent<Light>();
                key.transform.SetParent(root, false);
                key.transform.localPosition = new Vector3(1.6f, 1.3f, -1.7f);
                key.type = LightType.Point; key.color = Visuals.Hex("#DCE6FF"); key.range = 5f; key.intensity = 2.2f; key.shadows = LightShadows.None;
                showBugs.Add(root);
            }
        }

        void DestroyShowroom()
        {
            if (showroom != null) Destroy(showroom.gameObject);
            showroom = null;
            showBugs.Clear();
        }

        IEnumerator Roster()
        {
            BuildShowroom();
            RenderSettings.fog = false;
            var bg = cam.backgroundColor;
            cam.backgroundColor = Color.black;
            black = 0f;
            bars = 0.45f;
            // 3-day plan 3.1: the player explores the info hub at their own pace and presses START (or ENTER)
            hubActive = true; hubStart = false; hubTab = 1; hubTabAt = Time.time;
            SelectHubBug(0);
            while (!skip && !hubStart)
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) hubStart = true;
                    // 18 Dec: flashcards - left/right pick a card, SPACE (or up/down) flips it; on INSPIRATION left/right change page
                    bool deck = hubTab < 3;
                    if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) { if (deck) MoveCard(1); else SetHubTab((hubTab + 1) % HubTabs.Length); }
                    if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) { if (deck) MoveCard(-1); else SetHubTab((hubTab + HubTabs.Length - 1) % HubTabs.Length); }
                    if (deck && (kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame))
                        FlipCard(deckSel[hubTab]);
                    if (kb.digit1Key.wasPressedThisFrame) SetHubTab(0);
                    if (kb.digit2Key.wasPressedThisFrame) SetHubTab(1);
                    if (kb.digit3Key.wasPressedThisFrame) SetHubTab(2);
                    if (kb.digit4Key.wasPressedThisFrame) SetHubTab(3);
                }
                advance = false;   // clicks belong to the hub's own buttons, not "next shot"
                SetCamera(ShowOrigin + new Vector3(0f, 60f, -5f), ShowOrigin + new Vector3(0f, 120f, 40f), 40f);   // empty sky: black behind the cards
                yield return null;
            }
            hubActive = false;
            advance = false;
            rosterIndex = -1;
            DestroyShowroom();
            RenderSettings.fog = true;
            cam.backgroundColor = bg;
        }

        // ---------------------------------------------------------------- 5. select district

        /// <summary>0 = playable now, 1 = locked, 2 = signal lost (not built yet), 3 = restored.</summary>
        int DistrictState(int i)
        {
            int current = level != null ? level.levelNumber - 1 : 0;
            if (i < current) return 3;
            if (i == current) return 0;
            if (i == 1) return 1;
            return 2;
        }

        void LoadCardImages()
        {
            if (cardImages != null) return;
            cardImages = new[]
            {
                Resources.Load<Texture2D>("IntroCards/district1"),
                Resources.Load<Texture2D>("IntroCards/district2")
            };
        }

        IEnumerator Districts()
        {
            PrepareCityView();
            RealisticCity.SetCityPower(1f);
            LoadCardImages();
            BuildCityMap();
            BuildCityMap3D();   // 3-day plan 3.2: the map screen shows the 3D city model
            mapClickStart = false;
            var center = CityCenter();
            float size = level.Width * level.cellSize, angle = 150f;
            selected = Mathf.Clamp(level.levelNumber - 1, 0, 4);
            mapZoom = 0f; mapFade = 0f;
            menuStart = Time.time;
            float b0 = bars;
            advance = false;
            IntroAudio.Whoosh(0.4f);
            while (true)
            {
                float t = Time.time - menuStart;
                menuAlpha = Mathf.Clamp01(t / 0.4f);
                bars = Mathf.Lerp(b0, 0.4f, Mathf.Clamp01(t / 0.6f));
                black = Mathf.Max(0f, black - Time.deltaTime * 3f);
                angle += Time.deltaTime * 3f;
                OrbitCam(center, size, angle, 0.9f);

                var kb = Keyboard.current;
                if (kb != null && t > 0.3f)
                {
                    // City Map: move to the nearest district in the pressed direction (map y points down)
                    Vector2 dir = Vector2.zero;
                    if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) dir = Vector2.right;
                    if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) dir = Vector2.left;
                    if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) dir = Vector2.down;
                    if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) dir = Vector2.up;
                    if (dir != Vector2.zero)
                    {
                        int ns = MapNeighbour3D(selected, dir);
                        if (ns != selected) { selected = ns; selectAt = Time.time; IntroAudio.Tick(); }
                    }
                }
                // a mouse click selects a district on the 3D map (handled in OnGUI); clicking the selected one, or
                // ENTER, starts
                bool mouseClick = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
                if (((advance && !mouseClick) || mapClickStart) && t > 0.5f)
                {
                    advance = false;
                    mapClickStart = false;
                    if (DistrictState(selected) == 0) break;
                    shakeAt = Time.time; IntroAudio.Deny(); glitch = 0.35f;
                }
                advance = false;
                skip = false;
                yield return null;
            }
            IntroAudio.Impact(0.8f);
            flash = 0.5f;
            yield return MapZoomIn();
            DestroyCityMap3D();
        }

        IEnumerator CinematicSwoop()
        {
            var fromPos = cam.transform.position;
            var fromRot = cam.transform.rotation;
            float fromFov = cam.fieldOfView;
            float pitch = follow != null ? follow.viewPitch : 66f;
            var offset = follow != null ? follow.Offset : Quaternion.Euler(pitch, 0f, 0f) * new Vector3(0f, 0f, -9.5f);
            float toFov = follow != null ? follow.viewFov : 50f;
            float v0 = IntroAudio.DroneLevel, b0 = bars;
            float t0 = Time.time, dur = 2.0f;
            IntroAudio.Whoosh(0.6f);
            while (Time.time - t0 < dur)
            {
                float u = (Time.time - t0) / dur, t = Smooth(u);
                menuAlpha = 1f - Mathf.Clamp01(u * 3f);
                bars = Mathf.Lerp(b0, 0f, t);
                cam.transform.position = Vector3.Lerp(fromPos, player.position + offset, t);
                cam.transform.rotation = Quaternion.Slerp(fromRot, Quaternion.Euler(pitch, 0f, 0f), t);
                cam.fieldOfView = Mathf.Lerp(fromFov, toFov, t);
                RenderSettings.fogDensity = Mathf.Lerp(0.009f, savedFog, t);
                IntroAudio.DroneVolume(Mathf.Lerp(v0, 0f, t));
                yield return null;
            }
            menuAlpha = 0f; bars = 0f;
        }

        void CinematicCleanup()
        {
            RealisticCity.SetCityPower(1f);
            RenderSettings.fog = true;
            DestroyShowroom();
            DestroyCityMap3D();
            IntroAudio.DroneVolume(0f);
            IntroAudio.Dispose(3f);
        }

        // ================================================================ drawing

        void CreateCinematicStyles()
        {
            var f = GameHUD.HudFont;
            GUIStyle S(int size, Color c, bool bold = false, TextAnchor a = TextAnchor.MiddleLeft, bool wrap = false)
            {
                var st = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = a, wordWrap = wrap, richText = true, clipping = TextClipping.Overflow };
                if (f != null) st.font = f;
                st.normal.textColor = c;
                return st;
            }
            var white = new Color(0.95f, 0.96f, 0.97f);
            var dim = new Color(0.63f, 0.67f, 0.73f);
            bTag = S(15, dim, true);
            bLine = S(30, white, true);
            bCenter = S(40, white, true, TextAnchor.MiddleCenter);
            bTitle = S(150, white, true, TextAnchor.MiddleCenter);
            bNexus = S(64, Visuals.NeonYellow, true, TextAnchor.MiddleCenter);
            bSub = S(18, white, true, TextAnchor.MiddleCenter);
            bSmall = S(14, dim, true);
            bSmallR = S(14, dim, true, TextAnchor.MiddleRight);
            bSmallC = S(14, dim, true, TextAnchor.MiddleCenter);
            bCardNum = S(30, Visuals.NeonYellow, true);
            bCardName = S(21, white, true);
            bCardText = S(13, dim, false, TextAnchor.UpperLeft, true);
            bChip = S(11, Color.black, true, TextAnchor.MiddleCenter);
            bBugName = S(70, white, true);
            bBugText = S(18, new Color(0.82f, 0.85f, 0.9f), false, TextAnchor.UpperLeft, true);
            bStat = S(13, dim, true);
            bPowName = S(16, white, true);
            bBigNum = S(300, new Color(1f, 1f, 1f, 0.05f), true);
            bHeaderBig = S(48, white, true);
            bName = S(17, Visuals.Cyan, true);
            bDialogText = S(20, white, false, TextAnchor.UpperLeft, true);
            bClassified = S(22, Visuals.CorruptedRed, true, TextAnchor.MiddleCenter);

            noiseTex = new Texture2D(128, 128, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var r = new System.Random(9);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float v = (float)r.NextDouble();
                    v = v * v;
                    if (y % 3 == 0) v *= 0.6f;   // scan lines
                    noiseTex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            noiseTex.Apply();
            gradTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) { float a = 1f - y / 63f; gradTex.SetPixel(0, y, new Color(0f, 0f, 0f, a * a)); }
            gradTex.Apply();
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - Mathf.Pow(1f - t, 3f); }
        static string HexOf(Color c) => ColorUtility.ToHtmlStringRGB(c);
        static string Sp(string s) => string.Join(" ", s.ToCharArray()).Replace("   ", "     ");

        void Box(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); }

        void DrawCinematic()
        {
            if (bTag == null) CreateCinematicStyles();
            // designed for 1080p and scaled to any window (not clamped like the HUD, so nothing is cut off)
            float W = Screen.width, H = Screen.height, k = Mathf.Max(0.35f, H / 1080f);
            var saved = GUI.matrix;
            var scaled = Matrix4x4.Scale(new Vector3(k, k, 1f));
            GUI.matrix = scaled;
            float VW = W / k, VH = H / k;

            if (menuAlpha > 0f) DrawDistricts(VW, VH);
            if (hubActive) DrawHub(VW, VH);
            else if (rosterIndex >= 0) DrawRoster(VW, VH);
            if (titleStart >= 0f) DrawTitleSlam(VW, VH);
            DrawCaption(VW, VH);
            if (bDialog != null) DrawCinematicDialog(VW, VH);

            GUI.matrix = saved;
            if (terminalCount > 0) DrawTerminal(W, H);
            GUI.matrix = scaled;

            if (bars > 0f)
            {
                float bh = VH * 0.11f * bars;
                Box(new Rect(0, 0, VW, bh), Color.black);
                Box(new Rect(0, VH - bh, VW, bh), Color.black);
            }
            if (glitch > 0.01f) DrawGlitch(VW, VH);
            if (black > 0f) Box(new Rect(0, 0, VW, VH), new Color(0f, 0f, 0f, black));
            if (centerText != null) DrawCenter(VW, VH);
            if (flash > 0f) Box(new Rect(0, 0, VW, VH), new Color(1f, 1f, 1f, flash * 0.85f));

            if (menuAlpha <= 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.55f);
                GUI.Label(new Rect(VW - 360f, VH - 40f, 320f, 24f), "ENTER  NEXT        ESC  SKIP", bSmallR);
            }
            GUI.color = Color.white;
            GUI.matrix = saved;
        }

        void DrawCaption(float VW, float VH)
        {
            if (capTag == null && capLine == null) return;
            float t = Time.time - capStart;
            float a = Mathf.Clamp01(t / 0.25f);
            float x = 80f - (1f - Ease(t / 0.4f)) * 30f, y = VH * 0.7f;
            if (capTag != null)
            {
                Box(new Rect(x, y + 3f, 3f, 16f), new Color(Visuals.NeonYellow.r, Visuals.NeonYellow.g, Visuals.NeonYellow.b, a));
                GUI.color = new Color(0f, 0f, 0f, 0.6f * a);
                GUI.Label(new Rect(x + 15f, y + 1f, 900f, 22f), Sp(capTag), bTag);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(x + 14f, y, 900f, 22f), Sp(capTag), bTag);
            }
            if (capLine != null)
            {
                int n = Mathf.Clamp(Mathf.FloorToInt((t - 0.15f) * 50f), 0, capLine.Length);
                bLine.fontSize = capLine.Length > 60 ? 24 : 30;
                GUI.color = new Color(0f, 0f, 0f, 0.6f * a);
                GUI.Label(new Rect(x + 2f, y + 32f, 1400f, 44f), capLine.Substring(0, n), bLine);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(x, y + 30f, 1400f, 44f), capLine.Substring(0, n), bLine);
            }
            GUI.color = Color.white;
        }

        void DrawCenter(float VW, float VH)
        {
            float t = Time.time - centerStart;
            float a = Mathf.Clamp01(t / 0.3f);
            var r = new Rect(0f, VH * 0.45f, VW, 60f);
            if (glitch > 0.2f)
            {
                float j = glitch * 8f;
                GUI.color = new Color(0f, 0.85f, 1f, 0.5f * a);
                GUI.Label(new Rect(r.x - j, r.y, r.width, r.height), centerText, bCenter);
                GUI.color = new Color(1f, 0.15f, 0.25f, 0.5f * a);
                GUI.Label(new Rect(r.x + j, r.y, r.width, r.height), centerText, bCenter);
            }
            bCenter.normal.textColor = centerColor;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(r, centerText, bCenter);
            bCenter.normal.textColor = Color.white;
            GUI.color = Color.white;
        }

        void DrawGlitch(float VW, float VH)
        {
            int n = Mathf.CeilToInt(glitch * 14f);
            for (int i = 0; i < n; i++)
            {
                float y = Random.value * VH, h = 2f + Random.value * 22f * glitch;
                float x = (Random.value - 0.5f) * 80f * glitch;
                float pick = Random.value;
                Color c = pick < 0.5f ? new Color(0f, 0f, 0f, 0.55f * glitch)
                        : pick < 0.75f ? new Color(0f, 0.85f, 1f, 0.22f * glitch)
                        : new Color(1f, 0.15f, 0.3f, 0.22f * glitch);
                Box(new Rect(x, y, VW, h), c);
            }
            GUI.color = Color.white;
        }

        void DrawCinematicDialog(float VW, float VH)
        {
            var r = new Rect(VW / 2f - 400f, VH * 0.72f, 800f, 92f);
            float a = Mathf.Clamp01((Time.time - bDialogStart) / 0.2f);
            if (bDialogStart < 0f) a = 1f;
            GameHUD.DrawPanel(r, a);
            DrawBytePortrait(new Rect(r.x + 18f, r.y + 18f, 56f, 56f));
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(r.x + 92f, r.y + 10f, 200f, 24f), "B Y T E", bName);
            GUI.Label(new Rect(r.x + 92f, r.y + 36f, r.width - 110f, 52f), bDialog.Substring(0, VisibleChars(bDialog, bDialogStart)), bDialogText);
            GUI.color = Color.white;
        }

        /// <summary>Text drawn letter by letter with an animated gap (logo "tracking" in).</summary>
        void DrawTracked(string text, GUIStyle st, float cx, float cy, float gap, Color c)
        {
            float total = 0f;
            var sizes = new float[text.Length];
            for (int i = 0; i < text.Length; i++) { sizes[i] = st.CalcSize(new GUIContent(text[i].ToString())).x; total += sizes[i]; }
            total += gap * (text.Length - 1);
            float x = cx - total / 2f, h = st.fontSize * 1.4f;
            var keep = st.normal.textColor;
            st.normal.textColor = Color.white;
            for (int i = 0; i < text.Length; i++)
            {
                GUI.color = c;
                var a = st.alignment; st.alignment = TextAnchor.MiddleLeft;
                GUI.Label(new Rect(x, cy - h / 2f, sizes[i] + 10f, h), text[i].ToString(), st);
                st.alignment = a;
                x += sizes[i] + gap;
            }
            st.normal.textColor = keep;
            GUI.color = Color.white;
        }

        void DrawTitleSlam(float VW, float VH)
        {
            float t = Time.time - titleStart, a = titleFade;
            Box(new Rect(0, VH * 0.2f, VW, VH * 0.6f), new Color(0f, 0f, 0f, 0.35f * a));
            float cy = VH * 0.4f;
            // long names (e.g. UNDERGROUND TRANSIT) are shrunk so they fit the screen (24 Nov)
            int keepTitleSize = bTitle.fontSize;
            float finalGap = titleMain.Length > 8 ? 4f : 8f, titleW = finalGap * (titleMain.Length - 1);
            foreach (char ch in titleMain) titleW += bTitle.CalcSize(new GUIContent(ch.ToString())).x;
            if (titleW > VW * 0.86f) bTitle.fontSize = Mathf.Max(60, Mathf.FloorToInt(keepTitleSize * VW * 0.86f / titleW));
            DrawTracked(titleMain, bTitle, VW / 2f, cy, Mathf.Lerp(70f, finalGap, Ease(t / 0.7f)), new Color(1f, 1f, 1f, a));
            bTitle.fontSize = keepTitleSize;
            float a2 = Mathf.Clamp01((t - 0.15f) / 0.3f) * a;
            var y = Visuals.NeonYellow;
            DrawTracked(titleSecond, bNexus, VW / 2f, cy + 118f, Mathf.Lerp(70f, 30f, Ease((t - 0.15f) / 0.7f)), new Color(y.r, y.g, y.b, a2));
            float lw = 560f * Ease((t - 0.35f) / 0.5f);
            Box(new Rect(VW / 2f - lw / 2f, cy + 172f, lw, 2f), new Color(y.r, y.g, y.b, a));
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((t - 0.6f) / 0.4f) * a);
            GUI.Label(new Rect(0, cy + 186f, VW, 30f), titleThird, bSub);
            GUI.color = Color.white;
        }

        void DrawStatBar(float x, float y, string label, int value, float t, Color c)
        {
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y, 140f, 18f), Sp(label), bStat);
            int shown = Mathf.Clamp(Mathf.FloorToInt((t - 0.3f) * 28f), 0, value);
            for (int i = 0; i < 10; i++)
                Box(new Rect(x + 150f + i * 22f, y + 5f, 18f, 8f), i < shown ? c : new Color(1f, 1f, 1f, 0.12f));
            GUI.color = Color.white;
        }

        void SetHubTab(int t)
        {
            if (t == hubTab) return;
            hubTab = t; hubTabAt = Time.time;
            IntroAudio.Tick();
            if (t == 1) SelectHubBug(hubBug);
        }

        void SelectHubBug(int i)
        {
            hubBug = i; rosterIndex = i; rosterStart = Time.time;
            IntroAudio.Whoosh(0.4f); glitch = Mathf.Max(glitch, 0.25f);
        }

        /// <summary>A clickable area of the hub: true on the frame the mouse is pressed inside it.</summary>
        static bool HubClick(Rect r)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { e.Use(); return true; }
            return false;
        }

        void HubButton(Rect r, string label, bool selected, Color accent, float a, System.Action onClick)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Box(r, selected ? new Color(accent.r, accent.g, accent.b, 0.92f * a) : new Color(0.02f, 0.03f, 0.05f, (hover ? 0.85f : 0.65f) * a));
            if (!selected) { Box(new Rect(r.x, r.yMax - 2f, r.width, 2f), new Color(accent.r, accent.g, accent.b, (hover ? 0.9f : 0.45f) * a)); }
            var st = new GUIStyle(bCardName) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
            st.normal.textColor = selected ? Color.black : Color.white;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(r, Sp(label), st);
            if (HubClick(r)) onClick();
        }

        /// <summary>3-day plan 3.1: tab bar, START button, and the GAMEPLAY / POWER-UPS / INSPIRATION pages
        /// (the BUGS page is DrawRoster with the Bug picker below it).</summary>
        void DrawHub(float VW, float VH)
        {
            float a = 1f;
            var acc = Visuals.Cyan;
            Box(new Rect(0, 0, VW, VH), new Color(0.01f, 0.012f, 0.02f, 0.94f));
            float tx = 60f, ty = VH * 0.055f, tw = 250f, th = 50f;
            GUI.color = Color.white;
            GUI.Label(new Rect(tx, ty - 30f, 600f, 20f), Sp("NEXUS DATABASE  ·  CLICK TO EXPLORE"), bSmall);
            for (int i = 0; i < HubTabs.Length; i++)
            {
                int k = i;
                HubButton(new Rect(tx + i * (tw + 12f), ty, tw, th), $"{i + 1}  {HubTabs[i]}", i == hubTab, acc, a, () => SetHubTab(k));
            }
            var y = Visuals.NeonYellow;
            HubButton(new Rect(VW - 60f - 260f, ty, 260f, th), "START  >", true, y, a * (0.85f + 0.15f * Mathf.Sin(Time.time * 4f)), () => { hubStart = true; IntroAudio.Impact(0.5f); });
            GUI.color = new Color(1f, 1f, 1f, 0.75f);
            GUI.Label(new Rect(VW - 60f - 260f, ty + th + 6f, 260f, 20f), "or press ENTER", bSmallR);
            GUI.Label(new Rect(60f, VH * 0.89f, VW - 120f, 20f), "1-4  switch pages   ·   < >  pick a card   ·   SPACE or CLICK  flip it   ·   ENTER  start   ·   ESC  skip", bSmall);
            GUI.color = Color.white;

            float fade = Ease((Time.time - hubTabAt) / 0.3f);
            float cx = 60f, cy = VH * 0.2f, cw = VW - 120f;
            GUI.color = new Color(1f, 1f, 1f, fade);
            var head = new GUIStyle(bHeaderBig) { fontSize = 44 };
            var body = new GUIStyle(bBugText) { wordWrap = true };
            if (hubTab < 3)
            {
                // 18 Dec (user): the information as flip cards, like the power-up cards in Blur
                GUI.Label(new Rect(cx, cy - 12f, cw, 60f), Sp(hubTab == 0 ? "HOW TO PLAY" : hubTab == 1 ? "KNOW YOUR ENEMY" : "POWER-UPS"), head);
                GUI.color = new Color(1f, 1f, 1f, 0.75f * fade);
                GUI.Label(new Rect(cx, cy + 46f, cw, 24f), "Click a card to flip it", bSmall);
                DrawDeck(VW, VH, fade);
            }
            else
            {
                GUI.Label(new Rect(cx, cy, cw, 60f), Sp("INSPIRATION"), head);
                var cards = new (string t, string d)[]
                {
                    ("MAZE CHASE", "Inspired by the 1980 arcade classic Pac-Man: a maze full of dots, enemies on your tail, and a power-up that turns the hunt around. PC Man - Nexus moves it into a 3D cyberpunk city with a story, four regions and smarter enemies."),
                    ("POWER-UP COMBAT", "Inspired by the racing game Blur (2010): glowing pickups that change a chase in a second. Our versions: a shield that blocks one hit, a speed burst, a magnet - and the Energy Blast shockwave."),
                    ("ONE CITY", "Neon streets, sky decks, an abandoned fun park and the old bio-lab beneath it. Every region you restore brings the light back to more of Nexus City."),
                };
                float w = (cw - 2f * 30f) / 3f;
                for (int i = 0; i < cards.Length; i++)
                {
                    var r = new Rect(cx + i * (w + 30f), cy + 96f, w, VH * 0.3f);
                    Box(r, new Color(1f, 1f, 1f, 0.05f * fade));
                    Box(new Rect(r.x, r.y, 4f, r.height), new Color(acc.r, acc.g, acc.b, fade));
                    GUI.color = new Color(1f, 1f, 1f, fade);
                    GUI.Label(new Rect(r.x + 28f, r.y + 26f, r.width - 56f, 34f), cards[i].t, new GUIStyle(bCardName) { fontSize = 26 });
                    GUI.Label(new Rect(r.x + 28f, r.y + 76f, r.width - 56f, r.height - 90f), cards[i].d, body);
                }
                GUI.color = new Color(1f, 1f, 1f, 0.6f * fade);
                GUI.Label(new Rect(cx, cy + 110f + VH * 0.3f, cw, 22f), "A fan-made course project. Pac-Man is a trademark of Bandai Namco; Blur is by Bizarre Creations / Activision. Names are used only to credit the inspiration.", bSmall);
            }
            GUI.color = Color.white;
        }

        // ---------------------------------------------------------------- flashcards (18 Dec)

        struct HubCard { public string front, sub, back, foot; public Color col; public Texture2D icon; public int bug; public string big; }
        readonly int[] deckSel = new int[3];
        readonly float[][] flipCur = { new float[8], new float[8], new float[8] };
        readonly float[][] flipTo = { new float[8], new float[8], new float[8] };
        HubCard[][] decks;
        Texture2D[] bugIcons;

        void MoveCard(int d)
        {
            int n = Deck(hubTab).Length;
            deckSel[hubTab] = (deckSel[hubTab] + d + n) % n;
            IntroAudio.Tick();
        }

        void FlipCard(int i)
        {
            if (hubTab > 2) return;
            deckSel[hubTab] = i;
            flipTo[hubTab][i] = flipTo[hubTab][i] > 0.5f ? 0f : 1f;
            IntroAudio.Whoosh(0.3f);
        }

        HubCard[] Deck(int tab)
        {
            if (decks == null) BuildDecks();
            return decks[tab];
        }

        void BuildDecks()
        {
            var cy = Visuals.Cyan;
            decks = new HubCard[3][];
            decks[0] = new[]
            {
                new HubCard { big = "01", front = "COLLECT THE CORES", sub = "EVERY MAP", col = Visuals.NeonYellow, foot = "AT LEAST 5 PER MAP",
                    back = "Every map hides Nexus Cores. The big counter top left is this map, the small line under it the whole level." },
                new HubCard { big = "02", front = "RESTART THE GENERATOR", sub = "CLEAR THE MAP", col = cy, foot = "GENERATOR · TUBE · ELEVATOR · PORTAL",
                    back = "With every core collected, reach the Generator - or the tube, elevator or portal - to clear the map." },
                new HubCard { big = "03", front = "AVOID THE BUGS", sub = "LIVES", col = Visuals.CorruptedRed, foot = "3 · 3 · 2 · 1 LIVES PER MAP",
                    back = "A touch costs a life. Neon District and Skyline: 3 lives per map. The Park: 2. The Data Core: 1 per sector." },
                new HubCard { big = "04", front = "FIGHT BACK", sub = "ENERGY BLAST", col = Visuals.Hex("#7CF3FF"), foot = "SPACE",
                    back = "Orbs fill your energy. SPACE fires an Energy Blast that pushes and stuns nearby Bugs. Fruits turn the hunt around." },
                new HubCard { big = "05", front = "MAZE MOVES", sub = "TURN EARLY", col = Visuals.Purple, foot = "TAB  ·  BIG MAP",
                    back = "Press a turn early: PC Man remembers it for 1.5 s and takes the next opening. TAB opens the big map." },
                new HubCard { big = "06", front = "CONTROLS", sub = "KEYBOARD", col = Visuals.Hex("#A6FF2E"), foot = "ESC  ·  PAUSE",
                    back = "W A S D / arrows: move\nSPACE: Energy Blast\nTAB: big map\nENTER: next / continue\nESC: pause" },
            };
            decks[1] = new HubCard[Bugs.Length];
            for (int i = 0; i < Bugs.Length; i++)
                decks[1][i] = new HubCard { bug = i, front = Bugs[i].name, sub = Bugs[i].cls, col = BugAI.ColorFor(Bugs[i].type), back = Bugs[i].desc,
                    foot = "WEAK TO  ·  APPLE + ENERGY BLAST" };
            var pp = PlayerPowers.Instance;
            float dev = pp != null ? pp.devourTime : 8f, spd = pp != null ? pp.speedTime : 6f, mag = pp != null ? pp.magnetTime : 10f;
            decks[2] = new[]
            {
                new HubCard { icon = Minimap.FruitIcon(PowerUpType.Devour), front = "DEVOUR MODE", sub = "APPLE", col = PowerUp.ColorFor(PowerUpType.Devour), foot = $"LASTS  {dev:0} S",
                    back = "Every Bug turns blue and runs away - eat them for 200, 400, 800, 1600 points. They blink white just before it ends." },
                new HubCard { icon = Minimap.FruitIcon(PowerUpType.SpeedBurst), front = "SPEED BURST", sub = "LIME", col = PowerUp.ColorFor(PowerUpType.SpeedBurst), foot = $"LASTS  {spd:0} S",
                    back = "PC Man moves 45% faster and leaves a light trail. Outrun a chase or grab far cores." },
                new HubCard { icon = Minimap.FruitIcon(PowerUpType.Shield), front = "ENERGY SHIELD", sub = "PLUM", col = PowerUp.ColorFor(PowerUpType.Shield), foot = "LASTS  UNTIL A HIT",
                    back = "Absorbs the next Bug hit - your life is safe once. Precious in the Data Core, where you have only one." },
                new HubCard { icon = Minimap.FruitIcon(PowerUpType.Magnet), front = "MAGNETIC FIELD", sub = "GRAPES", col = PowerUp.ColorFor(PowerUpType.Magnet), foot = $"LASTS  {mag:0} S",
                    back = "Pulls every orb within 3 cells to you, so your energy fills fast for the next Energy Blast." },
            };
        }

        /// <summary>A Bug's card picture: a round glowing body with two eyes, in the Bug's colour (made in code).</summary>
        Texture2D BugIcon(int i)
        {
            if (bugIcons == null) bugIcons = new Texture2D[Bugs.Length];
            if (bugIcons[i] != null) return bugIcons[i];
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var c = BugAI.ColorFor(Bugs[i].type);
            float m = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - m) / m, dy = (y - m) / m, d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color px = new Color(0, 0, 0, 0);
                    if (d < 1f)
                    {
                        float shade = 0.55f + 0.45f * Mathf.Clamp01(0.6f - dy * 0.5f - dx * 0.2f);
                        px = new Color(c.r * shade, c.g * shade, c.b * shade, Mathf.Clamp01((1f - d) * 30f));
                        if (d > 0.86f) px = Color.Lerp(px, Color.white, 0.35f);
                    }
                    foreach (float ex in new[] { -0.33f, 0.33f })
                    {
                        float e = Mathf.Sqrt((dx - ex) * (dx - ex) + (dy - 0.12f) * (dy - 0.12f));
                        if (e < 0.2f) px = new Color(1f, 1f, 1f, 1f);
                        float pu = Mathf.Sqrt((dx - ex * 1.1f) * (dx - ex * 1.1f) + (dy - 0.08f) * (dy - 0.08f));
                        if (pu < 0.09f) px = new Color(0.05f, 0.02f, 0.05f, 1f);
                    }
                    tex.SetPixel(x, y, px);
                }
            tex.Apply();
            return bugIcons[i] = tex;
        }

        void DrawDeck(float VW, float VH, float fade)
        {
            var cards = Deck(hubTab);
            int n = cards.Length, tab = hubTab;
            float gap = 26f, w = Mathf.Min(300f, (VW - 120f - gap * (n - 1)) / n), h = Mathf.Min(460f, VH * 0.5f);
            float x0 = VW / 2f - (n * w + (n - 1) * gap) / 2f, y0 = VH * 0.3f;
            var e = Event.current;
            if (e.type == EventType.Repaint)
                for (int i = 0; i < n; i++) flipCur[tab][i] = Mathf.MoveTowards(flipCur[tab][i], flipTo[tab][i], Time.unscaledDeltaTime * 3.2f);
            for (int i = 0; i < n; i++)
            {
                var cd = cards[i];
                bool sel = i == deckSel[tab];
                var full = new Rect(x0 + i * (w + gap), y0 - (sel ? 16f : 0f), w, h);
                bool hover = full.Contains(e.mousePosition);
                float f = flipCur[tab][i], sx = Mathf.Abs(Mathf.Cos(f * Mathf.PI));
                bool back = f > 0.5f;
                var r = new Rect(full.center.x - w * sx / 2f, full.y, Mathf.Max(2f, w * sx), h);
                var c = cd.col;
                if (sel || hover) Box(new Rect(r.x - 6f, r.y - 6f, r.width + 12f, r.height + 12f), new Color(c.r, c.g, c.b, (sel ? 0.3f : 0.16f) * fade));
                Box(r, back ? new Color(0.03f, 0.035f, 0.05f, 0.98f * fade) : new Color(0.055f, 0.065f, 0.095f, 0.98f * fade));
                Box(new Rect(r.x, r.y, r.width, 6f), new Color(c.r, c.g, c.b, fade));
                Box(new Rect(r.x, r.yMax - 3f, r.width, 3f), new Color(c.r, c.g, c.b, 0.6f * fade));
                if (sx > 0.55f)
                {
                    float a = fade * Mathf.Clamp01((sx - 0.55f) / 0.3f);
                    if (!back) DrawCardFront(r, cd, a, i);
                    else DrawCardBack(r, cd, a);
                }
                if (HubClick(full)) FlipCard(i);
            }
            GUI.color = Color.white;
        }

        void DrawCardFront(Rect r, HubCard cd, float a, int i)
        {
            var c = cd.col;
            GUI.color = new Color(1f, 1f, 1f, 0.55f * a);
            GUI.Label(new Rect(r.x + 18f, r.y + 16f, 80f, 20f), (i + 1).ToString("00"), bSmall);
            float s = r.width * 0.5f;
            var pic = new Rect(r.center.x - s / 2f, r.y + r.height * 0.14f, s, s);
            if (cd.big != null)
            {
                var bs = new GUIStyle(bHeaderBig) { fontSize = Mathf.RoundToInt(s * 0.62f), alignment = TextAnchor.MiddleCenter };
                bs.normal.textColor = new Color(c.r, c.g, c.b, a);
                GUI.color = Color.white;
                GUI.Label(pic, cd.big, bs);
            }
            else
            {
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(pic, cd.icon != null ? cd.icon : BugIcon(cd.bug), ScaleMode.ScaleToFit);
            }
            var ns = new GUIStyle(bCardName) { fontSize = 24, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(r.x + 10f, r.y + r.height * 0.62f, r.width - 20f, 60f), cd.front, ns);
            var ss = new GUIStyle(bSmallC) { fontSize = 13 };
            ss.normal.textColor = new Color(c.r, c.g, c.b, a);
            GUI.Label(new Rect(r.x, r.y + r.height * 0.62f + 58f, r.width, 20f), Sp(cd.sub), ss);
            GUI.color = new Color(1f, 1f, 1f, 0.45f * a);
            GUI.Label(new Rect(r.x, r.yMax - 34f, r.width, 20f), "CLICK TO FLIP", new GUIStyle(bSmallC) { fontSize = 11 });
            GUI.color = Color.white;
        }

        void DrawCardBack(Rect r, HubCard cd, float a)
        {
            var c = cd.col;
            float x = r.x + 20f, w = r.width - 40f, y = r.y + 22f;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(x, y, w, 30f), cd.front, new GUIStyle(bCardName) { fontSize = 20 });
            y += 34f;
            var body = new GUIStyle(bBugText) { wordWrap = true, fontSize = 16 };
            float bh = body.CalcHeight(new GUIContent(cd.back), w);
            GUI.Label(new Rect(x, y, w, bh + 4f), cd.back, body);
            y += bh + 14f;
            if (cd.icon == null && cd.big == null)
            {
                // Bug stats: three bars of 10 + its two powers
                var b = Bugs[cd.bug];
                var stats = new (string, int)[] { ("SPEED", b.speed), ("AGGRESSION", b.aggression), ("DETECTION", b.detection) };
                float pw = (w - 92f) / 10f;
                foreach (var (label, v) in stats)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.8f * a);
                    GUI.Label(new Rect(x, y - 3f, 92f, 18f), label, new GUIStyle(bSmall) { fontSize = 11 });
                    for (int k = 0; k < 10; k++)
                        Box(new Rect(x + 92f + k * pw, y + 2f, pw - 3f, 7f), k < v ? new Color(c.r, c.g, c.b, a) : new Color(1f, 1f, 1f, 0.12f * a));
                    y += 20f;
                }
                y += 6f;
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(x, y, w, 20f), b.p1, new GUIStyle(bPowName) { fontSize = 14 });
                GUI.Label(new Rect(x, y + 18f, w, 34f), b.p1d, new GUIStyle(bSmall) { fontSize = 12, wordWrap = true });
                GUI.Label(new Rect(x, y + 46f, w, 20f), b.p2, new GUIStyle(bPowName) { fontSize = 14 });
                GUI.Label(new Rect(x, y + 64f, w, 34f), b.p2d, new GUIStyle(bSmall) { fontSize = 12, wordWrap = true });
            }
            Box(new Rect(x, r.yMax - 50f, w, 1f), new Color(1f, 1f, 1f, 0.15f * a));
            var fs = new GUIStyle(bPowName) { fontSize = 14, wordWrap = true };
            fs.normal.textColor = new Color(c.r, c.g, c.b, a);
            GUI.color = Color.white;
            GUI.Label(new Rect(x, r.yMax - 42f, w, 30f), cd.foot, fs);
        }

        void DrawRoster(float VW, float VH)
        {
            float t = Time.time - rosterStart;
            if (rosterIndex >= Bugs.Length) { DrawClassified(VW, VH, t); return; }
            var b = Bugs[rosterIndex];
            var c = BugAI.ColorFor(b.type);
            float e = Ease(t / 0.35f);
            float x = VW * 0.5f + (1f - e) * 120f, y = VH * 0.17f;
            float a = e;

            // huge faint index behind the Bug (left)
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(60f, VH * 0.42f, 600f, 320f), (rosterIndex + 1).ToString("00"), bBigNum);

            GUI.Label(new Rect(x, y, 600f, 20f), Sp("KNOW YOUR ENEMY"), bSmall);
            GUI.Label(new Rect(x, y, VW * 0.42f, 20f), $"{rosterIndex + 1:00} / {(hubActive ? Bugs.Length : Bugs.Length + 3):00}", bSmallR);
            Box(new Rect(x, y + 26f, VW * 0.42f, 1f), new Color(1f, 1f, 1f, 0.2f * a));

            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(x - 4f, y + 36f, 900f, 90f), Sp(b.name), bBugName);
            Box(new Rect(x, y + 128f, 70f * e, 4f), c);

            // class chip + first seen
            var chip = new Rect(x, y + 146f, bChip.CalcSize(new GUIContent(b.cls)).x + 22f, 22f);
            Box(chip, new Color(c.r, c.g, c.b, 0.9f * a));
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(chip, b.cls, bChip);
            GUI.Label(new Rect(chip.xMax + 14f, chip.y, 400f, 22f), "FIRST SEEN  ·  " + b.first, bSmall);

            GUI.Label(new Rect(x, y + 182f, VW * 0.4f, 60f), b.desc, bBugText);

            float sy = y + 252f;
            DrawStatBar(x, sy, "SPEED", b.speed, t, c);
            DrawStatBar(x, sy + 26f, "AGGRESSION", b.aggression, t, c);
            DrawStatBar(x, sy + 52f, "DETECTION", b.detection, t, c);

            float py = sy + 96f;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(x, py, 300f, 18f), Sp("POWERS"), bSmall);
            DrawPower(x, py + 24f, b.p1, b.p1d, c, a);
            DrawPower(x, py + 66f, b.p2, b.p2d, c, a);

            // weakness
            float wy = py + 118f;
            Box(new Rect(x, wy, VW * 0.42f, 1f), new Color(1f, 1f, 1f, 0.15f * a));
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(new Rect(x, wy + 12f, 26f, 26f), Minimap.FruitIcon(PowerUpType.Devour));
            GUI.Label(new Rect(x + 36f, wy + 10f, 600f, 18f), Sp("WEAKNESS"), bSmall);
            GUI.Label(new Rect(x + 36f, wy + 28f, 700f, 22f), "APPLE (Devour Mode) eats it  ·  ENERGY BLAST stuns it", bPowName);

            // auto-advance bar (not in the interactive hub) + tip
            if (!hubActive)
            {
                Box(new Rect(x, VH * 0.86f, VW * 0.42f, 2f), new Color(1f, 1f, 1f, 0.12f));
                Box(new Rect(x, VH * 0.86f, VW * 0.42f * Mathf.Clamp01(t / 4.4f), 2f), new Color(c.r, c.g, c.b, 0.9f));
            }
            GUI.color = new Color(1f, 1f, 1f, 0.7f * a);
            GUI.Label(new Rect(x, VH * 0.86f + 8f, 600f, 20f), "TIP  ·  every Bug is slower than you", bSmall);
            GUI.color = Color.white;
        }

        void DrawPower(float x, float y, string name, string desc, Color c, float a)
        {
            Box(new Rect(x, y + 5f, 8f, 8f), new Color(c.r, c.g, c.b, a));
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(x + 20f, y - 2f, 400f, 22f), name, bPowName);
            GUI.Label(new Rect(x + 20f, y + 18f, 600f, 20f), desc, bSmall);
            GUI.color = Color.white;
        }

        void DrawClassified(float VW, float VH, float t)
        {
            float a = Ease(t / 0.3f);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(0, VH * 0.17f, VW, 20f), Sp("MORE BUGS DETECTED"), bSmallC);
            GUI.Label(new Rect(0, VH * 0.2f, VW, 40f), "They show themselves in other districts.", new GUIStyle(bBugText) { alignment = TextAnchor.MiddleCenter });
            float cw = 280f, ch = 380f, gap = 30f, x0 = VW / 2f - (cw * 3f + gap * 2f) / 2f, y = VH * 0.3f;
            string[] where = { "DISTRICT 03", "DISTRICT 04", "DISTRICT 05  ·  BOSS" };
            for (int i = 0; i < 3; i++)
            {
                float e = Ease((t - i * 0.1f) / 0.35f);
                var r = new Rect(x0 + i * (cw + gap), y + (1f - e) * 50f, cw, ch);
                Box(r, new Color(0.03f, 0.03f, 0.04f, 0.92f * e));
                GUI.color = new Color(0.35f, 0.35f, 0.38f, e);
                GUI.DrawTextureWithTexCoords(new Rect(r.x + 10f, r.y + 10f, r.width - 20f, r.height * 0.62f), noiseTex,
                    new Rect(Random.value, Random.value, 0.6f, 0.8f));
                GUI.color = new Color(1f, 1f, 1f, e);
                GUI.Label(new Rect(r.x, r.y + r.height * 0.27f, r.width, 50f), "?", new GUIStyle(bHeaderBig) { alignment = TextAnchor.MiddleCenter, fontSize = 80 });
                var stamp = new Rect(r.x + 30f, r.y + r.height * 0.5f, r.width - 60f, 34f);
                Box(stamp, new Color(0f, 0f, 0f, 0.6f * e));
                GUI.color = new Color(1f, 1f, 1f, e);
                GUI.Label(stamp, Sp("CLASSIFIED"), bClassified);
                GUI.Label(new Rect(r.x + 16f, r.yMax - 92f, r.width - 32f, 30f), "? ? ? ? ?", bCardName);
                GUI.Label(new Rect(r.x + 16f, r.yMax - 58f, r.width - 32f, 20f), "SIGNAL DETECTED  ·  " + where[i], bSmall);
                Box(new Rect(r.x, r.yMax - 3f, r.width, 3f), new Color(Visuals.CorruptedRed.r, Visuals.CorruptedRed.g, Visuals.CorruptedRed.b, 0.7f * e));
            }
            GUI.color = Color.white;
        }

        /// <summary>District selection = the City Map (IntroSequence.CityMap.cs). The old card row is kept in DrawCard.</summary>
        void DrawDistricts(float VW, float VH) => DrawCityMap(VW, VH);

        void DrawCard(int i, Rect r, bool sel, float a)
        {
            if (a <= 0.01f) return;
            int st = DistrictState(i);
            var y = Visuals.NeonYellow;
            Box(r, new Color(0.02f, 0.022f, 0.03f, 0.9f * a));
            var img = new Rect(r.x + 8f, r.y + 8f, r.width - 16f, r.height * 0.56f);

            Texture2D tex = i < 2 && cardImages != null ? cardImages[i] : null;
            if (st == 2 || tex == null)
            {
                GUI.color = new Color(0.32f, 0.33f, 0.36f, a);
                GUI.DrawTextureWithTexCoords(img, noiseTex, new Rect(Random.value, Random.value, 0.5f, 0.6f));
            }
            else
            {
                float imgAspect = img.width / img.height, texAspect = tex.width / (float)tex.height;
                float zoom = sel ? 0.78f : 0.85f;
                float uvH = zoom, uvW = Mathf.Min(1f, uvH * imgAspect / texAspect);
                float pan = 0.5f + 0.5f * Mathf.Sin(Time.time * 0.12f + i * 1.7f);
                var uv = new Rect((1f - uvW) * pan, (1f - uvH) * 0.5f, uvW, uvH);
                GUI.color = st == 1 ? new Color(0.32f, 0.32f, 0.35f, a) : new Color(1f, 1f, 1f, a);
                GUI.DrawTextureWithTexCoords(img, tex, uv);
            }
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(new Rect(img.x, img.y + img.height * 0.45f, img.width, img.height * 0.55f), gradTex);

            // number + status chip on the image
            bCardNum.normal.textColor = st == 0 ? y : new Color(0.75f, 0.78f, 0.83f);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(img.x + 12f, img.y + 8f, 100f, 40f), (i + 1).ToString("00"), bCardNum);
            string chipText = st == 0 ? "AVAILABLE" : st == 1 ? "LOCKED" : st == 3 ? "RESTORED" : "SIGNAL LOST";
            Color chipCol = st == 0 ? y : st == 1 ? new Color(0.7f, 0.72f, 0.76f) : st == 3 ? Visuals.Hex("#5CFF8A") : Visuals.CorruptedRed;
            var chip = new Rect(img.xMax - bChip.CalcSize(new GUIContent(chipText)).x - 30f, img.y + 14f, bChip.CalcSize(new GUIContent(chipText)).x + 18f, 20f);
            Box(chip, new Color(chipCol.r, chipCol.g, chipCol.b, 0.92f * a));
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(chip, chipText, bChip);
            if (st == 2)
                GUI.Label(new Rect(img.x, img.center.y - 14f, img.width, 28f), Sp("NO SIGNAL"), new GUIStyle(bSmallC) { fontSize = 16 });

            // text block
            float tx = r.x + 16f, ty = img.yMax + 14f, tw = r.width - 32f;
            string name = st == 2 ? "— — — — —" : DistrictNames[i];
            GUI.Label(new Rect(tx, ty, tw, 28f), name, bCardName);
            if (st != 2)
            {
                GUI.Label(new Rect(tx, ty + 30f, tw, 36f), DistrictDesc[i], bCardText);
                Box(new Rect(tx, ty + 72f, tw, 1f), new Color(1f, 1f, 1f, 0.12f * a));
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(tx, ty + 80f, tw, 16f), Sp("THREATS"), new GUIStyle(bSmall) { fontSize = 10 });
                GUI.Label(new Rect(tx, ty + 96f, tw, 18f), DistrictThreats[i], new GUIStyle(bCardText) { fontSize = 12, wordWrap = false });
                if (st == 0)
                    GUI.Label(new Rect(tx, ty + 116f, tw, 18f), "<color=#FF3158>●</color>  GENERATOR OFFLINE", new GUIStyle(bSmall) { fontSize = 11 });
                else if (st == 3)
                    GUI.Label(new Rect(tx, ty + 116f, tw, 18f), "<color=#5CFF8A>●</color>  GENERATOR ONLINE", new GUIStyle(bSmall) { fontSize = 11 });
            }
            else
                GUI.Label(new Rect(tx, ty + 30f, tw, 36f), "District data corrupted.", bCardText);

            // frame
            if (sel)
            {
                var c = st == 0 ? y : new Color(0.85f, 0.87f, 0.9f);
                Box(new Rect(r.x, r.y, r.width, 2f), new Color(c.r, c.g, c.b, a));
                Box(new Rect(r.x, r.yMax - 4f, r.width, 4f), new Color(c.r, c.g, c.b, a));
                Box(new Rect(r.x, r.y, 2f, r.height), new Color(c.r, c.g, c.b, a));
                Box(new Rect(r.xMax - 2f, r.y, 2f, r.height), new Color(c.r, c.g, c.b, a));
            }
            else
            {
                Box(new Rect(r.x, r.y, r.width, 1f), new Color(1f, 1f, 1f, 0.12f * a));
                Box(new Rect(r.x, r.yMax - 1f, r.width, 1f), new Color(1f, 1f, 1f, 0.12f * a));
            }
            GUI.color = Color.white;
        }
    }
}
