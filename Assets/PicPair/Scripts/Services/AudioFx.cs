using System;
using System.Collections.Generic;
using PicPair.Game;
using UnityEngine;

namespace PicPair.Services
{
    public enum Sfx { Click, Hover, Select, Match, Error, OhNo, Shuffle, Hint, Freeze, Win, Lose, Star, Tick, Pop, Whoosh, Ice }

    /// <summary>
    /// All sounds are synthesised at startup (no audio files needed). Swap in real clips later by
    /// assigning <see cref="Override"/>.
    /// </summary>
    public sealed class AudioFx : MonoBehaviour
    {
        /// <summary>Clips are made at the device output rate so nothing gets resampled (Macs often run at 48 kHz).</summary>
        private static int Rate = 44100;
        public static AudioFx Instance { get; private set; }
        public static readonly Dictionary<Sfx, AudioClip> Override = new Dictionary<Sfx, AudioClip>();

        private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        private AudioSource[] voices;
        private int nextVoice;
        private AudioSource music;
        private float lastHover;

        public static void Create(Transform parent)
        {
            if (Instance != null) return;
            var go = new GameObject("[Audio]");
            go.transform.SetParent(parent, false);
            Instance = go.AddComponent<AudioFx>();
            Instance.Build();
        }

        private void Build()
        {
            int outRate = AudioSettings.outputSampleRate;
            Rate = outRate >= 8000 ? outRate : 44100;
            voices = new AudioSource[10];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = MusicVolume;
            music.priority = 0; // never let a burst of effects steal the music voice
            music.playOnAwake = false;

            clips[Sfx.Click] = Make("click", 0.06f, t => Tone(t, 900, 0.06f, 0.5f) * Env(t, 0.002f, 0.06f));
            clips[Sfx.Hover] = Make("hover", 0.03f, t => Tone(t, 1500, 0, 0.15f) * Env(t, 0.002f, 0.03f));
            clips[Sfx.Select] = Make("select", 0.09f, t => Tone(t, t < 0.04f ? 660 : 990, 0.1f, 0.45f) * Env(t, 0.003f, 0.09f));
            clips[Sfx.Pop] = Make("pop", 0.08f, t => Tone(t, 400 + 1200 * t / 0.08f, 0, 0.5f) * Env(t, 0.002f, 0.08f));
            clips[Sfx.Match] = Make("match", 0.42f, t =>
                Bell(t, 1046.5f, 0f) + Bell(t, 1318.5f, 0.06f) + Bell(t, 1568f, 0.12f));
            clips[Sfx.Error] = Make("error", 0.2f, t => Square(t, 150) * 0.25f * Env(t, 0.005f, 0.2f) + Square(t, 156) * 0.2f * Env(t, 0.005f, 0.2f));
            // Drop the original game's clip at Resources/PicPair/Audio/OhNo to override this fallback.
            clips[Sfx.OhNo] = Resources.Load<AudioClip>("PicPair/Audio/OhNo") ?? clips[Sfx.Error];
            clips[Sfx.Shuffle] = Make("shuffle", 0.45f, t => Noise() * 0.35f * Mathf.Sin(Mathf.PI * t / 0.45f) * (0.5f + 0.5f * Mathf.Sin(t * 60)));
            clips[Sfx.Whoosh] = Make("whoosh", 0.3f, t => Noise() * 0.25f * Mathf.Sin(Mathf.PI * t / 0.3f));
            clips[Sfx.Hint] = Make("hint", 0.5f, t => Bell(t, 1760, 0) * 0.7f + Bell(t, 2349, 0.12f) * 0.7f);
            clips[Sfx.Freeze] = Make("freeze", 0.8f, t =>
            {
                float s = 0;
                for (int k = 0; k < 6; k++) s += Bell(t, 2000 + k * 370, k * 0.08f) * 0.35f;
                return s;
            });
            clips[Sfx.Ice] = Make("ice", 0.25f, t => (Noise() * 0.4f + Tone(t, 2600, 0, 0.2f)) * Env(t, 0.001f, 0.25f));
            clips[Sfx.Star] = Make("star", 0.5f, t => Bell(t, 1568, 0) + Bell(t, 3136, 0.02f) * 0.4f);
            clips[Sfx.Tick] = Make("tick", 0.05f, t => Tone(t, 1200, 0, 0.3f) * Env(t, 0.001f, 0.05f));
            clips[Sfx.Win] = Make("win", 1.3f, t =>
                Pluck(t, 523.25f, 0f) + Pluck(t, 659.25f, 0.12f) + Pluck(t, 783.99f, 0.24f) + Pluck(t, 1046.5f, 0.36f) * 1.2f + Pluck(t, 783.99f, 0.36f) * 0.6f);
            clips[Sfx.Lose] = Make("lose", 1.0f, t =>
                Pluck(t, 392f, 0f) + Pluck(t, 329.63f, 0.2f) + Pluck(t, 261.63f, 0.4f) * 1.2f);

            music.clip = MakeMusic();
        }

        public static void Play(Sfx sfx, float pitch = 1f, float volume = 1f)
        {
            if (Instance == null || !SaveSystem.Data.sound) return;
            Instance.PlayInternal(sfx, null, pitch, volume);
        }

        /// <summary>Uses an image pack's sound override when present, falling back to the game's usual sound.</summary>
        public static void PlayForSelectedPack(Sfx sfx, float pitch = 1f, float volume = 1f)
        {
            if (Instance == null || !SaveSystem.Data.sound) return;
            Instance.PlayInternal(sfx, Pictures.PackSound(SaveSystem.Data.photoSet, sfx), pitch, volume);
        }

