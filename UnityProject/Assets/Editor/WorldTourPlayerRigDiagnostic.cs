using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

public static class WorldTourPlayerRigDiagnostic
{
    private const string RigName = "OVRCameraRig";
    private const string FloorName = "Hub_Floor";
    private const string CustomHandsName = "hands_model_rigged";

    [MenuItem("VR World Tour/Diagnose Hub Locomotion and Hands")]
    public static void Diagnose()
    {
        Scene scene = SceneManager.GetActiveScene();
        StringBuilder report = new StringBuilder(6000);

        report.AppendLine("VR WORLD TOUR — PLAYER RIG / LOCOMOTION / HANDS DIAGNOSTIC");
        report.AppendLine("Scene: " + scene.path);
        report.AppendLine("Play Mode: " + (Application.isPlaying ? "YES" : "NO"));
        report.AppendLine("Platform: " + Application.platform);
        report.AppendLine("");

        Transform rig = FindTransformInScene(scene, RigName);
        GameObject floorObject = FindGameObjectInScene(scene, FloorName);
        GameObject customHands = FindGameObjectInScene(scene, CustomHandsName);

        if (rig == null)
        {
            report.AppendLine("RIG: FAIL — OVRCameraRig was not found in the active scene.");
            CopyAndShow(report.ToString(), "OVRCameraRig not found.");
            return;
        }

        report.AppendLine("=== 1. CAMERA RIG ===");
        report.AppendLine("Rig path: " + GetPath(rig));
        report.AppendLine("Rig world position: " + Format(rig.position));
        report.AppendLine("Rig world rotation: " + Format(rig.eulerAngles));

        Camera headCamera = FindHeadCamera(rig);
        Transform head = headCamera != null ? headCamera.transform : FindTransformInChildren(rig, "CenterEyeAnchor");
        report.AppendLine("CenterEyeAnchor: " + (head != null ? GetPath(head) : "<not found>"));
        if (head != null)
        {
            report.AppendLine("Head world position: " + Format(head.position));
            report.AppendLine("Head local position: " + Format(head.localPosition));
            report.AppendLine("Head parent: " + (head.parent != null ? GetPath(head.parent) : "<none>"));
            if (head.parent != null)
                report.AppendLine("TrackingSpace local position: " + Format(head.parent.localPosition));
        }
        else
        {
            report.AppendLine("Head camera: <not found>");
        }

        report.AppendLine("");
        report.AppendLine("=== 2. GROUNDING / CHARACTER CONTROLLER ===");

        UnityEngine.CharacterController character = rig.GetComponent<UnityEngine.CharacterController>();
        if (character == null)
        {
            report.AppendLine("CharacterController on OVRCameraRig: MISSING");
        }
        else
        {
            report.AppendLine("CharacterController enabled: " + character.enabled);
            report.AppendLine("CharacterController height/radius: " +
                character.height.ToString("F3") + " / " + character.radius.ToString("F3"));
            report.AppendLine("CharacterController center: " + Format(character.center));
            report.AppendLine("CharacterController bounds min: " + Format(character.bounds.min));
            report.AppendLine("CharacterController bounds max: " + Format(character.bounds.max));
            report.AppendLine("CharacterController isGrounded: " + character.isGrounded);
        }

        if (floorObject == null)
        {
            report.AppendLine("Hub_Floor: MISSING");
        }
        else
        {
            Collider floorCollider = floorObject.GetComponent<Collider>();
            report.AppendLine("Hub_Floor active: " + floorObject.activeInHierarchy);
            report.AppendLine("Hub_Floor collider: " +
                (floorCollider != null ? floorCollider.GetType().Name : "<missing>"));
            if (floorCollider != null)
            {
                report.AppendLine("Hub_Floor collider enabled: " + floorCollider.enabled);
                report.AppendLine("Hub_Floor bounds: min " + Format(floorCollider.bounds.min) +
                    " / max " + Format(floorCollider.bounds.max));

                Vector3 probeOrigin = new Vector3(
                    rig.position.x,
                    Mathf.Max(rig.position.y, floorCollider.bounds.max.y) + 3f,
                    rig.position.z);
                Ray probe = new Ray(probeOrigin, Vector3.down);
                if (floorCollider.enabled &&
                    floorCollider.Raycast(probe, out RaycastHit hit, 100f))
                {
                    report.AppendLine("Hub_Floor raycast: HIT at " + Format(hit.point) +
                        ", normal " + Format(hit.normal));
                    if (character != null)
                    {
                        float footGap = character.bounds.min.y - hit.point.y;
                        report.AppendLine("Character foot-to-floor gap: " + footGap.ToString("F3") + " m");
                        if (footGap < -0.05f)
                            report.AppendLine("GROUND WARNING: CharacterController bottom is below the floor hit.");
                        else if (footGap > 0.20f)
                            report.AppendLine("GROUND WARNING: CharacterController bottom is well above the floor hit.");
                    }

                    if (head != null)
                    {
                        float headHeight = head.position.y - hit.point.y;
                        report.AppendLine("Head height above floor: " + headHeight.ToString("F3") + " m");
                        if (Application.isPlaying && headHeight < 0.9f)
                            report.AppendLine("HEAD WARNING: CenterEyeAnchor is very close to/below the floor.");
                    }
                }
                else
                {
                    report.AppendLine("Hub_Floor raycast: MISS from the rig's X/Z position.");
                }
            }
        }

        report.AppendLine("");
        report.AppendLine("=== 3. ACTIVE MOVEMENT SYSTEMS ===");

        MonoBehaviour[] behaviours = rig.GetComponentsInChildren<MonoBehaviour>(true);
        List<string> locomotionNames = new List<string>();
        List<string> teleportNames = new List<string>();
        List<string> handComponents = new List<string>();

        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour == null)
                continue;

