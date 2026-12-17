using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Nexus
{
    /// <summary>
    /// Keeps the state of the current level: score, energy, Nexus Cores, lives, completion / game over.
    /// Other scripts read from here; they do not keep their own copy of the score.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Level")]
        public string levelName = "Neon District";

        [Header("Scoring")]
        public int orbScore = 10;
        public int coreScore = 500;
        public float orbEnergy = 1f;      // +1 energy per orb (max 100)
        public float maxEnergy = 100f;

        [Header("Lives (GDD 6)")]
        [Tooltip("Lives at the start of every map of this level (each section, floor, room). Team decision 16 Dec: Level 1 and 2 = 3, Amusement Park = 2, Data Core = 1 per room and in the hall")]
        public int startLives = 3;

        public int Score { get; private set; }
        public float Energy { get; private set; }
        public int CoresCollected { get; private set; }
        public int CoresRequired { get; private set; } = 10;
        public bool AllCoresCollected => CoresCollected + coresCarried >= CoresRequired;
        int coresCarried;   // Data Core hall: the cores already brought back from the sectors
        public bool LevelComplete { get; private set; }
        public int Lives { get; private set; }
        public bool GameOver { get; private set; }
        /// <summary>False after the level is complete, the game is over or the game is paused: movement and enemies stop.</summary>
        public bool IsPlaying => !LevelComplete && !GameOver && !IntroSequence.Active && !PauseMenu.Paused && !TubeTransit.Busy && !DataCorePower.Busy;

        /// <summary>Sections (one-city redesign): cores of the earlier sections, and of the whole level, for the HUD.</summary>
        public int CoresBefore { get; private set; }
        public int CoresTotal { get; private set; } = 10;
        public int CoresShown => CoresBefore + CoresCollected;
        /// <summary>Cores of THIS map (section, floor, room) for the HUD - the reactor hall counts the cores already brought back.</summary>
        public int MapCoresCollected => CoresCollected + coresCarried;
        /// <summary>True when the level is split into several maps, so the HUD also shows the whole level's total.</summary>
        public bool HasLevelTotal => CoresTotal != CoresRequired;
        /// <summary>True in a section that ends at a tube station (the next section follows, not a new level).</summary>
        public bool HasNextSection => LevelBuilder.Instance != null && LevelBuilder.Instance.HasNextSection;

        public event Action OnAllCoresCollected;
        /// <summary>Static pickup events for the AudioManager (it lives across scene loads).</summary>
        public static event Action OrbCollected, CoreCollected;
        public event Action OnLevelComplete;
        public event Action OnLifeLost;
        public event Action OnGameOver;

        float gameOverTime, completeTime;

        /// <summary>True when this level has a next region to load (LevelBuilder.nextScenePath).</summary>
        public bool HasNextLevel => LevelBuilder.Instance != null && (LevelBuilder.Instance.HasNextSection || !string.IsNullOrEmpty(LevelBuilder.Instance.nextScenePath));

        void Awake()
        {
            Instance = this;
            Lives = startLives;
        }

        void Update()
        {
            // Short delay so a key held during the hit does not restart immediately
            var kb = Keyboard.current;
            if (GameOver && kb != null && kb.spaceKey.wasPressedThisFrame && Time.unscaledTime - gameOverTime > 0.5f)
                Restart();
            // Level complete: ENTER loads the next region
            if (LevelComplete && HasNextLevel && kb != null && Time.unscaledTime - completeTime > 1.5f
                && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                if (HasNextSection) TubeTransit.Depart();   // board the tube: ride to the next section
                else if (!TubeTransit.Busy) LoadScene(LevelBuilder.Instance.nextScenePath);
            }
        }

        /// <summary>Removes one life (collected Nexus Cores stay collected). At 0 lives the game is over.</summary>
        public void LoseLife()
        {
            if (!IsPlaying) return;
            Lives = Mathf.Max(0, Lives - 1);
            OnLifeLost?.Invoke();
            if (Lives == 0)
            {
                GameOver = true;
                gameOverTime = Time.unscaledTime;
                OnGameOver?.Invoke();
            }
        }

        /// <summary>Reloads the current scene (new game).</summary>
        public void Restart()
        {
            IntroSequence.SkipNextLevelCard = true;   // retrying a level does not show its title card again
            // Sections: retry the same section with full lives and what the player had when it started
            var lb = LevelBuilder.Instance;
            if (lb != null && lb.IsSectioned && lb.SectionIndex > 0)
            {
                LevelSession.Carry = true;
                LevelSession.Score = LevelSession.EntryScore;
                LevelSession.Energy = LevelSession.EntryEnergy;
                LevelSession.Lives = startLives;
            }
            else LevelSession.Carry = false;
            LoadScene(SceneManager.GetActiveScene().path);
        }

        public static void LoadScene(string path)
        {
#if UNITY_EDITOR
            // Works in Play mode even if the scene is not in the Build Settings
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(path);
#endif
        }

        void Start()
        {
            if (LevelBuilder.Instance != null)
            {
                var lb = LevelBuilder.Instance;
                levelName = lb.levelName;
                if (lb.CoreCount > 0) CoresRequired = lb.CoreCount;
                CoresTotal = lb.IsSectioned ? lb.TotalCores : CoresRequired;
                CoresBefore = lb.IsSectioned ? lb.CoresBeforeSection : 0;
                if (lb.IsDataCoreRooms)
                {
                    // Data Core v2: every map has its own lives (startLives, 1 in the Data Core); score and energy come with PC Man through the portals
                    CoresTotal = DataCoreSession.CoresTotal;
                    CoresBefore = DataCoreSession.CoresDone;
                    if (lb.DcHall) { CoresRequired = CoresTotal; coresCarried = CoresBefore; }
                    Score = DataCoreSession.Score;
                    Energy = DataCoreSession.Energy;
                    Lives = startLives;
                    levelName = lb.DcHall ? $"{lb.levelName}  ·  REACTOR HALL" : $"{lb.levelName}  ·  SECTOR {lb.DcRoom + 1:00} {lb.DcRoomName(lb.DcRoom)}";
                }
                if (lb.IsSectioned)
                {
                    levelName = lb.sectionNames != null && lb.sectionNames.Length > 0
                        ? $"{lb.levelName}  ·  {lb.SectionLabel(lb.SectionIndex)}" : $"{lb.levelName}  {lb.SectionLetter}";
                    if (LevelSession.Carry)
                    {
                        Score = LevelSession.Score;
                        Energy = LevelSession.Energy;
                        // 3-day plan 2.7: every section / floor starts with the level's full lives (no carry-over)
                        Lives = startLives;
                    }
                    LevelSession.Carry = false;
                    LevelSession.EntryScore = Score;
                    LevelSession.EntryEnergy = Energy;
                }
            }
        }

        public void CollectOrb()
        {
            Score += orbScore;
            Energy = Mathf.Min(maxEnergy, Energy + orbEnergy);
            OrbCollected?.Invoke();
        }

        public void CollectCore()
        {
            Score += coreScore;
            CoresCollected++;
            CoreCollected?.Invoke();
            if (CoresCollected == CoresRequired) OnAllCoresCollected?.Invoke();
        }

        /// <summary>Extra points (eating a Bug in Devour Mode, picking up a power-up).</summary>
        public void AddScore(int points) => Score += points;

        public bool UseEnergy(float amount)
        {
            if (Energy < amount) return false;
            Energy -= amount;
            return true;
        }

        public void CompleteLevel()
        {
            if (LevelComplete || !AllCoresCollected) return;
            LevelComplete = true;
            completeTime = Time.unscaledTime;
            OnLevelComplete?.Invoke();
        }
    }
}
