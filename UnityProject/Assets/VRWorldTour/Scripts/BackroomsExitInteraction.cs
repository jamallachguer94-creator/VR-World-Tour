using UnityEngine;

/// <summary>
/// Walk-through exit for THE BACKROOMS.
/// Approaching the EXIT automatically loads the portal hub; no controller button is required.
/// </summary>
[DisallowMultipleComponent]
public sealed class BackroomsExitInteraction : MonoBehaviour
{
    [SerializeField] private Transform playerRoot;
    [SerializeField] private Transform headTransform;
    [SerializeField] private Transform promptRoot;
    [SerializeField, Min(0.5f)] private float activationDistance = 3.6f;

    [SerializeField] private BackroomsEncounters encounters;

    private bool returnStarted;

    private void Awake()
    {
        ResolveReferences();
        MakeDoorPassable();
        if (promptRoot != null)
            promptRoot.gameObject.SetActive(false);
    }

    private void Update()
    {
        ResolveReferences();

        Transform playerReference = headTransform != null ? headTransform : playerRoot;
        if (playerReference == null)
            return;

        Vector3 playerPosition = playerReference.position;
        Vector3 exitPosition = transform.position;
        playerPosition.y = 0f;
        exitPosition.y = 0f;

        bool nearExit = (playerPosition - exitPosition).sqrMagnitude <=
                        activationDistance * activationDistance;

        UpdatePrompt(nearExit && (encounters == null || encounters.Complete));

        // The portal hub return is automatic and deliberately does not depend on
        // XR controller input, which differs between hand tracking and controllers.
        if (!nearExit || returnStarted)
            return;

        // Locked until all four monsters have been encountered.
        if (encounters != null && !encounters.Complete)
        {
            encounters.RemindLocked();
            return;
        }

        ReturnToPortalHub();
    }

    private void ResolveReferences()
    {
        if (playerRoot == null)
        {
            GameObject rig = GameObject.Find("OVRCameraRig");
            if (rig != null)
                playerRoot = rig.transform;
        }

        if (headTransform == null && Camera.main != null)
            headTransform = Camera.main.transform;
    }

    private void MakeDoorPassable()
    {
        // Older saved scenes may still have the original solid door collider.
        // Disable it at runtime so the EXIT can be walked through.
        Transform panel = transform.Find("Exit_Door_Panel");
        if (panel == null)
            return;

        Collider panelCollider = panel.GetComponent<Collider>();
        if (panelCollider != null)
            panelCollider.enabled = false;
    }

    private void UpdatePrompt(bool visible)
    {
        if (promptRoot == null)
            return;

        if (promptRoot.gameObject.activeSelf != visible)
            promptRoot.gameObject.SetActive(visible);
    }

    private void ReturnToPortalHub()
    {
        ExperienceSceneRouter router = ExperienceSceneRouter.Instance;
        if (router == null)
            router = FindAnyObjectByType<ExperienceSceneRouter>();

        if (router == null)
        {
            Debug.LogError("Cannot return to the portal hub: ExperienceSceneRouter is missing.", this);
            return;
        }

        if (router.IsTransitioning)
        {
            returnStarted = true;
            return;
        }

        returnStarted = true;
        Debug.Log("Backrooms EXIT reached. Returning to the portal hub (MainMenu).", this);
        router.ReturnToMainMenu();
    }
}
