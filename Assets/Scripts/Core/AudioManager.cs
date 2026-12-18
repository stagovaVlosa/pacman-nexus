using System.Collections.Generic;
using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// Music, sound effects and BYTE's voice (3-day plan 2.4). Creates itself when the game starts and lives across
    /// scene loads. Clips are in Assets/Resources/Audio (made by Docs/Audio/make_audio.py, synthesised, no samples):
    ///  - music_level1..4: one loop per level; fades in after the intro, ducks while BYTE speaks, off in cinematics.
    ///  - sfx_*: orb, core, power-up, hit, Energy Blast, gate/tube open, level complete, Game Over.
    ///  - voice_*: short BYTE lines. A line plays when BYTE shows a matching message (ByteCompanion.Voice), never in a
    ///    cinematic, never on top of another voice line, and the same line at most once every 20 s.
    /// Pause is handled by AudioListener.pause (PauseMenu).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        public static float MusicVolume = 0.3f, SfxVolume = 0.75f, VoiceVolume = 1f;
        const float VoiceCooldown = 20f;

        AudioSource music, sfx, voice;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastVoice = new Dictionary<string, float>();
        GameManager hookedGm;
        PlayerPowers hookedPowers;
        int musicLevel = -1;
        float lastOrb;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AudioManager>();
        }

        void Awake()
        {
            music = NewSource(true);
            sfx = NewSource(false);
            voice = NewSource(false);
            foreach (var c in Resources.LoadAll<AudioClip>("Audio")) clips[c.name] = c;
            GameManager.OrbCollected += OnOrb;
            GameManager.CoreCollected += OnCore;
            EnergyBlast.Fired += OnBlast;
            ByteCompanion.Voice += OnByteLine;
        }

        void OnDestroy()
        {
            GameManager.OrbCollected -= OnOrb;
            GameManager.CoreCollected -= OnCore;
            EnergyBlast.Fired -= OnBlast;
            ByteCompanion.Voice -= OnByteLine;
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f;
            return s;
        }

        public void Play(string clip, float volume = 1f, float pitch = 1f)
        {
            if (!clips.TryGetValue(clip, out var c)) return;
            sfx.pitch = pitch;
            sfx.PlayOneShot(c, volume * SfxVolume);
        }

        void OnOrb()
        {
            if (Time.time - lastOrb < 0.05f) return;
            lastOrb = Time.time;
            Play("sfx_orb", 0.5f, Random.Range(0.96f, 1.06f));
        }
        void OnCore() => Play("sfx_core", 1f);
        void OnBlast() => Play("sfx_blast", 0.9f);

        void Update()
        {
            // hook the events of the current scene's objects (they are new after every scene load)
            var gm = GameManager.Instance;
            if (gm != null && gm != hookedGm)
            {
                hookedGm = gm;
                gm.OnAllCoresCollected += () => Play("sfx_gate", 0.9f);
                gm.OnLevelComplete += () => Play("sfx_complete", 1f);
                gm.OnGameOver += () => Play("sfx_gameover", 1f);
                gm.OnLifeLost += OnLifeLost;
            }
            if (hookedPowers == null)
            {
                var pp = FindFirstObjectByType<PlayerPowers>();
                if (pp != null) { hookedPowers = pp; pp.OnActivated += _ => Play("sfx_power", 0.9f); }
            }

            // music: the level's loop; silent in the intro, level cards and the ending; ducked under BYTE's voice
            bool cinematic = IntroSequence.Active || DataCoreOutro.Active;
            int lvl = LevelBuilder.Instance != null ? LevelBuilder.Instance.levelNumber : 0;
            if (lvl > 0 && lvl != musicLevel && clips.TryGetValue("music_level" + lvl, out var mc))
            {
                musicLevel = lvl;
                music.clip = mc;
                music.volume = 0f;
                music.Play();
            }
            float target = cinematic || lvl == 0 ? 0f : MusicVolume * (voice.isPlaying ? 0.4f : 1f);
            if (gm != null && (gm.GameOver || gm.LevelComplete)) target *= 0.35f;
            float speed = target > music.volume ? 0.25f : 0.8f;   // slow fade in, quicker fade out / duck
            music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime * speed);
        }

        /// <summary>BYTE's spoken lines. Off since 18 Dec (user request); the voice clips were removed from Resources.</summary>
        public static bool VoiceEnabled = false;

        void OnLifeLost()
        {
            Play("sfx_hit", 1f);
            var gm = GameManager.Instance;
            if (gm == null || gm.Lives <= 0) return;   // Game Over has its own sound
            SayVoice(gm.Lives == 1 ? "last_life" : "ouch");
        }

        /// <summary>BYTE showed a line: play the matching voice clip, if there is one.</summary>
        void OnByteLine(string text)
        {
            var key = VoiceFor(text);
            if (key != null) SayVoice(key);
        }

        void SayVoice(string key)
        {
            if (!VoiceEnabled) return;   // 18 Dec (user): BYTE no longer speaks - text box only
            if (IntroSequence.Active || DataCoreOutro.Active) return;
            if (!clips.TryGetValue("voice_" + key, out var c)) return;
            if (lastVoice.TryGetValue(key, out float at) && Time.time - at < VoiceCooldown) return;
            if (voice.isPlaying && key != "reveal" && key != "drain") return;   // never talk over himself (story lines win)
            lastVoice[key] = Time.time;
            voice.Stop();
            voice.clip = c;
            voice.volume = VoiceVolume;
            voice.Play();
        }

        static string VoiceFor(string t)
        {
            if (t.Contains("Now we know")) return "reveal";
            if (t.Contains("draining into the ground")) return "drain";
            if (t.Contains("Overcharge")) return "devour";
            if (t.Contains("Speed Burst")) return "speed";
            if (t.Contains("Energy Shield")) return "shield";
            if (t.Contains("Magnetic Field")) return "magnet";
            if (t.Contains("every core in this sector")) return "sector_done";
            if (t.Contains("is open - go in") || t.Contains("Next: ")) return "portal_open";
            if (t.Contains("elevator is open")) return "elevator_open";
            if (t.Contains("tube station is open")) return "tube_open";
            if (t.Contains("Return to the Generator")) return "generator";
            if (t.Contains("Floor clear")) return "floor_clear";
            if (t.Contains("Section clear")) return "section_clear";
            if (t.Contains("Generator online")) return "restored";
            if (t.Contains("Find the")) return "find_cores";
            return null;
        }
    }
}
