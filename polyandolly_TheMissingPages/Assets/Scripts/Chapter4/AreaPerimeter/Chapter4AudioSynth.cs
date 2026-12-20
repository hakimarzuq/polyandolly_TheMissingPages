using System;
using UnityEngine;
using PolyAndOlly.Audio;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Generator audio prosedural ringan untuk SFX Chapter 4 & 5 Revisi.
    /// Otomatis memprioritaskan aset WAV berkualitas tinggi dari AudioLibrary jika tersedia.
    /// </summary>
    public static class Chapter4AudioSynth
    {
        private const int SampleRate = 44100;

        private static AudioClip _pencilSelectClip;
        private static AudioClip _chalkSuccessClip;
        private static AudioClip _chalkWrongClip;
        private static AudioClip _fencePopClip;
        private static AudioClip _waterGrowClip;
        private static AudioClip _phaseCompleteClip;
        private static AudioClip _stonePlaceClip;
        private static AudioClip _backspaceClip;
        private static AudioClip _airPumpClip;
        private static AudioClip _steamExhaustClip;
        private static AudioClip _catapultSnapClip;
        private static AudioClip _cardboardBounceClip;

        public static AudioClip GetPencilSelectClip()
        {
            AudioClip libClip = Application.isPlaying ? AudioManager.Library?.ch4PencilSelect?.GetFirstValidClip() : null;
            if (libClip != null) return libClip;
            if (_pencilSelectClip == null)
            {
                _pencilSelectClip = CreateClip("SFX_Ch4_PencilSelect", 0.09f, (t, dur) =>
                {
                    float env = Mathf.Exp(-t * 38f);
                    float scratch = Mathf.Sin(2f * Mathf.PI * (720f + 420f * (t / dur)) * t);
                    float tick = Mathf.Sin(2f * Mathf.PI * 1240f * t) * 0.45f;
                    return (scratch * 0.65f + tick) * env * 0.35f;
                });
            }
            return _pencilSelectClip;
        }

        public static AudioClip GetChalkSuccessClip()
        {
            AudioClip libClip = Application.isPlaying ? AudioManager.Library?.sharedSuccess?.GetFirstValidClip() : null;
            if (libClip != null) return libClip;
            if (_chalkSuccessClip == null)
            {
                _chalkSuccessClip = CreateClip("SFX_Ch4_ChalkSuccess", 0.48f, (t, dur) =>
                {
                    // Dua nada ceria C5 -> G5
                    float n1 = t < 0.14f ? Mathf.Sin(2f * Mathf.PI * 523.25f * t) * Mathf.Exp(-t * 14f) : 0f;
                    float t2 = Mathf.Max(0f, t - 0.11f);
                    float n2 = t >= 0.11f
                        ? (Mathf.Sin(2f * Mathf.PI * 783.99f * t2) + 0.35f * Mathf.Sin(2f * Mathf.PI * 1567.98f * t2)) * Mathf.Exp(-t2 * 7.5f)
                        : 0f;
                    return (n1 * 0.55f + n2 * 0.75f) * 0.42f;
                });
            }
            return _chalkSuccessClip;
        }

        public static AudioClip GetChalkWrongClip()
        {
            AudioClip libClip = Application.isPlaying ? AudioManager.Library?.sharedError?.GetFirstValidClip() : null;
            if (libClip != null) return libClip;
            if (_chalkWrongClip == null)
            {
                _chalkWrongClip = CreateClip("SFX_Ch4_ChalkWrong", 0.30f, (t, dur) =>
                {
                    float freq = Mathf.Lerp(235f, 165f, t / dur);
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur));
                    float tone = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * (freq * 1.41f) * t);
                    return tone * env * 0.28f;
                });
            }
            return _chalkWrongClip;
        }

        public static AudioClip GetFencePopClip()
        {
            AudioClip libClip = Application.isPlaying ? AudioManager.Library?.ch4FencePop?.GetFirstValidClip() : null;
            if (libClip != null) return libClip;
            if (_fencePopClip == null)
            {
                _fencePopClip = CreateClip("SFX_Ch4_FencePop", 0.12f, (t, dur) =>
                {
                    float env = Mathf.Exp(-t * 32f);
                    float pitch = Mathf.Lerp(320f, 520f, Mathf.Min(1f, t * 18f));
                    float wood = Mathf.Sin(2f * Mathf.PI * pitch * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * (pitch * 2.1f) * t);
                    return wood * env * 0.42f;
                });
            }
            return _fencePopClip;
        }

        public static AudioClip GetWaterGrowClip()
        {
            AudioClip libClip = Application.isPlaying ? AudioManager.Library?.ch4WaterGrow?.GetFirstValidClip() : null;
            if (libClip != null) return libClip;
            if (_waterGrowClip == null)
            {
                _waterGrowClip = CreateClip("SFX_Ch4_WaterGrow", 0.17f, (t, dur) =>
                {
                    float p = t / dur;
                    float bubbleFreq = Mathf.Lerp(420f, 960f, p);
                    float chimeFreq = 880f;
                    float env = Mathf.Exp(-t * 16f);
                    float sig = Mathf.Sin(2f * Mathf.PI * bubbleFreq * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * chimeFreq * t) * 0.4f;
                    return sig * env * 0.35f;
                });
            }
            return _waterGrowClip;
        }

        public static AudioClip GetPhaseCompleteClip()
        {
            AudioClip libClip = Application.isPlaying ? AudioManager.Library?.sharedPhaseFanfare?.GetFirstValidClip() : null;
            if (libClip != null) return libClip;
            if (_phaseCompleteClip == null)
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
                _phaseCompleteClip = CreateClip("SFX_Ch4_PhaseComplete", 0.72f, (t, dur) =>
                {
                    float sum = 0f;
                    for (int i = 0; i < notes.Length; i++)
                    {
                        float start = i * 0.11f;
                        if (t < start) continue;
                        float localT = t - start;
                        float env = Mathf.Exp(-localT * 6.5f);
                        sum += Mathf.Sin(2f * Mathf.PI * notes[i] * localT) * env;
                    }
                    return Mathf.Clamp(sum * 0.28f, -0.9f, 0.9f);
                });
            }
            return _phaseCompleteClip;
        }

        public static AudioClip GetStonePlaceClip()
        {
            AudioClip libClip = Application.isPlaying ? AudioManager.Library?.ch4StonePlace?.GetFirstValidClip() : null;
            if (libClip != null) return libClip;
            if (_stonePlaceClip == null)
            {
                _stonePlaceClip = CreateClip("SFX_Ch4_StonePlace", 0.13f, (t, dur) =>
                {
                    float env = Mathf.Exp(-t * 28f);
                    float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 115f, t / dur) * t);
                    float knock = Mathf.Sin(2f * Mathf.PI * 390f * t) * 0.35f;
                    return (thud * 0.8f + knock) * env * 0.45f;
                });
            }
            return _stonePlaceClip;
        }

        public static AudioClip GetBackspaceClip()
        {
            AudioClip libClip = Application.isPlaying ? AudioManager.Library?.ch4Backspace?.GetFirstValidClip() : null;
            if (libClip != null) return libClip;
            if (_backspaceClip == null)
            {
                _backspaceClip = CreateClip("SFX_Ch4_Backspace", 0.08f, (t, dur) =>
                {
                    float env = Mathf.Exp(-t * 40f);
                    float freq = Mathf.Lerp(620f, 340f, t / dur);
                    return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.32f;
                });
            }
            return _backspaceClip;
        }

        public static AudioClip GetAirPumpClip()
        {
            if (_airPumpClip == null)
            {
                _airPumpClip = CreateClip("SFX_Ch4_AirPump", 0.22f, (t, dur) =>
                {
                    float p = t / dur;
                    float freq = Mathf.Lerp(140f, 360f, p);
                    float swoosh = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.55f;
                    float puff = (Mathf.PerlinNoise(t * 260f, 0.5f) * 2f - 1f) * 0.35f;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(p)) * Mathf.Exp(-t * 4.5f);
                    return (swoosh + puff) * env * 0.50f;
                });
            }
            return _airPumpClip;
        }

        public static AudioClip GetSteamExhaustClip()
        {
            if (_steamExhaustClip == null)
            {
                System.Random rng = new System.Random(4091);
                float[] noise = new float[Mathf.RoundToInt(0.95f * SampleRate)];
                float prev = 0f;
                for (int i = 0; i < noise.Length; i++)
                {
                    float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                    prev = prev * 0.55f + white * 0.45f; // smoothed hissing band
                    noise[i] = prev;
                }

                _steamExhaustClip = CreateClip("SFX_Ch4_SteamExhaust_PSSHHH", 0.95f, (t, dur) =>
                {
                    int idx = Mathf.Clamp(Mathf.FloorToInt(t * SampleRate), 0, noise.Length - 1);
                    float env = Mathf.Min(1f, t * 42f) * Mathf.Exp(-t * 2.8f);
                    float whistle = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(920f, 410f, t / dur) * t) * 0.14f;
                    return (noise[idx] * 0.85f + whistle) * env * 0.62f;
                });
            }
            return _steamExhaustClip;
        }

        public static AudioClip GetCatapultSnapLaunchClip()
        {
            if (_catapultSnapClip == null)
            {
                _catapultSnapClip = CreateClip("SFX_Ch4_CatapultSnapLaunch", 0.55f, (t, dur) =>
                {
                    float p = t / dur;
                    float thwack = t < 0.08f ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 72f, t / 0.08f) * t) * Mathf.Exp(-t * 26f) : 0f;
                    float whooshFreq = Mathf.Lerp(180f, 640f, p);
                    float whoosh = Mathf.Sin(2f * Mathf.PI * whooshFreq * t) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(p)) * 0.55f;
                    return (thwack * 0.9f + whoosh) * 0.58f;
                });
            }
            return _catapultSnapClip;
        }

        public static AudioClip GetCardboardBounceClip()
        {
            if (_cardboardBounceClip == null)
            {
                _cardboardBounceClip = CreateClip("SFX_Ch4_CardboardBounce", 0.24f, (t, dur) =>
                {
                    float p = t / dur;
                    float freq = Mathf.Lerp(165f, 78f, p);
                    float env = Mathf.Exp(-t * 16f);
                    float body = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 245f * t);
                    return body * env * 0.55f;
                });
            }
            return _cardboardBounceClip;
        }

        private static AudioClip CreateClip(string clipName, float durationSeconds, Func<float, float, float> sampleFunc)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(durationSeconds * SampleRate));
            float[] data = new float[totalSamples];
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                data[i] = Mathf.Clamp(sampleFunc(t, durationSeconds), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
