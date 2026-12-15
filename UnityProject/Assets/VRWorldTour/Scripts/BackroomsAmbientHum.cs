using UnityEngine;

/// <summary>Creates a quiet original fluorescent-room hum at runtime.</summary>
[DisallowMultipleComponent]
public sealed class BackroomsAmbientHum : MonoBehaviour
{
    [SerializeField, Range(0f, 0.25f)] private float volume = 0.055f;
    private AudioClip runtimeClip;
    private AudioSource source;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = volume;
        source.spatialize = false;

        const int sampleRate = 22050;
        const int seconds = 4;
        int count = sampleRate * seconds;
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / sampleRate;
            float fade = Mathf.Min(1f, Mathf.Min(t * 8f, (seconds - t) * 8f));
            samples[i] = fade * (
                0.46f * Mathf.Sin(2f * Mathf.PI * 55f * t) +
                0.19f * Mathf.Sin(2f * Mathf.PI * 110f * t) +
                0.08f * Mathf.Sin(2f * Mathf.PI * 165f * t));
        }

        runtimeClip = AudioClip.Create("Backrooms_Fluorescent_Hum", count, 1, sampleRate, false);
        runtimeClip.SetData(samples, 0);
        source.clip = runtimeClip;
        source.Play();
    }

    private void OnDestroy()
    {
        if (source != null)
        {
            source.Stop();
            source.clip = null;
        }
        if (runtimeClip != null) Destroy(runtimeClip);
    }
}
