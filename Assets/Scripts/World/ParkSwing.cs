using UnityEngine;

namespace Nexus
{
    /// <summary>
    /// Level 3 Amusement Park (10 Dec, user: "the squeaking sound from the swings"): the abandoned swings sway in the
    /// wind and their rusty chains squeak at the end of each swing. The squeak is synthesised in code (like IntroAudio,
    /// no audio files) and plays as 3D sound from the swing set, so you only hear it when Pac-Man is near the playground.
    /// </summary>
    public class ParkSwing : MonoBehaviour
    {
        public Transform[] seats;        // pivots at the top bar; they rotate around their local x axis
        public float[] amplitude;        // degrees
        public float[] loudness;         // 0..1 per seat (the broken one is quieter)

        AudioSource source;
        float[] phase, lastVel;
        static AudioClip squeak;
        const float Period = 2.1f;

        void Start()
        {
            int n = seats != null ? seats.Length : 0;
            phase = new float[n];
            lastVel = new float[n];
            for (int i = 0; i < n; i++) phase[i] = Random.value * Mathf.PI * 2f;
            if (squeak == null) squeak = MakeSqueak();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 3f;
            source.maxDistance = 19f;
            source.dopplerLevel = 0f;
            source.volume = 0.55f;
        }

        void Update()
        {
            if (seats == null) return;
            float t = Time.time;
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] == null) continue;
                // gusts: the swing goes higher and lower over time
                float gust = 0.55f + 0.45f * Mathf.PerlinNoise(i * 3.7f, t * 0.15f);
                float w = Mathf.PI * 2f / Period;
                float a = amplitude[i] * gust;
                float angle = a * Mathf.Sin(w * t + phase[i]);
                float vel = Mathf.Cos(w * t + phase[i]);
                seats[i].localRotation = Quaternion.Euler(angle, 0f, 0f);
                // squeak at the forward end of each swing (velocity turns), louder when it swings higher
                if (lastVel[i] > 0f && vel <= 0f && !IntroSequence.Active && source != null && a > 4f)
                {
                    source.pitch = Random.Range(0.85f, 1.15f) * (i % 2 == 0 ? 1f : 0.9f);
                    source.PlayOneShot(squeak, loudness[i] * Mathf.InverseLerp(4f, 14f, a));
                }
                lastVel[i] = vel;
            }
        }

        /// <summary>A rusty chain squeak: a rising and falling whine with a stick-slip stutter and a metallic edge.</summary>
        static AudioClip MakeSqueak()
        {
            const int SR = 44100;
            const float Dur = 0.42f;
            int n = Mathf.RoundToInt(SR * Dur);
            var d = new float[n];
            var rng = new System.Random(77);
            float ph = 0f, peak = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR, k = t / Dur;
                float f = 760f + 520f * Mathf.Sin(Mathf.PI * k) + 25f * Mathf.Sin(2f * Mathf.PI * 7f * t);   // whine glides up and down
                ph += 2f * Mathf.PI * f / SR;
                float tone = Mathf.Sin(ph) + 0.5f * Mathf.Sin(2f * ph + 0.3f) + 0.28f * Mathf.Sin(3f * ph + 1.1f) + 0.12f * Mathf.Sin(5f * ph);
                float stick = 0.55f + 0.45f * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 46f * t + 3f * Mathf.Sin(2f * Mathf.PI * 3f * t)));   // stick-slip stutter
                float env = Mathf.Clamp01(t / 0.035f) * Mathf.Pow(1f - k, 1.6f);
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.06f;
                d[i] = (tone * stick + noise) * env;
                peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            }
            for (int i = 0; i < n; i++) d[i] = d[i] / peak * 0.45f;
            var clip = AudioClip.Create("SwingSqueak", n, 1, SR, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
