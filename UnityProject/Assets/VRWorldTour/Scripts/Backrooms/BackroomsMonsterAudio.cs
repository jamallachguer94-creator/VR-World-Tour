using UnityEngine;

/// <summary>Three spatial sources per monster: looping presence, footsteps and voice.</summary>
[DisallowMultipleComponent]
public sealed class BackroomsMonsterAudio : MonoBehaviour
{
    [SerializeField] private string soundPrefix = "entity";
    [SerializeField, Range(0f, 1f)] private float ambientVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float stepVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] private float vocalVolume = 0.6f;
    [SerializeField, Min(5f)] private float audibleRange = 20f;
    [SerializeField] private Vector2 vocalInterval = new Vector2(8f, 18f);

    private AudioSource ambient, steps, voice;
    private AudioClip vocalClip, stepClip;
    private float nextVocal;

    public void Configure(string prefix, float range, Vector2 interval)
    {
        soundPrefix = prefix;
        audibleRange = range;
        vocalInterval = interval;
    }

    private void Awake()
    {
        ambient = CreateSource(ambientVolume, true);
        steps = CreateSource(stepVolume, false);
        voice = CreateSource(vocalVolume, false);
        ambient.clip = Resources.Load<AudioClip>("Backrooms/" + soundPrefix + "_ambient");
        stepClip = Resources.Load<AudioClip>("Backrooms/" + soundPrefix + "_step");
        vocalClip = Resources.Load<AudioClip>("Backrooms/" + soundPrefix + "_vocal");
        if (ambient.clip == null || stepClip == null || vocalClip == null)
            Debug.LogError("Missing monster sounds for '" + soundPrefix + "' in Resources/Backrooms.", this);
        nextVocal = Time.time + Random.Range(vocalInterval.x, vocalInterval.y);
    }

    private void Start()
    {
        if (ambient.clip != null) ambient.Play();
    }

    private AudioSource CreateSource(float volume, bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.volume = volume;
        source.spatialBlend = 1f;
        source.dopplerLevel = 0f;
        source.minDistance = 1.5f;
        source.maxDistance = audibleRange;
        source.rolloffMode = AudioRolloffMode.Linear;
        return source;
    }

    /// <summary>Raises the presence loop while the monster is alert or chasing.</summary>
    public void SetIntensity(float intensity01)
    {
        if (ambient == null) return;
        ambient.volume = Mathf.MoveTowards(ambient.volume,
            ambientVolume * Mathf.Lerp(0.7f, 1.25f, intensity01), Time.deltaTime * 0.4f);
    }

    /// <summary>Silences the monster while it is hidden.</summary>
    public void SetAudible(bool audible)
    {
        if (ambient != null) ambient.mute = !audible;
    }

    public void Step()
    {
        if (stepClip == null) return;
        steps.pitch = Random.Range(0.92f, 1.08f);
        steps.PlayOneShot(stepClip);
    }

    public void Vocalise()
    {
        if (vocalClip == null || voice.isPlaying) return;
        voice.pitch = Random.Range(0.94f, 1.05f);
        voice.PlayOneShot(vocalClip);
        nextVocal = Time.time + Random.Range(vocalInterval.x, vocalInterval.y);
    }

    private void Update()
    {
        if (Time.time >= nextVocal) Vocalise();
    }
}
