using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-time editor setup for the six VR World Tour scenes.
/// It uses the Meta XR prefabs installed by Meta XR All / Interaction SDK.
/// </summary>
public static class WorldTourMetaXRSetup
{
    private const string MetaCorePackage = "com.meta.xr.sdk.core";
    private const string MetaInteractionPackage = "com.meta.xr.sdk.interaction.ovr";

    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/Experience01.unity",
        "Assets/Scenes/Experience02.unity",
        "Assets/Scenes/Experience03.unity",
        "Assets/Scenes/Experience04.unity",
        "Assets/Scenes/Experience05.unity"
    };

    [MenuItem("VR World Tour/Install Meta XR Rig + UI in All 6 Scenes")]
    public static void InstallMetaXRInAllScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        string cameraRigPath = FindPrefabPath("OVRCameraRig", MetaCorePackage);
        string interactionRigPath = FindPrefabPath(
            "OVRComprehensiveInteractionRig",
            MetaInteractionPackage);

        if (string.IsNullOrEmpty(cameraRigPath) || string.IsNullOrEmpty(interactionRigPath))
        {
            string missing = string.IsNullOrEmpty(cameraRigPath)
                ? "OVRCameraRig"
                : "OVRComprehensiveInteractionRig";

            EditorUtility.DisplayDialog(
                "Meta XR prefab not found",
                "Unity could not locate the required prefab: " + missing + ".\n\n" +
                "Confirm that Meta XR All 210.0.0 has finished importing, then try again. " +
                "No scenes were changed by this run.",
                "OK");
            return;
        }

        GameObject cameraRigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(cameraRigPath);
        GameObject interactionRigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(interactionRigPath);
        if (cameraRigPrefab == null || interactionRigPrefab == null)
        {
            EditorUtility.DisplayDialog(
                "Meta XR prefab load failed",
                "The Meta XR prefab path was found, but Unity could not load it. " +
                "Wait for package import to finish and try again.",
                "OK");
            return;
        }

        int completedScenes = 0;
        int scenesWithErrors = 0;

        try
        {
            for (int i = 0; i < ScenePaths.Length; i++)
            {
                string scenePath = ScenePaths[i];
                EditorUtility.DisplayProgressBar(
                    "Preparing VR World Tour",
                    "Updating " + Path.GetFileNameWithoutExtension(scenePath),
                    (float)i / ScenePaths.Length);

                if (!File.Exists(scenePath))
                {
                    Debug.LogError("VR World Tour scene file was not found: " + scenePath);
                    scenesWithErrors++;
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    Debug.LogError("Unity could not open scene: " + scenePath);
                    scenesWithErrors++;
                    continue;
                }

                GameObject cameraRig = FindCameraRig(scene);
                if (cameraRig == null)
                {
                    cameraRig = PrefabUtility.InstantiatePrefab(cameraRigPrefab, scene) as GameObject;
                    if (cameraRig == null)
                    {
                        Debug.LogError("Could not instantiate OVRCameraRig in " + scenePath);
                        scenesWithErrors++;
                        continue;
                    }

                    Undo.RegisterCreatedObjectUndo(cameraRig, "Add Meta XR Camera Rig");
                    cameraRig.name = "OVRCameraRig";
                    cameraRig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                }

                if (!HasComprehensiveInteractionRig(cameraRig.transform))
                {
                    GameObject interactionRig = PrefabUtility.InstantiatePrefab(
                        interactionRigPrefab,
                        scene) as GameObject;

                    if (interactionRig == null)
                    {
                        Debug.LogError("Could not instantiate the Meta interaction rig in " + scenePath);
                        scenesWithErrors++;
                        continue;
                    }

                    Undo.RegisterCreatedObjectUndo(
                        interactionRig,
                        "Add Meta Comprehensive Interaction Rig");

                    interactionRig.transform.SetParent(cameraRig.transform, false);
                    interactionRig.transform.localPosition = Vector3.zero;
                    interactionRig.transform.localRotation = Quaternion.identity;
                    interactionRig.transform.localScale = Vector3.one;
                }

                RemoveOldStandaloneMainCameras(scene, cameraRig.transform);

                Camera centerEyeCamera = FindCenterEyeCamera(cameraRig.transform);
                if (centerEyeCamera == null)
                {
                    Debug.LogError(
                        "OVRCameraRig was added, but a CenterEyeAnchor camera was not found in " +
                        scenePath + ". Check the imported Meta prefab.");
                    scenesWithErrors++;
                    EditorSceneManager.SaveScene(scene);
                    continue;
                }

                Undo.RecordObject(centerEyeCamera.gameObject, "Set VR Main Camera");
                centerEyeCamera.tag = "MainCamera";

                if (scenePath.EndsWith("/MainMenu.unity", StringComparison.Ordinal))
                {
                    MainMenuUIController menuController =
                        centerEyeCamera.GetComponent<MainMenuUIController>();

                    if (menuController == null)
                    {
                        menuController = Undo.AddComponent<MainMenuUIController>(
                            centerEyeCamera.gameObject);
                    }

                    menuController.BuildMenuForEditor();
                }
                else
                {
                    ExperienceSceneReturnUI returnController =
                        centerEyeCamera.GetComponent<ExperienceSceneReturnUI>();

                    if (returnController == null)
                    {
                        returnController = Undo.AddComponent<ExperienceSceneReturnUI>(
                            centerEyeCamera.gameObject);
                    }

                    returnController.BuildReturnButtonForEditor();
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                completedScenes++;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        EditorSceneManager.OpenScene(ScenePaths[0], OpenSceneMode.Single);

        EditorUtility.DisplayDialog(
            "VR World Tour setup",
            "Completed scenes: " + completedScenes + " / " + ScenePaths.Length + "\n" +
            "Scenes with issues: " + scenesWithErrors + "\n\n" +
            "Next, run Meta's Ray Interaction Quick Action on each saved World Space Canvas. " +
            "See docs/META_XR_SETUP.md for the exact steps.",
            "OK");
    }

    private static string FindPrefabPath(string prefabName, string packageName)
    {
        string packageFolder = "Packages/" + packageName;
        string[] guids = AssetDatabase.FindAssets(
            prefabName + " t:Prefab",
            new[] { packageFolder });

        if (guids.Length == 0)
        {
            guids = AssetDatabase.FindAssets(prefabName + " t:Prefab");
        }

        string[] paths = guids
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path =>
                string.Equals(
                    Path.GetFileNameWithoutExtension(path),
                    prefabName,
                    StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (paths.Length == 0)
        {
            return null;
        }

        return paths.FirstOrDefault(path => path.StartsWith(
            packageFolder,
            StringComparison.OrdinalIgnoreCase)) ?? paths[0];
    }

    private static GameObject FindCameraRig(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == "OVRCameraRig")
                {
                    return transforms[i].gameObject;
                }
            }
        }

        return null;
    }

    private static bool HasComprehensiveInteractionRig(Transform cameraRig)
    {
        Transform[] children = cameraRig.GetComponentsInChildren<Transform>(true);
        return children.Any(child =>
            child != cameraRig &&
            child.name.StartsWith(
                "OVRComprehensiveInteractionRig",
                StringComparison.Ordinal));
    }

    private static void RemoveOldStandaloneMainCameras(Scene scene, Transform cameraRig)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Camera[] cameras = root.GetComponentsInChildren<Camera>(true);
            foreach (Camera camera in cameras)
            {
                if (camera == null ||
                    camera.gameObject.name != "Main Camera" ||
                    camera.transform.IsChildOf(cameraRig))
                {
                    continue;
                }

                Undo.DestroyObjectImmediate(camera.gameObject);
            }
        }
    }

    private static Camera FindCenterEyeCamera(Transform cameraRig)
    {
        Camera[] cameras = cameraRig.GetComponentsInChildren<Camera>(true);
        Camera centerEye = cameras.FirstOrDefault(camera =>
            camera != null && camera.gameObject.name == "CenterEyeAnchor");

        if (centerEye != null)
        {
            return centerEye;
        }

        Camera taggedCamera = cameras.FirstOrDefault(camera =>
            camera != null && camera.CompareTag("MainCamera"));

        if (taggedCamera != null)
        {
            return taggedCamera;
        }

        return cameras.FirstOrDefault(camera => camera != null && camera.enabled);
    }
}
