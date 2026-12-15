using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Nexus
{
    /// <summary>
    /// Reads a text layout and builds the maze.
    ///   #  wall           .  energy orb       C  Nexus Core
    ///   P  player start   G  generator        -  enemy door     (space) empty floor
    ///   Bugs (an orb is placed under B and the digits too):
    ///   H  Chaser spawn   B  Blocker post     1-9  Patroller route: two cells with the same digit
    ///   S  Sentinel (guards the nearest Nexus Core, Level 2+)
    ///   Power-ups: *  Devour Mode   &gt;  Speed Burst   +  Energy Shield   %  Magnet
    ///   Level 3 (Underground Transit), all walkable with an orb unless noted:
    ///   =  train track east-west   |  train track north-south   _  station platform (safe)
    ///   T  parked abandoned train (a wall)   W  wrap tunnel at the edge of the map
    ///   X  Glitch spawn (for now only an orb; the teleporting Glitch comes later)
    ///   Level 3 Amusement Park (9 Dec): K = carousel ring, F = fountain, Y = playground (walls, built as 5x5 park features)
    ///   Level 4 Data Core (9 Dec): ~ = open pit under the catwalks (wall), R = the reactor (wall, 5x5 feature),
    ///   a b c d = laser gates of server rooms 1-4 (walls until DataCorePower opens them, room by room)
    ///   (a layout without any power-up gets a default set: 4 Devour near the corners, 2 Speed, 2 Shield, 1 Magnet)
    /// Row 0 of the text is the far (top) side of the maze.
    /// </summary>
    public class LevelBuilder : MonoBehaviour
    {
        public static LevelBuilder Instance { get; private set; }

        [Header("Level")]
        public string levelName = "Neon District";
        public int levelNumber = 1;
        public LevelTheme theme = LevelTheme.NeonDistrict;
        [Tooltip("Scene loaded after this level (empty = last level in this build)")]
        public string nextScenePath = "";

        [Header("Layout")]
        public TextAsset layout;
        [Tooltip("One-city redesign: the level split into sections linked by glass transit tubes (Level 1: A, B, C). " +
                 "Empty = the single 'layout' above. All sections but the last get a tube station on 'G' instead of the Generator.")]
        public TextAsset[] sections;
        [Tooltip("Optional names for the sections (Level 2: UPPER ROAD, MIDDLE DECK, LOWER DECK). Empty = SECTION A, B, C.")]
        public string[] sectionNames;
        [Tooltip("Level 4 Data Core v2: the 4 sector rooms, each its own map entered through a portal of the reactor hall ('layout' = the hall).")]
        public TextAsset[] dataCoreRooms;
        public string[] dataCoreRoomNames = { "GREENHOUSE", "BIO-VAT LAB", "FILTER STATION", "CONTAINMENT" };
        public float cellSize = 1f;
        public float wallHeight = 1.2f;
        [Tooltip("How many rows of background buildings surround the maze")]
        public int skylineBand = 3;

        [Header("Look")]
        [Tooltip("Realistic city (RealisticCity.cs): block-sized buildings, PBR textures, street lamps, night lighting. Off = the previous neon look (CityVisuals).")]
        public bool realisticLook = false;
        [Tooltip("Level 3 Amusement Park: a little snow lying on hedges, trees, roofs and the ground (no falling snow). Paths stay clear.")]
        public bool parkSnow = false;   // 10 Dec: user removed the snow patches

        [Header("Optional prefabs (leave empty = placeholder shapes)")]
        public GameObject wallPrefab;
        public GameObject orbPrefab;
        public GameObject corePrefab;
        public GameObject generatorPrefab;
        public GameObject playerPrefab;
        [FormerlySerializedAs("hunterPrefab")] public GameObject bugPrefab;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int CoreCount { get; private set; }

        // ---- Level 4 Data Core v2: the reactor hall + 4 sector maps ----
        public bool IsDataCoreRooms => theme == LevelTheme.DataCore && dataCoreRooms != null && dataCoreRooms.Length > 0;
        /// <summary>-1 = the reactor hall (or not the Data Core), 0-3 = a sector room.</summary>
        public int DcRoom => IsDataCoreRooms ? DataCoreSession.Room : -1;
        public bool DcHall => IsDataCoreRooms && DataCoreSession.Room < 0;
        public string DcRoomName(int r) => dataCoreRoomNames != null && r >= 0 && r < dataCoreRoomNames.Length ? dataCoreRoomNames[r] : $"SECTOR {r + 1:00}";

        // ---- sections (one-city redesign) ----
        public bool IsSectioned => sections != null && sections.Length > 0;
        public int SectionIndex { get; private set; }
        public int SectionCount => IsSectioned ? sections.Length : 1;
        public bool HasNextSection => IsSectioned && SectionIndex < sections.Length - 1;
        public string SectionLetter => LevelSession.Letter(SectionIndex);
        /// <summary>Display name of section i: its name from sectionNames, or "SECTION A/B/C".</summary>
        public string SectionLabel(int i) =>
            sectionNames != null && i >= 0 && i < sectionNames.Length && !string.IsNullOrEmpty(sectionNames[i])
                ? sectionNames[i].ToUpper() : $"SECTION {LevelSession.Letter(i)}";
        /// <summary>Nexus Cores of the whole level (every section) and of the sections before this one.</summary>
        public int TotalCores { get; private set; }
        public int CoresBeforeSection { get; private set; }
        public int CoresInSection(int i) => IsSectioned && i >= 0 && i < sections.Length && sections[i] != null ? CountCores(sections[i].text) : 0;
        static int CountCores(string text) { int n = 0; foreach (char ch in text) if (ch == 'C') n++; return n; }
        public Vector2Int PlayerStart { get; private set; }
        public Vector2Int GeneratorCell { get; private set; }
        /// <summary>Every Bug of the level, Chasers first.</summary>
        public readonly List<BugSpawn> BugSpawns = new List<BugSpawn>();

        public struct BugSpawn
        {
            public BugType type;
            public Vector2Int cell;
            public Vector2Int routeEnd;   // Patroller only
        }

        /// <summary>Cells that started with a Nexus Core (use HasCore to see if it is still there).</summary>
        public readonly List<Vector2Int> CoreCells = new List<Vector2Int>();

        /// <summary>Level 3: cells with train tracks ('=' and '|'), platforms ('_'), parked trains ('T', walls) and wrap tunnels ('W').</summary>
        public readonly HashSet<Vector2Int> TrackCells = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> PlatformCells = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> ParkedTrainCells = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> WrapCells = new HashSet<Vector2Int>();
        /// <summary>Level 3 Ring Line: 'V' cells = the city in the middle of the ring (a wall, shown as the city).</summary>
        public readonly HashSet<Vector2Int> ViewCells = new HashSet<Vector2Int>();
        /// <summary>Level 3 Amusement Park: wall cells that are park features (K carousel, F fountain).</summary>
        public readonly Dictionary<Vector2Int, char> FeatureCells = new Dictionary<Vector2Int, char>();
        /// <summary>Level 4 Data Core: '~' pit cells under the catwalks (walls).</summary>
        public readonly HashSet<Vector2Int> PitCells = new HashSet<Vector2Int>();
        /// <summary>Level 4 Data Core: laser gate cells of each server room (index 0-3 = 'a'-'d').</summary>
        public readonly List<List<Vector2Int>> RoomGates = new List<List<Vector2Int>>();
        /// <summary>Level 4 Data Core: walkable cell -> its server room (cells of the hub are not in here).</summary>
        public readonly Dictionary<Vector2Int, int> RoomOf = new Dictionary<Vector2Int, int>();
        public int RoomCount => RoomGates.Count;
        /// <summary>Changes whenever a wall opens (a laser gate) - the minimap redraws.</summary>
        public int WallsVersion { get; private set; }
        /// <summary>True while the gate cells of 'room' are still closed.</summary>
        public bool RoomLocked(int room) => room >= 0 && room < RoomGates.Count && RoomGates[room].Count > 0 && walls[RoomGates[room][0].x, RoomGates[room][0].y];
        /// <summary>Data Core hall: a portal of a sector that is already done (green on the minimap).</summary>
        public bool IsDonePortal(Vector2Int c)
        {
            if (!DcHall) return false;
            for (int r = 0; r < RoomGates.Count && r < DataCoreSession.Rooms; r++)
                if (DataCoreSession.Done[r] && RoomGates[r].Contains(c)) return true;
            return false;
        }

        /// <summary>True for a gate cell that is still closed.</summary>
        public bool IsClosedGate(Vector2Int c)
        {
            if (!InBounds(c) || !walls[c.x, c.y]) return false;
            foreach (var g in RoomGates) if (g.Contains(c)) return true;
            return false;
        }

        /// <summary>Level 4: opens the laser gate of a server room (the cells become walkable for everyone).</summary>
        public void OpenRoom(int room)
        {
            if (room < 0 || room >= RoomGates.Count) return;
            foreach (var c in RoomGates[room]) walls[c.x, c.y] = false;
            WallsVersion++;
        }

        /// <summary>Track cell -> true when the track runs north-south ('|'), false for east-west ('=').</summary>
        public readonly Dictionary<Vector2Int, bool> TrackVertical = new Dictionary<Vector2Int, bool>();

        bool[,] walls;
        readonly Dictionary<Vector2Int, Collectible> collectibles = new Dictionary<Vector2Int, Collectible>();
        readonly Dictionary<Vector2Int, PowerUp> powerUps = new Dictionary<Vector2Int, PowerUp>();
        /// <summary>Power-ups still lying in the level (minimap).</summary>
        public IReadOnlyDictionary<Vector2Int, PowerUp> PowerUps => powerUps;

        void Awake()
        {
            Instance = this;
            LevelSession.EnterScene(gameObject.scene.path);
            var source = layout;
            if (IsDataCoreRooms)
            {
                DataCoreSession.Enter(gameObject.scene.path);
                for (int i = 0; i < dataCoreRooms.Length && i < DataCoreSession.Rooms; i++)
                    DataCoreSession.RoomCores[i] = dataCoreRooms[i] != null ? CountCores(dataCoreRooms[i].text) : 0;
                if (DataCoreSession.Room >= 0 && DataCoreSession.Room < dataCoreRooms.Length) source = dataCoreRooms[DataCoreSession.Room];
            }
            if (IsSectioned)
            {
                SectionIndex = Mathf.Clamp(LevelSession.Section, 0, sections.Length - 1);
                source = sections[SectionIndex];
                for (int i = 0; i < sections.Length; i++)
                {
                    int n = CoresInSection(i);
                    TotalCores += n;
                    if (i < SectionIndex) CoresBeforeSection += n;
                }
            }
            if (source == null)
            {
                Debug.LogError("LevelBuilder: no layout TextAsset assigned.");
                return;
            }
            RealisticCity.Active = realisticLook;
            // Realistic look: one warm accent (Pac-Man yellow) instead of the neon cyan, so the UI matches the city
            GameHUD.Accent = realisticLook ? Visuals.Hex("#FFC93C") : CityVisuals.AccentFor(theme);
            // Skyline floors: the lower the floor, the deeper among the same towers (RealisticCity / CityVisuals)
            // (Level 2 is played bottom-up: lower deck first, the upper road last)
            RealisticCity.FloorDepth = IsSectioned && theme == LevelTheme.SkylineZone ? SectionCount - 1 - SectionIndex : 0;
            Build(source.text);
            if (IsSectioned && SectionIndex > 0) TubeTransit.StartArrival();
            // Level 2+: title card with BYTE's story lines (Level 1 has the full intro cinematic); later sections arrive by tube
            bool dcCard = !IsDataCoreRooms || (DcHall && !DataCoreSession.CardShown);
            if (levelNumber > 1 && SectionIndex == 0 && dcCard) { IntroSequence.StartLevelCard(this); if (IsDataCoreRooms) DataCoreSession.CardShown = true; }
            else IntroSequence.SkipNextLevelCard = false;
        }

        // ---------- Grid helpers (used by player, enemies, minimap) ----------

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;

        public bool IsWalkable(Vector2Int c) => InBounds(c) && !walls[c.x, c.y];

        public Vector3 CellToWorld(Vector2Int c, float y = 0f) =>
            new Vector3(c.x * cellSize, y, (Height - 1 - c.y) * cellSize);

        public Vector2Int WorldToCell(Vector3 p) =>
            new Vector2Int(Mathf.RoundToInt(p.x / cellSize), Height - 1 - Mathf.RoundToInt(p.z / cellSize));

        /// <summary>True while the Nexus Core on this cell has not been collected yet.</summary>
        public bool HasCore(Vector2Int c) =>
            collectibles.TryGetValue(c, out var item) && item != null && item.kind == Collectible.Kind.NexusCore;

        /// <summary>Called by the player every time it reaches the center of a cell.</summary>
        public void OnPlayerEnteredCell(Vector2Int cell)
        {
            if (collectibles.TryGetValue(cell, out var item))
            {
                collectibles.Remove(cell);
                item.Collect();
            }
            if (powerUps.TryGetValue(cell, out var power))
            {
                powerUps.Remove(cell);
                if (power != null) power.Collect();
            }
        }

        /// <summary>Magnet: every Energy Orb within 'radius' steps of 'center' flies to 'target' and is collected.</summary>
        public void PullOrbs(Vector2Int center, int radius, Transform target)
        {
            foreach (var c in GridPath.CellsWithin(this, center, radius))
            {
                if (!collectibles.TryGetValue(c, out var item) || item == null || item.kind != Collectible.Kind.Orb) continue;
                collectibles.Remove(c);
                item.FlyTo(target);
            }
        }

        // ---------- Building ----------

        void Build(string text)
        {
            var rows = new List<string>();
            foreach (var line in text.Replace("\r", "").Split('\n'))
                if (line.Length > 0) rows.Add(line);

            Height = rows.Count;
            Width = 0;
            foreach (var r in rows) Width = Mathf.Max(Width, r.Length);
            walls = new bool[Width, Height];

            var wallsRoot = new GameObject("Walls").transform;
            var itemsRoot = new GameObject("Collectibles").transform;
            wallsRoot.SetParent(transform, false);
            CityVisuals.BeginCity(transform, theme);
            itemsRoot.SetParent(transform, false);

            // Pass 1: read the grid (walls must be known before buildings look at their neighbours)
            var walkableItems = new List<(Vector2Int cell, char ch)>();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    char ch = x < rows[y].Length ? rows[y][x] : '#';
                    var cell = new Vector2Int(x, y);
                    if (ch == '#') walls[x, y] = true;
                    else if (ch == 'T') { walls[x, y] = true; ParkedTrainCells.Add(cell); }
                    else if (ch == 'V') { walls[x, y] = true; ViewCells.Add(cell); }
                    else if (ch == 'K' || ch == 'F' || ch == 'Y' || ch == 'R') { walls[x, y] = true; FeatureCells[cell] = ch; }
                    else if (ch == '~') { walls[x, y] = true; PitCells.Add(cell); }
                    else if (ch >= 'a' && ch <= 'd')
                    {
                        walls[x, y] = true;   // laser gate: closed until its room opens
                        int r = ch - 'a';
                        while (RoomGates.Count <= r) RoomGates.Add(new List<Vector2Int>());
                        RoomGates[r].Add(cell);
                    }
                    else walkableItems.Add((cell, ch));
                    // Level 3 sets must be known before the walls are built (they decorate the faces next to them)
                    if (ch == '=' || ch == '|') { TrackCells.Add(cell); TrackVertical[cell] = ch == '|'; }
                    else if (ch == '_') PlatformCells.Add(cell);
                    else if (ch == 'W') WrapCells.Add(cell);
                    if (ch == 'G') GeneratorCell = cell;   // known before the walls are built (Data Core: the room portal sits on it)
                }
            }

            if (RoomGates.Count > 0) FindRooms(walkableItems);

            // Items standing on a platform (a Core, a Bug...) still get the platform under them
            var platformFill = new List<Vector2Int>();
            foreach (var (cell, ch) in walkableItems)
            {
                if (ch == '_' || ch == '=' || ch == '|') continue;
                bool ew = rows[cell.y].Length > cell.x + 1 && cell.x > 0 && rows[cell.y][cell.x - 1] == '_' && rows[cell.y][cell.x + 1] == '_';
                bool ns = cell.y > 0 && cell.y + 1 < Height && cell.x < rows[cell.y - 1].Length && cell.x < rows[cell.y + 1].Length
                          && rows[cell.y - 1][cell.x] == '_' && rows[cell.y + 1][cell.x] == '_';
                if (ew || ns) platformFill.Add(cell);
            }
            foreach (var c in platformFill) PlatformCells.Add(c);

            // Pass 2: build
            // SSAO off underground: ~20 ms per frame on a laptop GPU, and the dark tunnels barely show it
            RealisticCity.SetSSAO(realisticLook && theme != LevelTheme.UndergroundTransit && theme != LevelTheme.AmusementPark && theme != LevelTheme.DataCore);
            if (realisticLook && wallPrefab == null)
                RealisticCity.BuildMazeBuildings(this, wallsRoot);
            else
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                        if (walls[x, y]) BuildWall(new Vector2Int(x, y), CellToWorld(new Vector2Int(x, y)), wallsRoot);

            var blockers = new List<Vector2Int>();
            var sentinels = new List<Vector2Int>();
            var routes = new SortedDictionary<char, List<Vector2Int>>();
            foreach (var (cell, ch) in walkableItems)
            {
                if (ch >= '1' && ch <= '9')
                {
                    if (!routes.TryGetValue(ch, out var route)) routes[ch] = route = new List<Vector2Int>();
                    route.Add(cell);
                    AddCollectible(cell, Collectible.Kind.Orb, itemsRoot);
                    continue;
                }
                switch (ch)
                {
                    case '.':
                        AddCollectible(cell, Collectible.Kind.Orb, itemsRoot);
                        break;
                    case '=':
                    case '|':
                        TrackCells.Add(cell);
                        TrackVertical[cell] = ch == '|';
                        AddCollectible(cell, Collectible.Kind.Orb, itemsRoot);
                        break;
                    case '_':
                        PlatformCells.Add(cell);
                        AddCollectible(cell, Collectible.Kind.Orb, itemsRoot);
                        break;
                    case 'W':
                        WrapCells.Add(cell);
                        AddCollectible(cell, Collectible.Kind.Orb, itemsRoot);
                        break;
                    case 'X':
                        // Glitch spawn: empty (with an orb) until the Glitch Bug exists - a second Hunter made the wide
                        // Level 3 too hard (Autopilot lost all lives)
                        AddCollectible(cell, Collectible.Kind.Orb, itemsRoot);
                        break;
                    case 'C':
                        AddCollectible(cell, Collectible.Kind.NexusCore, itemsRoot);
                        CoreCount++;
                        CoreCells.Add(cell);
                        break;
                    case 'P':
                        PlayerStart = cell;
                        break;
                    case 'G':
                        GeneratorCell = cell;
                        break;
                    case 'H':
                        BugSpawns.Add(new BugSpawn { type = BugType.Chaser, cell = cell });
                        break;
                    case 'B':
                        blockers.Add(cell);
                        AddCollectible(cell, Collectible.Kind.Orb, itemsRoot);
                        break;
                    case 'S':
                        sentinels.Add(cell);
                        AddCollectible(cell, Collectible.Kind.Orb, itemsRoot);
                        break;
                }
            }
            // Data Core hall: coming back from a sector, Pac-Man arrives in front of its portal
            if (DcHall && DataCoreSession.ArriveFrom >= 0 && DataCoreSession.ArriveFrom < RoomGates.Count)
                foreach (var g in RoomGates[DataCoreSession.ArriveFrom])
                    foreach (var d in GridPath.Dirs)
                        if (IsWalkable(g + d)) PlayerStart = g + d;

            foreach (var pair in routes)
            {
                if (pair.Value.Count != 2)
                {
                    Debug.LogWarning($"LevelBuilder: Patroller route '{pair.Key}' needs exactly 2 cells (has {pair.Value.Count}).");
                    continue;
                }
                BugSpawns.Add(new BugSpawn { type = BugType.Patroller, cell = pair.Value[0], routeEnd = pair.Value[1] });
            }
            foreach (var b in blockers)
                BugSpawns.Add(new BugSpawn { type = BugType.Blocker, cell = b });
            foreach (var s in sentinels)
                BugSpawns.Add(new BugSpawn { type = BugType.Sentinel, cell = s });

            // Buildings between the camera and Pac-Man / the Bugs turn semi-transparent
            wallsRoot.gameObject.AddComponent<BuildingFader>();

            var city = BuildFloor();
            // the city's Ring Line runs around every level (2 cells outside the maze), a train circling on it
            RingLine.Build(this, transform);
            // Level 3 (the Ring Line itself): real trains on the main loop track
            if (theme == LevelTheme.UndergroundTransit) RingTrain.BuildAll(this, transform);
            BuildGenerator();
            PlacePowerUps(walkableItems, itemsRoot);
            BuildPlayer();
            BuildBugs();
            // Level 4: laser gates open room by room, the reactor, the ending (DataCorePower + DataCoreOutro)
            if (theme == LevelTheme.DataCore) gameObject.AddComponent<DataCorePower>();
            // FPS: merge the skyline band, static-batch the maze buildings
            CityVisuals.Optimize(wallsRoot, city, cellSize);
        }

        /// <summary>
        /// Level 4: every server room = the cells behind its laser gate. The hub is everything reachable from the start
        /// with all gates closed; a room is what a gate leads to on its other side.
        /// </summary>
        void FindRooms(List<(Vector2Int cell, char ch)> items)
        {
            var open = new HashSet<Vector2Int>();
            foreach (var (cell, _) in items) open.Add(cell);
            var start = PlayerStart;
            foreach (var (cell, ch) in items) if (ch == 'P') start = cell;
            var hub = Flood(start, open);
            for (int r = 0; r < RoomGates.Count; r++)
                foreach (var g in RoomGates[r])
                    foreach (var d in GridPath.Dirs)
                    {
                        var n = g + d;
                        if (!open.Contains(n) || hub.Contains(n) || RoomOf.ContainsKey(n)) continue;
                        foreach (var c in Flood(n, open)) RoomOf[c] = r;
                    }
            foreach (var gates in RoomGates) foreach (var g in gates) RoomOf[g] = RoomGates.IndexOf(gates);
        }

        static HashSet<Vector2Int> Flood(Vector2Int from, HashSet<Vector2Int> open)
        {
            var seen = new HashSet<Vector2Int> { from };
            var q = new Queue<Vector2Int>();
            q.Enqueue(from);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var d in GridPath.Dirs)
                {
                    var n = c + d;
                    if (open.Contains(n) && seen.Add(n)) q.Enqueue(n);
                }
            }
            return seen;
        }

        void BuildWall(Vector2Int cell, Vector3 pos, Transform parent)
        {
            if (wallPrefab != null)
            {
                Instantiate(wallPrefab, pos, Quaternion.identity, parent);
                return;
            }
            CityVisuals.BuildBuilding(this, cell, parent, false);
        }

        Transform BuildFloor()
        {
            var city = new GameObject("City").transform;
            city.SetParent(transform, false);
            if (realisticLook)
            {
                RealisticCity.BuildStreets(this, city, skylineBand);
                RealisticCity.BuildSkyline(this, city, skylineBand);
                CityVisuals.ApplyAtmosphere();      // base volume (kept for the HUD colours); overridden below
                RealisticCity.ApplyAtmosphere();
                CityVisuals.AddReflectionProbe(this, city, skylineBand);
                return city;
            }
            CityVisuals.BuildGround(this, city, skylineBand);
            CityVisuals.BuildStreetLines(this, city);
            CityVisuals.BuildSkyline(this, city, skylineBand);
            CityVisuals.ApplyAtmosphere();
            CityVisuals.AddReflectionProbe(this, city, skylineBand);
            return city;
        }

        static Mesh orbMesh;

        /// <summary>One small icosphere (radius 0.5, like Unity's sphere) shared by every Energy Orb.</summary>
        static Mesh OrbMesh()
        {
            if (orbMesh != null) return orbMesh;
            var mb = new MeshBuilder();
            mb.Icosahedron(Vector3.zero, 0.5f, 1, false);
            orbMesh = mb.ToMesh("OrbLowPoly");
            return orbMesh;
        }

        void AddCollectible(Vector2Int cell, Collectible.Kind kind, Transform parent)
        {
            GameObject go;
            var prefab = kind == Collectible.Kind.Orb ? orbPrefab : corePrefab;
            if (prefab != null)
            {
                go = Instantiate(prefab, CellToWorld(cell), Quaternion.identity, parent);
            }
            else
            {
                go = new GameObject(kind == Collectible.Kind.Orb ? "EnergyOrb" : "NexusCore");
                go.transform.SetParent(parent, false);
                go.transform.position = CellToWorld(cell);
                if (kind == Collectible.Kind.Orb)
                {
                    // Shared material (one for all orbs), bright enough for bloom to make it glow.
                    // FPS: shared low-poly sphere (80 triangles instead of Unity's 768; ~300 orbs per level)
                    // Realistic look: smaller warm pellets (classic Pac-Man pellet tone) with less glow,
                    // so they mark the path without flooding the screen with cyan
                    var orbMat = realisticLook
                        ? Visuals.GetMaterial(Visuals.Hex("#FFE2B0"), Visuals.Hex("#FFD79A"), 1.5f)
                        : Visuals.GetMaterial(Visuals.Cyan, Visuals.Cyan, 2.8f);
                    var orb = Visuals.MeshPart("Visual", go.transform, OrbMesh(), orbMat);
                    orb.transform.localPosition = new Vector3(0, 0.45f, 0);
                    orb.transform.localScale = Vector3.one * (realisticLook ? 0.14f : 0.18f);
                }
                else
                {
                    Visuals.Shape(PrimitiveType.Cylinder, "Platform", go.transform, new Vector3(0, 0.03f, 0),
                        new Vector3(0.7f, 0.03f, 0.7f), Visuals.GetMaterial(Visuals.DarkBlue, Visuals.Cyan, 1f));
                    // Own materials per core so each one can pulse (Collectible animates them)
                    var visual = Visuals.Shape(PrimitiveType.Sphere, "Visual", go.transform, new Vector3(0, 0.6f, 0),
                        Vector3.one * 0.45f, Visuals.Lit(Visuals.NeonYellow, 0f, 0.5f, Visuals.NeonYellow, 4f));
                    // Soft yellow aura around the core (rim glow, follows the core's bob)
                    var halo = Visuals.Shape(PrimitiveType.Sphere, "Halo", visual.transform, Vector3.zero,
                        Vector3.one * 1.7f, Visuals.Glow(Visuals.NeonYellow, 1.2f, 2f));
                    halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (realisticLook)
                    {
                        // Objective marker: thin yellow beam rising from the core, fading upward (no street light looks like this)
                        var beam = Visuals.Shape(PrimitiveType.Cylinder, "Beam", go.transform, new Vector3(0, 2.2f, 0),
                            new Vector3(0.09f, 2.0f, 0.09f), Visuals.Glow(Visuals.NeonYellow, 1.1f, 0f, Visuals.GradientTexture(false), true));
                        beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    var light = new GameObject("Glow").AddComponent<Light>();
                    light.transform.SetParent(go.transform, false);
                    light.transform.localPosition = new Vector3(0, 0.8f, 0);
                    light.type = LightType.Point;
                    light.color = Visuals.NeonYellow;
                    light.range = 3f;
                    light.intensity = 2.5f;
                    light.shadows = LightShadows.None;
                }
            }
            if (!go.TryGetComponent(out Collectible c)) c = go.AddComponent<Collectible>();
            c.kind = kind;
            collectibles[cell] = c;
        }

        // ---------- Power-ups ----------

        static PowerUpType? PowerFor(char ch)
        {
            switch (ch)
            {
                case '*': return PowerUpType.Devour;
                case '>': return PowerUpType.SpeedBurst;
                case '+': return PowerUpType.Shield;
                case '%': return PowerUpType.Magnet;
                default: return null;
            }
        }

        /// <summary>
        /// Power-ups from the layout characters; if the layout has none, a default set on street crossings:
        /// Devour near the four corners (like the classic power pellets), Speed top/bottom, Shield left/right,
        /// Magnet a bit above the centre. Never on the start, the Generator, a Core, a Bug spawn or next to a Core.
        /// </summary>
        void PlacePowerUps(List<(Vector2Int cell, char ch)> items, Transform parent)
        {
            var placed = new List<(Vector2Int, PowerUpType)>();
            foreach (var (cell, ch) in items)
            {
                var p = PowerFor(ch);
                if (p.HasValue) placed.Add((cell, p.Value));
            }

            if (placed.Count == 0)
            {
                var blocked = new HashSet<Vector2Int> { PlayerStart, GeneratorCell };
                foreach (var c in CoreCells) { blocked.Add(c); foreach (var d in GridPath.Dirs) blocked.Add(c + d); }
                foreach (var b in BugSpawns) { blocked.Add(b.cell); blocked.Add(b.routeEnd); }
                var crossings = new List<Vector2Int>();
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        var c = new Vector2Int(x, y);
                        if (!IsWalkable(c) || blocked.Contains(c)) continue;
                        bool h = IsWalkable(c + Vector2Int.left) || IsWalkable(c + Vector2Int.right);
                        bool v = IsWalkable(c + Vector2Int.up) || IsWalkable(c + Vector2Int.down);
                        if (h && v) crossings.Add(c);
                    }
                // Rare on purpose (16 Nov: was 9, felt too busy): 2 Apples (Devour) + one of each other fruit
                var wanted = new (float, float, PowerUpType)[]
                {
                    (0.18f, 0.18f, PowerUpType.Devour), (0.82f, 0.80f, PowerUpType.Devour),
                    (0.80f, 0.15f, PowerUpType.SpeedBurst),
                    (0.15f, 0.75f, PowerUpType.Shield),
                    (0.55f, 0.45f, PowerUpType.Magnet),
                };
                foreach (var (fx, fy, type) in wanted)
                {
                    var goal = new Vector2((Width - 1) * fx, (Height - 1) * fy);
                    Vector2Int best = new Vector2Int(-1, -1);
                    float bestD = float.MaxValue;
                    foreach (var c in crossings)
                    {
                        bool tooClose = false;
                        foreach (var (pc, _) in placed)
                            if (Mathf.Abs(pc.x - c.x) + Mathf.Abs(pc.y - c.y) < 8) { tooClose = true; break; }
                        if (tooClose) continue;
                        float d = (new Vector2(c.x, c.y) - goal).sqrMagnitude;
                        if (d < bestD) { bestD = d; best = c; }
                    }
                    if (best.x >= 0) placed.Add((best, type));
                }
            }

            foreach (var (cell, type) in placed)
            {
                // The power-up replaces the orb on its cell
                if (collectibles.TryGetValue(cell, out var orb))
                {
                    collectibles.Remove(cell);
                    if (orb != null) { if (Application.isPlaying) Destroy(orb.gameObject); else DestroyImmediate(orb.gameObject); }
                }
                powerUps[cell] = PowerUp.Create(type, CellToWorld(cell), parent);
            }
        }

        void BuildGenerator()
        {
            // Sections: a glass tube station instead of the Generator (all sections but the last), and the
            // arrival tube on the start cell (all sections but the first)
            if (IsSectioned && SectionIndex > 0) TubeStation.Build(this, PlayerStart, true);
            if (HasNextSection)
            {
                TubeStation.Build(this, GeneratorCell, false);
                return;
            }
            if (DcRoom >= 0) return;   // Data Core sector: 'G' is the portal back to the reactor hall (RealisticCity.DataCore + DataCorePower)
            GameObject go;
            if (generatorPrefab != null)
            {
                go = Instantiate(generatorPrefab, CellToWorld(GeneratorCell), Quaternion.identity, transform);
            }
            else if (theme == LevelTheme.DataCore)
            {
                // Level 4: the reactor's control pedestal (the reactor itself is built by RealisticCity.DataCore)
                go = new GameObject("Generator");
                go.transform.SetParent(transform, false);
                go.transform.position = CellToWorld(GeneratorCell);
                Visuals.Shape(PrimitiveType.Cylinder, "Base", go.transform, new Vector3(0, 0.08f, 0),
                    new Vector3(0.8f, 0.08f, 0.8f), Visuals.GetMaterial(Visuals.Hex("#1A1D24"), Color.black, 0f));
                Visuals.Shape(PrimitiveType.Cylinder, "Core", go.transform, new Vector3(0, 0.2f, 0),
                    new Vector3(0.55f, 0.03f, 0.55f), Visuals.GetMaterial(Visuals.CorruptedRed, Visuals.CorruptedRed, 2f));
                Visuals.Shape(PrimitiveType.Cube, "Key", go.transform, new Vector3(0, 0.45f, 0),
                    new Vector3(0.16f, 0.36f, 0.16f), Visuals.GetMaterial(Visuals.Hex("#2A2E38"), Color.black, 0f));
            }
            else
            {
                go = new GameObject("Generator");
                go.transform.SetParent(transform, false);
                go.transform.position = CellToWorld(GeneratorCell);
                Visuals.Shape(PrimitiveType.Cylinder, "Base", go.transform, new Vector3(0, 0.05f, 0),
                    new Vector3(0.95f, 0.05f, 0.95f), Visuals.GetMaterial(Visuals.DarkBlue, Color.black, 0f));
                Visuals.Shape(PrimitiveType.Cylinder, "Core", go.transform, new Vector3(0, 0.6f, 0),
                    new Vector3(0.45f, 0.5f, 0.45f), Visuals.GetMaterial(Visuals.CorruptedRed, Visuals.CorruptedRed, 2f));
                // Energy beam going up into the sky, visible from far away
                Visuals.Shape(PrimitiveType.Cylinder, "Beam", go.transform, new Vector3(0, 3.6f, 0),
                    new Vector3(0.12f, 2.5f, 0.12f), Visuals.GetMaterial(Visuals.CorruptedRed, Visuals.CorruptedRed, 2.5f));
            }
            if (!go.TryGetComponent(out Generator gen)) gen = go.AddComponent<Generator>();
            gen.cell = GeneratorCell;
        }

        void BuildPlayer()
        {
            GameObject go;
            if (playerPrefab != null)
            {
                go = Instantiate(playerPrefab);
            }
            else
            {
                go = new GameObject("PacMan");
                var body = new GameObject("Body").transform;
                body.SetParent(go.transform, false);
                PacManModel.Create(body, 0.46f);  // approved design: Docs/PacManRobot_Design.md
                Silhouette.Add(body, 0.46f * 1.1f, Visuals.NeonYellow);
                var light = new GameObject("Glow").AddComponent<Light>();
                light.transform.SetParent(go.transform, false);
                light.type = LightType.Point;
                light.color = Visuals.NeonYellow;
                light.range = 3.5f;
                light.intensity = 2.5f;
            }
            // Yellow ring on the street so Pac-Man is always easy to find
            GroundRing.Create(go.transform, Visuals.NeonYellow, 0.6f, 0.35f);
            if (!go.TryGetComponent(out PlayerMovement mover)) mover = go.AddComponent<PlayerMovement>();
            mover.Init(this, PlayerStart);
            if (!go.TryGetComponent(out PlayerLives _)) go.AddComponent<PlayerLives>();
            if (!go.TryGetComponent(out EnergyBlast _)) go.AddComponent<EnergyBlast>();
            if (!go.TryGetComponent(out PlayerPowers _)) go.AddComponent<PlayerPowers>();

            // BYTE, the hologram companion (its own object, so it can lag behind smoothly)
            ByteCompanion.Create(go.transform);
        }

        void BuildBugs()
        {
            var root = new GameObject("Bugs").transform;
            root.SetParent(transform, false);
            foreach (var spawn in BugSpawns)
            {
                var color = BugAI.ColorFor(spawn.type);
                GameObject go;
                if (bugPrefab != null)
                {
                    go = Instantiate(bugPrefab, root);
                    go.name = spawn.type + "Bug";
                }
                else
                {
                    go = new GameObject(spawn.type + "Bug");
                    go.transform.SetParent(root, false);
                    var body = new GameObject("Body").transform;
                    body.SetParent(go.transform, false);
                    BugModel.Create(body, 0.42f, color);
                    Silhouette.Add(body, 0.42f * 1.15f, color);
                    var light = new GameObject("Glow").AddComponent<Light>();
                    light.transform.SetParent(go.transform, false);
                    light.type = LightType.Point;
                    light.color = color;
                    light.range = 4f;
                    light.intensity = 4f;
                }
                // Colored ring on the street, visible even behind buildings
                GroundRing.Create(go.transform, color, 0.5f, 1.2f);
                if (!go.TryGetComponent(out BugAI bug)) bug = go.AddComponent<BugAI>();
                bug.Init(this, spawn.type, spawn.cell, spawn.routeEnd);
            }
        }
    }
}
