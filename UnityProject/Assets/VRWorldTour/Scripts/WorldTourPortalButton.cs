using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Handles the destination card hover/reveal and opens the matching experience.
/// The card's CanvasGroup remains raycastable while visually hidden, so the
/// Meta controller ray can reveal it when the user points at the info area.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class WorldTourPortalButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Range(0, 6)]
    public int experienceIndex;

    public WorldTourPortalVisual portalVisual;
    public CanvasGroup informationCanvasGroup;
    public Transform informationCardRoot;
    public Renderer[] informationPanelRenderers;
    public Renderer informationHintRenderer;
    [Min(0.05f)] public float informationFadeDuration = 0.24f;

    [Header("Automatic Gate Entry")]
    public bool autoEnterOnProximity = true;
    [Min(0.25f)] public float autoEnterDistance = 1.7f;
    [Min(0.1f)] public float dwellSeconds = 1.5f;
    [Min(0.25f)] public float promptDistance = 4f;
    public TextMesh prompt;
    [Min(0.5f)] public float autoEnterVerticalRange = 2.4f;

    private Button button;
    private bool isOpening;
    private Coroutine informationRoutine;
    private Transform playerHead;
    private float dwell;
    private bool armed;          // set once the player has been outside the entry area
    private bool wasNear;
    private bool confirmWasDown;

    /// <summary>0..1 progress of standing in the portal.</summary>
    public float Charge => Mathf.Clamp01(dwell / dwellSeconds);

    private void Awake()
    {
        button = GetComponent<Button>();
        if (button == null)
        {
            Debug.LogError("WorldTourPortalButton requires a Button component.", this);
            enabled = false;
            return;
        }

        button.onClick.AddListener(BeginOpenExperience);
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            playerHead = mainCamera.transform;
        }

        if (informationCanvasGroup != null)
        {
            informationCanvasGroup.alpha = 0f;
            informationCanvasGroup.interactable = true;
            informationCanvasGroup.blocksRaycasts = true;
        }

        SetPanelRenderers(false);
        if (informationHintRenderer != null)
        {
            informationHintRenderer.enabled = true;
        }

        if (informationCardRoot != null)
        {
            informationCardRoot.localScale = Vector3.one * 0.94f;
        }
    }

    private void Update()
    {
        if (!autoEnterOnProximity ||
            isOpening ||
            portalVisual == null ||
            WorldTourSceneTransitionOverlay.IsManualPreviewSession)
        {
            return;
        }

        if (playerHead == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                playerHead = mainCamera.transform;
            }
        }

        if (playerHead == null)
        {
            return;
        }

        // Never arm while a transition runs: the rig is still being moved to its saved pose,
        // which lies inside the portal the player left by.
        ExperienceSceneRouter activeRouter = ExperienceSceneRouter.Instance;
        if (activeRouter != null && activeRouter.IsTransitioning)
        {
            armed = false;
            dwell = 0f;
            return;
        }

        Vector3 gatePosition = portalVisual.transform.position;
        Vector3 headPosition = playerHead.position;
        Vector3 toGate = gatePosition - headPosition;
        toGate.y = 0f;
        float distance = toGate.magnitude;

        bool near = distance <= promptDistance;
        if (near != wasNear)
        {
            wasNear = near;
            portalVisual.SetHighlighted(near);
            if (near) Play("portal_near");
        }

        // Re-arm only after stepping away, so returning next to a portal never re-enters it.
        if (distance > autoEnterDistance + 0.4f) armed = true;

        Vector3 look = Vector3.ProjectOnPlane(playerHead.forward, Vector3.up);
        bool inside = armed && distance <= autoEnterDistance &&
                      Mathf.Abs(headPosition.y - gatePosition.y) <= autoEnterVerticalRange &&
                      Vector3.Angle(look, toGate) <= 45f;

        dwell = inside ? dwell + Time.deltaTime : 0f;

        // Trigger (either hand) or the E key enters immediately while inside.
        bool confirm = TriggerDown(UnityEngine.XR.XRNode.RightHand) || TriggerDown(UnityEngine.XR.XRNode.LeftHand) ||
                       (Keyboard.current != null && Keyboard.current.eKey.isPressed);
        bool confirmed = inside && confirm && !confirmWasDown;
        confirmWasDown = confirm;

        if (prompt != null)
        {
            string text = !near ? string.Empty
                : !inside ? "WALK UP AND FACE THE PORTAL"
                : $"HOLD STILL TO ENTER  {Mathf.RoundToInt(Charge * 100f)}%\nor press TRIGGER / E";
            if (prompt.text != text) prompt.text = text;
        }

        if (inside && (confirmed || dwell >= dwellSeconds))
        {
            Play("portal_enter");
            BeginOpenExperience();
        }
    }

    private static bool TriggerDown(UnityEngine.XR.XRNode node)
    {
        var device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
        return device.isValid &&
               device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool down) && down;
    }

    private void Play(string clipName)
    {
        AudioClip clip = Resources.Load<AudioClip>("Backrooms/" + clipName);
        if (clip == null || portalVisual == null) return;
        AudioSource.PlayClipAtPoint(clip, portalVisual.transform.position + Vector3.up * 1.6f, 0.6f);
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(BeginOpenExperience);
        }

        if (informationRoutine != null)
        {
            StopCoroutine(informationRoutine);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (portalVisual != null)
        {
            portalVisual.SetHighlighted(true);
        }

        SetInformationVisible(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (portalVisual != null)
        {
            portalVisual.SetHighlighted(false);
        }

        SetInformationVisible(false);
    }

    private void SetInformationVisible(bool visible)
    {
        if (informationHintRenderer != null)
        {
            informationHintRenderer.enabled = !visible;
        }

        if (informationRoutine != null)
        {
            StopCoroutine(informationRoutine);
        }

        informationRoutine = StartCoroutine(AnimateInformationCard(visible));
    }

    private IEnumerator AnimateInformationCard(bool visible)
    {
        if (visible)
        {
            SetPanelRenderers(true);
        }

        float startAlpha = informationCanvasGroup != null
            ? informationCanvasGroup.alpha
            : (visible ? 0f : 1f);
        float targetAlpha = visible ? 1f : 0f;

        Vector3 startScale = informationCardRoot != null
            ? informationCardRoot.localScale
            : Vector3.one;
        Vector3 targetScale = Vector3.one * (visible ? 1f : 0.94f);

        float elapsed = 0f;
        float duration = Mathf.Max(0.05f, informationFadeDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            if (informationCanvasGroup != null)
            {
                informationCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            }

            if (informationCardRoot != null)
            {
                informationCardRoot.localScale = Vector3.Lerp(startScale, targetScale, t);
            }

            yield return null;
        }

        if (informationCanvasGroup != null)
        {
            informationCanvasGroup.alpha = targetAlpha;
        }

        if (informationCardRoot != null)
        {
            informationCardRoot.localScale = targetScale;
        }

        if (!visible)
        {
            SetPanelRenderers(false);
        }

        informationRoutine = null;
    }

    private void SetPanelRenderers(bool visible)
    {
        if (informationPanelRenderers == null)
        {
            return;
        }

        for (int i = 0; i < informationPanelRenderers.Length; i++)
        {
            if (informationPanelRenderers[i] != null)
            {
                informationPanelRenderers[i].enabled = visible;
            }
        }
    }

    private void BeginOpenExperience()
    {
        if (isOpening)
        {
            return;
        }

        ExperienceSceneRouter router = ExperienceSceneRouter.Instance;
        if (router == null)
        {
            router = FindAnyObjectByType<ExperienceSceneRouter>();
        }

        if (router == null)
        {
            Debug.LogError("No ExperienceSceneRouter exists in the active scene.", this);
            return;
        }

        isOpening = true;

        if (portalVisual != null)
        {
            portalVisual.PlayActivation();
        }

        // Use this activated gate as the origin of the procedural psychedelic passage.
        // The gate visuals remain untouched; the approach trigger starts the transition.
        Transform activatedGate = portalVisual != null ? portalVisual.transform : transform;
        router.OpenExperience(experienceIndex, activatedGate);
    }
}
