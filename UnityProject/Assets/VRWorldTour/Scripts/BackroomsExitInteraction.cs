using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRInputDevices = UnityEngine.XR.InputDevices;
using XRNode = UnityEngine.XR.XRNode;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// Returns to the portal hub when the player crosses the exit trigger.
/// A/B on the right controller and E/Enter/Space in the Editor are backups.
/// </summary>
[DisallowMultipleComponent]
public sealed class BackroomsExitInteraction : MonoBehaviour
{
    [SerializeField] private Transform playerRoot;
    [SerializeField] private Transform headTransform;
    [SerializeField] private Transform promptRoot;
    [SerializeField, Min(0.5f)] private float activationDistance = 3.1f;

    private XRInputDevice rightController;
    private bool previousPressed;
    private bool returnRequested;

    private void Awake()
    {
        ResolveReferences();
        if (promptRoot != null) promptRoot.gameObject.SetActive(false);
    }

    private void Update()
    {
        ResolveReferences();
        if (playerRoot == null) return;

        Vector3 playerPosition = headTransform != null
            ? headTransform.position
            : playerRoot.position;
        Vector3 exitPosition = transform.position;
        playerPosition.y = 0f;
        exitPosition.y = 0f;
        bool near = (playerPosition - exitPosition).sqrMagnitude <=
                    activationDistance * activationDistance;

        if (promptRoot != null)
        {
            if (promptRoot.gameObject.activeSelf != near)
                promptRoot.gameObject.SetActive(near);

            if (near && headTransform != null)
            {
                Vector3 towardPlayer = headTransform.position - promptRoot.position;
                towardPlayer.y = 0f;
                if (towardPlayer.sqrMagnitude > 0.001f)
                    promptRoot.rotation = Quaternion.LookRotation(towardPlayer.normalized, Vector3.up);
            }
        }

        bool pressed = ReadReturnButton();
        if (near && pressed && !previousPressed)
            ReturnToHub("right controller A/B or keyboard");

        previousPressed = pressed;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (returnRequested || other == null) return;

        bool isPlayer =
            other.GetComponent<UnityEngine.CharacterController>() != null ||
            (playerRoot != null &&
             (other.transform == playerRoot || other.transform.IsChildOf(playerRoot)));

        if (isPlayer)
            ReturnToHub("exit doorway trigger");
    }

    private void ResolveReferences()
    {
        if (playerRoot == null)
        {
            GameObject rig = GameObject.Find("OVRCameraRig");
            if (rig != null) playerRoot = rig.transform;
        }

        if (headTransform == null && Camera.main != null)
            headTransform = Camera.main.transform;

        if (!rightController.isValid)
            rightController = XRInputDevices.GetDeviceAtXRNode(XRNode.RightHand);
    }

    private bool ReadReturnButton()
    {
#if UNITY_EDITOR
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.eKey.wasPressedThisFrame ||
             keyboard.enterKey.wasPressedThisFrame ||
             keyboard.spaceKey.wasPressedThisFrame))
            return true;
#endif

        if (!rightController.isValid)
            rightController = XRInputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        if (!rightController.isValid) return false;

        bool primaryPressed =
            rightController.TryGetFeatureValue(XRCommonUsages.primaryButton, out bool aPressed) &&
            aPressed;
        bool secondaryPressed =
            rightController.TryGetFeatureValue(XRCommonUsages.secondaryButton, out bool bPressed) &&
            bPressed;

        return primaryPressed || secondaryPressed;
    }

    private void ReturnToHub(string source)
    {
        if (returnRequested) return;

        ExperienceSceneRouter router = ExperienceSceneRouter.Instance;
        if (router != null)
        {
            if (router.IsTransitioning) return;

            returnRequested = true;
            Debug.Log("Backrooms exit activated by " + source + ". Returning to MainMenu.", this);
            router.ReturnToMainMenu();
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            Debug.LogError(
                "Backrooms exit cannot return: MainMenu is missing from the active Build Profile.",
                this);
            return;
        }

        returnRequested = true;
        Debug.LogWarning(
            "ExperienceSceneRouter was not found. Loading MainMenu directly as a fallback.",
            this);
        AsyncOperation operation = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        if (operation == null)
        {
            returnRequested = false;
            Debug.LogError("Unity could not start loading MainMenu.", this);
        }
    }
}
