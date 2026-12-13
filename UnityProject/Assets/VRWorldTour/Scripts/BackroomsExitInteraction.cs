using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

/// <summary>Shows BACK near the exit; A on the right controller returns to the hub.</summary>
[DisallowMultipleComponent]
public sealed class BackroomsExitInteraction : MonoBehaviour
{
    [SerializeField] private Transform playerRoot;
    [SerializeField] private Transform headTransform;
    [SerializeField] private Transform promptRoot;
    [SerializeField, Min(0.5f)] private float activationDistance = 3.1f;

    private XRInputDevice rightController;
    private bool previousPressed;

    private void Awake()
    {
        ResolveReferences();
        if (promptRoot != null) promptRoot.gameObject.SetActive(false);
    }

    private void Update()
    {
        ResolveReferences();
        if (playerRoot == null) return;

        Vector3 playerPosition = playerRoot.position;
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
        {
            ExperienceSceneRouter router = ExperienceSceneRouter.Instance;
            if (router != null) router.ReturnToMainMenu();
            else Debug.LogError("ExperienceSceneRouter.Instance is missing.", this);
        }
        previousPressed = pressed;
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
            rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
    }

    private bool ReadReturnButton()
    {
#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) return true;
#endif
        if (!rightController.isValid)
            rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        return rightController.isValid &&
               rightController.TryGetFeatureValue(XRCommonUsages.primaryButton, out bool pressed) &&
               pressed;
    }
}
