using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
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
    [Min(0.25f)] public float autoEnterDistance = 2.4f;
    [Min(0.5f)] public float autoEnterVerticalRange = 2.4f;

    private Button button;
    private bool isOpening;
    private Coroutine informationRoutine;
    private Transform playerHead;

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

        Vector3 gatePosition = portalVisual.transform.position;
        Vector3 headPosition = playerHead.position;
        Vector2 horizontalOffset = new Vector2(
            headPosition.x - gatePosition.x,
            headPosition.z - gatePosition.z);

        if (horizontalOffset.sqrMagnitude <= autoEnterDistance * autoEnterDistance &&
            Mathf.Abs(headPosition.y - gatePosition.y) <= autoEnterVerticalRange)
        {
            Debug.Log("Approaching portal. Starting the gate passage at " + horizontalOffset.magnitude.ToString("F2") + " m.", this);
            BeginOpenExperience();
        }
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
