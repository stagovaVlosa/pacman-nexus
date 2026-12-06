using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// One-city redesign: a level can be split into sections (Level 1 = A, B, C) linked by glass transit tubes.
    /// Every section is the same scene reloaded with another layout, so what the player has must survive the
    /// reload: which section, score, energy and lives. Static, reset when Play starts.
    /// A different scene (the next level) always starts at section A with a fresh state.
    /// </summary>
    public static class LevelSession
    {
        public static string ScenePath;
        public static int Section;

        /// <summary>True when the next load should take over Score / Energy / Lives below (tube ride or retry).</summary>
        public static bool Carry;
        public static int Score, Lives;
        public static float Energy;

        /// <summary>What the player had when the current section started (a retry after Game Over restarts from here).</summary>
        public static int EntryScore;
        public static float EntryEnergy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ScenePath = null;
            Section = 0;
            Carry = false;
        }

        /// <summary>Called by LevelBuilder.Awake. A scene other than the last one starts again at section A.</summary>
        public static void EnterScene(string path)
        {
            if (ScenePath == path) return;
            ScenePath = path;
            Section = 0;
            Carry = false;
        }

        public static string Letter(int section) => ((char)('A' + section)).ToString();
    }
}
