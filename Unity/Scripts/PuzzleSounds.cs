using UnityEngine;

namespace BioChemBitCodec.Unity
{
    /// <summary>Short tones for the puzzle, generated at start so the package needs no audio files.</summary>
    internal sealed class PuzzleSounds
    {
        private const int SampleRate = 44100;

        private readonly AudioSource _source;
        private readonly AudioClip _place = Tones("Place", 0.09f, 523.25f);
        private readonly AudioClip _remove = Tones("Remove", 0.09f, 311.13f);
        private readonly AudioClip _connect = Tones("Connect", 0.06f, 659.25f, 783.99f);
        private readonly AudioClip _solved = Tones("Solved", 0.13f, 523.25f, 659.25f, 783.99f, 1046.5f);

        public PuzzleSounds(GameObject owner)
        {
            _source = owner.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.3f;
        }

        public void Place() => _source.PlayOneShot(_place);
        public void Remove() => _source.PlayOneShot(_remove);
        public void Connect() => _source.PlayOneShot(_connect);
        public void Solved() => _source.PlayOneShot(_solved);

        public void Release()
        {
            foreach (AudioClip clip in new[] { _place, _remove, _connect, _solved }) Object.Destroy(clip);
        }

        // Plays the notes one after the other; each rings on for three note lengths
        private static AudioClip Tones(string name, float noteSeconds, params float[] frequencies)
        {
            int note = (int)(noteSeconds * SampleRate), ring = note * 3;
            var samples = new float[note * (frequencies.Length - 1) + ring];
            for (int n = 0; n < frequencies.Length; n++)
                for (int i = 0; i < ring; i++)
                {
                    float attack = Mathf.Min(1f, i / (0.004f * SampleRate)), fade = 1f - (float)i / ring;
                    float phase = 2f * Mathf.PI * frequencies[n] * i / SampleRate;
                    samples[n * note + i] += 0.35f * attack * fade * fade * (Mathf.Sin(phase) + 0.25f * Mathf.Sin(2f * phase));
                }
            AudioClip clip = AudioClip.Create("BioChemBitCodec " + name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
