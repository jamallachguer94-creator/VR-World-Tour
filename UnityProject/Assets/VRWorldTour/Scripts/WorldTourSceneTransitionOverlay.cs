using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent world-transition overlay. When the MainMenu contains the imported
/// triangular_trip model, this component moves that scene instance under the
/// persistent router, hides it during normal play, and animates it around the
/// headset view during world changes. The camera is never moved.
/// If the model is unavailable, the original 2D ring transition remains as a fallback.
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldTourSceneTransitionOverlay : MonoBehaviour
{
    private const string TriangularTripObjectName = "triangular_trip";
    private const float TripDistanceFromCamera = 1.8f;
    private const float TripTargetDiameter = 1.75f;
    private const float TripRootSpinDegreesPerSecond = 42f;

    private CanvasGroup canvasGroup;
    private Text destinationLabel;
    private RectTransform[] animatedRings;
    private float[] ringSpeeds;
    private bool overlayCreated;

    private Transform triangularTripRoot;
    private Vector3 triangularTripBaseScale;
    private Transform[] rotatingTripParts;
    private Quaternion[] rotatingTripPartInitialRotations;
    private Vector3[] rotatingTripPartAxes;
    private float[] rotatingTripPartSpeeds;
    private Quaternion tripMotionBaseRotation;
    private float tripMotionStartTime;

    public bool HasTriangularTrip => triangularTripRoot != null;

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

        // Keep the original 2D rings as a fallback only. When Triangular Trip is
        // present, the imported 3D model is the transition animation.
        if (!HasTriangularTrip)
        {
            CreateFallbackRings(canvasRect);
        }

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
        GameObject modelObject = GameObject.Find(TriangularTripObjectName);
        if (modelObject == null)
        {
            Debug.LogWarning(
                "Triangular Trip transition model was not found in MainMenu. " +
                "The 2D ring transition will be used as a fallback.",
                this);
            return;
        }

        triangularTripRoot = modelObject.transform;

        Renderer[] renderers = triangularTripRoot.GetComponentsInChildren<Renderer>(true);
        float largestDimension = 0f;
        if (renderers.Length > 0)
        {
            Bounds combinedBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combinedBounds.Encapsulate(renderers[i].bounds);
            }

            largestDimension = Mathf.Max(
                combinedBounds.size.x,
                combinedBounds.size.y,
                combinedBounds.size.z);
        }

        // Reparent the existing MainMenu instance under the persistent router.
        // This preserves the model across LoadSceneMode.Single scene changes.
        triangularTripRoot.SetParent(transform, true);
        triangularTripRoot.name = "WorldTour_Persistent_TriangularTrip";
        triangularTripBaseScale = triangularTripRoot.localScale;

        if (largestDimension > 0.001f)
        {
            float fitScale = Mathf.Clamp(
                TripTargetDiameter / largestDimension,
                0.05f,
                8f);
            triangularTripBaseScale *= fitScale;
        }

        Animator[] animators = triangularTripRoot.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] != null)
            {
                // The imported model has no authored motion clip. We animate its
                // torus elements directly so no empty Animator controller is needed.
                animators[i].enabled = false;
            }
        }

        Transform[] allParts = triangularTripRoot.GetComponentsInChildren<Transform>(true);
        List<Transform> torusParts = new List<Transform>();
        for (int i = 0; i < allParts.Length; i++)
        {
            if (allParts[i] != triangularTripRoot &&
                allParts[i].name.IndexOf("torus", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                torusParts.Add(allParts[i]);
            }
        }

        rotatingTripParts = torusParts.ToArray();
        rotatingTripPartInitialRotations = new Quaternion[rotatingTripParts.Length];
        rotatingTripPartAxes = new Vector3[rotatingTripParts.Length];
        rotatingTripPartSpeeds = new float[rotatingTripParts.Length];

        for (int i = 0; i < rotatingTripParts.Length; i++)
        {
            rotatingTripPartInitialRotations[i] = rotatingTripParts[i].localRotation;
            rotatingTripPartAxes[i] = (i % 3 == 0)
                ? Vector3.forward
                : (i % 3 == 1 ? Vector3.up : Vector3.right);

            float direction = (i % 2 == 0) ? 1f : -1f;
            rotatingTripPartSpeeds[i] = direction * (54f + i * 5.5f);
        }

        triangularTripRoot.gameObject.SetActive(false);
        Debug.Log(
            $"Triangular Trip transition model captured. Animated torus parts: {rotatingTripParts.Length}.",
            this);
    }

    private void HandleTransitionSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        if (triangularTripRoot == null)
        {
            // Supports starting directly in an Experience scene and later returning
            // to MainMenu, where the model first becomes available.
            CaptureTriangularTripFromMainMenu();

            if (HasTriangularTrip && animatedRings != null)
            {
                for (int i = 0; i < animatedRings.Length; i++)
                {
                    if (animatedRings[i] != null)
                    {
                        animatedRings[i].gameObject.SetActive(false);
                    }
                }
            }

            return;
        }

        // MainMenu is re-instantiated on ReturnToMainMenu. Hide and remove that
        // scene copy because the original model is already persistent under this router.
        GameObject reloadedSceneCopy = GameObject.Find(TriangularTripObjectName);
        if (reloadedSceneCopy != null &&
            reloadedSceneCopy.transform != triangularTripRoot)
        {
            reloadedSceneCopy.SetActive(false);
            Destroy(reloadedSceneCopy);
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleTransitionSceneLoaded;
    }

    private void CreateFallbackRings(RectTransform canvasRect)
    {
        Sprite ringSprite = CreateRingSprite();
        Color[] ringColors =
        {
            new Color(0.12f, 0.74f, 1f, 0.95f),
            new Color(0.55f, 0.28f, 1f, 0.90f),
            new Color(0.94f, 0.28f, 0.72f, 0.84f),
            new Color(0.20f, 0.90f, 0.86f, 0.78f)
        };

        animatedRings = new RectTransform[ringColors.Length];
        ringSpeeds = new float[] { 24f, -33f, 17f, -12f };

        for (int i = 0; i < ringColors.Length; i++)
        {
            GameObject ringObject = new GameObject(
                "Portal_Transition_Ring_" + (i + 1),
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            RectTransform ringRect = ringObject.GetComponent<RectTransform>();
            ringRect.SetParent(canvasRect, false);
            ringRect.anchorMin = new Vector2(0.5f, 0.5f);
            ringRect.anchorMax = new Vector2(0.5f, 0.5f);
            ringRect.anchoredPosition = Vector2.zero;
            ringRect.sizeDelta = Vector2.one * (235f + i * 74f);

            Image ringImage = ringObject.GetComponent<Image>();
            ringImage.sprite = ringSprite;
            ringImage.color = ringColors[i];
            ringImage.raycastTarget = false;

            animatedRings[i] = ringRect;
        }
    }

    private void Update()
    {
        if (animatedRings != null)
        {
            for (int i = 0; i < animatedRings.Length; i++)
            {
                if (animatedRings[i] == null)
                {
                    continue;
                }

                animatedRings[i].Rotate(
                    0f,
                    0f,
                    ringSpeeds[i] * Time.unscaledDeltaTime,
                    Space.Self);

                float pulse = 1f + 0.035f *
                    Mathf.Sin(Time.unscaledTime * 1.1f + i * 0.65f);

                float baseSize = 235f + i * 74f;
                animatedRings[i].sizeDelta = Vector2.one * baseSize * pulse;
            }
        }

        if (triangularTripRoot == null || !triangularTripRoot.gameObject.activeInHierarchy)
        {
            return;
        }

        float elapsed = Time.unscaledTime - tripMotionStartTime;
        triangularTripRoot.rotation =
            tripMotionBaseRotation *
            Quaternion.AngleAxis(elapsed * TripRootSpinDegreesPerSecond, Vector3.forward);

        for (int i = 0; i < rotatingTripParts.Length; i++)
        {
            Transform part = rotatingTripParts[i];
            if (part == null)
            {
                continue;
            }

            part.localRotation =
                rotatingTripPartInitialRotations[i] *
                Quaternion.AngleAxis(elapsed * rotatingTripPartSpeeds[i], rotatingTripPartAxes[i]);
        }
    }

    public void SetDestination(string displayName)
    {
        Initialize();

        if (destinationLabel != null)
        {
            destinationLabel.text = "ENTERING  " + displayName;
        }
    }

    /// <summary>
    /// Brings the imported Triangular Trip model into view and expands it before
    /// the normal black fade. The player camera is not translated or rotated.
    /// </summary>
    public IEnumerator PlayTriangularTripDeparture(float duration)
    {
        Initialize();

        if (!HasTriangularTrip || canvasGroup == null)
        {
            yield break;
        }

        if (!PositionTriangularTripInFrontOfCamera())
        {
            Debug.LogWarning(
                "Triangular Trip could not find an active headset camera. " +
                "Continuing with the standard fade transition.",
                this);
            yield break;
        }

        triangularTripRoot.gameObject.SetActive(true);
        triangularTripRoot.localScale = triangularTripBaseScale * 0.06f;
        tripMotionBaseRotation = triangularTripRoot.rotation;
        tripMotionStartTime = Time.unscaledTime;

        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.05f, duration);

        while (elapsed < safeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            triangularTripRoot.localScale = Vector3.Lerp(
                triangularTripBaseScale * 0.06f,
                triangularTripBaseScale * 1.08f,
                eased);

            // A subtle dimming keeps the current world visible around the model.
            canvasGroup.alpha = Mathf.Lerp(0f, 0.16f, eased);
            yield return null;
        }

        triangularTripRoot.localScale = triangularTripBaseScale * 1.08f;
        canvasGroup.alpha = 0.16f;
    }

    public IEnumerator FadeToBlack(float duration)
    {
        Initialize();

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

        if (HasTriangularTrip && PositionTriangularTripInFrontOfCamera())
        {
            triangularTripRoot.gameObject.SetActive(true);
            triangularTripRoot.localScale = triangularTripBaseScale * 1.08f;
            tripMotionBaseRotation = triangularTripRoot.rotation;
            tripMotionStartTime = Time.unscaledTime;

            float elapsed = 0f;
            float safeDuration = Mathf.Max(0.01f, duration);

            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                float eased = t * t * (3f - 2f * t);

                canvasGroup.alpha = 1f - eased;
                triangularTripRoot.localScale = Vector3.Lerp(
                    triangularTripBaseScale * 1.08f,
                    triangularTripBaseScale * 0.035f,
                    eased);

                yield return null;
            }

            canvasGroup.alpha = 0f;
            triangularTripRoot.localScale = triangularTripBaseScale * 0.035f;
            triangularTripRoot.gameObject.SetActive(false);
        }
        else
        {
            yield return AnimateAlpha(canvasGroup.alpha, 0f, duration);
        }

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
    }

    private bool PositionTriangularTripInFrontOfCamera()
    {
        if (triangularTripRoot == null)
        {
            return false;
        }

        Camera transitionCamera = Camera.main;
        if (transitionCamera == null)
        {
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null &&
                    cameras[i].enabled &&
                    cameras[i].gameObject.activeInHierarchy)
                {
                    transitionCamera = cameras[i];
                    break;
                }
            }
        }

        if (transitionCamera == null)
        {
            return false;
        }

        Transform cameraTransform = transitionCamera.transform;
        triangularTripRoot.position =
            cameraTransform.position + cameraTransform.forward * TripDistanceFromCamera;

        // Face the model toward the viewer while keeping the headset upright.
        triangularTripRoot.rotation =
            Quaternion.LookRotation(-cameraTransform.forward, cameraTransform.up);

        return true;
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

    private static Sprite CreateRingSprite()
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "WorldTour_Transition_Ring",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color[] pixels = new Color[size * size];
        float center = (size - 1) * 0.5f;
        float innerRadius = 0.36f;
        float outerRadius = 0.44f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - center) / center;
                float dy = (y - center) / center;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);

                float inner = Mathf.SmoothStep(innerRadius - 0.035f, innerRadius, radius);
                float outer = 1f - Mathf.SmoothStep(outerRadius, outerRadius + 0.035f, radius);
                float alpha = Mathf.Clamp01(inner * outer);

                float glow = Mathf.Exp(-Mathf.Pow((radius - 0.40f) * 24f, 2f));
                alpha = Mathf.Clamp01(alpha * 0.72f + glow * 0.28f);

                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f);
    }
}
