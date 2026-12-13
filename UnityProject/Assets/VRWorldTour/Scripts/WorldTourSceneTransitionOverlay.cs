using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runs the procedural Triangular Trip transition. All transition geometry is
/// generated at runtime by ProceduralTriangularTripEffect; no imported model,
/// AnimationClip, or Animator Controller is required.
/// The XR camera is never moved.
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldTourSceneTransitionOverlay : MonoBehaviour
{
    private const float DefaultGateDistance = 2.5f;
    private const float PreviewDurationSeconds = 5.2f;

    private CanvasGroup canvasGroup;
    private Text destinationLabel;
    private bool overlayCreated;
    private bool manualPassageTestRunning;

    private Transform activatedGate;
    private Camera transitionCamera;
    private GameObject activeProceduralEffectRoot;

    public bool HasTriangularTrip => true;

    // The isolated preview suppresses proximity-based gate activation for the
    // rest of the current Play Mode session, preventing accidental scene loads.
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
            "PREPARING YOUR 360° EXPERIENCE",
            new Vector2(0f, -246f),
            new Vector2(1400f, 46f),
            19,
            new Color(0.55f, 0.75f, 0.94f),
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

    public bool IsManualPassageTestRunning => manualPassageTestRunning;

    /// <summary>
    /// Starts the same procedural transition used in production, but does not
    /// load a destination scene. This is intended for Play Mode visual testing.
    /// </summary>
    public void TestTriangularTripPassageInPlayMode()
    {
        if (!Application.isPlaying)
        {
            Debug.LogError("The procedural Triangular Trip preview can only run in Play Mode.", this);
            return;
        }

        if (manualPassageTestRunning)
        {
            Debug.LogWarning("A procedural Triangular Trip preview is already running.", this);
            return;
        }

        manualPassageTestRunning = true;
        IsManualPreviewSession = true;
        StartCoroutine(RunManualPassageTest());
    }

    private IEnumerator RunManualPassageTest()
    {
        Transform previousGate = activatedGate;
        transitionCamera = FindTransitionCamera();

        if (activatedGate == null && transitionCamera != null)
        {
            activatedGate = FindBestForwardGate(transitionCamera);
        }

        if (activatedGate != null)
        {
            Debug.Log(
                "Procedural Triangular Trip preview using gate '" + activatedGate.name +
                "' as its approach reference. No scene will be loaded.",
                activatedGate);
        }
        else
        {
            Debug.LogWarning(
                "No forward-facing destination gate was found. The procedural passage will use headset forward.",
                this);
        }

        Debug.Log("Starting procedural Triangular Trip preview. No scene will be loaded.", this);
        yield return PlayTriangularTripDeparture(PreviewDurationSeconds);

        activatedGate = previousGate;
        manualPassageTestRunning = false;

        // Keep proximity activation suppressed until Play Mode is restarted.
        Debug.Log(
            "Procedural Triangular Trip preview finished. Automatic gate entry remains suppressed " +
            "until Play Mode is restarted.",
            this);
    }

    /// <summary>
    /// Generates a train of triangular 3D frames beyond the activated gate,
    /// sends them through the viewer's starting position, and clears them
    /// behind the viewer. Only the generated geometry moves; the XR camera
    /// remains under normal headset tracking.
    /// </summary>
    public IEnumerator PlayTriangularTripDeparture(float duration)
    {
        Initialize();

        transitionCamera = FindTransitionCamera();
        if (transitionCamera == null)
        {
            Debug.LogError("No active headset camera was found for the procedural Triangular Trip transition.", this);
            yield break;
        }

        DestroyActiveProceduralEffect();

        Vector3 cameraStartPosition = transitionCamera.transform.position;
        Vector3 gateOffset = activatedGate != null
            ? Vector3.ProjectOnPlane(activatedGate.position - cameraStartPosition, Vector3.up)
            : Vector3.zero;

        // In production, always honor the exact gate that was activated,
        // even when the player is looking away from it. Manual preview already
        // selects a forward-facing gate before reaching this method.
        if (gateOffset.sqrMagnitude < 0.01f)
        {
            gateOffset = Vector3.ProjectOnPlane(transitionCamera.transform.forward, Vector3.up);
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

        activeProceduralEffectRoot = new GameObject("WorldTour_Procedural_TriangularTrip");
        activeProceduralEffectRoot.transform.SetParent(transform, false);

        ProceduralTriangularTripEffect effect =
            activeProceduralEffectRoot.AddComponent<ProceduralTriangularTripEffect>();

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        canvasGroup.alpha = 0f;

        Debug.Log(
            "Procedural Triangular Trip: generating 7 triangular 3D frames; direction " +
            passageDirection + "; selected gate distance " + gateDistance.ToString("F2") +
            " m; duration " + safeDuration.ToString("F2") +
            " s. No imported model, AnimationClip, or Animator is used.",
            this);

        yield return effect.Play(
            cameraStartPosition,
            passageDirection,
            gateDistance,
            safeDuration);

        DestroyActiveProceduralEffect();
        canvasGroup.alpha = 0f;

        Debug.Log(
            "Procedural Triangular Trip geometry has completely cleared behind the viewer.",
            this);
    }

    public IEnumerator FadeToBlack(float duration)
    {
        Initialize();
        DestroyActiveProceduralEffect();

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

        DestroyActiveProceduralEffect();
        yield return AnimateAlpha(canvasGroup.alpha, 0f, duration);

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
    }

    private void DestroyActiveProceduralEffect()
    {
        if (activeProceduralEffectRoot == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(activeProceduralEffectRoot);
        }
        else
        {
            DestroyImmediate(activeProceduralEffectRoot);
        }

        activeProceduralEffectRoot = null;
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
        DestroyActiveProceduralEffect();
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
