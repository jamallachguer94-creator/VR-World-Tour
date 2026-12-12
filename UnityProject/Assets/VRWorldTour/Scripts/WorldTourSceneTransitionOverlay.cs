using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Runs the imported Sketchfab Triangular Trip animation as a gate-anchored
/// approach followed by a forward passage around the headset. The tracked XR
/// camera is never translated; the animated corridor moves around the viewer.
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldTourSceneTransitionOverlay : MonoBehaviour
{
    private const string TriangularTripObjectName = "triangular_trip";
    private const int PortalCopyCount = 3;
    private const float PortalTargetDiameter = 4.2f;
    private const float PortalSpacing = 2.8f;
    private const float ApproachDistanceBeyondGate = 4.0f;
    private const float ApproachPhaseSeconds = 1.15f;
    private const float PassageDistanceBehindPlayer = 5.5f;

    private CanvasGroup canvasGroup;
    private Text destinationLabel;
    private bool overlayCreated;
    private bool manualPassageTestRunning;

    private Transform triangularTripRoot;
    private Vector3 triangularTripBaseScale;
    private Vector3 modelCenterOffsetLocal;
    private bool triangularTripConfigured;

    private readonly List<GameObject> corridorCopies = new List<GameObject>();
    private Camera transitionCamera;
    private Transform activatedGate;
    private Vector3 cameraStartPosition;
    private Vector3 cameraForward;
    private Vector3 cameraUp;
    private Quaternion portalRotation;
    private float transitionGateDistance = 1.5f;

    public bool HasTriangularTrip => triangularTripRoot != null && triangularTripConfigured;

    public void Initialize()
    {
        if (overlayCreated)
        {
            return;
        }

        overlayCreated = true;
        CaptureTriangularTripFromMainMenu();
        SceneManager.sceneLoaded += HandleTransitionSceneLoaded;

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

    private void CaptureTriangularTripFromMainMenu()
    {
        if (triangularTripRoot != null)
        {
            return;
        }

        GameObject modelObject = GameObject.Find(TriangularTripObjectName);
        if (modelObject == null)
        {
            return;
        }

        triangularTripRoot = modelObject.transform;

        Renderer[] renderers = triangularTripRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogError("Triangular Trip has no renderers. Its imported meshes could not be found.", modelObject);
            triangularTripRoot = null;
            return;
        }

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }

        float largestDimension = Mathf.Max(
            combinedBounds.size.x,
            combinedBounds.size.y,
            combinedBounds.size.z);

        if (largestDimension <= 0.001f)
        {
            Debug.LogError("Triangular Trip has invalid or zero-sized model bounds.", modelObject);
            triangularTripRoot = null;
            return;
        }

        modelCenterOffsetLocal = triangularTripRoot.InverseTransformPoint(combinedBounds.center);
        float fitScale = PortalTargetDiameter / largestDimension;
        triangularTripBaseScale = triangularTripRoot.localScale * fitScale;

        // Keep the same imported model instance alive when LoadSceneMode.Single
        // unloads MainMenu. No portal gates or hub objects are modified.
        triangularTripRoot.SetParent(transform, true);
        triangularTripRoot.name = "WorldTour_Persistent_TriangularTrip";
        triangularTripRoot.localScale = triangularTripBaseScale;
        triangularTripRoot.gameObject.SetActive(false);

        Animator animator = triangularTripRoot.GetComponentInChildren<Animator>(true);
        triangularTripConfigured = animator != null &&
                                   animator.runtimeAnimatorController != null &&
                                   animator.runtimeAnimatorController.animationClips != null &&
                                   animator.runtimeAnimatorController.animationClips.Length > 0;

        if (!triangularTripConfigured)
        {
            Debug.LogError(
                "The Triangular Trip model was found, but its original Sketchfab animation is not configured. " +
                "Run VR World Tour > Prepare Triangular Trip Animation (Sketchfab) once in the Unity Editor, " +
                "then save MainMenu.",
                modelObject);
            return;
        }

        Debug.Log(
            "Triangular Trip ready. Original animation: " +
            animator.runtimeAnimatorController.animationClips[0].name +
            " (" + animator.runtimeAnimatorController.animationClips[0].length.ToString("F2") + " seconds).",
            animator);
    }

    private void HandleTransitionSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        if (triangularTripRoot == null)
        {
            // If the application starts directly in an experience, capture the
            // scene's model when the hub is first loaded later.
            CaptureTriangularTripFromMainMenu();
            return;
        }

        // The MainMenu scene is recreated on return. Reuse the persistent copy,
        // and remove only the newly loaded duplicate named triangular_trip.
        GameObject reloadedSceneCopy = GameObject.Find(TriangularTripObjectName);
        if (reloadedSceneCopy != null && reloadedSceneCopy.transform != triangularTripRoot)
        {
            reloadedSceneCopy.SetActive(false);
            Destroy(reloadedSceneCopy);
        }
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
    /// Runs the portal corridor in Play Mode without loading another scene.
    /// This isolates the visual passage from destination-video setup and scene routing.
    /// </summary>
    public void TestTriangularTripPassageInPlayMode()
    {
        if (!Application.isPlaying)
        {
            Debug.LogError("Triangular Trip passage preview can only run in Play Mode.", this);
            return;
        }

        if (manualPassageTestRunning)
        {
            Debug.LogWarning("A Triangular Trip passage preview is already running.", this);
            return;
        }

        manualPassageTestRunning = true;
        StartCoroutine(RunManualPassageTest());
    }

    private IEnumerator RunManualPassageTest()
    {
        Debug.Log("Starting isolated Triangular Trip passage preview. No scene will be loaded.", this);
        yield return PlayTriangularTripDeparture(5.208f);
        manualPassageTestRunning = false;
        Debug.Log("Isolated Triangular Trip passage preview finished.", this);
    }

    /// <summary>
    /// Plays the real imported Sketchfab animation on three animated layers.
    /// The copies move from in front of the player to behind the player, so
    /// the viewer experiences a forward passage through the animated structures.
    /// The headset/camera itself never moves.
    /// </summary>
    public IEnumerator PlayTriangularTripDeparture(float duration)
    {
        Initialize();

        if (!HasTriangularTrip || canvasGroup == null)
        {
            Debug.LogError(
                "Triangular Trip cannot play because its original Sketchfab animation has not been prepared. " +
                "Run VR World Tour > Prepare Triangular Trip Animation (Sketchfab) in the Unity Editor.",
                this);
            yield break;
        }

        transitionCamera = FindTransitionCamera();
        if (transitionCamera == null)
        {
            Debug.LogError("No active headset camera was found for the Triangular Trip transition.", this);
            yield break;
        }

        cameraStartPosition = transitionCamera.transform.position;
        cameraUp = Vector3.up;

        // Aim the transition along the line from the headset to the gate that
        // activated this destination. Manual preview falls back to headset forward.
        Vector3 gateOffset = activatedGate != null
            ? Vector3.ProjectOnPlane(activatedGate.position - cameraStartPosition, Vector3.up)
            : Vector3.zero;

        if (gateOffset.sqrMagnitude < 0.01f)
        {
            gateOffset = Vector3.ProjectOnPlane(transitionCamera.transform.forward, Vector3.up);
        }

        if (gateOffset.sqrMagnitude < 0.01f)
        {
            gateOffset = Vector3.forward;
        }

        cameraForward = gateOffset.normalized;
        portalRotation = Quaternion.LookRotation(-cameraForward, cameraUp);

        transitionGateDistance = activatedGate != null
            ? Vector3.Dot(
                Vector3.ProjectOnPlane(activatedGate.position - cameraStartPosition, Vector3.up),
                cameraForward)
            : 1.5f;

        transitionGateDistance = Mathf.Clamp(transitionGateDistance, 0.75f, 3.0f);

        PrepareCorridorCopies();

        float safeDuration = Mathf.Max(0.1f, duration);
        float approachDuration = Mathf.Min(ApproachPhaseSeconds, safeDuration * 0.35f);
        float passageDuration = Mathf.Max(0.05f, safeDuration - approachDuration);
        float passageTravelDistance =
            transitionGateDistance +
            (PortalCopyCount - 1) * PortalSpacing +
            PassageDistanceBehindPlayer;

        float elapsed = 0f;

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        canvasGroup.alpha = 0f;

        while (elapsed < safeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            // Phase 1: the animated layers emerge from beyond the selected gate
            // and converge on its plane. The lead layer reaches the gate first.
            float approachT = Mathf.Clamp01(elapsed / approachDuration);
            float approachEase = Mathf.SmoothStep(0f, 1f, approachT);

            // Phase 2: the complete sequence travels from the gate, through the
            // viewer's position, and beyond them. The headset itself never moves.
            float passageT = Mathf.Clamp01((elapsed - approachDuration) / passageDuration);
            float passageEase = Mathf.SmoothStep(0f, 1f, passageT);

            float approachMovement = ApproachDistanceBeyondGate * approachEase;
            float passageMovement = passageTravelDistance * passageEase;

            for (int i = 0; i < corridorCopies.Count; i++)
            {
                GameObject portal = corridorCopies[i];
                if (portal == null)
                {
                    continue;
                }

                float startDistance = GetPortalStartDistance(i);
                float currentDistance = startDistance - approachMovement - passageMovement;
                PositionPortalCenter(portal.transform, currentDistance);
            }

            // Keep the hub visible while the animated layers arrive and pass.
            canvasGroup.alpha = Mathf.Lerp(0f, 0.08f, Mathf.SmoothStep(0f, 1f, elapsed / safeDuration));
            yield return null;
        }

        HideCorridorCopies();
        canvasGroup.alpha = 0f;
    }

    private void PrepareCorridorCopies()
    {
        HideCorridorCopies();
        corridorCopies.Clear();

        for (int i = 0; i < PortalCopyCount; i++)
        {
            GameObject portalObject = i == 0
                ? triangularTripRoot.gameObject
                : Instantiate(triangularTripRoot.gameObject, transform);

            portalObject.name = "WorldTour_TriangularTrip_Portal_" + (i + 1);
            portalObject.transform.SetParent(transform, true);
            portalObject.transform.localScale = triangularTripBaseScale;

            Animator animator = portalObject.GetComponentInChildren<Animator>(true);
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                Debug.LogError("A Triangular Trip corridor copy has no configured Animator Controller.", portalObject);
                portalObject.SetActive(false);
                continue;
            }

            animator.enabled = true;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = 1f;

            portalObject.SetActive(true);

            animator.Rebind();
            animator.Play(Animator.StringToHash("Base Layer.TriangularTrip"), 0, 0f);
            animator.Update(0f);

            PositionPortalCenter(portalObject.transform, GetPortalStartDistance(i));

            corridorCopies.Add(portalObject);
        }
    }

    private float GetPortalStartDistance(int index)
    {
        return transitionGateDistance +
               ApproachDistanceBeyondGate +
               (PortalCopyCount - 1 - index) * PortalSpacing;
    }

    private void PositionPortalCenter(Transform portal, float distance)
    {
        portal.rotation = portalRotation;
        portal.localScale = triangularTripBaseScale;

        Vector3 targetCenter = cameraStartPosition + cameraForward * distance;
        Vector3 scaledLocalCenterOffset = Vector3.Scale(
            modelCenterOffsetLocal,
            triangularTripBaseScale);

        portal.position = targetCenter - portalRotation * scaledLocalCenterOffset;
    }

    private void HideCorridorCopies()
    {
        for (int i = corridorCopies.Count - 1; i >= 0; i--)
        {
            GameObject portal = corridorCopies[i];
            if (portal == null)
            {
                continue;
            }

            portal.SetActive(false);

            if (portal.transform != triangularTripRoot)
            {
                Destroy(portal);
            }
        }

        corridorCopies.Clear();

        if (triangularTripRoot != null)
        {
            triangularTripRoot.gameObject.SetActive(false);
            triangularTripRoot.name = "WorldTour_Persistent_TriangularTrip";
        }
    }

    public IEnumerator FadeToBlack(float duration)
    {
        Initialize();

        if (canvasGroup == null)
        {
            yield break;
        }

        HideCorridorCopies();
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

        HideCorridorCopies();
        yield return AnimateAlpha(canvasGroup.alpha, 0f, duration);

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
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
        SceneManager.sceneLoaded -= HandleTransitionSceneLoaded;
        HideCorridorCopies();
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
