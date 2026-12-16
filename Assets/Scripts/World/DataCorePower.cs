using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// Level 4 DATA CORE, the final level. v2 (11 Dec, user: "each room a way bigger map with its own 3 lives; inside a
    /// room you can't see the other rooms or the corridors, the minimap shows only that room"):
    ///  - REACTOR HALL (the hub map): catwalks over the pit, the reactor in the middle, 4 ring portals. The portal of the
    ///    next sector is open (blue), finished sectors are green (RESTORED), the others red with laser bars.
    ///    Walking into the open portal = the sector's own map is loaded (DataCoreSession.Room).
    ///  - SECTOR ROOM: PC Man arrives at the room's portal ('G', behind the start). Collect the room's cores, the portal
    ///    turns blue, walk back into it = back to the hall, the next portal opens.
    ///  - all 4 sectors done: the reactor turns cyan; the Generator on its ring starts it -> DataCoreOutro.
    /// Portal ride: PC Man is pulled into the ring, a blue flash with the sector name, the map is reloaded, and on the
    /// other side he comes out of the portal (Busy stops play meanwhile).
    /// The rooms, portals and reactor are built by RealisticCity.DataCore and registered here.
    /// </summary>
    public class DataCorePower : MonoBehaviour
    {
        static readonly Color LockedRed = Visuals.Hex("#FF2A3A");
        static readonly Color OpenBlue = Visuals.Hex("#3AB8FF");
        static readonly Color DoneGreen = Visuals.Hex("#3DFF9A");

        /// <summary>True during a portal ride (play stops: GameManager.IsPlaying).</summary>
        public static bool Busy { get; private set; }

        class Portal
        {
            public GameObject lasers, swirl;
            public Material ring, swirlMat;
            public Light light;
            public TextMesh line1, line2;
            public Vector3 center;
            public Vector2Int cell;
        }

        static readonly Dictionary<int, Portal> portals = new Dictionary<int, Portal>();   // hall: room index -> portal; room: -1 -> its exit
        static Material coreMat, haloMat, cageGlow, reactorStrip, beamMat;
        static Transform beam;
        static Transform[] cage;
        static Light reactorLight;
        static Color stripBase;
        static readonly List<TextMesh> hallSigns = new List<TextMesh>();

        public static Vector3 ReactorCenter { get; private set; }
        /// <summary>0 -> 1: the reactor starting up (set by DataCoreOutro).</summary>
        public static float Ignition;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Clear(); Busy = false; }

        public static void Clear()
        {
            portals.Clear();
            hallSigns.Clear();
            coreMat = haloMat = cageGlow = reactorStrip = beamMat = null;
            beam = null; cage = null; reactorLight = null;
            Ignition = 0f;
        }

        /// <summary>Registers a portal: room 0-3 in the hall, -1 = the exit portal of a sector room.</summary>
        public static void AddPortal(int room, Vector2Int cell, Vector3 center, GameObject lasers, GameObject swirl, Material ring, Material swirlMat,
                                     Light light, TextMesh line1, TextMesh line2)
        {
            portals[room] = new Portal { cell = cell, center = center, lasers = lasers, swirl = swirl, ring = ring, swirlMat = swirlMat, light = light, line1 = line1, line2 = line2 };
        }

        public static void AddHallSign(TextMesh t) { if (t != null) hallSigns.Add(t); }

        public static void SetReactor(Vector3 center, Material core, Material halo, Material ringGlow, Material strip, Material beamMaterial,
                                      Transform beamTransform, Transform[] rings, Light light)
        {
            ReactorCenter = center;
            coreMat = core; haloMat = halo; cageGlow = ringGlow; reactorStrip = strip; beamMat = beamMaterial;
            beam = beamTransform; cage = rings; reactorLight = light;
            stripBase = strip.GetColor("_EmissionColor");
        }

        // ------------------------------------------------------------------ play

        LevelBuilder level;
        bool started, outro, readyShown, exitOpen, leaving;
        int coresLeft = -1;
        float readyAt = -1f, openedAt = -1f;
        ByteCompanion byteBot;
        // portal ride overlay
        float flash; string flashTitle, flashSub;
        GUIStyle sTitle, sSub;

        bool Hall => level != null && level.DcHall;
        int Room => level != null ? level.DcRoom : -1;

        void Awake()
        {
            Busy = DataCoreSession.Transit;   // arriving through a portal: play waits for the arrival
            if (Busy) flash = 1f;
        }

        void Start()
        {
            level = LevelBuilder.Instance;
            if (DataCoreSession.Transit) StartCoroutine(Arrive());
            if (Hall)
            {
                // finished sectors green, the next one waiting to open, the rest locked
                int next = DataCoreSession.NextRoom;
                foreach (var pair in portals)
                    SetPortal(pair.Value, DataCoreSession.Done[pair.Key] ? 2 : 0, 1f, pair.Key);
                if (next < 0) readyAt = Time.time - 5f;
            }
            else if (portals.TryGetValue(-1, out var exit)) SetPortal(exit, 0, 1f, Room);
        }

        void Say(string text, float seconds)
        {
            if (byteBot == null) byteBot = FindFirstObjectByType<ByteCompanion>();
            if (byteBot != null) byteBot.Say(text, seconds);
        }

        static void Message(string text, float seconds)
        {
            if (GameHUD.Instance != null) GameHUD.Instance.ShowMessage(text, seconds);
        }

        static string Sector(int r) => $"SECTOR {r + 1:00}";

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || level == null) return;
            float t = Time.time;
            var player = PlayerMovement.Instance;

            if (!started && gm.IsPlaying)
            {
                started = true;
                if (Hall)
                {
                    int next = DataCoreSession.NextRoom;
                    if (next >= 0)
                    {
                        level.OpenRoom(next);
                        openedAt = t;
                        int n = DataCoreSession.RoomCores[next];
                        if (DataCoreSession.ArriveFrom < 0)
                        {
                            Message($"REACTOR HALL  -  {Sector(next)} PORTAL OPEN", 3.5f);
                            Say($"The {DataCoreSession.CoresTotal} Nexus Cores are spread over four lab sectors. The portal to {Sector(next)}, the {level.DcRoomName(next)}, is open - go in!", 7f);
                        }
                        else
                        {
                            Message($"{Sector(DataCoreSession.ArriveFrom)} RESTORED  -  {Sector(next)} PORTAL OPEN", 3.5f);
                            Say(LeakLine(DataCoreSession.ArriveFrom) + $" Next: {Sector(next)}, the {level.DcRoomName(next)} - {n} cores in there.", 8f);
                        }
                    }
                    else
                    {
                        Message("LEAK SEALED  -  START THE REACTOR IN THE MIDDLE", 4.5f);
                        Say("Now we know! A cracked containment vat leaked into the reactor's coolant lines - THAT is why the whole city went dark. The leak is sealed. Start the reactor!", 10f);
                    }
                }
                else
                {
                    coresLeft = gm.CoresRequired - gm.CoresCollected;
                    Message($"{Sector(Room)}  ·  {level.DcRoomName(Room)}  ·  {gm.CoresRequired} CORES", 3.5f);
                    Say(RoomLine(Room, gm.CoresRequired), 7f);
                }
            }

            if (Hall)
            {
                int next = DataCoreSession.NextRoom;
                if (next >= 0 && portals.TryGetValue(next, out var p) && openedAt >= 0f)
                    SetPortal(p, 1, Mathf.Clamp01((t - openedAt) / 1f), next);
                // walking into the open portal
                if (next >= 0 && !leaving && gm.IsPlaying && player != null && portals.TryGetValue(next, out var op) && player.LastReachedCell == op.cell)
                    StartCoroutine(Depart(next, op));
                if (gm.AllCoresCollected && !readyShown) { readyShown = true; if (readyAt < 0f) readyAt = t; }
                if (gm.LevelComplete && !outro && string.IsNullOrEmpty(level.nextScenePath))
                {
                    outro = true;
                    DataCoreOutro.Begin();
                }
                AnimateReactor(t);
            }
            else if (Room >= 0)
            {
                int left = gm.CoresRequired - gm.CoresCollected;
                if (coresLeft >= 0 && left < coresLeft && left > 0) Message($"{Sector(Room)}  ·  {gm.CoresCollected} / {gm.CoresRequired} CORES", 2f);
                if (coresLeft > 0 && left == 0)
                {
                    exitOpen = true;
                    openedAt = t;
                    Message($"{Sector(Room)} RESTORED  -  RETURN TO THE PORTAL", 4f);
                    Say("That's every core in this sector! Get back to the portal - it takes us to the reactor hall.", 6f);
                }
                coresLeft = left;
                if (portals.TryGetValue(-1, out var exit))
                {
                    if (exitOpen) SetPortal(exit, 1, Mathf.Clamp01((t - openedAt) / 1f), Room);
                    if (!leaving && gm.IsPlaying && player != null && player.LastReachedCell == exit.cell)
                    {
                        if (exitOpen) StartCoroutine(Return(exit));
                        else if (!warnedAt.HasValue || t - warnedAt.Value > 2.5f) { warnedAt = t; Message($"COLLECT ALL {gm.CoresRequired} CORES OF {Sector(Room)} FIRST", 2.5f); }
                    }
                }
            }
        }

        float? warnedAt;

        static string RoomLine(int r, int n)
        {
            switch (r)
            {
                case 0: return $"The Greenhouse. Everything is overgrown - the {n} Nexus Cores are hidden between the hedges. Watch the Hunter!";
                case 1: return $"The Bio-Vat Lab. Don't touch the green stuff! {n} cores, and a Sentinel guarding one of them.";
                case 2: return $"The Filter Station. Keep away from the sludge pools! {n} cores here, and the Bugs are getting nervous.";
                default: return $"Containment - the last sector. Whatever leaked out started here. {n} cores, heavily guarded. Let's finish this!";
            }
        }

        /// <summary>15 Dec Bio-Lab story: what BYTE has worked out after each sector (the leak is found step by step).</summary>
        static string LeakLine(int done)
        {
            switch (done)
            {
                case 0: return "Those plants weren't planted, PC Man - they grew out of some green sludge.";
                case 1: return "The bio-vats are cracked... the sludge leaked out of them.";
                default: return "The filters are clogged with that sludge - and it's flowing towards the reactor!";
            }
        }

        /// <summary>state 0 locked (red, lasers), 1 open (blue swirl), 2 done (green, closed). k = 0..1 fade into the state.</summary>
        void SetPortal(Portal p, int state, float k, int room)
        {
            var target = state == 1 ? OpenBlue : state == 2 ? DoneGreen : LockedRed;
            var from = state == 1 ? LockedRed : target;
            var col = Color.Lerp(from, target, k);
            if (p.ring != null) { p.ring.SetColor("_Color", col); p.ring.SetFloat("_Intensity", state == 1 ? 3f : 2.4f); }
            if (p.light != null) { p.light.color = col; p.light.intensity = state == 1 ? 3f : 2f; }
            bool lasers = state == 0 || (state == 1 && k < 0.6f && Mathf.Repeat(k * 12f, 1f) > 0.45f);
            if (p.lasers != null && p.lasers.activeSelf != lasers) p.lasers.SetActive(lasers);
            bool swirl = state == 1 && k > 0.3f;
            if (p.swirl != null)
            {
                if (p.swirl.activeSelf != swirl) p.swirl.SetActive(swirl);
                if (swirl) p.swirl.transform.Rotate(Vector3.forward, 90f * Time.deltaTime, Space.Self);
            }
            if (p.swirlMat != null) p.swirlMat.SetFloat("_Intensity", 1.6f + 0.4f * Mathf.Sin(Time.time * 3f));
            string n = level != null ? level.DcRoomName(room) : "";
            if (p.line1 != null) { p.line1.color = col; }
            if (p.line2 != null)
            {
                p.line2.color = col;
                p.line2.text = Hall
                    ? (state == 2 ? "RESTORED" : state == 1 ? "PORTAL OPEN" : "SYSTEM LOCKDOWN")
                    : (state == 1 ? "RETURN TO THE REACTOR HALL" : "COLLECT THE CORES");
            }
        }

        // ------------------------------------------------------------------ portal rides

        IEnumerator Depart(int room, Portal p)
        {
            leaving = true;
            yield return Ride(p, $"{Sector(room)}  //  {level.DcRoomName(room)}", $"{DataCoreSession.RoomCores[room]} NEXUS CORES  ·  3 LIVES");
            DataCoreSession.Room = room;
            DataCoreSession.ArriveFrom = -1;
            Reload();
        }

        IEnumerator Return(Portal p)
        {
            leaving = true;
            int room = Room;
            yield return Ride(p, "REACTOR HALL", $"{Sector(room)} RESTORED");
            DataCoreSession.Done[room] = true;
            DataCoreSession.ArriveFrom = room;
            DataCoreSession.Room = -1;
            Reload();
        }

        IEnumerator Ride(Portal p, string title, string sub)
        {
            Busy = true;
            var player = PlayerMovement.Instance;
            IntroAudio.Init();
            IntroAudio.Riser(0.45f);
            var start = player != null ? player.transform.position : p.center;
            var scale = player != null ? player.transform.localScale : Vector3.one;
            float t0 = Time.time;
            while (Time.time - t0 < 1.1f)
            {
                float k = (Time.time - t0) / 1.1f;
                if (player != null)
                {
                    player.transform.position = Vector3.Lerp(start, p.center + Vector3.up * 0.1f, Mathf.SmoothStep(0f, 1f, k));
                    player.transform.localScale = scale * Mathf.Lerp(1f, 0.05f, k * k);
                }
                flash = Mathf.Clamp01((k - 0.45f) / 0.55f);
                yield return null;
            }
            flash = 1f;
            IntroAudio.Whoosh(0.6f);
            flashTitle = title; flashSub = sub;
            yield return new WaitForSeconds(1.1f);
            var gm = GameManager.Instance;
            if (gm != null) { DataCoreSession.Score = gm.Score; DataCoreSession.Energy = gm.Energy; }
        }

        void Reload()
        {
            DataCoreSession.Transit = true;
            IntroSequence.SkipNextLevelCard = true;
            GameManager.LoadScene(gameObject.scene.path);
        }

        IEnumerator Arrive()
        {
            DataCoreSession.Transit = false;
            flash = 1f;
            flashTitle = Hall ? "REACTOR HALL" : $"{Sector(Room)}  //  {level.DcRoomName(Room)}";
            flashSub = Hall ? "" : $"{DataCoreSession.RoomCores[Room]} NEXUS CORES  ·  3 LIVES";
            yield return null;
            var player = PlayerMovement.Instance;
            var scale = player != null ? player.transform.localScale : Vector3.one;
            if (player != null) player.transform.localScale = scale * 0.05f;
            IntroAudio.Init();
            IntroAudio.Impact(0.5f);
            float t0 = Time.time;
            while (Time.time - t0 < 1.2f)
            {
                float k = (Time.time - t0) / 1.2f;
                flash = 1f - k;
                if (player != null) player.transform.localScale = scale * Mathf.Lerp(0.05f, 1f, Mathf.SmoothStep(0f, 1f, k));
                yield return null;
            }
            if (player != null) player.transform.localScale = scale;
            flash = 0f;
            yield return new WaitForSeconds(0.6f);
            flashTitle = null;
            Busy = false;
        }

        void OnGUI()
        {
            if (flash <= 0.001f && flashTitle == null) return;
            float W = Screen.width, H = Screen.height;
            GUI.depth = -5;
            var old = GUI.color;
            GUI.color = new Color(0.55f, 0.85f, 1f, flash);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            GUI.color = new Color(0.02f, 0.06f, 0.12f, flash * 0.9f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            GUI.color = old;
            if (flashTitle == null) return;
            if (sTitle == null)
            {
                float s = H / 1080f;
                sTitle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(64 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                sSub = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(24 * s), alignment = TextAnchor.MiddleCenter };
                if (GameHUD.HudFont != null) { sTitle.font = GameHUD.HudFont; sSub.font = GameHUD.HudFont; }
            }
            float a = Mathf.Clamp01(flash * 1.5f + (flashTitle != null && flash < 0.05f ? 1f : 0f));
            sTitle.normal.textColor = new Color(1f, 1f, 1f, a);
            sSub.normal.textColor = new Color(0.6f, 0.9f, 1f, a);
            GUI.Label(new Rect(0, H * 0.4f, W, H * 0.1f), flashTitle, sTitle);
            if (!string.IsNullOrEmpty(flashSub)) GUI.Label(new Rect(0, H * 0.5f, W, H * 0.05f), flashSub, sSub);
        }

        // ------------------------------------------------------------------ the reactor

        bool signsOnline;

        void AnimateReactor(float t)
        {
            if (Ignition > 0.9f && !signsOnline)
            {
                signsOnline = true;
                foreach (var s in hallSigns)
                {
                    if (s == null) continue;
                    if (s.text.Contains("LOCKDOWN") || s.text.Contains("BREACH")) s.text = "ALL SYSTEMS ONLINE";
                    s.color = OpenBlue;
                }
            }
            if (coreMat == null) return;
            float ready = readyAt >= 0f ? Mathf.Clamp01((t - readyAt) / 1.2f) : 0f;
            float ign = Mathf.Clamp01(Ignition);
            var idle = Visuals.Hex("#7DFF3A");   // 15 Dec: the reactor is poisoned by the bio-lab leak (sick green)
            var cyan = Visuals.Hex("#5FE6FF");
            var white = Visuals.Hex("#DFFBFF");
            var col = Color.Lerp(Color.Lerp(idle, cyan, ready), white, ign * 0.6f);
            float pulse = ready > 0f ? 0.8f * Mathf.Sin(t * 4f) : 0.4f * Mathf.Sin(t * 1.6f);
            float inten = Mathf.Lerp(1.2f, 2.6f, ready) + pulse + ign * 7f;
            coreMat.SetColor("_Color", col);
            coreMat.SetFloat("_Intensity", Mathf.Max(0.3f, inten));
            haloMat.SetColor("_Color", col);
            haloMat.SetFloat("_Intensity", Mathf.Max(0.2f, inten * 0.7f));
            cageGlow.SetColor("_Color", col);
            cageGlow.SetFloat("_Intensity", 1.6f + ready + ign * 4f);
            reactorStrip.SetColor("_EmissionColor", Color.Lerp(stripBase, cyan * 2.6f, Mathf.Max(ready, ign)));
            if (cage != null)
            {
                float speed = Mathf.Lerp(8f, 45f, ready) + ign * ign * 500f;
                for (int i = 0; i < cage.Length; i++)
                    if (cage[i] != null) cage[i].Rotate(Vector3.up, speed * (i % 2 == 0 ? 1f : -1.3f) * Time.deltaTime, Space.Self);
            }
            if (reactorLight != null)
            {
                reactorLight.color = col;
                reactorLight.intensity = Mathf.Lerp(1.6f, 3f, ready) + ign * 9f;
                reactorLight.range = Mathf.Lerp(7f, 9f, ready) + ign * 16f;
            }
            if (beamMat != null)
            {
                float b = Mathf.Clamp01((ign - 0.55f) / 0.3f);
                beamMat.SetColor("_Color", col);
                beamMat.SetFloat("_Intensity", b * (4f + Mathf.Sin(t * 30f) * 0.4f));
                if (beam != null) beam.localScale = new Vector3(0.3f + b * 0.9f, 20f, 0.3f + b * 0.9f);
            }
        }
    }
}
