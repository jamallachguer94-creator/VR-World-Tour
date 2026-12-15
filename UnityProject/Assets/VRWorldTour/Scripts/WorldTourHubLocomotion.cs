using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// Hub movement for both Quest controllers and desktop Play Mode testing.
///
/// VR:
/// - Left thumbstick moves relative to the headset's horizontal facing.
/// - Press the left stick to sprint.
/// - Right thumbstick turns (snap by default; click the right stick to switch to smooth turning).
///
/// Desktop Play Mode:
/// - WASD moves the player around the hub.
/// - Hold the right mouse button and move the mouse to look around.
/// - Left Shift moves faster.
/// - Escape releases the mouse cursor.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class WorldTourHubLocomotion : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform headTransform;

    [Header("VR Movement")]
    [SerializeField] private bool enableSmoothMovement = true;
    [SerializeField, Min(0.1f)] private float moveSpeed = 1.4f;
    [SerializeField, Range(0.05f, 0.5f)] private float stickDeadZone = 0.18f;
    [SerializeField, Min(-30f)] private float gravity = -9.81f;

    [Header("Spawn Grounding")]
    [SerializeField] private bool alignSpawnToHubFloor = true;
    [SerializeField, Min(0.5f)] private float spawnProbeHeight = 3f;
    [SerializeField, Min(5f)] private float spawnProbeDistance = 1000f;
    [SerializeField, Range(0.005f, 0.08f)] private float spawnGroundOffset = 0.025f;
    [SerializeField, Range(0f, 0.3f)] private float trackingSpaceHeightOffset = 0.22f;

    [Header("VR Turning")]
    [SerializeField] private bool enableSnapTurn = true;
    [SerializeField, Range(15f, 60f)] private float snapTurnAngle = 30f;
    [SerializeField, Range(0.1f, 1f)] private float snapTurnCooldown = 0.28f;

    [SerializeField, Range(30f, 120f)] private float smoothTurnSpeed = 70f;
    [SerializeField] private bool useSnapTurn = true;

    [Header("Comfort")]
    [SerializeField, Min(1f)] private float sprintMultiplier = 1.8f;
    [SerializeField, Min(0.5f)] private float acceleration = 7f;

    private const float DesktopEyeHeight = 1.6f;

    private Vector3 planarVelocity;
    private bool sprinting, leftClickWasDown, rightClickWasDown, snapArmed = true;

    public bool UsingSnapTurn => useSnapTurn;
    public bool IsSprinting => sprinting;

    [Header("Desktop Play Mode Controls")]
    [SerializeField] private bool enableDesktopPlayModeControls = true;
    [SerializeField, Min(0.1f)] private float desktopMoveSpeed = 4f;
    [SerializeField, Min(1f)] private float desktopSprintMultiplier = 2f;
    [SerializeField, Min(0.1f)] private float desktopMouseSensitivity = 2.2f;
    [SerializeField, Range(45f, 85f)] private float desktopMaxLookAngle = 80f;

    private CharacterController characterController;
    private XRInputDevice leftController;
    private XRInputDevice rightController;
    private float verticalVelocity;
    private float nextSnapTurnTime;
    private float desktopPitch;
    private bool desktopMovementActive;
    private bool desktopSprintActive;
    private bool desktopMouseLookActive;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLockMode;

    /// <summary>Configure the existing XR rig for seated Backrooms movement.</summary>
    public void ConfigureForBackrooms(Transform trackedHead)
    {
        headTransform = trackedHead;
        enableSmoothMovement = true;
        moveSpeed = 1.35f;
        alignSpawnToHubFloor = true;
        trackingSpaceHeightOffset = 0f;
        enableSnapTurn = true;
        snapTurnAngle = 30f;
        snapTurnCooldown = 0.30f;

        if (characterController == null)
            characterController = GetComponent<CharacterController>();
        if (characterController != null)
            ConfigureCharacterController();
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        ConfigureCharacterController();
        RefreshDevices();

        if (headTransform != null)
        {
            desktopPitch = NormalizeAngle(headTransform.localEulerAngles.x);
        }
    }

    private IEnumerator Start()
    {
        // Head height must be measured from the floor, not from where the headset started.
        if (OVRManager.instance != null)
            OVRManager.instance.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;

        // Without a headset the tracked camera sits on the floor; lift it for desktop testing.
        if (Application.isEditor && !XRSettings.isDeviceActive && headTransform != null &&
            headTransform.parent != null && headTransform.parent != transform)
        {
            Vector3 eye = headTransform.parent.localPosition;
            eye.y = DesktopEyeHeight;
            headTransform.parent.localPosition = eye;
        }

        if (!alignSpawnToHubFloor)
        {
            yield break;
        }

        // Let the OVR rig and physics scene initialize before correcting its
        // root position. Raycast directly against Hub_Floor so the dome,
        // portal frames and other colliders cannot be mistaken for ground.
        yield return null;
        yield return new WaitForFixedUpdate();
        yield return null;

        ApplyTrackingSpaceHeightOffset();
        AlignSpawnToHubFloor();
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

        Vector2 movementAxis = ReadThumbstick(leftController);
        Vector2 turnAxis = ReadThumbstick(rightController);

        bool leftClick = ReadClick(leftController);
        if (leftClick && !leftClickWasDown) sprinting = !sprinting;
        leftClickWasDown = leftClick;
        if (movementAxis.sqrMagnitude < stickDeadZone * stickDeadZone) sprinting = false;

        bool rightClick = ReadClick(rightController);
        if (rightClick && !rightClickWasDown) useSnapTurn = !useSnapTurn;
        rightClickWasDown = rightClick;

        ApplyDesktopControls(ref movementAxis);
        FollowHead();
        ApplyMovement(movementAxis);
        ApplyTurn(turnAxis.x);
    }

    private void OnDisable()
    {
        ReleaseDesktopMouseLook();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            ReleaseDesktopMouseLook();
        }
    }

    private void OnGUI()
    {
        if (!Application.isEditor || !Application.isPlaying ||
            !enableDesktopPlayModeControls)
        {
            return;
        }

        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 13,
            wordWrap = true,
            padding = new RectOffset(12, 12, 7, 7)
        };

        GUI.Label(
            new Rect(14f, 14f, 345f, 56f),
            "DESKTOP PREVIEW\nWASD: move   SHIFT: sprint   Hold RMB: look   ESC: release mouse",
            style);
    }

    private void ApplyTrackingSpaceHeightOffset()
    {
        // Raise the tracked head and hands slightly without lifting the body collider
        // off the floor. CenterEyeAnchor is parented to the OVRCameraRig TrackingSpace.
        if (headTransform == null || headTransform.parent == null || trackingSpaceHeightOffset <= 0f)
        {
            return;
        }

        Transform trackingSpace = headTransform.parent;
        Vector3 localPosition = trackingSpace.localPosition;
        localPosition.y += trackingSpaceHeightOffset;
        trackingSpace.localPosition = localPosition;
    }

    private void AlignSpawnToHubFloor()
    {
        if (characterController == null || !characterController.enabled)
        {
            Debug.LogError("Hub spawn alignment requires an enabled CharacterController.", this);
            return;
        }

        GameObject floorObject = GameObject.Find("Hub_Floor");
        if (floorObject == null)
        {
            Debug.LogError("Hub_Floor was not found. The portal hub may not have been generated.", this);
            return;
        }

        Collider floorCollider = floorObject.GetComponent<Collider>();
        if (floorCollider == null || !floorCollider.enabled)
        {
            Debug.LogError("Hub_Floor has no enabled collider. The player cannot be grounded.", floorObject);
            return;
        }

        float originY = Mathf.Max(
            transform.position.y + spawnProbeHeight,
            floorCollider.bounds.max.y + spawnProbeHeight);

        Vector3 probeOrigin = new Vector3(
            transform.position.x,
            originY,
            transform.position.z);

        Ray floorProbe = new Ray(probeOrigin, Vector3.down);
        if (!floorCollider.Raycast(floorProbe, out RaycastHit floorHit, spawnProbeDistance))
        {
            Debug.LogError(
                "The OVRCameraRig spawn point is not above the Hub_Floor collider. " +
                "Check the floor mesh collider and the rig's X/Z starting position.",
                this);
            return;
        }

        float currentFootY = characterController.bounds.min.y;
        float targetFootY = floorHit.point.y + spawnGroundOffset;
        float correction = targetFootY - currentFootY;

        if (Mathf.Abs(correction) > 0.001f)
        {
            characterController.enabled = false;
            transform.position += Vector3.up * correction;
            characterController.enabled = true;
            Physics.SyncTransforms();
        }

        verticalVelocity = -1f;

        Debug.Log(
            $"VR World Tour spawn aligned to Hub_Floor at Y={floorHit.point.y:F3}. " +
            $"Rig correction: {correction:F3} m.",
            this);
    }

    private void ConfigureCharacterController()
    {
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

    private static Vector2 ReadThumbstick(XRInputDevice device)
    {
        if (!device.isValid)
        {
            return Vector2.zero;
        }

        return device.TryGetFeatureValue(XRCommonUsages.primary2DAxis, out Vector2 axis)
            ? axis
            : Vector2.zero;
    }

    private void ApplyDesktopControls(ref Vector2 movementAxis)
    {
        desktopMovementActive = false;
        desktopSprintActive = false;

        if (!Application.isEditor || !enableDesktopPlayModeControls ||
            Keyboard.current == null)
        {
            ReleaseDesktopMouseLook();
            return;
        }

        Keyboard keyboard = Keyboard.current;
        float horizontal = 0f;
        float forward = 0f;

        if (keyboard.aKey.isPressed) horizontal -= 1f;
        if (keyboard.dKey.isPressed) horizontal += 1f;
        if (keyboard.sKey.isPressed) forward -= 1f;
        if (keyboard.wKey.isPressed) forward += 1f;

        Vector2 keyboardAxis = new Vector2(horizontal, forward);
        if (keyboardAxis.sqrMagnitude > 1f)
        {
            keyboardAxis.Normalize();
        }

        // Keyboard input takes priority when the user is actively moving on PC.
        if (keyboardAxis.sqrMagnitude > 0.001f)
        {
            movementAxis = keyboardAxis;
            desktopMovementActive = true;
            desktopSprintActive = keyboard.leftShiftKey.isPressed ||
                                  keyboard.rightShiftKey.isPressed;
        }

        Mouse mouse = Mouse.current;
        bool wantsMouseLook = mouse != null && mouse.rightButton.isPressed &&
                              !keyboard.escapeKey.wasPressedThisFrame;

        if (wantsMouseLook)
        {
            if (!desktopMouseLookActive)
            {
                previousCursorVisible = Cursor.visible;
                previousCursorLockMode = Cursor.lockState;
                desktopMouseLookActive = true;
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }

            Vector2 delta = mouse.delta.ReadValue();
            Transform head = headTransform != null ? headTransform : transform;

            float yaw = delta.x * desktopMouseSensitivity * 0.08f;
            transform.RotateAround(head.position, Vector3.up, yaw);

            desktopPitch = Mathf.Clamp(
                desktopPitch - delta.y * desktopMouseSensitivity * 0.08f,
                -desktopMaxLookAngle,
                desktopMaxLookAngle);

            if (headTransform != null)
            {
                headTransform.localRotation = Quaternion.Euler(desktopPitch, 0f, 0f);
            }
        }
        else
        {
            ReleaseDesktopMouseLook();
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            ReleaseDesktopMouseLook();
        }
    }

    private void ReleaseDesktopMouseLook()
    {
        if (!desktopMouseLookActive)
        {
            return;
        }

        Cursor.lockState = previousCursorLockMode;
        Cursor.visible = previousCursorVisible;
        desktopMouseLookActive = false;
    }

    private void ApplyMovement(Vector2 axis)
    {
        if (!enableSmoothMovement)
        {
            verticalVelocity = 0f;
            return;
        }

        float magnitude = Mathf.Min(1f, axis.magnitude);
        if (magnitude < stickDeadZone)
            axis = Vector2.zero;
        else   // rescale so speed starts at zero just outside the dead zone
            axis = axis.normalized * ((magnitude - stickDeadZone) / (1f - stickDeadZone));

        Transform head = headTransform != null ? headTransform : transform;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        }

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        float speed = desktopMovementActive
            ? desktopMoveSpeed * (desktopSprintActive ? desktopSprintMultiplier : 1f)
            : moveSpeed * (sprinting ? sprintMultiplier : 1f);
        Vector3 wanted = (forward * axis.y + right * axis.x) * speed;
        planarVelocity = Vector3.MoveTowards(planarVelocity, wanted, acceleration * Time.deltaTime);
        Vector3 horizontalVelocity = planarVelocity;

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

    private void ApplyTurn(float horizontalAxis)
    {
        if (!enableSnapTurn) return;
        Transform head = headTransform != null ? headTransform : transform;

        if (!useSnapTurn)
        {
            if (Mathf.Abs(horizontalAxis) > stickDeadZone)
                transform.RotateAround(head.position, Vector3.up,
                    horizontalAxis * smoothTurnSpeed * Time.deltaTime);
            return;
        }

        // One snap per flick: the stick has to return towards the centre first.
        if (Mathf.Abs(horizontalAxis) < 0.35f) snapArmed = true;
        if (!snapArmed || Mathf.Abs(horizontalAxis) < 0.7f || Time.time < nextSnapTurnTime) return;
        transform.RotateAround(head.position, Vector3.up, Mathf.Sign(horizontalAxis) * snapTurnAngle);
        nextSnapTurnTime = Time.time + snapTurnCooldown;
        snapArmed = false;
    }

    /// <summary>Keeps the body capsule under the headset so physical steps still collide.</summary>
    private void FollowHead()
    {
        if (headTransform == null) return;
        Vector3 local = transform.InverseTransformPoint(headTransform.position);
        Vector3 offset = new Vector3(local.x - characterController.center.x, 0f,
            local.z - characterController.center.z);
        if (offset.sqrMagnitude < 0.0004f) return;

        // Move the capsule to the head, letting walls stop it.
        Vector3 before = transform.position;
        characterController.Move(transform.TransformVector(offset));
        Vector3 moved = transform.position - before;
        moved.y = 0f;
        transform.position -= moved;
        characterController.center += transform.InverseTransformVector(moved);
    }

    private static bool ReadClick(XRInputDevice device) =>
        device.isValid && device.TryGetFeatureValue(XRCommonUsages.primary2DAxisClick, out bool down) && down;

    private static float NormalizeAngle(float angle)
    {
        if (angle > 180f) angle -= 360f;
        return angle;
    }
}
