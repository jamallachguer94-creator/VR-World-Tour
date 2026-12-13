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
    private const float ExpectedTransitionClipLength = 5.208f;
    private const float TransitionClipLengthTolerance = 0.15f;
    // The imported Sketchfab asset already contains the animated geometric parts.
    // Duplicating the entire model creates overlapping nested arches rather than
    // making its internal animation feel like a passage around the viewer.
    private const float PortalTargetDiameter = 4.2f;
    private const float ApproachDistanceBeyondGate = 4.0f;
    private const float EnclosureHoldSeconds = 0.45f;
    private const float PassageDistanceBehindPlayer = 6.0f;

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

    // Prevent proximity-based gate entry from launching a real scene transition
    // while the isolated visual preview is running.
    // Once the isolated preview has been used, keep proximity auto-entry locked
    // for the remainder of this Play Mode session. This prevents the player from
    // immediately being routed into a destination while trying to inspect the result.
    public static bool IsManualPreviewSession { get; private set; }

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
        AnimationClip[] controllerClips =
            animator != null && animator.runtimeAnimatorController != null
                ? animator.runtimeAnimatorController.animationClips
                : null;

        AnimationClip preparedClip = controllerClips != null
            ? System.Array.Find(
                controllerClips,
                clip => clip != null &&
                        Mathf.Abs(clip.length - ExpectedTransitionClipLength) <=
                        TransitionClipLengthTolerance)
            : null;

        triangularTripConfigured = preparedClip != null;

        if (!triangularTripConfigured)
        {
            string foundDurations = controllerClips == null || controllerClips.Length == 0
                ? "<no controller clips>"
                : string.Join(
                    ", ",
                    System.Array.ConvertAll(
                        controllerClips,
                        clip => clip != null
                            ? clip.name + " (" + clip.length.ToString("F2") + " s)"
                            : "<null>"));

            Debug.LogError(
                "Triangular Trip is not ready: the Animator Controller must reference the trimmed " +
                "Sketchfab transition clip of approximately " +
                ExpectedTransitionClipLength.ToString("F3") + " seconds. " +
                "Controller currently exposes: " + foundDurations + ". " +
                "Open MainMenu and run VR World Tour > Prepare Triangular Trip Animation (Sketchfab), " +
                "then save the scene before testing again.",
                animator != null ? animator : modelObject);
            return;
        }

        Debug.Log(
            "Triangular Trip ready. Prepared animation: " +
            preparedClip.name + " (" + preparedClip.length.ToString("F2") + " seconds).",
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
        IsManualPreviewSession = true;
        StartCoroutine(RunManualPassageTest());
    }

    private IEnumerator RunManualPassageTest()
    {
        Transform previousGate = activatedGate;
        if (activatedGate == null)
        {
            activatedGate = FindBestForwardGate(FindTransitionCamera());
        }

        if (activatedGate != null)
        {
            Debug.Log(
                "Isolated preview using gate '" + activatedGate.name +
                "' as its approach reference. No scene will be loaded.",
                activatedGate);
        }
        else
        {
            Debug.LogWarning(
                "No forward-facing destination gate was found for the isolated preview. " +
                "The passage will use the headset's forward direction as a fallback.",
                this);
        }

        Debug.Log("Starting isolated Triangular Trip passage preview. No scene will be loaded.", this);
        yield return PlayTriangularTripDeparture(5.208f);
        activatedGate = previousGate;
        // Keep proximity activation suppressed until Play Mode is stopped.
        // The user can then restart Play Mode to test a real destination gate.
        manualPassageTestRunning = false;
        Debug.Log("Isolated Triangular Trip passage preview finished. " +
                  "Automatic gate entry remains suppressed until Play Mode is restarted.", this);
    }

    /// <summary>
    /// Plays the original imported Sketchfab model once. Its internal animated
    /// geometry approaches the selected gate, moves through the tracked viewer
    /// position, pauses briefly around the player, then clears behind them.
    /// This script never repositions the XR camera; normal head tracking remains active.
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

        // The isolated preview automatically uses the gate most closely aligned
        // with the headset's forward direction. Production transitions supply the
        // exact activated gate through SetActivatedGate().
        if (activatedGate == null)
        {
            activatedGate = FindBestForwardGate(transitionCamera);
        }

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

        if (activatedGate != null)
        {
            float measuredGateDistance = Vector3.Dot(
                Vector3.ProjectOnPlane(activatedGate.position - cameraStartPosition, Vector3.up),
                cameraForward);

            // Keep the real gate distance. The former 3 m upper clamp caused the
            // model to start near the player even when the selected gate was much
            // farther away, removing the visible approach from that gate.
            transitionGateDistance = measuredGateDistance > 0.75f
                ? measuredGateDistance
                : 2.5f;
        }
        else
        {
            transitionGateDistance = 2.5f;
        }

        Debug.Log(
            "Triangular Trip passage direction: " + cameraForward +
            "; gate distance: " + transitionGateDistance.ToString("F2") +
            " m; using one original animated model instance.",
            this);

        PrepareCorridorCopies();

        float safeDuration = Mathf.Max(0.1f, duration);
        float holdDuration = Mathf.Min(EnclosureHoldSeconds, safeDuration * 0.2f);
        float travelDuration = Mathf.Max(0.05f, safeDuration - holdDuration);
        float totalTravelDistance =
            ApproachDistanceBeyondGate +
            transitionGateDistance +
            PassageDistanceBehindPlayer;

        // Allocate the available travel time in proportion to each real-world
        // segment. The sequence is: beyond gate -> gate -> player -> behind player.
        float approachDuration =
            travelDuration * (ApproachDistanceBeyondGate / totalTravelDistance);
        float enterPlayerDuration =
            travelDuration * (transitionGateDistance / totalTravelDistance);
        float exitPlayerDuration =
            travelDuration * (PassageDistanceBehindPlayer / totalTravelDistance);

        float approachEnd = approachDuration;
        float enterPlayerEnd = approachEnd + enterPlayerDuration;
        float enclosureEnd = enterPlayerEnd + holdDuration;

        float elapsed = 0f;

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        canvasGroup.alpha = 0f;

        while (elapsed < safeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float currentDistance;

            if (elapsed <= approachEnd)
            {
                // Phase 1: the original animated structure moves from beyond the
                // selected gate onto the gate plane.
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, approachDuration));
                float eased = Mathf.SmoothStep(0f, 1f, t);
                currentDistance = transitionGateDistance +
                                  ApproachDistanceBeyondGate * (1f - eased);
            }
            else if (elapsed <= enterPlayerEnd)
            {
                // Phase 2: the structure advances from the gate plane to the
                // tracked headset position. Its internal Sketchfab animation
                // continues playing while the viewer enters the geometry.
                float t = Mathf.Clamp01(
                    (elapsed - approachEnd) / Mathf.Max(0.01f, enterPlayerDuration));
                float eased = Mathf.SmoothStep(0f, 1f, t);
                currentDistance = transitionGateDistance * (1f - eased);
            }
            else if (elapsed <= enclosureEnd)
            {
                // Phase 3: hold the animated geometry around the player briefly.
                // The headset remains free to track and rotate normally.
                currentDistance = 0f;
            }
            else
            {
                // Phase 4: continue beyond the headset and clear behind the player.
                float t = Mathf.Clamp01(
                    (elapsed - enclosureEnd) / Mathf.Max(0.01f, exitPlayerDuration));
                float eased = Mathf.SmoothStep(0f, 1f, t);
                currentDistance = -PassageDistanceBehindPlayer * eased;
            }

            for (int i = 0; i < corridorCopies.Count; i++)
            {
                GameObject portal = corridorCopies[i];
                if (portal != null)
                {
                    PositionPortalCenter(portal.transform, currentDistance);
                }
            }

            // Keep the hub subtly visible until the geometry clears; the router
            // then performs the full fade to black and loads the destination.
            canvasGroup.alpha = Mathf.Lerp(
                0f,
                0.08f,
                Mathf.SmoothStep(0f, 1f, elapsed / safeDuration));

            yield return null;
        }

        HideCorridorCopies();
        canvasGroup.alpha = 0f;
    }

    private void PrepareCorridorCopies()
    {
        HideCorridorCopies();
        corridorCopies.Clear();

        // Reuse the single imported Sketchfab model. Its hierarchy already
        // contains the animated geometric elements; duplicating the whole asset
        // produces overlapping copies and unnecessary renderer/draw-call cost.
        GameObject portalObject = triangularTripRoot.gameObject;
        portalObject.name = "WorldTour_TriangularTrip_Portal";
        portalObject.transform.SetParent(transform, true);
        portalObject.transform.localScale = triangularTripBaseScale;

        Animator animator = portalObject.GetComponentInChildren<Animator>(true);
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            Debug.LogError(
                "The Triangular Trip model has no configured Animator Controller.",
                portalObject);
            portalObject.SetActive(false);
            return;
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

        PositionPortalCenter(
            portalObject.transform,
            transitionGateDistance + ApproachDistanceBeyondGate);

        corridorCopies.Add(portalObject);
    }

    private void PositionPortalCenter(Transform portal, float distance)
    {
        portal.rotation = portalRotation;
        portal.localScale = triangularTripBaseScale;

        // Re-centre against the live tracked camera position so normal head
        // translation does not leave the passage behind the viewer.
        Vector3 liveCameraPosition = transitionCamera != null
            ? transitionCamera.transform.position
            : cameraStartPosition;
        Vector3 targetCenter = liveCameraPosition + cameraForward * distance;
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
        SceneManager.sceneLoaded -= HandleTransitionSceneLoaded;
        manualPassageTestRunning = false;
        IsManualPreviewSession = false;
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
