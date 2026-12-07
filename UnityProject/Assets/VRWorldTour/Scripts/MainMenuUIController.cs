using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Builds a clean world-space menu with five experience buttons at runtime.
/// Attach this component to the Main Camera in MainMenu.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class MainMenuUIController : MonoBehaviour
{
    private static readonly Color BackgroundColor = new Color(0.025f, 0.045f, 0.085f, 0.98f);
    private static readonly Color[] CardColors =
    {
        new Color(0.055f, 0.23f, 0.36f, 1f),
        new Color(0.075f, 0.29f, 0.36f, 1f),
        new Color(0.12f, 0.22f, 0.40f, 1f),
        new Color(0.22f, 0.18f, 0.38f, 1f),
        new Color(0.31f, 0.17f, 0.31f, 1f)
    };

    private Font uiFont;
    private bool menuCreated;

    private void Start()
    {
        if (menuCreated)
        {
            return;
        }

        Camera viewCamera = GetComponent<Camera>();
        if (viewCamera == null)
        {
            Debug.LogError("MainMenuUIController needs a Camera component.", this);
            return;
        }

        if (ExperienceSceneRouter.Instance == null)
        {
            Debug.LogError("No ExperienceSceneRouter was found in MainMenu.", this);
            return;
        }

        EnsureInputSystemEventSystem();
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildMenu(viewCamera);
        menuCreated = true;
    }

    private static void EnsureInputSystemEventSystem()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            eventSystem = Object.FindObjectOfType<EventSystem>();
        }

        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
        }

        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    private void BuildMenu(Camera viewCamera)
    {
        GameObject canvasObject = new GameObject(
            "WorldTour_MainMenuCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.SetParent(viewCamera.transform, false);
        canvasRect.localPosition = new Vector3(0f, 0f, 2.35f);
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one * 0.001f;
        canvasRect.sizeDelta = new Vector2(1600f, 900f);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = viewCamera;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.dynamicPixelsPerUnit = 10f;

        CreateImage("Background", canvasRect, Vector2.zero, new Vector2(1600f, 900f), BackgroundColor);

        CreateText(
            "Title",
            canvasRect,
            "VR WORLD TOUR",
            new Vector2(0f, 337f),
            new Vector2(1400f, 90f),
            68,
            Color.white,
            FontStyle.Bold);

        CreateText(
            "Subtitle",
            canvasRect,
            "FIVE EXPERIENCES  •  ONE IMMERSIVE WORLD",
            new Vector2(0f, 253f),
            new Vector2(1400f, 45f),
            25,
            new Color(0.62f, 0.78f, 0.91f, 1f),
            FontStyle.Normal);

        CreateImage(
            "HeaderAccent",
            canvasRect,
            new Vector2(0f, 218f),
            new Vector2(620f, 4f),
            new Color(0.16f, 0.72f, 0.88f, 1f));

        float[] cardPositions = { -570f, -285f, 0f, 285f, 570f };

        for (int i = 0; i < 5; i++)
        {
            CreateExperienceButton(canvasRect, i, cardPositions[i]);
        }

        CreateText(
            "Footer",
            canvasRect,
            "SELECT AN EXPERIENCE TO BEGIN",
            new Vector2(0f, -385f),
            new Vector2(1300f, 48f),
            22,
            new Color(0.60f, 0.69f, 0.80f, 1f),
            FontStyle.Normal);

        CreateText(
            "VersionLabel",
            canvasRect,
            "VR WORLD TOUR  •  5 EXPERIENCE SLOTS",
            new Vector2(0f, -425f),
            new Vector2(1300f, 30f),
            15,
            new Color(0.34f, 0.43f, 0.56f, 1f),
            FontStyle.Normal);
    }

    private void CreateExperienceButton(RectTransform parent, int index, float xPosition)
    {
        GameObject buttonObject = new GameObject(
            $"ExperienceButton_{index + 1:00}",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button));

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.SetParent(parent, false);
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = new Vector2(xPosition, -48f);
        buttonRect.sizeDelta = new Vector2(250f, 335f);

        Image cardImage = buttonObject.GetComponent<Image>();
        cardImage.color = CardColors[index];

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = cardImage;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = CardColors[index];
        colors.highlightedColor = Color.Lerp(CardColors[index], Color.white, 0.16f);
        colors.pressedColor = Color.Lerp(CardColors[index], Color.black, 0.18f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.25f, 0.28f, 0.32f, 0.55f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.12f;
        button.colors = colors;

        CreateImage(
            $"Accent_{index + 1:00}",
            buttonRect,
            new Vector2(0f, 145f),
            new Vector2(250f, 7f),
            new Color(0.38f, 0.84f, 0.96f, 1f));

        CreateText(
            $"Number_{index + 1:00}",
            buttonRect,
            $"{index + 1:00}",
            new Vector2(0f, 68f),
            new Vector2(220f, 82f),
            62,
            Color.white,
            FontStyle.Bold);

        CreateText(
            $"Name_{index + 1:00}",
            buttonRect,
            $"EXPERIENCE {index + 1:00}",
            new Vector2(0f, -14f),
            new Vector2(230f, 60f),
            25,
            Color.white,
            FontStyle.Bold);

        CreateText(
            $"Action_{index + 1:00}",
            buttonRect,
            "OPEN EXPERIENCE",
            new Vector2(0f, -111f),
            new Vector2(225f, 42f),
            17,
            new Color(0.77f, 0.88f, 0.96f, 1f),
            FontStyle.Bold);

        int sceneIndex = index;
        button.onClick.AddListener(() => ExperienceSceneRouter.Instance?.OpenExperience(sceneIndex));
    }

    private void CreateImage(
        string objectName,
        RectTransform parent,
        Vector2 anchoredPosition,
        Vector2 size,
        Color color)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private void CreateText(
        string objectName,
        RectTransform parent,
        string value,
        Vector2 anchoredPosition,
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
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Text text = textObject.GetComponent<Text>();
        text.font = uiFont;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
    }
}
