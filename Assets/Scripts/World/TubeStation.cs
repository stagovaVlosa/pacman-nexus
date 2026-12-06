using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// Glass transit tube station (one-city redesign). In a section that has a next section (Level 1 A and B)
    /// it stands on the 'G' cell instead of the Generator:
    ///  - locked (dim red rings) until every Nexus Core of the section is collected;
    ///  - then it opens: rings turn cyan, a light comes on and the HUD says so;
    ///  - Pac-Man reaching it with all cores completes the section; the HUD asks for ENTER and
    ///    TubeTransit plays the ride to the next section. The player decides when to board.
    /// The arrival tube (sections B, C) is the same shape on the 'P' cell, always open, purely decorative.
    /// The tube rises from the street, bends at the top and runs sideways off the map, above the roofs.
    /// Skyline Zone (vertical = true): a glass ELEVATOR instead - a straight shaft from the floor above down
    /// through the deck into the clouds, linking the upper road, the middle deck and the lower deck.
    /// </summary>
    public class TubeStation : MonoBehaviour
    {
        public const float RiseHeight = 5.2f, RunLength = 46f;
        /// <summary>Elevator (Skyline Zone): how far the shaft reaches above and below the deck.</summary>
        public const float ElevUp = 4.6f, ElevDown = 9f;

        public static TubeStation Departure { get; private set; }
        public static TubeStation Arrival { get; private set; }

        public Vector2Int cell;
        /// <summary>World direction the tube leaves in at the top (east or west, towards the nearer map edge).</summary>
        public Vector3 runDir = Vector3.right;
        public bool isArrival;
        /// <summary>Glass elevator (Skyline Zone floors) instead of the bent tube.</summary>
        public bool vertical;

        Transform rings;
        Light glow;
        bool open, playerWasHere;
        float openT;
        Material ringLocked, ringOpen;

        public Vector3 Base => transform.position;
        public Vector3 Top => transform.position + Vector3.up * RiseHeight;
        public Vector3 End => Top + runDir * RunLength;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Departure = null; Arrival = null; }

        /// <summary>Builds a station on 'cell'. Arrival = the decorative tube Pac-Man comes out of.</summary>
        public static TubeStation Build(LevelBuilder lb, Vector2Int cell, bool arrival)
        {
            var go = new GameObject(arrival ? "ArrivalTube" : "TubeStation");
            go.transform.SetParent(lb.transform, false);
            go.transform.position = lb.CellToWorld(cell);
            var st = go.AddComponent<TubeStation>();
            st.cell = cell;
            st.isArrival = arrival;
            st.runDir = cell.x < lb.Width / 2 ? Vector3.left : Vector3.right;
            st.vertical = lb.theme == LevelTheme.SkylineZone;
            st.BuildVisual();
            if (arrival) Arrival = st; else Departure = st;
            return st;
        }

        void BuildVisual()
        {
            var cyan = Visuals.Cyan;
            ringLocked = Visuals.GetMaterial(Visuals.CorruptedRed * 0.5f, Visuals.CorruptedRed, 1.2f);
            ringOpen = Visuals.GetMaterial(cyan * 0.6f, cyan, 3.2f);
            var glass = Visuals.Glass(new Color(0.6f, 0.85f, 1f), 0.07f, Color.black);   // faint: rings carry the glow
            var steel = Visuals.Lit(new Color(0.22f, 0.25f, 0.3f), 0.85f, 0.6f);

            // floor plate + door ring at street level
            Visuals.Shape(PrimitiveType.Cylinder, "Plate", transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.15f, 0.03f, 1.15f), steel);

            if (vertical) { BuildElevator(glass, steel); return; }

            // vertical glass shaft
            Visuals.Shape(PrimitiveType.Cylinder, "Shaft", transform, new Vector3(0f, RiseHeight / 2f, 0f), new Vector3(0.95f, RiseHeight / 2f, 0.95f), glass);
            // elbow + horizontal run above the roofs, off the map
            Visuals.Shape(PrimitiveType.Sphere, "Elbow", transform, Vector3.up * RiseHeight, Vector3.one * 0.98f, glass);
            var run = Visuals.Shape(PrimitiveType.Cylinder, "Run", transform, Vector3.up * RiseHeight + runDir * (RunLength / 2f),
                new Vector3(0.95f, RunLength / 2f, 0.95f), glass);
            run.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // light rings around the glass: thin torus loops, all in one mesh (material swaps red -> cyan)
            var mb = new MeshBuilder();
            for (float y = 0.35f; y < RiseHeight; y += 0.7f)
                mb.Tube(MeshBuilder.Circle(0.5f, 20, new Vector3(0f, y, 0f), MeshBuilder.Flat), 0.03f, 6, true);
            var across = Quaternion.LookRotation(runDir);   // Circle lies in XY: facing along the run = a ring around it
            for (float s = 0.8f; s < RunLength; s += 1.4f)
                mb.Tube(MeshBuilder.Circle(0.5f, 20, Vector3.up * RiseHeight + runDir * s, across), 0.03f, 6, true);
            rings = Visuals.MeshPart("Rings", transform, mb.ToMesh("TubeRings"), ringLocked).transform;

            // steel supports under the run, every 9 units
            for (float s = 4f; s < RunLength; s += 9f)
                Visuals.Shape(PrimitiveType.Cylinder, "Pylon", transform, runDir * s + Vector3.up * (RiseHeight / 2f - 0.3f),
                    new Vector3(0.12f, RiseHeight / 2f - 0.3f, 0.12f), steel);

            glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up * 1.4f;
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
            glow.color = cyan;
            glow.range = 6f;
            glow.intensity = 0f;

            foreach (var rend in GetComponentsInChildren<Renderer>())
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (isArrival) SetOpen(true, instant: true);
        }

        /// <summary>Skyline elevator: one glass shaft through the deck, rings all the way, a steel collar at deck level.</summary>
        void BuildElevator(Material glass, Material steel)
        {
            float len = ElevUp + ElevDown, mid = (ElevUp - ElevDown) / 2f;
            Visuals.Shape(PrimitiveType.Cylinder, "Shaft", transform, new Vector3(0f, mid, 0f), new Vector3(0.95f, len / 2f, 0.95f), glass);
            Visuals.Shape(PrimitiveType.Cylinder, "Collar", transform, new Vector3(0f, -0.16f, 0f), new Vector3(1.25f, 0.14f, 1.25f), steel);
            var mb = new MeshBuilder();
            for (float y = -ElevDown + 0.35f; y < ElevUp; y += 0.6f)
                mb.Tube(MeshBuilder.Circle(0.5f, 20, new Vector3(0f, y, 0f), MeshBuilder.Flat), 0.03f, 6, true);
            rings = Visuals.MeshPart("Rings", transform, mb.ToMesh("ElevatorRings"), ringLocked).transform;

            glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up * 1.4f;
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
            glow.color = Visuals.Cyan;
            glow.range = 6f;
            glow.intensity = 0f;
            foreach (var rend in GetComponentsInChildren<Renderer>())
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (isArrival) SetOpen(true, instant: true);
        }

        void SetOpen(bool value, bool instant = false)
        {
            open = value;
            openT = instant ? 1f : 0f;
            Visuals.SetMaterial(rings.gameObject, value ? ringOpen : ringLocked);
            glow.intensity = value && instant ? 3f : 0f;
        }

        public bool IsOpen => open;

        public bool PlayerIsHere =>
            PlayerMovement.Instance != null && PlayerMovement.Instance.LastReachedCell == cell;

        void Update()
        {
            if (open && openT < 1f)
            {
                // the station lights up: a few flickers, then full
                openT = Mathf.Min(1f, openT + Time.deltaTime / 0.9f);
                bool off = openT < 0.6f && Mathf.Repeat(openT * 10f, 1f) < 0.4f;
                glow.intensity = off ? 0f : 3f * openT;
            }
            if (isArrival) return;

            var gm = GameManager.Instance;
            if (gm == null) return;
            if (!open && gm.AllCoresCollected)
            {
                SetOpen(true);
                if (GameHUD.Instance != null)
                    GameHUD.Instance.ShowMessage(vertical ? "ELEVATOR OPEN  -  GO TO THE ELEVATOR" : "TUBE STATION OPEN  -  GO TO THE STATION", 3.5f);
            }
            if (!gm.IsPlaying) return;

            bool here = PlayerIsHere;
            if (here && !playerWasHere)
            {
                if (gm.AllCoresCollected) gm.CompleteLevel();
                else if (GameHUD.Instance != null)
                    GameHUD.Instance.ShowMessage($"Collect all {gm.CoresRequired} Nexus Cores to open the {(vertical ? "elevator" : "tube")}", 2f);
            }
            playerWasHere = here;
        }
    }
}
