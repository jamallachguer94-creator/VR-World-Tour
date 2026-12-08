using UnityEngine;

/// <summary>
/// Generates an original, gentle cosmic ambient soundtrack at runtime.
/// The loop uses warm sustained synth pads, slow major/minor seventh chords
/// and sparse soft chimes. No external music file or third-party recording
/// is required.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class WorldTourAmbientMusic : MonoBehaviour
{
    [Header("Playback")]
    [SerializeField] private bool playAmbientMusic = true;
    [SerializeField, Range(0f, 1f)] private float volume = 0.24f;
    [SerializeField, Range(0.5f, 1f)] private float pitch = 1f;

    private const int SampleRate = 22050;
    private const int Channels = 2;
    private const float LoopSeconds = 24f;
    private const float ChordSeconds = 6f;

    private AudioSource audioSource;
    private AudioClip generatedClip;

    private static readonly float[][] Chords =
    {
        // Dmaj9
        new[] { 146.83f, 185.00f, 220.00f, 277.18f, 329.63f },
        // Bm7
        new[] { 123.47f, 146.83f, 185.00f, 220.00f, 293.66f },
        // Gmaj9
        new[] { 98.00f, 146.83f, 196.00f, 246.94f, 293.66f },
        // Asus4 / Aadd9
        new[] { 110.00f, 146.83f, 164.81f, 220.00f, 246.94f }
    };

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.dopplerLevel = 0f;
        audioSource.volume = volume;
        audioSource.pitch = pitch;

        if (playAmbientMusic)
        {
            generatedClip = CreateAmbientClip();
            audioSource.clip = generatedClip;
        }
    }

    private void Start()
    {
        if (Application.isPlaying && playAmbientMusic &&
            audioSource != null && generatedClip != null)
        {
            audioSource.Play();
        }
    }

    private void OnValidate()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource != null)
        {
            audioSource.volume = volume;
            audioSource.pitch = pitch;
            audioSource.spatialBlend = 0f;
        }
    }

    private void OnDestroy()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
        }

        if (generatedClip != null)
        {
            if (Application.isPlaying)
            {
                Destroy(generatedClip);
            }
            else
            {
                DestroyImmediate(generatedClip);
            }

            generatedClip = null;
        }
    }

    private AudioClip CreateAmbientClip()
    {
        int frameCount = Mathf.RoundToInt(LoopSeconds * SampleRate);
        float[] samples = new float[frameCount * Channels];

        for (int frame = 0; frame < frameCount; frame++)
        {
            float time = (float)frame / SampleRate;
            float pad = GetChordProgression(time);
            float leftBell = GetBellLayer(time, 0.0f);
            float rightBell = GetBellLayer(time, 0.31f);

            // Slow, quiet stereo breathing gives the sustained notes a sense of space.
            float breathing = 0.94f +
                0.06f * Mathf.Sin(2f * Mathf.PI * 0.0833333f * time);

            float left = (pad * 0.29f + leftBell * 0.052f) * breathing;
            float right = (pad * 0.285f + rightBell * 0.052f) * breathing;

            // A barely audible high shimmer, kept well below the musical tones.
            float shimmer = Mathf.Sin(2f * Mathf.PI * QuantizeFrequency(1318.51f) * time) *
                            Mathf.Sin(2f * Mathf.PI * 0.125f * time);
            left += shimmer * 0.0025f;
            right -= shimmer * 0.0025f;

            int sampleIndex = frame * Channels;
            samples[sampleIndex] = Mathf.Clamp(left, -0.85f, 0.85f);
            samples[sampleIndex + 1] = Mathf.Clamp(right, -0.85f, 0.85f);
        }

        AudioClip clip = AudioClip.Create(
            "VRWorldTour_Celestial_Ambience",
            frameCount,
            Channels,
            SampleRate,
            false);

        clip.SetData(samples, 0);
        clip.wrapMode = AudioWrapMode.Loop;
        return clip;
    }

    private static float GetChordProgression(float time)
    {
        float wrappedTime = Mathf.Repeat(time, LoopSeconds);
        int chordIndex = Mathf.FloorToInt(wrappedTime / ChordSeconds) % Chords.Length;
        float positionInChord = wrappedTime - chordIndex * ChordSeconds;
        const float crossfadeSeconds = 1.05f;

        if (positionInChord < crossfadeSeconds)
        {
            int previousChord = (chordIndex + Chords.Length - 1) % Chords.Length;
            float blend = Smooth01(positionInChord / crossfadeSeconds);
            return Mathf.Lerp(
                GetChord(previousChord, time),
                GetChord(chordIndex, time),
                blend);
        }

        if (positionInChord > ChordSeconds - crossfadeSeconds)
        {
            int nextChord = (chordIndex + 1) % Chords.Length;
            float blend = Smooth01(
                (positionInChord - (ChordSeconds - crossfadeSeconds)) /
                crossfadeSeconds);

            return Mathf.Lerp(
                GetChord(chordIndex, time),
                GetChord(nextChord, time),
                blend);
        }

        return GetChord(chordIndex, time);
    }

    private static float GetChord(int chordIndex, float time)
    {
        float[] notes = Chords[chordIndex];
        float value = 0f;

        for (int i = 0; i < notes.Length; i++)
        {
            float frequency = QuantizeFrequency(notes[i]);
            float phase = 2f * Mathf.PI * frequency * time + i * 0.19f;
            float fundamental = Mathf.Sin(phase);
            float overtone = Mathf.Sin(phase * 2f + 0.23f) * 0.16f;
            float slowDrift = 0.92f + 0.08f *
                Mathf.Sin(2f * Mathf.PI * (i + 1) / LoopSeconds * time);

            value += (fundamental + overtone) * slowDrift;
        }

        return value / (notes.Length * 1.16f);
    }

    private static float GetBellLayer(float time, float offset)
    {
        float[] eventTimes = { 2.2f, 7.4f, 13.1f, 19.5f };
        float[] notes = { 659.25f, 783.99f, 587.33f, 880.00f };
        float result = 0f;

        for (int i = 0; i < eventTimes.Length; i++)
        {
            float age = time - eventTimes[i] - offset;
            if (age < 0f || age > 3.8f)
            {
                continue;
            }

            float frequency = QuantizeFrequency(notes[i]);
            float envelope = Mathf.Exp(-age * 1.05f) *
                             (1f - Mathf.Exp(-age * 9f));
            float phase = 2f * Mathf.PI * frequency * age;

            float bell = Mathf.Sin(phase) * 0.72f +
                         Mathf.Sin(phase * 2.756f) * 0.19f +
                         Mathf.Sin(phase * 4.12f) * 0.09f;

            result += bell * envelope;
        }

        return result;
    }

    private static float QuantizeFrequency(float frequency)
    {
        // Frequencies complete an integer number of cycles per loop so the
        // loop boundary has matching oscillator phase.
        return Mathf.Round(frequency * LoopSeconds) / LoopSeconds;
    }

    private static float Smooth01(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }
}
