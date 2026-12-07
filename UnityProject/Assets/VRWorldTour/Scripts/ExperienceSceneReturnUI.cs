using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Adds and wires a world-space return button in an experience scene.
/// Attach this component to the CenterEyeAnchor camera.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class ExperienceSceneReturnUI : MonoBehaviour
{
    private const string CanvasObjectName = "Experience_ReturnCanvas";

    private void Start()
    {
        if (ExperienceSceneRouter.Instance == null)
        {
            Debug.LogError("No ExperienceSceneRouter exists. Open this experience through MainMenu first.", this);
            return;
        }

        Camera viewCamera = GetComponent<Camera>();
        if (viewCamera == null)
        {
            Debug.LogError("ExperienceSceneReturnUI needs a Camera component.", this);
            return;
        }

        EnsureInputSystemEventSystem();

        RectTransform canvas = FindReturnCanvas();
        if (canvas == null)
        {
            canvas = BuildReturnButton(viewCamera);
        }

        ApplyReturnCanvasPose(canvas, viewCamera);

        Button returnButton = canvas.GetComponentInChildren<Button>(true);
        if (returnButton != null)
        {
            returnButton.onClick.RemoveAllListeners();
            returnButton.onClick.AddListener(
                () => ExperienceSceneRouter.Instance?.ReturnToMainMenu());
        }
    }

    /// <summary>
    /// Called by the editor setup tool so the return Canvas is saved in the scene.
    /// </summary>
    public void BuildReturnButtonForEditor()
    {
        if (Application.isPlaying)
        {
            return;
        }

        Camera viewCamera = GetComponent<Camera>();
        if (viewCamera == null)
        {
            Debug.LogError("Cannot build the return button: this object has no Camera.", this);
            return;
        }

        RectTransform canvas = FindReturnCanvas();
        if (canvas == null)
        {
            canvas = BuildReturnButton(viewCamera);
        }

        ApplyReturnCanvasPose(canvas, viewCamera);
    }

    private static void ApplyReturnCanvasPose(RectTransform canvasRect, Camera viewCamera)
    {
        canvasRect.SetParent(viewCamera.transform, false);
        canvasRect.localPosition = new Vector3(-0.28f, 0.25f, 1.05f);
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one * 0.001f;
        canvasRect.sizeDelta = new Vector2(460f, 112f);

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

    private RectTransform FindReturnCanvas()
    {
        Transform existing = transform.Find(CanvasObjectName);
        return existing != null ? existing.GetComponent<RectTransform>() : null;
    }

    private static void EnsureInputSystemEventSystem()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            eventSystem = Object.FindAnyObjectByType<EventSystem>();
        }

        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
        }

        bool hasMetaPointableModule = false;
        MonoBehaviour[] behaviours = eventSystem.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null &&
                behaviours[i].GetType().Name == "PointableCanvasModule")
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

    private static RectTransform BuildReturnButton(Camera viewCamera)
    {
        GameObject canvasObject = new GameObject(
            CanvasObjectName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.SetParent(viewCamera.transform, false);
        canvasRect.localPosition = new Vector3(-0.28f, 0.25f, 1.05f);
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one * 0.001f;
        canvasRect.sizeDelta = new Vector2(460f, 112f);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = viewCamera;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.dynamicPixelsPerUnit = 25f;

        GameObject buttonObject = new GameObject(
            "BackToMainMenuButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button));

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.SetParent(canvasRect, false);
        buttonRect.anchorMin = Vector2.zero;
        buttonRect.anchorMax = Vector2.one;
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        Image background = buttonObject.GetComponent<Image>();
        background.color = new Color(0.035f, 0.20f, 0.32f, 0.96f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.035f, 0.20f, 0.32f, 0.96f);
        colors.highlightedColor = new Color(0.10f, 0.36f, 0.50f, 1f);
        colors.pressedColor = new Color(0.02f, 0.12f, 0.22f, 1f);
        button.colors = colors;

        GameObject labelObject = new GameObject(
            "Label",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.SetParent(buttonRect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12f, 4f);
        labelRect.offsetMax = new Vector2(-12f, -4f);

        Text label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = "BACK TO MAIN MENU";
        label.fontSize = 28;
        label.fontStyle = FontStyle.Bold;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;

        return canvasRect;
    }
}
