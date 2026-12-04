using System;
using System.Collections.Generic;
using UnityEngine;

namespace Doudizhu.Audio
{
    public enum DdzSfx
    {
        Click,
        CardSelect,
        Deal,
        PlayCard,
        Pass,
        Bid,
        Bomb,
        Rocket,
        Spring,
        Win,
        Lose,
        TurnAlert,
        AlertLowCards,
        Emote
    }

    /// <summary>
    /// Zero-asset procedural audio synthesizer producing crisp Daoist pentatonic & card-table
    /// AudioClips at startup across PC, Android, iOS, WebGL, and WeChat Mini-Game.
    /// </summary>
    public sealed class DdzSoundEngine : MonoBehaviour
    {
        public bool muted;
        [Range(0f, 1f)] public float volume = 0.65f;

        private AudioSource _source;
        private readonly Dictionary<DdzSfx, AudioClip> _clips = new Dictionary<DdzSfx, AudioClip>();

        private void Awake()
        {
            _source = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            if (Application.isBatchMode) return;

            _clips[DdzSfx.Click] = SynthTone("sfx_click", 0.055f, 660f, 880f, 0.25f, noiseMix: 0.05f);
            _clips[DdzSfx.CardSelect] = SynthTone("sfx_select", 0.045f, 880f, 1174f, 0.22f, noiseMix: 0.12f);
            _clips[DdzSfx.Deal] = SynthArpeggio("sfx_deal", new[] { 392f, 440f, 523.25f, 587.33f }, 0.06f, 0.22f);
            _clips[DdzSfx.PlayCard] = SynthTone("sfx_play", 0.09f, 523.25f, 392f, 0.32f, noiseMix: 0.28f);
            _clips[DdzSfx.Pass] = SynthTone("sfx_pass", 0.12f, 330f, 261.63f, 0.20f, noiseMix: 0.02f);
            _clips[DdzSfx.Bid] = SynthArpeggio("sfx_bid", new[] { 523.25f, 659.25f }, 0.09f, 0.28f);
            _clips[DdzSfx.Bomb] = SynthTone("sfx_bomb", 0.42f, 150f, 42f, 0.55f, noiseMix: 0.65f);
            _clips[DdzSfx.Rocket] = SynthTone("sfx_rocket", 0.55f, 220f, 1280f, 0.50f, noiseMix: 0.45f);
            _clips[DdzSfx.Spring] = SynthArpeggio("sfx_spring", new[] { 523.25f, 587.33f, 659.25f, 783.99f, 1046.5f }, 0.08f, 0.30f);
            _clips[DdzSfx.Win] = SynthArpeggio("sfx_win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.11f, 0.35f);
            _clips[DdzSfx.Lose] = SynthArpeggio("sfx_lose", new[] { 440f, 392f, 329.63f, 261.63f }, 0.13f, 0.28f);
            _clips[DdzSfx.TurnAlert] = SynthTone("sfx_turn", 0.10f, 783.99f, 783.99f, 0.20f, noiseMix: 0f);
            _clips[DdzSfx.AlertLowCards] = SynthArpeggio("sfx_lowcards", new[] { 987.77f, 1318.51f, 987.77f, 1318.51f }, 0.065f, 0.36f);
            _clips[DdzSfx.Emote] = SynthArpeggio("sfx_emote", new[] { 659.25f, 880f, 1174.66f }, 0.055f, 0.28f);
        }

        public void Play(DdzSfx sfx)
        {
            if (muted || _source == null || Application.isBatchMode) return;
            if (_clips.TryGetValue(sfx, out AudioClip clip) && clip != null)
            {
                _source.PlayOneShot(clip, Mathf.Clamp01(volume));
            }
        }

        private static AudioClip SynthTone(string name, float duration, float fStart, float fEnd, float gain, float noiseMix)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(64, Mathf.CeilToInt(sampleRate * duration));
            float[] data = new float[count];
            var rng = new System.Random(name.GetHashCode());
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float freq = Mathf.Lerp(fStart, fEnd, u);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, u * 12f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - u, 1.8f);
                float tone = Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Clamp((tone * (1f - noiseMix) + noise * noiseMix) * env * gain, -1f, 1f);
            }
            var clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthArpeggio(string name, float[] freqs, float noteDur, float gain)
        {
            const int sampleRate = 22050;
            int noteSamples = Mathf.Max(64, Mathf.CeilToInt(sampleRate * noteDur));
            int total = noteSamples * freqs.Length;
            float[] data = new float[total];
            for (int n = 0; n < freqs.Length; n++)
            {
                float f = freqs[n];
                int baseIdx = n * noteSamples;
                for (int i = 0; i < noteSamples; i++)
                {
                    float u = (float)i / noteSamples;
                    float env = Mathf.Sin(Mathf.Min(1f, u * 10f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - u, 1.5f);
                    float phase = 2f * Mathf.PI * f * i / sampleRate;
                    // Guzheng-like plucked harmonic decay
                    float val = (Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f) * (1f - u) + 0.15f * Mathf.Sin(phase * 3f) * (1f - u)) * env * gain;
                    data[baseIdx + i] = Mathf.Clamp(val, -1f, 1f);
                }
            }
            var clip = AudioClip.Create(name, total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
