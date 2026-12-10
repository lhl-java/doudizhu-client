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
    /// Zero-asset procedural audio synthesizer with logical audio buses (Master/UI/SFX/Voice),
    /// quadratic perceptual loudness mapping, voice pooling, and subtle pitch jitter.
    /// </summary>
    public sealed class DdzSoundEngine : MonoBehaviour
    {
        public enum AudioBus { UI, Sfx, Voice }

        public bool muted;
        [Range(0f, 1f)] public float volume = 0.65f;
        [Range(0f, 1f)] public float uiBusScale = 0.85f;
        [Range(0f, 1f)] public float sfxBusScale = 1.0f;
        [Range(0f, 1f)] public float voiceBusScale = 1.0f;

        private const int PoolSize = 4;
        private readonly AudioSource[] _pool = new AudioSource[PoolSize];
        private int _poolCursor;
        private readonly Dictionary<DdzSfx, AudioClip> _clips = new Dictionary<DdzSfx, AudioClip>();
        private float _duckTimer;

        private void Awake()
        {
            muted = PlayerPrefs.GetInt("ddz_audio_muted", 0) == 1;
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat("ddz_audio_vol", 0.65f));

            var primary = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            _pool[0] = primary;
            for (int i = 1; i < PoolSize; i++)
            {
                _pool[i] = gameObject.AddComponent<AudioSource>();
            }
            for (int i = 0; i < PoolSize; i++)
            {
                _pool[i].playOnAwake = false;
                _pool[i].spatialBlend = 0f;
            }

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

        private void Update()
        {
            if (_duckTimer > 0f) _duckTimer = Mathf.Max(0f, _duckTimer - Time.unscaledDeltaTime);
        }

        public void SetMuted(bool isMuted)
        {
            muted = isMuted;
            PlayerPrefs.SetInt("ddz_audio_muted", muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void SetVolume(float newVol)
        {
            volume = Mathf.Clamp01(newVol);
            PlayerPrefs.SetFloat("ddz_audio_vol", volume);
            PlayerPrefs.Save();
        }

        public void Play(DdzSfx sfx)
        {
            if (muted || Application.isBatchMode) return;
            if (!_clips.TryGetValue(sfx, out AudioClip clip) || clip == null) return;

            AudioSource src = _pool[_poolCursor % PoolSize];
            _poolCursor++;
            if (src == null) return;

            AudioBus bus = ResolveBus(sfx);
            float busGain = bus == AudioBus.UI ? uiBusScale : (bus == AudioBus.Voice ? voiceBusScale : sfxBusScale);
            // Quadratic curve approximates perceptual decibel slider linearity cleanly without an AudioMixer dependency.
            float masterGain = Mathf.Clamp01(volume);
            float gain = (masterGain * masterGain) * (busGain * busGain);

            bool isHeavyStinger = sfx == DdzSfx.Bomb || sfx == DdzSfx.Rocket || sfx == DdzSfx.Spring || sfx == DdzSfx.Win;
            if (isHeavyStinger) _duckTimer = 0.45f;
            else if (_duckTimer > 0f && bus == AudioBus.UI) gain *= 0.65f;

            bool varyPitch = sfx == DdzSfx.Click || sfx == DdzSfx.CardSelect || sfx == DdzSfx.Deal || sfx == DdzSfx.PlayCard;
            src.pitch = varyPitch ? UnityEngine.Random.Range(0.95f, 1.05f) : 1.0f;
            if (varyPitch) gain *= UnityEngine.Random.Range(0.92f, 1.02f);

            src.PlayOneShot(clip, Mathf.Clamp01(gain));
        }

        private static AudioBus ResolveBus(DdzSfx sfx)
        {
            switch (sfx)
            {
                case DdzSfx.Click:
                case DdzSfx.CardSelect:
                case DdzSfx.TurnAlert:
                    return AudioBus.UI;
                case DdzSfx.Bid:
                case DdzSfx.Pass:
                case DdzSfx.Emote:
                case DdzSfx.AlertLowCards:
                    return AudioBus.Voice;
                default:
                    return AudioBus.Sfx;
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
