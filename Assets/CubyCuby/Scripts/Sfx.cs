using UnityEngine;

namespace CubyCuby
{
    /// Sonidos PROVISIONALES, sintetizados al arrancar. Los definitivos los pone el colaborador de audio.
    public class Sfx : MonoBehaviour
    {
        private const int Rate = 22050;

        public bool Enabled = true, QuietHammers;
        private AudioSource source;
        private AudioClip pop, thud, clean, buy, done, power, no;
        private float nextPop, nextTick, nextHammer;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            pop = Make(0.07f, 520f, 170f, 0.12f);
            thud = Make(0.16f, 150f, 55f, 0.2f);
            clean = Make(0.16f, 700f, 1150f, 0f);
            buy = Make(0.18f, 420f, 840f, 0f);
            done = Make(0.9f, 392f, 1046f, 0f);
            power = Make(0.4f, 260f, 780f, 0.15f);
            no = Make(0.12f, 190f, 140f, 0.05f);
        }

        /// Cuantos mas pulsadores, mas grave y mas lleno.
        public void Press(float side)
        {
            if (Time.unscaledTime < nextPop) return;
            nextPop = Time.unscaledTime + 0.03f;
            Play(pop, 0.35f, Mathf.Lerp(1.25f, 0.6f, Mathf.InverseLerp(1f, 30f, side)));
            if (side >= 4f) Play(thud, Mathf.Lerp(0.2f, 0.7f, Mathf.InverseLerp(4f, 38f, side)), 1f);
        }

        public void Tick() { if (Time.unscaledTime < nextTick) return; nextTick = Time.unscaledTime + 0.05f; Play(pop, 0.07f, 1.5f); }

        /// Muy flojo: suenan sin parar. Se quita aparte en las opciones.
        public void Hammer()
        {
            if (QuietHammers || Time.unscaledTime < nextHammer) return;
            nextHammer = Time.unscaledTime + 0.09f;
            Play(pop, 0.035f, 1.7f);
        }

        public void Clean() => Play(clean, 0.16f, 1f);
        public void Buy() => Play(buy, 0.35f, 1f);
        public void Done() => Play(done, 0.45f, 1f);
        public void Power() => Play(power, 0.3f, 1f);
        public void No() => Play(no, 0.4f, 1f);

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (!Enabled) return;
            source.pitch = pitch * Random.Range(0.95f, 1.05f);
            source.PlayOneShot(clip, volume);
        }

        private static AudioClip Make(float seconds, float from, float to, float noise)
        {
            int count = (int)(Rate * seconds);
            var data = new float[count];
            var random = new System.Random(7);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                phase += Mathf.Lerp(from, to, t) / Rate;
                float tone = Mathf.Sin(phase * 2f * Mathf.PI), hiss = (float)random.NextDouble() * 2f - 1f;
                data[i] = Mathf.Lerp(tone, hiss, noise) * (1f - t) * (1f - t) * Mathf.Min(1f, i / 60f) * 0.8f;
            }
            var clip = AudioClip.Create("sfx", count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
