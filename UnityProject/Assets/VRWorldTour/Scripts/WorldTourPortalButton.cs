using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Connects a world-space portal plaque to one of the seven 360 experiences.
/// The plaque is a Unity UI Button so it can reuse Meta's existing
/// PointableCanvasModule controller-ray interaction.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class WorldTourPortalButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Range(0, 6)]
    public int experienceIndex;

    public WorldTourPortalVisual portalVisual;

    private Button button;
    private bool isOpening;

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
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(BeginOpenExperience);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (portalVisual != null)
        {
            portalVisual.SetHighlighted(true);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (portalVisual != null)
        {
            portalVisual.SetHighlighted(false);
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
        StartCoroutine(ActivateAndOpen(router));
    }

    private IEnumerator ActivateAndOpen(ExperienceSceneRouter router)
    {
        if (portalVisual != null)
        {
            portalVisual.PlayActivation();
        }

        // Give the player a short visual confirmation before changing scenes.
        yield return new WaitForSeconds(0.45f);
        router.OpenExperience(experienceIndex);
    }
}
