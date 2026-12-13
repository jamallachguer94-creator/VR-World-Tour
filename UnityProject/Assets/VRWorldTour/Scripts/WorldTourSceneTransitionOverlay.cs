using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the runtime-generated psychedelic gate passage and the scene fade.
/// The gate visuals are not modified and the tracked XR camera is never moved.
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldTourSceneTransitionOverlay : MonoBehaviour
{
    private const float DefaultGateDistance = 2.5f;
    private const float PreviewDurationSeconds = 6.8f;

    private CanvasGroup canvasGroup;
    private Text destinationLabel;
    private bool overlayCreated;
    private bool manualPassageTestRunning;

    private Transform activatedGate;
    private GameObject activePassageRoot;

    public bool HasPsychedelicPassage => true;
    public bool IsManualPassageTestRunning => manualPassageTestRunning;

    // The isolated preview disables proximity entry until Play Mode is restarted.
    public static bool IsManualPreviewSession { get; private set; }

    public void Initialize()
    {
        if (overlayCreated)
        {
            return;
        }

        overlayCreated = true;

        GameObject canvasObject = new GameObject(
            "WorldTour_SceneTransitionOverlay",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(CanvasGroup));

        canvasObject.transform.SetParent(transform, false);

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGroup = canvasObject.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        GameObject background = new GameObject(
            "Black_Fade",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.SetParent(canvasRect, false);
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = Color.black;
        backgroundImage.raycastTarget = false;

        destinationLabel = CreateText(
            canvasRect,
            "Destination_Label",
            "ENTERING DESTINATION",
            new Vector2(0f, -190f),
            new Vector2(1400f, 72f),
            34,
            Color.white,
            FontStyle.Bold);

        CreateText(
            canvasRect,
            "Transition_Subtitle",
            "WARPING THROUGH THE PORTAL",
            new Vector2(0f, -246f),
            new Vector2(1400f, 46f),
            19,
            new Color(0.7f, 0.9f, 1f),
            FontStyle.Normal);

        canvasObject.SetActive(true);
    }

    public void SetActivatedGate(Transform gate)
    {
        activatedGate = gate;
    }

    public void SetDestination(string displayName)
    {
        Initialize();

        if (destinationLabel != null)
        {
            destinationLabel.text = "ENTERING  " + displayName;
        }
    }

    public void TestPsychedelicPassageInPlayMode()
    {
        if (!Application.isPlaying)
        {
            Debug.LogError("The psychedelic gate passage preview can only run in Play Mode.", this);
            return;
        }

        if (manualPassageTestRunning)
        {
            Debug.LogWarning("A psychedelic gate passage preview is already running.", this);
            return;
        }

        manualPassageTestRunning = true;
        IsManualPreviewSession = true;
        StartCoroutine(RunManualPassageTest());
    }

    private IEnumerator RunManualPassageTest()
    {
        Transform previousGate = activatedGate;
        Camera camera = FindTransitionCamera();

        if (activatedGate == null && camera != null)
        {
            activatedGate = FindBestForwardGate(camera);
        }

        if (activatedGate != null)
        {
            Debug.Log(
                "Psychedelic passage preview aligned with gate '" + activatedGate.name +
                "'. No scene will be loaded.",
                activatedGate);
        }
        else
        {
            Debug.LogWarning(
                "No forward-facing gate was found. The preview will use headset forward.",
                this);
        }

        Debug.Log("Starting isolated psychedelic gate passage. No scene will be loaded.", this);
        yield return PlayPsychedelicGatePassage(PreviewDurationSeconds);

        activatedGate = previousGate;
        manualPassageTestRunning = false;

        Debug.Log(
            "Psychedelic passage preview finished. Automatic gate entry remains suppressed " +
            "until Play Mode is restarted.",
            this);
    }

    /// <summary>
    /// Forms a colourful rotating tunnel just beyond the selected gate, then
    /// sweeps the tunnel through the player's starting position and fully behind
    /// them. The headset remains under normal XR tracking throughout.
    /// </summary>
    public IEnumerator PlayPsychedelicGatePassage(float duration)
    {
        Initialize();

        Camera camera = FindTransitionCamera();
        if (camera == null)
        {
            Debug.LogError("No active headset camera was found for the gate passage.", this);
            yield break;
        }

        DestroyActivePassage();

        Vector3 viewerStartPosition = camera.transform.position;
        Vector3 gateOffset = activatedGate != null
            ? Vector3.ProjectOnPlane(activatedGate.position - viewerStartPosition, Vector3.up)
            : Vector3.zero;

        if (gateOffset.sqrMagnitude < 0.01f)
        {
            gateOffset = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
        }

        if (gateOffset.sqrMagnitude < 0.01f)
        {
            gateOffset = Vector3.forward;
        }

        Vector3 passageDirection = gateOffset.normalized;
        float gateDistance = activatedGate != null
            ? Vector3.Dot(gateOffset, passageDirection)
            : DefaultGateDistance;

        if (gateDistance < 0.75f)
        {
            gateDistance = DefaultGateDistance;
        }

        float safeDuration = Mathf.Max(0.1f, duration);

        activePassageRoot = new GameObject("WorldTour_Psychedelic_Gate_Passage");
        activePassageRoot.transform.SetParent(transform, false);

        ProceduralPsychedelicGatePassage effect =
            activePassageRoot.AddComponent<ProceduralPsychedelicGatePassage>();

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        canvasGroup.alpha = 0f;

        Debug.Log(
            "Psychedelic Gate Passage: direction " + passageDirection +
            "; gate distance " + gateDistance.ToString("F2") +
            " m; duration " + safeDuration.ToString("F2") +
            " s. Runtime-generated rainbow vortex; no imported animation or model.",
            this);

        yield return effect.Play(
            viewerStartPosition,
            passageDirection,
            gateDistance,
            safeDuration);

        DestroyActivePassage();
        canvasGroup.alpha = 0f;
    }

    public IEnumerator FadeToBlack(float duration)
    {
        Initialize();
        DestroyActivePassage();

        if (canvasGroup == null)
        {
            yield break;
        }

        canvasGroup.gameObject.SetActive(true);
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = false;
        yield return AnimateAlpha(canvasGroup.alpha, 1f, duration);
    }

    public IEnumerator FadeFromBlack(float duration)
    {
        Initialize();

        if (canvasGroup == null)
        {
            yield break;
        }

        DestroyActivePassage();
        yield return AnimateAlpha(canvasGroup.alpha, 0f, duration);

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
    }

    private void DestroyActivePassage()
    {
        if (activePassageRoot == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(activePassageRoot);
        }
        else
        {
            DestroyImmediate(activePassageRoot);
        }

        activePassageRoot = null;
    }

    private static Transform FindBestForwardGate(Camera camera)
    {
        if (camera == null)
        {
            return null;
        }

        Vector3 cameraForward = Vector3.ProjectOnPlane(
            camera.transform.forward,
            Vector3.up).normalized;

        if (cameraForward.sqrMagnitude < 0.01f)
        {
            return null;
        }

        WorldTourPortalButton[] portalButtons =
            FindObjectsByType<WorldTourPortalButton>(FindObjectsSortMode.None);

        Transform bestGate = null;
        float bestAlignment = 0.35f;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < portalButtons.Length; i++)
        {
            WorldTourPortalButton button = portalButtons[i];
            if (button == null || button.portalVisual == null)
            {
                continue;
            }

            Transform candidate = button.portalVisual.transform;
            Vector3 offset = Vector3.ProjectOnPlane(
                candidate.position - camera.transform.position,
                Vector3.up);

            float distance = offset.magnitude;
            if (distance < 0.1f)
            {
                continue;
            }

            float alignment = Vector3.Dot(cameraForward, offset / distance);
            bool moreAligned = alignment > bestAlignment + 0.015f;
            bool equallyAlignedButCloser =
                Mathf.Abs(alignment - bestAlignment) <= 0.015f &&
                distance < bestDistance;

            if (moreAligned || equallyAlignedButCloser)
            {
                bestAlignment = alignment;
                bestDistance = distance;
                bestGate = candidate;
            }
        }

        return bestGate;
    }

    private static Camera FindTransitionCamera()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera != null && mainCamera.isActiveAndEnabled)
        {
            return mainCamera;
        }

        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].isActiveAndEnabled)
            {
                return cameras[i];
            }
        }

        return null;
    }

    private IEnumerator AnimateAlpha(float from, float to, float duration)
    {
        float elapsed = 0f;
        duration = Mathf.Max(0.01f, duration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            canvasGroup.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }

        canvasGroup.alpha = to;
    }

    private void OnDestroy()
    {
        manualPassageTestRunning = false;
        IsManualPreviewSession = false;
        DestroyActivePassage();
    }

    private static Text CreateText(
        RectTransform parent,
        string objectName,
        string value,
        Vector2 position,
        Vector2 size,
        int fontSize,
        Color color,
        FontStyle style)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }
}
