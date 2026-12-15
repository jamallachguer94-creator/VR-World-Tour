using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Optional controller for a 360-degree video scene.
/// Configure the VideoPlayer, VideoClip, RenderTexture and panoramic skybox
/// material in the Inspector. The material should use Skybox/Panoramic.
/// </summary>
[DisallowMultipleComponent]
public sealed class Video360ExperienceController : MonoBehaviour
{
    [Header("Video")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private VideoClip videoClip;
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool loopVideo = true;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField, Range(0f, 1f)] private float audioVolume = 1f;

    [Header("360 output")]
    [SerializeField] private RenderTexture videoTexture;
    [SerializeField] private Material panoramicSkyboxMaterial;

    private Material runtimeSkyboxMaterial;
    private Material previousSkyboxMaterial;
    private bool playWhenPrepared;
    private bool isPreparing;
    private bool frameReadySubscribed;

    public bool HasPreparationFailed { get; private set; }
    public bool HasRenderedFirstFrame { get; private set; }
    public bool IsVideoPlaying => videoPlayer != null && videoPlayer.isPlaying;

    public bool CanPrepare =>
        isActiveAndEnabled &&
        videoPlayer != null &&
        videoPlayer.isActiveAndEnabled &&
        videoClip != null &&
        videoTexture != null &&
        panoramicSkyboxMaterial != null;

    public bool IsVideoPrepared =>
        videoPlayer != null && videoPlayer.isPrepared;

    private void Awake()
    {
        if (videoPlayer == null)
        {
            videoPlayer = GetComponent<VideoPlayer>();
        }

        if (videoPlayer == null)
        {
            Debug.LogError("Video360ExperienceController requires a VideoPlayer component.", this);
            HasPreparationFailed = true;
            enabled = false;
            return;
        }

        if (videoClip == null)
        {
            Debug.LogWarning("No VideoClip is assigned. This experience is waiting for its video.", this);
            HasPreparationFailed = true;
            enabled = false;
            return;
        }

        if (videoTexture == null)
        {
            Debug.LogError("Assign a RenderTexture before using this 360 video controller.", this);
            HasPreparationFailed = true;
            enabled = false;
            return;
        }

        if (!videoTexture.IsCreated() && !videoTexture.Create())
        {
            Debug.LogError("Unity could not create the 360 video RenderTexture.", this);
            HasPreparationFailed = true;
            enabled = false;
            return;
        }

        videoPlayer.playOnAwake = false;
        videoPlayer.source = VideoSource.VideoClip;
        videoPlayer.clip = videoClip;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = videoTexture;
        videoPlayer.isLooping = loopVideo;

        ConfigureAudioOutput();

        videoPlayer.prepareCompleted += HandlePrepared;
        videoPlayer.errorReceived += HandleVideoError;

        if (panoramicSkyboxMaterial != null)
        {
            previousSkyboxMaterial = RenderSettings.skybox;
            runtimeSkyboxMaterial = new Material(panoramicSkyboxMaterial);
            runtimeSkyboxMaterial.SetTexture("_MainTex", videoTexture);
            RenderSettings.skybox = runtimeSkyboxMaterial;
        }
        else
        {
            Debug.LogWarning(
                "No panoramic skybox material is assigned. The video can prepare, but it will not fill the 360 view.",
                this);
        }
    }

