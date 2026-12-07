using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent scene router for the home menu and five experience scenes.
/// Keep this component on its own root GameObject, not on a scene camera.
/// </summary>
[DisallowMultipleComponent]
public sealed class ExperienceSceneRouter : MonoBehaviour
{
    private const int RequiredExperienceCount = 5;

    public static ExperienceSceneRouter Instance { get; private set; }

    [Header("Scene names (must match the active Build Profile)")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField]
    private string[] experienceSceneNames =
    {
        "Experience01",
        "Experience02",
        "Experience03",
        "Experience04",
        "Experience05"
    };

    private bool isLoading;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void OpenExperience01() => OpenExperience(0);
    public void OpenExperience02() => OpenExperience(1);
    public void OpenExperience03() => OpenExperience(2);
    public void OpenExperience04() => OpenExperience(3);
    public void OpenExperience05() => OpenExperience(4);

    public void OpenExperience(int index)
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
            Debug.LogError($"Experience index {index} is outside the valid range 0–4.", this);
            return;
        }

        LoadSceneByName(experienceSceneNames[index]);
    }

    public void ReturnToMainMenu()
    {
        LoadSceneByName(mainMenuSceneName);
    }

    private void LoadSceneByName(string sceneName)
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
                "Create it in Unity and add it to the active Build Profile.",
                this);
            return;
        }

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        if (loadOperation == null)
        {
            Debug.LogError($"Unity could not start loading scene '{sceneName}'.", this);
            return;
        }

        isLoading = true;
        loadOperation.completed += _ => isLoading = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
