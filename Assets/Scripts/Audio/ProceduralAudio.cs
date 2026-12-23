using System.Collections.Generic;
using UnityEngine;

namespace USR
{
    /// <summary>
    /// Suara placeholder yang disintesis lewat kode. Letakkan AudioClip bernama sama di
    /// Assets/Resources/Audio untuk menggantinya (mis. "crash", "music_race", "engine_viper").
    /// </summary>
    public static class ProceduralAudio
    {
        private const int Rate = 22050;
        private static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        private static AudioClip Get(string name, float seconds, System.Func<float, int, System.Random, float> fn)
        {
            AudioClip clip;
            if (cache.TryGetValue(name, out clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null)
            {
                int n = Mathf.RoundToInt(Rate * seconds);
                float[] data = new float[n];
                System.Random rng = new System.Random(name.Length * 7919);
                for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(fn(i / (float)Rate, i, rng), -1f, 1f);
                clip = AudioClip.Create(name, n, 1, Rate, false);
                clip.SetData(data, 0);
            }
            cache[name] = clip;
            return clip;
        }

        private static float Noise(System.Random r) { return (float)(r.NextDouble() * 2.0 - 1.0); }
        private static float Sin(float f, float t) { return Mathf.Sin(2f * Mathf.PI * f * t); }

        public static AudioClip Engine(CarDefinition d)
        {
            // Frekuensi dibulatkan agar loop 1 detik tersambung mulus.
            float f = Mathf.Round(70f * d.enginePitch);
            float rough = d.engineRoughness;
            return Get("engine_" + d.id, 1f, (t, i, r) =>
                0.38f * Sin(f, t) + 0.24f * Sin(f * 2f, t) + 0.14f * Sin(f * 3f, t) +
                rough * 0.22f * Sin(Mathf.Round(f * 0.5f), t) * (1f + Sin(f * 4f, t)) + 0.05f * rough * Noise(r));
        }

        public static AudioClip Turbo() { return Get("turbo", 1f, (t, i, r) => 0.2f * Sin(1400f, t) + 0.1f * Sin(2100f, t) + 0.08f * Noise(r)); }
        public static AudioClip Nitro()
        {
            float last = 0f;
            return Get("nitro", 1f, (t, i, r) => { last = Mathf.Lerp(last, Noise(r), 0.45f); return last * 0.8f + 0.12f * Sin(90f, t); });
        }
        public static AudioClip Skid() { return Get("skid", 1f, (t, i, r) => 0.22f * Sin(880f, t) * (0.7f + 0.3f * Sin(23f, t)) + 0.22f * Noise(r)); }
        public static AudioClip Brake() { return Get("brake", 1f, (t, i, r) => 0.18f * Sin(2300f, t) * (0.6f + 0.4f * Sin(11f, t)) + 0.04f * Noise(r)); }
        public static AudioClip Crash()
        {
            return Get("crash", 0.6f, (t, i, r) => Mathf.Exp(-7f * t) * (Noise(r) * 0.8f + Sin(70f, t) * 0.5f));
        }
        public static AudioClip Rain()
        {
            float last = 0f;
            return Get("rain", 2f, (t, i, r) => { last = Mathf.Lerp(last, Noise(r), 0.6f); return last * 0.35f; });
        }
        public static AudioClip Beep() { return Get("beep", 0.18f, (t, i, r) => 0.5f * Sin(660f, t) * Mathf.Clamp01((0.18f - t) * 25f)); }
        public static AudioClip Go() { return Get("go", 0.5f, (t, i, r) => 0.5f * Sin(1320f, t) * Mathf.Clamp01((0.5f - t) * 6f)); }
        public static AudioClip Click() { return Get("click", 0.05f, (t, i, r) => 0.35f * Sin(900f, t) * (1f - t * 20f)); }

        /// <summary>Loop musik 8 ketukan x 4 bar: kick, hi-hat, bass, dan arpeggio.</summary>
        public static AudioClip Music(bool race)
        {
            float bpm = race ? 140f : 100f;
            float beat = 60f / bpm;
            float[] roots = race ? new[] { 55f, 55f, 65.41f, 49f } : new[] { 65.41f, 49f, 55f, 43.65f };
            float[] steps = { 1f, 1.5f, 2f, 2.378f, 3f, 2.378f, 2f, 1.5f };
            return Get(race ? "music_race" : "music_menu", beat * 16f, (t, i, r) =>
            {
                int bar = (int)(t / (beat * 4f)) % roots.Length;
                float root = roots[bar];
                float inBeat = t % beat;
                float eighth = t % (beat * 0.5f);
                float kick = Sin(110f * Mathf.Exp(-12f * inBeat) + 45f, inBeat) * Mathf.Exp(-9f * inBeat) * (race ? 0.55f : 0.3f);
                float hat = Noise(r) * Mathf.Exp(-60f * ((t + beat * 0.25f) % (beat * 0.5f))) * (race ? 0.16f : 0.07f);
                float bass = Mathf.Sign(Sin(root, t)) * 0.12f * Mathf.Exp(-5f * eighth);
                int step = (int)(t / (beat * 0.5f)) % steps.Length;
                float lead = Sin(root * 4f * steps[step], t) * 0.13f * Mathf.Exp(-7f * eighth);
                float pad = (Sin(root * 4f, t) + Sin(root * 6f, t)) * 0.04f;
                return kick + hat + bass + lead + pad;
            });
        }
    }
}
