using UnityEngine;

namespace FlagQuiz
{
    /// <summary>Sound effects and a music loop made in code, so no audio files are needed.</summary>
    public static class SynthSounds
    {
        private const int Rate = 22050;

        public static AudioClip Click()
        {
            var data = Buffer(0.07f);
            Tone(data, 0f, 0.07f, 880f, 0.5f, 0.002f);
            return Clip("Click", data);
        }

        public static AudioClip Correct()
        {
            var data = Buffer(0.4f);
            Tone(data, 0f, 0.14f, 659.25f, 0.45f, 0.005f);   // E5
            Tone(data, 0.1f, 0.3f, 987.77f, 0.45f, 0.005f);  // B5
            return Clip("Correct", data);
        }

        public static AudioClip Wrong()
        {
            var data = Buffer(0.4f);
            Tone(data, 0f, 0.2f, 196f, 0.5f, 0.005f);
            Tone(data, 0.15f, 0.25f, 146.83f, 0.55f, 0.005f);
            return Clip("Wrong", data);
        }

        public static AudioClip StageClear()
        {
            var data = Buffer(1.1f);
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < notes.Length; i++)
            {
                float length = i == notes.Length - 1 ? 0.7f : 0.25f;
                Tone(data, i * 0.13f, length, notes[i], 0.4f, 0.005f);
            }
            return Clip("StageClear", data);
        }

        /// <summary>A calm 24 second loop: C, A minor, F and G, played twice.</summary>
        public static AudioClip Music()
        {
            const float beat = 0.75f;
            float[][] chords =
            {
                new[] { 261.63f, 329.63f, 392f },    // C
                new[] { 220f, 261.63f, 329.63f },    // Am
                new[] { 174.61f, 220f, 261.63f },    // F
                new[] { 196f, 246.94f, 293.66f }     // G
            };
            int[] pattern = { 0, 1, 2, 1, 0, 2, 1, 2 };

            var data = Buffer(beat * 4 * chords.Length * 2);
            for (int bar = 0; bar < chords.Length * 2; bar++)
            {
                float[] chord = chords[bar % chords.Length];
                float start = bar * beat * 4;

                foreach (float note in chord) Tone(data, start, beat * 4.5f, note, 0.07f, 0.6f);
                Tone(data, start, beat * 3.5f, chord[0] / 2f, 0.16f, 0.05f);

                for (int step = 0; step < pattern.Length; step++)
                {
                    // The second time round plays an octave higher, for variety.
                    float octave = bar >= chords.Length && step % 2 == 0 ? 4f : 2f;
                    Tone(data, start + step * beat / 2f, 0.5f,
                        chord[pattern[step]] * octave, 0.09f, 0.01f);
                }
            }
            return Clip("Music", data);
        }

        private static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        // Adds a soft sine note. Tails wrap to the start, which keeps the music loop seamless.
        private static void Tone(float[] data, float start, float length, float frequency,
            float volume, float attack)
        {
            int first = (int)(start * Rate);
            int count = (int)(length * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float fadeOut = 1f - i / (float)count;
                float envelope = Mathf.Min(1f, t / attack) * fadeOut * fadeOut;
                float phase = 2f * Mathf.PI * frequency * t;
                float wave = Mathf.Sin(phase) + 0.25f * Mathf.Sin(2f * phase);
                data[(first + i) % data.Length] += wave * envelope * volume;
            }
        }

        private static AudioClip Clip(string name, float[] data)
        {
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);

            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
