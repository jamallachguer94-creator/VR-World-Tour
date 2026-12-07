using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class MainMenuUIController : MonoBehaviour
{
    private const int ExperienceCount = 7;
    private const string CanvasObjectName = "WorldTour_MainMenuCanvas";
    private const float CanvasDistance = 1.15f;
    private const float CanvasScale = 0.00085f;

    private static readonly Color BackgroundColor = new Color(0.025f, 0.045f, 0.085f, 0.98f);
    private static readonly Color[] CardColors =
    {
        new Color(0.055f, 0.23f, 0.36f, 1f),
        new Color(0.075f, 0.29f, 0.36f, 1f),
        new Color(0.12f, 0.22f, 0.40f, 1f),
        new Color(0.22f, 0.18f, 0.38f, 1f),
        new Color(0.31f, 0.17f, 0.31f, 1f),
        new Color(0.20f, 0.29f, 0.22f, 1f),
        new Color(0.28f, 0.30f, 0.32f, 1f)
    };

    private static readonly string[] ExperienceTitles =
    {
        "NASA SPACEWALK",
        "SWISS TRAIN",
        "VIRTUAL PLANT CELL",
        "EARTH 360 EXPLORER",
        "KRUSTY KRAB",
        "ANITKABIR 360",
        "COMING SOON"
    };

    private static readonly Vector2[] CardPositions =
    {
        new Vector2(-510f, 78f), new Vector2(-170f, 78f),
        new Vector2(170f, 78f), new Vector2(510f, 78f),
        new Vector2(-340f, -207f), new Vector2(0f, -207f),
        new Vector2(340f, -207f)
    };

    private Font uiFont;
    private bool menuReady;

    private void Start()
    {
        if (menuReady) return;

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

        RectTransform canvas = FindMenuCanvas();
        if (canvas == null) canvas = BuildMenu(viewCamera);

        ApplyMenuCanvasPose(canvas, viewCamera);
        WireMenuButtons(canvas);
        menuReady = true;
    }

    public void BuildMenuForEditor()
    {
        if (Application.isPlaying) return;

        Camera viewCamera = GetComponent<Camera>();
        if (viewCamera == null)
        {
            Debug.LogError("Cannot build the menu: this object has no Camera.", this);
            return;
        }

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        RectTransform canvas = FindMenuCanvas();

        if (canvas == null)
        {
            canvas = BuildMenu(viewCamera);
        }
        else
        {
            ClearMenuChildren(canvas);
            PopulateMenu(canvas);
        }

        ApplyMenuCanvasPose(canvas, viewCamera);
        WireMenuButtons(canvas);
    }

    private void ApplyMenuCanvasPose(RectTransform canvasRect, Camera viewCamera)
    {
        canvasRect.SetParent(viewCamera.transform, false);
        canvasRect.localPosition = new Vector3(0f, 0f, CanvasDistance);
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one * CanvasScale;
        canvasRect.sizeDelta = new Vector2(1600f, 900f);

        Canvas canvas = canvasRect.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = viewCamera;
            canvas.sortingOrder = 100;
        }

        CanvasScaler scaler = canvasRect.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.dynamicPixelsPerUnit = 25f;
        }
    }

    private RectTransform FindMenuCanvas()
    {
        Transform existing = transform.Find(CanvasObjectName);
        return existing != null ? existing.GetComponent<RectTransform>() : null;
    }

    private static void EnsureInputSystemEventSystem()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();

        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
        }

        bool hasMetaPointableModule = false;
        MonoBehaviour[] behaviours = eventSystem.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null && behaviours[i].GetType().Name == "PointableCanvasModule")
            {
                hasMetaPointableModule = true;
                break;
            }
        }

        if (!hasMetaPointableModule &&
            eventSystem.GetComponent<InputSystemUIInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    private RectTransform BuildMenu(Camera viewCamera)
    {
        GameObject canvasObject = new GameObject(
            CanvasObjectName, typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.SetParent(viewCamera.transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = viewCamera;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.dynamicPixelsPerUnit = 25f;

        PopulateMenu(canvasRect);
        return canvasRect;
    }

    private void PopulateMenu(RectTransform canvasRect)
    {
        CreateImage("Background", canvasRect, Vector2.zero,
            new Vector2(1600f, 900f), BackgroundColor);

        CreateText("Title", canvasRect, "VR WORLD TOUR",
            new Vector2(0f, 342f), new Vector2(1400f, 78f), 62, Color.white, FontStyle.Bold);

        CreateText("Subtitle", canvasRect, "SEVEN EXPERIENCES  •  ONE IMMERSIVE WORLD",
            new Vector2(0f, 270f), new Vector2(1400f, 42f), 23,
            new Color(0.62f, 0.78f, 0.91f, 1f), FontStyle.Normal);

        CreateImage("HeaderAccent", canvasRect, new Vector2(0f, 238f),
            new Vector2(620f, 4f), new Color(0.16f, 0.72f, 0.88f, 1f));

        for (int i = 0; i < ExperienceCount; i++)
        {
            CreateExperienceButton(canvasRect, i, CardPositions[i]);
        }

        CreateText("Footer", canvasRect, "SELECT AN EXPERIENCE TO BEGIN",
            new Vector2(0f, -365f), new Vector2(1300f, 42f), 20,
            new Color(0.60f, 0.69f, 0.80f, 1f), FontStyle.Normal);

        CreateText("VersionLabel", canvasRect, "VR WORLD TOUR  •  7 EXPERIENCE SLOTS",
            new Vector2(0f, -415f), new Vector2(1300f, 28f), 14,
            new Color(0.34f, 0.43f, 0.56f, 1f), FontStyle.Normal);
    }

    private static void ClearMenuChildren(RectTransform canvas)
    {
        for (int i = canvas.childCount - 1; i >= 0; i--)
        {
            Transform child = canvas.GetChild(i);

            // Meta XR's "Add Ray Interaction to Canvas" action creates a
            // Surface helper under the Canvas. Keep it when rebuilding menu UI,
            // otherwise the ray can no longer interact with the rebuilt cards.
            if (IsMetaRayCanvasSurface(child))
            {
                continue;
            }

            DestroyImmediate(child.gameObject);
        }
    }

    private static bool IsMetaRayCanvasSurface(Transform candidate)
    {
        if (candidate == null)
        {
            return false;
        }

        if (string.Equals(candidate.name, "Surface", StringComparison.Ordinal))
        {
            return true;
        }

        MonoBehaviour[] components = candidate.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] == null)
            {
                continue;
            }

            string typeName = components[i].GetType().Name;
            if (typeName.IndexOf("Pointable", StringComparison.OrdinalIgnoreCase) >= 0 ||
                typeName.IndexOf("BoundsClipper", StringComparison.OrdinalIgnoreCase) >= 0 ||
                typeName.IndexOf("CanvasSurface", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    private void WireMenuButtons(RectTransform canvas)
    {
        Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
        const string prefix = "ExperienceButton_";

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (!button.name.StartsWith(prefix, StringComparison.Ordinal)) continue;

            string numberText = button.name.Substring(prefix.Length);
            if (!int.TryParse(numberText, out int oneBasedIndex)) continue;

            int sceneIndex = oneBasedIndex - 1;
            if (sceneIndex < 0 || sceneIndex >= ExperienceCount) continue;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(
                () => ExperienceSceneRouter.Instance?.OpenExperience(sceneIndex));
        }
    }

    private void CreateExperienceButton(RectTransform parent, int index, Vector2 position)
    {
        GameObject buttonObject = new GameObject(
            $"ExperienceButton_{index + 1:00}",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.SetParent(parent, false);
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = position;
        buttonRect.sizeDelta = new Vector2(290f, 230f);

        Image cardImage = buttonObject.GetComponent<Image>();
        cardImage.color = CardColors[index];

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = cardImage;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        ColorBlock colors = button.colors;
        colors.normalColor = CardColors[index];
        colors.highlightedColor = Color.Lerp(CardColors[index], Color.white, 0.16f);
        colors.pressedColor = Color.Lerp(CardColors[index], Color.black, 0.18f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.25f, 0.28f, 0.32f, 0.55f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.12f;
        button.colors = colors;

        CreateImage($"Accent_{index + 1:00}", buttonRect,
            new Vector2(0f, 94f), new Vector2(290f, 6f), new Color(0.38f, 0.84f, 0.96f, 1f));
        CreateText($"Number_{index + 1:00}", buttonRect, $"{index + 1:00}",
            new Vector2(0f, 46f), new Vector2(250f, 58f), 48, Color.white, FontStyle.Bold);
        CreateText($"Name_{index + 1:00}", buttonRect, ExperienceTitles[index],
            new Vector2(0f, -15f), new Vector2(270f, 52f), 20, Color.white, FontStyle.Bold);
        CreateText($"Action_{index + 1:00}", buttonRect, "OPEN EXPERIENCE",
            new Vector2(0f, -77f), new Vector2(260f, 34f), 14,
            new Color(0.77f, 0.88f, 0.96f, 1f), FontStyle.Bold);
    }

    private void CreateImage(string objectName, RectTransform parent,
        Vector2 position, Vector2 size, Color color)
    {
        GameObject imageObject = new GameObject(
            objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private void CreateText(string objectName, RectTransform parent, string value,
        Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style)
    {
        GameObject textObject = new GameObject(
            objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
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