    private void ConfigureAudioOutput()
    {
        if (videoClip.audioTrackCount == 0)
        {
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            Debug.LogError(
                "The assigned VideoClip has no imported audio track. Select the video asset and enable " +
                "Import Audio, or use VR World Tour > Repair Audio Import for All 360 Videos.",
                this);
            return;
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // 2D output preserves stereo/binaural ambience without placing sound at a point in the scene.
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = audioVolume;
        audioSource.mute = false;

        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.controlledAudioTrackCount = 1;
        videoPlayer.EnableAudioTrack(0, true);
        videoPlayer.SetTargetAudioSource(0, audioSource);

        Debug.Log(
            "360 video audio configured through a 2D AudioSource. Imported audio tracks: " +
            videoClip.audioTrackCount + ".",
            this);
    }

    private void Start()
    {
        // During a portal transition the router owns playback timing. Prepare
        // the video behind the black overlay; the router starts it when ready.
        if (ExperienceSceneRouter.Instance != null &&
            ExperienceSceneRouter.Instance.IsTransitioning)
        {
            PrepareForTransition();
            return;
        }

        if (playOnStart)
        {
            Play();
        }
        else
        {
            PrepareVideo();
        }
    }

    public void PrepareForTransition()
    {
        if (!CanPrepare)
        {
            HasPreparationFailed = true;
            return;
        }

        playWhenPrepared = false;
        HasRenderedFirstFrame = false;
        PrepareVideo();
    }

    public void PlayPreparedVideo()
    {
        if (!CanPrepare)
        {
            return;
        }

        if (!videoPlayer.isPrepared)
        {
            playWhenPrepared = true;
            PrepareVideo();
            return;
        }

        playWhenPrepared = false;
        BeginFirstFrameTracking();
        videoPlayer.Play();
    }

    public void Play()
    {
        if (videoPlayer == null || !enabled)
        {
            return;
        }

        if (!videoPlayer.isPrepared)
        {
            playWhenPrepared = true;
            PrepareVideo();
            return;
        }

        BeginFirstFrameTracking();
        videoPlayer.Play();
    }

    public void Pause()
    {
        playWhenPrepared = false;

        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            videoPlayer.Pause();
        }
    }

    public void TogglePlayback()
    {
        if (videoPlayer == null)
        {
            return;
        }

        if (videoPlayer.isPlaying)
        {
            Pause();
        }
        else
        {
            Play();
        }
    }

    public void StopPlayback()
    {
        playWhenPrepared = false;
        isPreparing = false;
        HasRenderedFirstFrame = false;
        StopFirstFrameTracking();

        if (videoPlayer != null)
        {
            videoPlayer.Stop();
        }
    }

    private void PrepareVideo()
    {
        if (videoPlayer == null || videoPlayer.isPrepared || isPreparing)
        {
            return;
        }

        isPreparing = true;
        videoPlayer.Prepare();
    }

    private void HandlePrepared(VideoPlayer source)
    {
        isPreparing = false;

        if (playWhenPrepared)
        {
            playWhenPrepared = false;
            BeginFirstFrameTracking();
            source.Play();
        }
    }

    private void BeginFirstFrameTracking()
    {
        HasRenderedFirstFrame = false;

        if (videoPlayer == null)
        {
            return;
        }

        videoPlayer.sendFrameReadyEvents = true;
        if (!frameReadySubscribed)
        {
            videoPlayer.frameReady += HandleFrameReady;
            frameReadySubscribed = true;
        }
    }

    private void HandleFrameReady(VideoPlayer source, long frameIndex)
    {
        if (frameIndex < 0)
        {
            return;
        }

        HasRenderedFirstFrame = true;
        source.sendFrameReadyEvents = false;
        source.frameReady -= HandleFrameReady;
        frameReadySubscribed = false;

        Debug.Log("360 video rendered its first frame. The destination environment is ready to reveal.", this);
    }

    private void StopFirstFrameTracking()
    {
        if (videoPlayer == null)
        {
            frameReadySubscribed = false;
            return;
        }

        videoPlayer.sendFrameReadyEvents = false;
        if (frameReadySubscribed)
        {
            videoPlayer.frameReady -= HandleFrameReady;
            frameReadySubscribed = false;
        }
    }

    private void HandleVideoError(VideoPlayer source, string message)
    {
        isPreparing = false;
        playWhenPrepared = false;
        HasPreparationFailed = true;
        Debug.LogError($"360 video playback failed: {message}", this);
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            StopFirstFrameTracking();
            videoPlayer.prepareCompleted -= HandlePrepared;
            videoPlayer.errorReceived -= HandleVideoError;
        }

        if (runtimeSkyboxMaterial != null)
        {
            if (RenderSettings.skybox == runtimeSkyboxMaterial)
            {
                RenderSettings.skybox = previousSkyboxMaterial;
            }

            Destroy(runtimeSkyboxMaterial);
        }
    }
}
