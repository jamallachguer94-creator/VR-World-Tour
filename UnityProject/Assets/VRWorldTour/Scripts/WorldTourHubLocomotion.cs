using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Optional comfort-oriented hub movement using the tracked controller thumbsticks.
/// Left stick moves relative to the headset's horizontal facing direction;
/// right stick performs snap turning. Disable this component to keep the hub stationary.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class WorldTourHubLocomotion : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform headTransform;

    [Header("Movement")]
    [SerializeField] private bool enableSmoothMovement = true;
    [SerializeField, Min(0.1f)] private float moveSpeed = 1.4f;
    [SerializeField, Range(0.05f, 0.5f)] private float stickDeadZone = 0.18f;
    [SerializeField, Min(-30f)] private float gravity = -9.81f;

    [Header("Turning")]
    [SerializeField] private bool enableSnapTurn = true;
    [SerializeField, Range(15f, 60f)] private float snapTurnAngle = 30f;
    [SerializeField, Range(0.1f, 1f)] private float snapTurnCooldown = 0.28f;

    private CharacterController characterController;
    private InputDevice leftController;
    private InputDevice rightController;
    private float verticalVelocity;
    private float nextSnapTurnTime;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        ConfigureCharacterController();
        RefreshDevices();
    }

    private void OnEnable()
    {
        RefreshDevices();
    }

    private void Update()
    {
        if (characterController == null || !characterController.enabled)
        {
            return;
        }

        if (!leftController.isValid || !rightController.isValid)
        {
            RefreshDevices();
        }

        Vector2 leftAxis = ReadThumbstick(leftController);
        Vector2 rightAxis = ReadThumbstick(rightController);

        ApplyMovement(leftAxis);
        ApplySnapTurn(rightAxis.x);
    }

    private void ConfigureCharacterController()
    {
        // The OVRCameraRig root stays at floor level; this capsule surrounds a
        // standing player while allowing the HMD to move naturally above it.
        characterController.height = 1.75f;
        characterController.radius = 0.28f;
        characterController.center = new Vector3(0f, 0.875f, 0f);
        characterController.skinWidth = 0.04f;
        characterController.stepOffset = 0.25f;
        characterController.slopeLimit = 45f;
        characterController.minMoveDistance = 0f;
    }

    private void RefreshDevices()
    {
        leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
    }

    private static Vector2 ReadThumbstick(InputDevice device)
    {
        if (!device.isValid)
        {
            return Vector2.zero;
        }

        return device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 axis)
            ? axis
            : Vector2.zero;
    }

    private void ApplyMovement(Vector2 axis)
    {
        if (!enableSmoothMovement)
        {
            verticalVelocity = 0f;
            return;
        }

        if (axis.sqrMagnitude < stickDeadZone * stickDeadZone)
        {
            axis = Vector2.zero;
        }
        else
        {
            axis = Vector2.ClampMagnitude(axis, 1f);
        }

        Transform head = headTransform != null ? headTransform : transform;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        }

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 horizontalVelocity = (forward * axis.y + right * axis.x) * moveSpeed;

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -1.5f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 movement = horizontalVelocity + Vector3.up * verticalVelocity;
        characterController.Move(movement * Time.deltaTime);
    }

    private void ApplySnapTurn(float horizontalAxis)
    {
        if (!enableSnapTurn || Mathf.Abs(horizontalAxis) < 0.7f ||
            Time.time < nextSnapTurnTime)
        {
            return;
        }

        float direction = Mathf.Sign(horizontalAxis);
        Transform head = headTransform != null ? headTransform : transform;
        transform.RotateAround(head.position, Vector3.up, direction * snapTurnAngle);
        nextSnapTurnTime = Time.time + snapTurnCooldown;
    }
}
