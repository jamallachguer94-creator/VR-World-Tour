using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class ExperienceSceneRouter : MonoBehaviour
{
    private const int RequiredExperienceCount = 7;
    private const float MinimumTransitionSeconds = 5f;
    private const float FadeDurationSeconds = 0.95f;
    private const float PsychedelicPassageSeconds = 6.8f;
    private const float VideoPrepareTimeoutSeconds = 45f;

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

        BeginTransition(experienceSceneNames[index], displayNames[index], true, activatedGate);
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

        // Start loading the destination in the background while the player sees
        // the gate ignition and vortex. Keep the current world active until the
        // passage is completely finished and the fade has covered the view.
        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
            sceneName,
            LoadSceneMode.Single);

        if (loadOperation == null)
        {
            Debug.LogError($"Unity could not start loading scene '{sceneName}'.", this);
            transitionOverlay.SetActivatedGate(null);
            FinishTransition();
            yield break;
        }

        loadOperation.allowSceneActivation = false;

        if (waitFor360Video && activatedGate != null)
        {
            Debug.Log(
                $"Portal approach accepted. Showing the psychedelic passage before revealing '{sceneName}'.",
                this);

            yield return transitionOverlay.PlayPsychedelicGatePassage(PsychedelicPassageSeconds);
        }

        transitionOverlay.SetActivatedGate(null);
        yield return transitionOverlay.FadeToBlack(FadeDurationSeconds);

        // Unity pauses async scene loading at 0.9 while activation is disabled.
        // Wait here under black, then activate only after the vortex has cleared.
        float sceneReadyStart = Time.unscaledTime;
        while (loadOperation.progress < 0.9f &&
               Time.unscaledTime - sceneReadyStart < VideoPrepareTimeoutSeconds)
        {
            yield return null;
        }

        if (loadOperation.progress < 0.9f)
        {
            Debug.LogWarning(
                $"Scene '{sceneName}' is taking longer than expected to preload. " +
                "Keeping the view black until Unity finishes the load.",
                this);
        }

        loadOperation.allowSceneActivation = true;

        while (!loadOperation.isDone)
        {
            yield return null;
        }

        // Allow the destination scene's Awake/Start methods to register the video player.
        yield return null;

        if (waitFor360Video)
        {
            // A scene can contain an unused/disabled controller as well as the configured
            // one. Select a controller that actually has all required video references.
            Video360ExperienceController[] videoControllers =
                FindObjectsByType<Video360ExperienceController>(FindObjectsSortMode.None);
            Video360ExperienceController videoController = null;

            for (int i = 0; i < videoControllers.Length; i++)
            {
                if (videoControllers[i] != null && videoControllers[i].CanPrepare)
                {
                    videoController = videoControllers[i];
                    break;
                }
            }

            if (videoController != null)
            {
                videoController.PrepareForTransition();

                float prepareStartTime = Time.unscaledTime;
                while (!videoController.IsVideoPrepared &&
                       !videoController.HasPreparationFailed &&
                       Time.unscaledTime - prepareStartTime < VideoPrepareTimeoutSeconds)
                {
                    yield return null;
                }

                if (videoController.IsVideoPrepared)
                {
                    // Start the panoramic video while the transition overlay is still black.
                    videoController.PlayPreparedVideo();
                }
                else
                {
                    Debug.LogError(
                        $"The 360 video in scene '{sceneName}' did not prepare before the transition timeout. " +
                        "Check its VideoClip, RenderTexture, VideoPlayer and media file access.",
                        videoController);
                }
            }
            else
            {
                Debug.LogError(
                    $"Scene '{sceneName}' contains {videoControllers.Length} Video360ExperienceController " +
                    "component(s), but none has a VideoPlayer, VideoClip and RenderTexture assigned. " +
                    "Open that scene and run VR World Tour > Configure 360 Video Players in 7 Populated Scenes.",
                    this);
            }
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
