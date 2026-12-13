using UnityEngine;
using UnityEngine.InputSystem;
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// Controller-ray teleport for the VR World Tour hub.
/// Aim the right controller at the floor; press its A button to move there.
/// In desktop Play Mode, left-click teleports toward the centre of the Game view.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(UnityEngine.CharacterController))]
public sealed class WorldTourHubTeleport : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform headTransform;
    [SerializeField] private UnityEngine.CharacterController characterController;

    [Header("Teleport")]
    [SerializeField, Min(2f)] private float maxTeleportDistance = 26f;
    [SerializeField, Range(0.1f, 2f)] private float landingMarkerRadius = 0.42f;
    [SerializeField, Range(0.5f, 1f)] private float minimumFloorNormalY = 0.68f;

    [Header("Visuals")]
    [SerializeField] private Color beamColor = new Color(0.18f, 0.86f, 1f, 1f);
    [SerializeField] private Color landingColor = new Color(0.42f, 1f, 0.91f, 1f);

    private XRInputDevice rightController;
    private LineRenderer beam;
    private LineRenderer landingRing;
    private Material beamMaterial;
    private Material ringMaterial;
    private bool previousTeleportButtonPressed;
    private Camera headCamera;

    private void Awake()
    {
        if (characterController == null)
        {
            characterController = GetComponent<UnityEngine.CharacterController>();
        }

        if (headTransform == null)
        {
            headTransform = transform;
        }

        headCamera = headTransform != null ? headTransform.GetComponent<Camera>() : null;
        RefreshController();
        CreateTeleportVisuals();
    }

    private void OnEnable()
    {
        RefreshController();
    }

    private void Update()
    {
        if (characterController == null || !characterController.enabled)
        {
            SetVisualsVisible(false);
            return;
        }

        UpdateControllerTeleport();

#if UNITY_EDITOR
        UpdateDesktopTeleport();
#endif
    }

    private void OnDisable()
    {
        SetVisualsVisible(false);
    }

    private void RefreshController()
    {
        rightController = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(
            UnityEngine.XR.XRNode.RightHand);
    }

    private void UpdateControllerTeleport()
    {
        if (!rightController.isValid)
        {
            RefreshController();
        }

        Vector3 controllerPosition = Vector3.zero;
        Quaternion controllerRotation = Quaternion.identity;

        bool poseAvailable =
            rightController.isValid &&
            rightController.TryGetFeatureValue(XRCommonUsages.devicePosition, out controllerPosition) &&
            rightController.TryGetFeatureValue(XRCommonUsages.deviceRotation, out controllerRotation);

        if (!poseAvailable)
        {
            SetVisualsVisible(false);
            previousTeleportButtonPressed = false;
            return;
        }

        // XR device poses are expressed in tracking-origin space, not in the
        // OVRCameraRig root's local space. Use the same TrackingSpace that
        // owns CenterEyeAnchor so the ray remains aligned after head-height
        // offsets and rig yaw changes.
        Transform trackingSpace = headTransform != null && headTransform.parent != null
            ? headTransform.parent
            : transform;

        Vector3 worldOrigin = trackingSpace.TransformPoint(controllerPosition);
        Quaternion worldRotation = trackingSpace.rotation * controllerRotation;
        Ray ray = new Ray(worldOrigin, worldRotation * Vector3.forward);
        bool validLanding = TryFindLanding(ray, out RaycastHit hit);
        UpdateVisuals(ray.origin, validLanding ? hit.point : ray.origin + ray.direction * maxTeleportDistance,
            validLanding, validLanding ? hit.normal : Vector3.up);

        bool teleportButtonPressed = ReadTeleportButtonPressed();
        if (teleportButtonPressed && !previousTeleportButtonPressed && validLanding)
        {
            TeleportTo(hit.point);
        }

        previousTeleportButtonPressed = teleportButtonPressed;
    }

    private bool ReadTeleportButtonPressed()
    {
        if (!rightController.isValid)
        {
            return false;
        }

        if (rightController.TryGetFeatureValue(XRCommonUsages.primaryButton, out bool pressed))
        {
            return pressed;
        }

        return rightController.TryGetFeatureValue(XRCommonUsages.primary2DAxisClick, out bool stickClicked) &&
               stickClicked;
    }

