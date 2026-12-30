using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace NOSim.Core
{
    public enum SoundCue { Lock, LockLost, LaunchRefused, Handoff, Loft }

    /// <summary>The sounds of core.md, "Sounds". We calculate them, so the mod has no sound files.</summary>
    public static class Sounds
    {
        private const int Rate = 44100;
        private const float Attack = 0.003f, Release = 0.012f;
        private const float GrowlRate = 30f; // The growl changes its volume 30 times per second.

        /// <summary>One part of a sound. The frequency goes from Start to End.</summary>
        private struct Note
        {
            internal float Start, End, Seconds, Level;
            internal bool Growl;
        }

        private static readonly Dictionary<SoundCue, Note[]> notes = new Dictionary<SoundCue, Note[]>
        {
            [SoundCue.Lock] = new[] { new Note { Start = 430f, End = 430f, Seconds = 0.22f, Level = 0.32f, Growl = true } },
            [SoundCue.LockLost] = new[] { new Note { Start = 270f, End = 180f, Seconds = 0.26f, Level = 0.32f, Growl = true } },
            [SoundCue.LaunchRefused] = new[] { Tone(330f, 0.07f, 0.3f), Silence(0.05f), Tone(330f, 0.07f, 0.3f) },
            [SoundCue.Handoff] = new[] { Tone(990f, 0.09f, 0.25f), Silence(0.035f), Tone(1320f, 0.09f, 0.25f) },
            [SoundCue.Loft] = new[] { new Note { Start = 620f, End = 1100f, Seconds = 0.16f, Level = 0.3f }, Silence(0.05f), new Note { Start = 620f, End = 1100f, Seconds = 0.16f, Level = 0.3f } }
        };

        private static readonly Dictionary<SoundCue, AudioClip> clips = new Dictionary<SoundCue, AudioClip>();
        private static readonly Dictionary<SoundCue, ConfigEntry<float>> volumes = new Dictionary<SoundCue, ConfigEntry<float>>();

        private static Note Tone(float frequency, float seconds, float level) => new Note { Start = frequency, End = frequency, Seconds = seconds, Level = level };
        private static Note Silence(float seconds) => new Note { Seconds = seconds };

        internal static void AddVolume(SoundCue cue, ConfigEntry<float> volume)
        {
            volumes[cue] = volume;
            volume.SettingChanged += (sender, args) => clips.Remove(cue); // The volume is part of the sound.
        }

        public static void Play(SoundCue cue)
        {
            if (volumes[cue].Value <= 0f || SoundManager.i == null) return;
            if (!clips.TryGetValue(cue, out AudioClip clip) || clip == null) clips[cue] = clip = Create(cue);
            SoundManager.PlayInterfaceOneShot(clip);
        }

        private static AudioClip Create(SoundCue cue)
        {
            List<float> samples = new List<float>();
            foreach (Note note in notes[cue]) Add(samples, note, volumes[cue].Value);
            AudioClip clip = AudioClip.Create($"NOSim {cue}", samples.Count, 1, Rate, false);
            clip.SetData(samples.ToArray(), 0);
            clip.hideFlags = HideFlags.HideAndDontSave;
            return clip;
        }

        private static void Add(List<float> samples, Note note, float volume)
        {
            int count = Mathf.RoundToInt(note.Seconds * Rate);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float time = (float)i / Rate;
                phase += Mathf.Lerp(note.Start, note.End, (float)i / count) / Rate;
                float wave = Mathf.Sin(2f * Mathf.PI * (phase % 1f));
                if (note.Growl) wave = (float)System.Math.Tanh(3f * wave) * 0.75f * (0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * GrowlRate * time));
                samples.Add(wave * note.Level * volume * Mathf.Clamp01(time / Attack) * Mathf.Clamp01((note.Seconds - time) / Release));
            }
        }
    }
}