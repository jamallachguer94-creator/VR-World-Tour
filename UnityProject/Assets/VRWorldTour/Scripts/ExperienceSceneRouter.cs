using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class ExperienceSceneRouter : MonoBehaviour
{
    private const int RequiredExperienceCount = 7;
    private const float MinimumTransitionSeconds = 5f;
    private const float FadeDurationSeconds = 0.95f;
    private const float BlackEnvironmentCoverSeconds = 0.42f;
    private const float PsychedelicPassageSeconds = 6.8f;
    private const float VideoPrepareTimeoutSeconds = 45f;
    private const float VideoFirstFrameTimeoutSeconds = 12f;

    public static ExperienceSceneRouter Instance { get; private set; }

    [Header("Scene names (must match the active Build Profile)")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField]
    private string[] experienceSceneNames =
    {
        "Experience01", "Experience02", "Experience03", "Experience04",
        "Experience05", "Experience06", "Experience07"
    };

    private bool isLoading;
    private WorldTourSceneTransitionOverlay transitionOverlay;

    public bool IsTransitioning { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        transitionOverlay = GetComponent<WorldTourSceneTransitionOverlay>();
        if (transitionOverlay == null)
        {
            transitionOverlay = gameObject.AddComponent<WorldTourSceneTransitionOverlay>();
        }

        transitionOverlay.Initialize();
    }

    public void OpenExperience01() => OpenExperience(0);
    public void OpenExperience02() => OpenExperience(1);
    public void OpenExperience03() => OpenExperience(2);
    public void OpenExperience04() => OpenExperience(3);
    public void OpenExperience05() => OpenExperience(4);
    public void OpenExperience06() => OpenExperience(5);
    public void OpenExperience07() => OpenExperience(6);

    public void OpenExperience(int index)
    {
        OpenExperience(index, null);
    }

    public void OpenExperience(int index, Transform activatedGate)
    {
        if (experienceSceneNames == null || experienceSceneNames.Length != RequiredExperienceCount)
        {
            Debug.LogError(
                $"ExperienceSceneRouter needs exactly {RequiredExperienceCount} experience scene names.",
                this);
            return;
        }

        if (index < 0 || index >= RequiredExperienceCount)
        {
            Debug.LogError($"Experience index {index} is outside the valid range 0–6.", this);
            return;
        }

        string[] displayNames =
        {
            "DESTINATION 01", "DESTINATION 02", "DESTINATION 03",
            "DESTINATION 04", "DESTINATION 05", "DESTINATION 06",
            "DESTINATION 07"
        };

        // Experience03 is an interactive level, not a 360 video.
        // Keep the synchronized video passage for the other six experiences.
        bool destinationUses360Video = index != 2;
        BeginTransition(
            experienceSceneNames[index],
            displayNames[index],
            destinationUses360Video,
            activatedGate);
    }

    public void ReturnToMainMenu()
    {
        BeginTransition(mainMenuSceneName, "VR WORLD TOUR HUB", false, null);
    }

    private void BeginTransition(
        string sceneName,
        string displayName,
        bool waitFor360Video,
        Transform activatedGate)
    {
        if (isLoading)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("A scene name is empty. Check the ExperienceSceneRouter Inspector.", this);
            return;
        }

        sceneName = sceneName.Trim();
        if (SceneManager.GetActiveScene().name == sceneName)
        {
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"Scene '{sceneName}' is not available in the active Build Profile. " +
                "Add the scene to the active Build Profile before selecting this gate.",
                this);
            return;
        }

        StartCoroutine(LoadSceneWithPortalTransition(
            sceneName,
            displayName,
            waitFor360Video,
            activatedGate));
    }

    private IEnumerator LoadSceneWithPortalTransition(
        string sceneName,
        string displayName,
        bool waitFor360Video,
        Transform activatedGate)
    {
        isLoading = true;
        IsTransitioning = true;

        float transitionStartTime = Time.unscaledTime;

        if (transitionOverlay == null)
        {
            transitionOverlay = GetComponent<WorldTourSceneTransitionOverlay>();
            if (transitionOverlay == null)
            {
                transitionOverlay = gameObject.AddComponent<WorldTourSceneTransitionOverlay>();
            }

            transitionOverlay.Initialize();
        }

        transitionOverlay.SetDestination(displayName);
        transitionOverlay.SetActivatedGate(activatedGate);

        if (waitFor360Video)
        {
            yield return LoadExperienceWithSynchronizedVideo(sceneName, activatedGate);
            FinishTransition();
            yield break;
        }

        // Returning to the hub keeps the simple opaque fade. Experience entry
        // uses the separate black-void/vortex/video synchronization sequence.
        yield return transitionOverlay.FadeToBlack(FadeDurationSeconds);

        AsyncOperation returnOperation = SceneManager.LoadSceneAsync(
            sceneName,
            LoadSceneMode.Single);

        if (returnOperation == null)
        {
            Debug.LogError($"Unity could not start loading scene '{sceneName}'.", this);
            yield return transitionOverlay.FadeFromBlack(FadeDurationSeconds);
            FinishTransition();
            yield break;
        }

        while (!returnOperation.isDone)
        {
            yield return null;
        }

        float elapsed = Time.unscaledTime - transitionStartTime;
        float timeBeforeReveal = MinimumTransitionSeconds - elapsed - FadeDurationSeconds;
        if (timeBeforeReveal > 0f)
        {
            yield return new WaitForSecondsRealtime(timeBeforeReveal);
        }

        yield return transitionOverlay.FadeFromBlack(FadeDurationSeconds);
        FinishTransition();
    }

    private IEnumerator LoadExperienceWithSynchronizedVideo(
        string sceneName,
        Transform activatedGate)
    {
        // First cover the hub with black, then remove all old-world renderers
        // and scene canvases. The vortex is created on this truly black stage.
        yield return transitionOverlay.EnterBlackEnvironment(
            BlackEnvironmentCoverSeconds);

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
            sceneName,
            LoadSceneMode.Single);

        if (loadOperation == null)
        {
            Debug.LogError($"Unity could not start loading scene '{sceneName}'.", this);
            transitionOverlay.RestoreBlackEnvironment();
            yield return transitionOverlay.FadeFromBlack(FadeDurationSeconds);
            yield break;
        }

        // Do not activate the destination yet. The tunnel is already centered
        // around the tracked player and remains there while the scene loads.
        loadOperation.allowSceneActivation = false;

        bool videoReady = false;
        bool passageFinished = false;

        StartCoroutine(RunPassageUntilVideoReady(
            () => videoReady,
            () => passageFinished = true));

        float sceneLoadStart = Time.unscaledTime;
        bool sceneLoadWarningLogged = false;
        while (loadOperation.progress < 0.9f)
        {
            if (!sceneLoadWarningLogged &&
                Time.unscaledTime - sceneLoadStart > VideoPrepareTimeoutSeconds)
            {
                sceneLoadWarningLogged = true;
                Debug.LogWarning(
                    $"Scene '{sceneName}' is still preloading. The vortex will remain visible until the scene and video are ready.",
                    this);
            }

            yield return null;
        }

        // Activating the scene replaces the hub camera rig (no duplicate XR rigs).
        // The overlay receives sceneLoaded and forces the new camera to stay black.
        loadOperation.allowSceneActivation = true;
        while (!loadOperation.isDone)
        {
            yield return null;
        }

        yield return null;
        transitionOverlay.SetActivatedGate(null);
        transitionOverlay.ApplyBlackEnvironmentToActiveScene();

        Video360ExperienceController[] videoControllers =
            FindObjectsByType<Video360ExperienceController>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        Video360ExperienceController videoController = null;
        for (int i = 0; i < videoControllers.Length; i++)
        {
            if (videoControllers[i] != null &&
                videoControllers[i].CanPrepare)
            {
                videoController = videoControllers[i];
                break;
            }
        }

        bool videoShown = false;
        string videoFailure = null;

        if (videoController == null)
        {
            videoFailure =
                $"No complete 360 video setup was found in '{sceneName}'. Assign its VideoPlayer, VideoClip, RenderTexture and panoramic skybox material.";
            Debug.LogError(
                videoFailure + " Check the scene and run VR World Tour > Configure 360 Video Players in 7 Populated Scenes.",
                this);
        }
        else
        {
            videoController.PrepareForTransition();

            float prepareStartTime = Time.unscaledTime;
            while (!videoController.IsVideoPrepared &&
                   !videoController.HasPreparationFailed &&
                   Time.unscaledTime - prepareStartTime < VideoPrepareTimeoutSeconds)
            {
                yield return null;
            }

            if (!videoController.IsVideoPrepared)
            {
                videoFailure =
                    $"The 360 video in '{sceneName}' failed to prepare.";
                Debug.LogError(
                    videoFailure + " Check the imported MP4, VideoClip, RenderTexture and Android codec compatibility.",
                    videoController);
            }
            else
            {
                // Start decoding while the camera still clears to black.
                // Do not reveal the skybox until VideoPlayer confirms a real frame.
                videoController.PlayPreparedVideo();

                float firstFrameStart = Time.unscaledTime;
                while ((!videoController.HasRenderedFirstFrame ||
                        !videoController.IsVideoPlaying) &&
                       !videoController.HasPreparationFailed &&
                       Time.unscaledTime - firstFrameStart < VideoFirstFrameTimeoutSeconds)
                {
                    yield return null;
                }

                if (videoController.HasRenderedFirstFrame && videoController.IsVideoPlaying)
                {
                    // The first frame is decoded and playing, but keep the
                    // camera and destination scene black until the vortex has
                    // completed its final exit.
                    videoShown = true;
                    Debug.Log(
                        $"First 360 frame for '{sceneName}' is ready. Holding it behind black while the vortex completes its exit.",
                        videoController);
                    videoReady = true;
                }
                else
                {
                    videoFailure =
                        $"The 360 video in '{sceneName}' did not render its first frame.";
                    Debug.LogError(videoFailure, videoController);
                }
            }
        }

        // On errors, release the effect so the transition cannot deadlock.
        // The camera remains black and an on-screen message explains the issue.
        if (!videoReady)
        {
            videoReady = true;
        }

        while (!passageFinished)
        {
            yield return null;
        }

        if (!videoShown)
        {
            transitionOverlay.ShowVideoPreparationFailure(
                string.IsNullOrEmpty(videoFailure)
                    ? "360 VIDEO COULD NOT START"
                    : "360 VIDEO NOT READY");
        }
        else
        {
            // The tunnel has completely disappeared against black. Restore the
            // destination skybox behind an opaque veil, then smoothly uncover it.
            transitionOverlay.RevealVideoEnvironment();
            yield return transitionOverlay.FadeFromBlack(FadeDurationSeconds);
        }
    }

    private IEnumerator RunPassageUntilVideoReady(
        Func<bool> videoReady,
        Action onFinished)
    {
        yield return transitionOverlay.PlayPsychedelicGatePassage(
            PsychedelicPassageSeconds,
            videoReady);

        if (onFinished != null)
        {
            onFinished();
        }
    }

    private void FinishTransition()
    {
        IsTransitioning = false;
        isLoading = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