#if UNITY_EDITOR
    private void UpdateDesktopTeleport()
    {
        if (Mouse.current == null || headCamera == null ||
            !Mouse.current.leftButton.wasPressedThisFrame ||
            Mouse.current.rightButton.isPressed)
        {
            return;
        }

        Ray ray = headCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (TryFindLanding(ray, out RaycastHit hit))
        {
            TeleportTo(hit.point);
        }
    }
#endif

    private bool TryFindLanding(Ray ray, out RaycastHit landingHit)
    {
        landingHit = default;

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            maxTeleportDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        if (hits == null || hits.Length == 0)
        {
            return false;
        }

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];

            if (hit.collider == null ||
                hit.collider == characterController ||
                hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            // The first real surface must be an upward-facing floor. Walls,
            // gate frames and the roof block the ray rather than allowing a
            // teleport through solid geometry.
            if (hit.normal.y < minimumFloorNormalY)
            {
                return false;
            }

            landingHit = hit;
            return true;
        }

        return false;
    }

    private void TeleportTo(Vector3 floorPoint)
    {
        Transform head = headTransform != null ? headTransform : transform;
        Vector3 horizontalHeadOffset = new Vector3(
            head.position.x - transform.position.x,
            0f,
            head.position.z - transform.position.z);

        Vector3 destinationRoot = floorPoint - horizontalHeadOffset;
        destinationRoot.y = transform.position.y;

        characterController.enabled = false;
        transform.position = destinationRoot;
        characterController.enabled = true;
    }

    private void CreateTeleportVisuals()
    {
        beamMaterial = CreateUnlitMaterial("VRWorldTour_TeleportBeam", beamColor);
        ringMaterial = CreateUnlitMaterial("VRWorldTour_TeleportLanding", landingColor);

        GameObject beamObject = new GameObject("Teleport_Remote_Beam");
        beamObject.transform.SetParent(transform, false);
        beam = beamObject.AddComponent<LineRenderer>();
        beam.useWorldSpace = true;
        beam.positionCount = 2;
        beam.startWidth = 0.014f;
        beam.endWidth = 0.008f;
        beam.startColor = beamColor;
        beam.endColor = new Color(beamColor.r, beamColor.g, beamColor.b, 0.25f);
        beam.sharedMaterial = beamMaterial;
        beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        beam.receiveShadows = false;

        GameObject ringObject = new GameObject("Teleport_Landing_Ring");
        landingRing = ringObject.AddComponent<LineRenderer>();
        landingRing.useWorldSpace = false;
        landingRing.loop = true;
        landingRing.positionCount = 49;
        landingRing.startWidth = 0.025f;
        landingRing.endWidth = 0.025f;
        landingRing.startColor = landingColor;
        landingRing.endColor = landingColor;
        landingRing.sharedMaterial = ringMaterial;
        landingRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        landingRing.receiveShadows = false;

        for (int i = 0; i < landingRing.positionCount; i++)
        {
            float angle = (float)i / (landingRing.positionCount - 1) * Mathf.PI * 2f;
            landingRing.SetPosition(i, new Vector3(
                Mathf.Cos(angle) * landingMarkerRadius,
                0f,
                Mathf.Sin(angle) * landingMarkerRadius));
        }

        SetVisualsVisible(false);
    }

    private void UpdateVisuals(Vector3 origin, Vector3 end, bool valid, Vector3 normal)
    {
        if (beam != null)
        {
            beam.enabled = true;
            beam.SetPosition(0, origin);
            beam.SetPosition(1, end);
            beam.startColor = valid ? beamColor : new Color(1f, 0.32f, 0.28f, 0.8f);
            beam.endColor = valid ? new Color(beamColor.r, beamColor.g, beamColor.b, 0.55f)
                                  : new Color(1f, 0.32f, 0.28f, 0.15f);
        }

        if (landingRing != null)
        {
            landingRing.enabled = valid;
            if (valid)
            {
                landingRing.transform.position = end + normal * 0.035f;
                landingRing.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
                float pulse = 1f + Mathf.Sin(Time.time * 3f) * 0.07f;
                landingRing.transform.localScale = Vector3.one * pulse;
            }
        }
    }

    private void SetVisualsVisible(bool visible)
    {
        if (beam != null) beam.enabled = visible;
        if (landingRing != null) landingRing.enabled = visible;
    }

    private static Material CreateUnlitMaterial(string materialName, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material material = new Material(shader)
        {
            name = materialName,
            color = color
        };

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    private void OnDestroy()
    {
        if (beamMaterial != null) Destroy(beamMaterial);
        if (ringMaterial != null) Destroy(ringMaterial);
    }
}
