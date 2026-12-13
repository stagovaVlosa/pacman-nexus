using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// Level 4 Data Core v2 (11 Dec): the reactor hall and the 4 sector rooms are separate maps in the same scene
    /// (the scene is reloaded with another layout, like the Level 1 sections). This keeps what must survive the reload:
    /// which map is loaded, which sectors are done, the score and energy, and where Pac-Man comes back to.
    /// Every map gives Pac-Man his own 3 lives (user: "each room its own 3 lives").
    /// </summary>
    public static class DataCoreSession
    {
        public const int Rooms = 4;
        /// <summary>-1 = the reactor hall, 0-3 = the sector rooms.</summary>
        public static int Room = -1;
        public static readonly bool[] Done = new bool[Rooms];
        public static readonly int[] RoomCores = new int[Rooms];
        /// <summary>What the player had when this map was entered (a retry after Game Over starts from here).</summary>
        public static int Score;
        public static float Energy;
        /// <summary>Hall: the sector Pac-Man just came back from (he arrives at its portal), -1 = the start.</summary>
        public static int ArriveFrom = -1;
        /// <summary>True while the next load is a portal arrival (DataCorePower plays the arrival).</summary>
        public static bool Transit;
        public static bool CardShown;
        static string scene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ResetAll(); scene = null; }

        public static void ResetAll()
        {
            Room = -1; ArriveFrom = -1; Transit = false; CardShown = false; Score = 0; Energy = 0f;
            for (int i = 0; i < Rooms; i++) Done[i] = false;
        }

        /// <summary>Called by LevelBuilder: coming from another scene starts the Data Core from the beginning.</summary>
        public static void Enter(string path)
        {
            if (scene == path) return;
            scene = path;
            ResetAll();
        }

        /// <summary>The first sector that is not done yet, -1 when all are done.</summary>
        public static int NextRoom { get { for (int i = 0; i < Rooms; i++) if (!Done[i]) return i; return -1; } }

        /// <summary>Nexus Cores already brought back from the finished sectors.</summary>
        public static int CoresDone { get { int n = 0; for (int i = 0; i < Rooms; i++) if (Done[i]) n += RoomCores[i]; return n; } }

        public static int CoresTotal { get { int n = 0; for (int i = 0; i < Rooms; i++) n += RoomCores[i]; return n; } }
    }
}