            string typeName = behaviour.GetType().Name;
            string path = GetPath(behaviour.transform);
            bool active = behaviour.isActiveAndEnabled;

            if (typeName.IndexOf("Locomotor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                typeName == "WorldTourHubLocomotion")
            {
                locomotionNames.Add(typeName + " | " + path + " | enabled=" + active);
            }

            if (typeName.IndexOf("Teleport", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                teleportNames.Add(typeName + " | " + path + " | enabled=" + active);
            }

            if (typeName == "OVRHand" || typeName.IndexOf("HandVisual", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                handComponents.Add(typeName + " | " + path + " | enabled=" + active);
                AppendHandVisualReference(report, behaviour);
            }
        }

        report.AppendLine("Locomotion components:");
        if (locomotionNames.Count == 0)
            report.AppendLine("  <none found>");
        else
            foreach (string item in locomotionNames)
                report.AppendLine("  " + item);

        report.AppendLine("Teleport components:");
        if (teleportNames.Count == 0)
            report.AppendLine("  <none found>");
        else
            foreach (string item in teleportNames)
                report.AppendLine("  " + item);

        bool hasCustomLocomotion = locomotionNames.Any(x => x.Contains("WorldTourHubLocomotion"));
        bool hasMetaLocomotor = locomotionNames.Any(x => x.Contains("FirstPersonLocomotor"));
        bool hasCustomTeleport = teleportNames.Any(x => x.Contains("WorldTourHubTeleport"));
        bool hasMetaTeleport = teleportNames.Any(x => x.Contains("TeleportControllerInteractor"));

        if (hasCustomLocomotion && hasMetaLocomotor)
            report.AppendLine("MOVEMENT WARNING: Both WorldTourHubLocomotion and Meta FirstPersonLocomotor are active under the same rig.");
        if (hasCustomTeleport && hasMetaTeleport)
            report.AppendLine("TELEPORT WARNING: Both WorldTourHubTeleport and Meta TeleportControllerInteractor are present under the same rig.");

        report.AppendLine("");
        report.AppendLine("=== 4. XR INPUT DEVICES ===");
        AppendXRDevice(report, XRNode.Head, "HMD");
        AppendXRDevice(report, XRNode.LeftHand, "LEFT CONTROLLER");
        AppendXRDevice(report, XRNode.RightHand, "RIGHT CONTROLLER");

        report.AppendLine("");
        report.AppendLine("=== 5. META HAND COMPONENTS ===");
        if (handComponents.Count == 0)
            report.AppendLine("No OVRHand / HandVisual components were found under OVRCameraRig.");
        else
            foreach (string item in handComponents)
                report.AppendLine(item);

        report.AppendLine("");
        report.AppendLine("=== 6. CUSTOM hands_model_rigged ASSET ===");
        if (customHands == null)
        {
            report.AppendLine("hands_model_rigged: NOT FOUND in the active scene.");
        }
        else
        {
            report.AppendLine("Found: " + customHands.name);
            report.AppendLine("Active in hierarchy: " + customHands.activeInHierarchy);
            report.AppendLine("Parent: " + (customHands.transform.parent != null
                ? GetPath(customHands.transform.parent)
                : "<scene root — not attached to OVRCameraRig>"));
            report.AppendLine("Under OVRCameraRig: " + customHands.transform.IsChildOf(rig));
            report.AppendLine("World position: " + Format(customHands.transform.position));

            SkinnedMeshRenderer[] skinned = customHands.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Renderer[] renderers = customHands.GetComponentsInChildren<Renderer>(true);
            Animator[] animators = customHands.GetComponentsInChildren<Animator>(true);
            report.AppendLine("Renderer count: " + renderers.Length);
            report.AppendLine("SkinnedMeshRenderer count: " + skinned.Length);
            report.AppendLine("Animator count: " + animators.Length);

            for (int i = 0; i < skinned.Length; i++)
            {
                SkinnedMeshRenderer renderer = skinned[i];
                report.AppendLine("  Skinned renderer[" + i + "] enabled=" + renderer.enabled +
                    ", active=" + renderer.gameObject.activeInHierarchy +
                    ", bones=" + (renderer.bones != null ? renderer.bones.Length : 0) +
                    ", rootBone=" + (renderer.rootBone != null ? renderer.rootBone.name : "<none>"));
            }

            if (!customHands.transform.IsChildOf(rig))
                report.AppendLine("HANDS WARNING: The custom hand model is a separate scene object, not attached to the tracked hand visuals.");
            if (skinned.Length > 0 && animators.Length == 0)
                report.AppendLine("HANDS NOTE: The custom model is skinned but has no Animator. It needs a compatible HandVisual / skeleton driver to follow tracked joints.");
        }

        report.AppendLine("");
        report.AppendLine("=== DIAGNOSTIC END ===");
        report.AppendLine("This command only reads scene/runtime state. It does not move the rig or edit assets.");

        CopyAndShow(report.ToString(), "The technical report was copied to the clipboard and written to the Unity Console.");
    }

    private static void AppendHandVisualReference(StringBuilder report, MonoBehaviour component)
    {
        if (component.GetType().Name.IndexOf("HandVisual", StringComparison.OrdinalIgnoreCase) < 0)
            return;

        try
        {
            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty handProperty =
                serialized.FindProperty("_hand") ??
                serialized.FindProperty("Hand") ??
                serialized.FindProperty("_handSource");

            if (handProperty != null && handProperty.propertyType == SerializedPropertyType.ObjectReference)
            {
                UnityEngine.Object reference = handProperty.objectReferenceValue;
                report.AppendLine("  HandVisual source: " +
                    (reference != null ? reference.name + " (" + reference.GetType().Name + ")" : "<not assigned>"));
            }
            else
            {
                report.AppendLine("  HandVisual source field: not exposed by this component version.");
            }
        }
        catch (Exception exception)
        {
            report.AppendLine("  HandVisual source inspection failed: " + exception.Message);
        }
    }

    private static void AppendXRDevice(StringBuilder report, XRNode node, string label)
    {
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        report.AppendLine(label + ": valid=" + device.isValid +
            ", name=" + (device.isValid ? device.name : "<unavailable>"));

        if (!device.isValid)
            return;

        if (node == XRNode.Head)
        {
            if (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked))
                report.AppendLine("  HMD tracking feature: " + tracked);
            if (device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position))
                report.AppendLine("  HMD tracked position: " + Format(position));
        }
        else
        {
            if (device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 axis))
                report.AppendLine("  Primary thumbstick: " + axis.ToString("F3"));
            else
                report.AppendLine("  Primary thumbstick: feature unavailable");
            if (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked))
                report.AppendLine("  Controller tracking feature: " + tracked);
        }
    }

    private static Transform FindTransformInScene(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
                if (transforms[i] != null && transforms[i].name == objectName)
                    return transforms[i];
        }

        return null;
    }

    private static GameObject FindGameObjectInScene(Scene scene, string objectName)
    {
        Transform found = FindTransformInScene(scene, objectName);
        return found != null ? found.gameObject : null;
    }

    private static Transform FindTransformInChildren(Transform root, string objectName)
    {
        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
            if (transforms[i] != null && transforms[i].name == objectName)
                return transforms[i];
        return null;
    }

    private static Camera FindHeadCamera(Transform root)
    {
        Camera[] cameras = root.GetComponentsInChildren<Camera>(true);
        return cameras.FirstOrDefault(camera =>
            camera != null && camera.gameObject.name == "CenterEyeAnchor");
    }

    private static string GetPath(Transform target)
    {
        if (target == null)
            return "<null>";

        List<string> parts = new List<string>();
        Transform current = target;
        while (current != null)
        {
            parts.Add(current.name);
            current = current.parent;
        }

        parts.Reverse();
        return string.Join("/", parts);
    }

    private static string Format(Vector3 value)
    {
        return "(" + value.x.ToString("F3") + ", " +
            value.y.ToString("F3") + ", " + value.z.ToString("F3") + ")";
    }

    private static void CopyAndShow(string report, string summary)
    {
        Debug.Log(report);
        EditorGUIUtility.systemCopyBuffer = report;
        EditorUtility.DisplayDialog(
            "VR World Tour rig diagnostic",
            summary + "\n\nNo project objects or assets were changed.",
            "OK");
    }
}
