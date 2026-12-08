using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Persistent screen-space portal transition. It fades to black while concentric
/// energy rings animate, waits for the destination 360 video to prepare, then
/// reveals the panoramic scene. The router enforces a five-second minimum.
/// </summary>
[DisallowMultipleComponent]
public sealed class WorldTourSceneTransitionOverlay : MonoBehaviour
{
    private CanvasGroup canvasGroup;
    private Text destinationLabel;
    private RectTransform[] animatedRings;
    private float[] ringSpeeds;
    private bool overlayCreated;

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

    private void Update()
    {
        if (animatedRings == null)
        {
            return;
        }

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

    public void SetDestination(string displayName)
    {
        Initialize();

        if (destinationLabel != null)
        {
            destinationLabel.text = "ENTERING  " + displayName;
        }
    }

    public IEnumerator FadeToBlack(float duration)
    {
        Initialize();

        if (canvasGroup == null)
        {
            yield break;
        }

        canvasGroup.transform.parent.gameObject.SetActive(true);
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        yield return AnimateAlpha(canvasGroup.alpha, 1f, duration);
    }

    public IEnumerator FadeFromBlack(float duration)
    {
        Initialize();

        if (canvasGroup == null)
        {
            yield break;
        }

        yield return AnimateAlpha(canvasGroup.alpha, 0f, duration);

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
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