        private void PlayInternal(Sfx sfx, AudioClip packClip, float pitch, float volume)
        {
            if (sfx == Sfx.Hover)
            {
                if (Time.unscaledTime - lastHover < 0.05f) return;
                lastHover = Time.unscaledTime;
            }
            var clip = packClip;
            if (clip == null && !Override.TryGetValue(sfx, out clip) && !clips.TryGetValue(sfx, out clip)) return;
            var v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.pitch = pitch;
            v.volume = volume;
            v.clip = clip;
            v.Play();
        }

        public static void RefreshMusic()
        {
            if (Instance == null) return;
            var m = Instance.music;
            if (SaveSystem.Data.music) { if (!m.isPlaying) m.Play(); }
            else m.Stop();
        }

        public static void MusicDuck(bool duck)
        {
            if (Instance == null) return;
            Instance.music.volume = duck ? MusicDuckVolume : MusicVolume;
        }

        /// <summary>
        /// Music volume. The clip itself is normalised to <see cref="MusicPeak"/>, so this sits the tune
        /// roughly 8 dB behind the effects on a phone speaker: clearly audible, but effects still cut through.
        /// </summary>
        private const float MusicVolume = 0.75f;
        private const float MusicDuckVolume = 0.3f;
        private const float MusicPeak = 0.9f;

        // ------------------------------------------------------------ synthesis

        private static readonly System.Random Rng = new System.Random(7);
        private static float Noise() => (float)(Rng.NextDouble() * 2 - 1);
        private static float Tone(float t, float f, float harmonic, float amp) =>
            amp * (Mathf.Sin(2 * Mathf.PI * f * t) + harmonic * Mathf.Sin(4 * Mathf.PI * f * t));
        private static float Square(float t, float f) => Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t));
        private static float Env(float t, float attack, float length) =>
            t < attack ? t / attack : Mathf.Clamp01(1 - (t - attack) / Mathf.Max(0.0001f, length - attack));

        private static float Bell(float t, float f, float start)
        {
            float u = t - start;
            if (u < 0) return 0;
            float e = Mathf.Exp(-u * 9f) * Mathf.Min(1, u * 400);
            return 0.3f * e * (Mathf.Sin(2 * Mathf.PI * f * u) + 0.35f * Mathf.Sin(2 * Mathf.PI * f * 2.76f * u));
        }

        private static float Pluck(float t, float f, float start)
        {
            float u = t - start;
            if (u < 0) return 0;
            float e = Mathf.Exp(-u * 4f) * Mathf.Min(1, u * 300);
            float tri = Mathf.PingPong(u * f * 2, 1) * 2 - 1;
            return 0.22f * e * (tri * 0.6f + Mathf.Sin(2 * Mathf.PI * f * u) * 0.4f);
        }

        private static AudioClip Make(string name, float seconds, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float fade = Mathf.Clamp01((n - i) / (Rate * 0.01f));
                data[i] = Mathf.Clamp(f(t) * fade, -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>A calm, looping pentatonic tune: 8 bars at 88 BPM, melody in quarter notes.</summary>
        private static AudioClip MakeMusic()
        {
            const float bpm = 88f;
            float beat = 60f / bpm;
            int bars = 8;
            float seconds = bars * 4 * beat;
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];

            float[] scale = { 261.63f, 293.66f, 329.63f, 392f, 440f, 523.25f };
            int[] melody = { 0, 2, 4, 2, 3, 2, 1, -1, 2, 3, 4, 5, 4, 2, 3, -1, 4, 3, 2, 0, 1, 2, 0, -1, 2, 4, 5, 4, 3, 1, 0, -1 };
            float[] bass = { 130.81f, 110f, 87.31f, 98f, 130.81f, 110f, 87.31f, 98f };
            float[][] chords =
            {
                new[] { 261.63f, 329.63f, 392f }, new[] { 220f, 261.63f, 329.63f },
                new[] { 174.61f, 220f, 261.63f }, new[] { 196f, 246.94f, 293.66f }
            };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float s = 0;
                // melody: quarter notes, one octave up (C5-C6) so phone speakers, which barely reproduce
                // anything under ~400 Hz, can actually play it
                int step = (int)(t / beat);
                int note = melody[step % melody.Length];
                float u = t - step * beat;
                if (note >= 0) s += Pluck(u, scale[note] * 2f, 0) * 0.55f;
                // bass: quarter notes
                int bstep = (int)(t / beat);
                float bu = t - bstep * beat;
                float bf = bass[(bstep / 4) % bass.Length];
                // overtones let small speakers "imply" the low note even when the fundamental is lost
                float bw = Mathf.Sin(2 * Mathf.PI * bf * bu) + 0.6f * Mathf.Sin(4 * Mathf.PI * bf * bu) + 0.3f * Mathf.Sin(6 * Mathf.PI * bf * bu);
                s += 0.2f * Mathf.Exp(-bu * 2.5f) * Mathf.Min(1, bu * 200) * bw;
                // pad, an octave up for the same reason
                var chord = chords[(bstep / 4) % chords.Length];
                foreach (var cf in chord) s += 0.025f * Mathf.Sin(4 * Mathf.PI * cf * t);
                // very soft shaker on the off-beats
                int half = (int)(t / (beat / 2));
                float hu = t - half * (beat / 2);
                if (half % 2 == 1) s += Noise() * 0.02f * Mathf.Exp(-hu * 40f);
                data[i] = s;
            }
            // normalise: the raw mix peaks around 0.4, which left the music far quieter than the effects
            float peak = 0f;
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float gain = peak > 0.0001f ? MusicPeak / peak : 1f;
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i] * gain, -1f, 1f);
            var clip = AudioClip.Create("music", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
