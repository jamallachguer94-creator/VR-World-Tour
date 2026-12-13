using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Read-only project audit for the seven-slot VR World Tour project.
/// It checks scene files, Build Settings, menu wiring, Meta XR ray surfaces,
/// video/audio assignments across all seven populated experiences.
/// It does not modify scenes or project settings.
/// </summary>
public static class WorldTourProjectAudit
{
    private const string SceneFolder = "Assets/Scenes";
    private const string VideoFolder = "Assets/VRWorldTour/Media/360Videos";

    private static readonly string[] ExperienceNames =
    {
        "Experience01", "Experience02", "Experience03", "Experience04",
        "Experience05", "Experience06", "Experience07"
    };

    private static readonly string[] PopulatedVideoExperiences =
    {
        "Experience01", "Experience02", "Experience04",
        "Experience05", "Experience06", "Experience07"
    };

    private static readonly string[] ExpectedVideoTokens =
    {
        "nasa", "nxvqgq7vsns", "3v15ib3pc94", "hedzv7d4cbq",
        "msi5vfpm mse", "w4vpgzjixui", "anitkabir360"
    };

    [MenuItem("VR World Tour/Audit Seven-Experience Project")]
    public static void RunAudit()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        SceneSetup[] originalSceneSetup = EditorSceneManager.GetSceneManagerSetup();
        List<string> errors = new List<string>();
        List<string> warnings = new List<string>();
        List<string> passed = new List<string>();

        try
        {
            AuditBuildSettings(errors, warnings, passed);
            AuditVideoFolder(warnings, passed);

            AuditScene("MainMenu", true, errors, warnings, passed);

            for (int i = 0; i < ExperienceNames.Length; i++)
            {
                bool hasVideo = PopulatedVideoExperiences.Contains(ExperienceNames[i]);
                string expectedToken = hasVideo ? ExpectedVideoTokens[i] : null;

                AuditScene(
                    ExperienceNames[i], false, errors, warnings, passed,
                    hasVideo, expectedToken);
            }
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(originalSceneSetup);
        }

        // Print the technical values needed to diagnose panoramic projection and stereo layout.
        List<string> videoDiagnostics = passed
            .Where(item =>
                item.Contains("source dimensions:") ||
                item.Contains("source frame rate:") ||
                item.Contains("skybox Mapping") ||
                item.Contains("skybox Image Type") ||
                item.Contains("skybox 3D Layout:") ||
                item.Contains("RenderTexture dimensions:"))
            .ToList();

        string summary =
            "VR WORLD TOUR — PROJECT AUDIT\n" +
            "Passed checks: " + passed.Count + "\n" +
            "Errors: " + errors.Count + "\n" +
            "Warnings: " + warnings.Count + "\n\n";

        if (videoDiagnostics.Count > 0)
        {
            summary += "VIDEO / SKYBOX DIAGNOSTICS\n- " +
                string.Join("\n- ", videoDiagnostics) + "\n\n";
        }

        if (errors.Count > 0)
        {
            summary += "ERRORS\n- " + string.Join("\n- ", errors) + "\n\n";
        }

        if (warnings.Count > 0)
        {
            summary += "WARNINGS\n- " + string.Join("\n- ", warnings) + "\n\n";
        }

        if (errors.Count == 0 && warnings.Count == 0)
        {
            summary += "All checked project items passed.";
        }
        else
        {
            summary += "Review the Console for the full report. This audit did not change any files.";
        }

        Debug.Log(summary);

        EditorUtility.DisplayDialog(
            "VR World Tour — Project Audit",
            "Passed: " + passed.Count + "\n" +
            "Errors: " + errors.Count + "\n" +
            "Warnings: " + warnings.Count + "\n\n" +
            (errors.Count == 0
                ? "No blocking issues were found by the local audit."
                : "Blocking issues were found. Open Console to read the exact items."),
            "OK");
    }

    private static void AuditRouterArray(
        Scene scene,
        string sceneName,
        List<string> errors,
        List<string> passed)
    {
        ExperienceSceneRouter[] routers = FindAll<ExperienceSceneRouter>(scene);
        if (routers.Length == 0)
        {
            errors.Add(sceneName + " is missing ExperienceSceneRouter.");
            return;
        }

        foreach (ExperienceSceneRouter router in routers)
        {
            SerializedObject serializedRouter = new SerializedObject(router);
            SerializedProperty names = serializedRouter.FindProperty("experienceSceneNames");

            if (names == null || names.arraySize != ExperienceNames.Length)
            {
                errors.Add(sceneName + " router must contain exactly seven experience scene names.");
                continue;
            }

            bool matches = true;
            for (int i = 0; i < ExperienceNames.Length; i++)
            {
                if (names.GetArrayElementAtIndex(i).stringValue != ExperienceNames[i])
                {
                    errors.Add(sceneName + " router entry " + i + " must be " + ExperienceNames[i] + ".");
                    matches = false;
                }
            }

            if (matches)
            {
                passed.Add(sceneName + " router contains all seven correct scene names.");
            }
        }
    }

    private static void AuditBuildSettings(
        List<string> errors,
        List<string> warnings,
        List<string> passed)
    {
        string[] requiredPaths = new string[ExperienceNames.Length + 1];
        requiredPaths[0] = SceneFolder + "/MainMenu.unity";

        for (int i = 0; i < ExperienceNames.Length; i++)
        {
            requiredPaths[i + 1] = SceneFolder + "/" + ExperienceNames[i] + ".unity";
        }

        foreach (string path in requiredPaths)
        {
            if (!File.Exists(path))
            {
                errors.Add("Missing scene file: " + path);
                continue;
            }

            EditorBuildSettingsScene entry = EditorBuildSettings.scenes
                .FirstOrDefault(scene => scene.path == path);

            if (entry == null)
            {
                errors.Add("Scene is missing from Editor Build Settings: " + path);
            }
            else if (!entry.enabled)
            {
                errors.Add("Scene is disabled in Editor Build Settings: " + path);
            }
            else
            {
                passed.Add("Build Settings includes " + path);
            }
        }

        warnings.Add(
            "Unity 6 Meta Quest Build Profile has its own Scene List. Confirm that MainMenu and " +
            "Experience01–Experience07 are also present in File > Build Profiles > Meta Quest.");
    }

    private static void AuditVideoFolder(List<string> warnings, List<string> passed)
    {
        if (!AssetDatabase.IsValidFolder(VideoFolder))
        {
            warnings.Add("360 video folder is missing: " + VideoFolder);
            return;
        }

        string[] videoGuids = AssetDatabase.FindAssets("t:VideoClip", new[] { VideoFolder });
        if (videoGuids.Length < PopulatedVideoExperiences.Length)
        {
            warnings.Add(
                "Found " + videoGuids.Length + " imported VideoClip assets; " +
                PopulatedVideoExperiences.Length + " populated scenes are expected.");
        }
        else
        {
            passed.Add("Found " + videoGuids.Length + " imported VideoClip assets in the local media folder.");
        }
    }

    private static void AuditScene(
        string sceneName,
        bool isMainMenu,
        List<string> errors,
        List<string> warnings,
        List<string> passed,
        bool expectsVideo = false,
        string expectedVideoToken = null)
    {
        string scenePath = SceneFolder + "/" + sceneName + ".unity";
        if (!File.Exists(scenePath))
        {
            errors.Add(sceneName + " scene does not exist. Run the seven-experience scene setup tool first.");
            return;
        }

        Scene scene;
        try
        {
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }
        catch (Exception exception)
        {
            errors.Add("Could not open " + sceneName + ": " + exception.Message);
            return;
        }

        Transform cameraRig = FindTransform(scene, "OVRCameraRig");
        if (cameraRig == null)
        {
            errors.Add(sceneName + " is missing OVRCameraRig.");
        }
        else
        {
            passed.Add(sceneName + " has OVRCameraRig.");
        }

        Camera centerEye = FindAll<Camera>(scene).FirstOrDefault(camera =>
            camera.gameObject.name == "CenterEyeAnchor" || camera.CompareTag("MainCamera"));

        if (centerEye == null)
        {
            errors.Add(sceneName + " has no CenterEyeAnchor/MainCamera.");
        }

        if (isMainMenu)
        {
            AuditMainMenu(scene, errors, warnings, passed);
        }
        else if (sceneName == "Experience03")
        {
            AuditRouterArray(scene, sceneName, errors, passed);
        }
        else
        {
            AuditExperienceUI(scene, sceneName, errors, warnings, passed);
        }

        AuditMissingScripts(scene, sceneName, warnings, passed);
        AuditEventSystem(scene, sceneName, warnings, passed);
        AuditAudioListeners(scene, sceneName, warnings, passed);

        VideoPlayer[] players = FindAll<VideoPlayer>(scene);
        Video360ExperienceController[] controllers =
            FindAll<Video360ExperienceController>(scene);

        if (expectsVideo)
        {
            AuditVideoScene(
                sceneName, players, controllers, errors, warnings, passed,
                expectedVideoToken);
        }
        else if (sceneName == "Experience03")
        {
            AuditBackroomsScene(scene, players, controllers, errors, warnings, passed);
        }
        else if (players.Length > 0 || controllers.Length > 0)
        {
            warnings.Add(sceneName + " has video components even though no video was expected by this audit.");
        }
    }

    private static void AuditBackroomsScene(
        Scene scene,
        VideoPlayer[] players,
        Video360ExperienceController[] controllers,
        List<string> errors,
        List<string> warnings,
        List<string> passed)
    {
        if (FindAll<WorldTourHubLocomotion>(scene).Length != 1)
            errors.Add("Experience03 Backrooms must have exactly one seated locomotion controller.");
        else
            passed.Add("Experience03 Backrooms has seated controller locomotion.");

        BackroomsExitInteraction[] exits = FindAll<BackroomsExitInteraction>(scene);
        if (exits.Length != 1)
            errors.Add("Experience03 Backrooms must have exactly one interactive exit.");
        else
            passed.Add("Experience03 Backrooms has one interactive exit.");

        BackroomsWatcherLookAt[] watchers = FindAll<BackroomsWatcherLookAt>(scene);
        if (watchers.Length < 2)
            errors.Add("Experience03 Backrooms must contain at least two passive watchers.");
        else
            passed.Add("Experience03 Backrooms has " + watchers.Length + " passive watchers.");

        Transform floor = FindTransform(scene, "Hub_Floor");
        Collider floorCollider = floor != null ? floor.GetComponent<Collider>() : null;
        if (floorCollider == null || !floorCollider.enabled)
            errors.Add("Experience03 Backrooms is missing its collidable Hub_Floor.");
        else
            passed.Add("Experience03 Backrooms has a collidable floor.");

        if (FindTransform(scene, "OVRCameraRig") == null)
            errors.Add("Experience03 Backrooms is missing OVRCameraRig.");
        else
            passed.Add("Experience03 Backrooms preserves the Meta XR camera rig.");

        if (players.Length > 0 || controllers.Length > 0)
            errors.Add("Experience03 Backrooms must not retain the old video player.");
        else
            passed.Add("Experience03 Backrooms no longer depends on a 360 video.");
    }

    private static void AuditMainMenu(
        Scene scene,
        List<string> errors,
        List<string> warnings,
        List<string> passed)
    {
        MainMenuUIController menuController = FindAll<MainMenuUIController>(scene).FirstOrDefault();
        if (menuController == null)
        {
            errors.Add("MainMenu is missing MainMenuUIController.");
        }
        else
        {
            passed.Add("MainMenu has MainMenuUIController.");
        }

        Transform canvasTransform = FindTransform(scene, "WorldTour_MainMenuCanvas");
        if (canvasTransform == null)
        {
            errors.Add("MainMenu is missing WorldTour_MainMenuCanvas.");
            return;
        }

        Button[] buttons = canvasTransform.GetComponentsInChildren<Button>(true);
        for (int i = 1; i <= 7; i++)
        {
            string expectedName = "ExperienceButton_" + i.ToString("00");
            if (!buttons.Any(button => button.name == expectedName))
            {
                errors.Add("MainMenu is missing " + expectedName + ".");
            }
        }

        if (buttons.Length < 7)
        {
            errors.Add("MainMenu has only " + buttons.Length + " buttons; seven are required.");
        }
        else
        {
            passed.Add("MainMenu has seven experience buttons.");
        }

        bool hasSurface = canvasTransform.GetComponentsInChildren<Transform>(true)
            .Any(transform => transform.name == "Surface");
        if (!hasSurface)
        {
            errors.Add("MainMenu Canvas is missing the Meta XR Surface helper. Re-run Add Ray Interaction to Canvas.");
        }
        else
        {
            passed.Add("MainMenu Canvas retains its Meta XR Surface helper.");
        }

        AuditRouterArray(scene, "MainMenu", errors, passed);
    }

    private static void AuditExperienceUI(
        Scene scene,
        string sceneName,
        List<string> errors,
        List<string> warnings,
        List<string> passed)
    {
        ExperienceSceneReturnUI returnUI = FindAll<ExperienceSceneReturnUI>(scene).FirstOrDefault();
        if (returnUI == null)
        {
            errors.Add(sceneName + " is missing ExperienceSceneReturnUI.");
        }
        else
        {
            passed.Add(sceneName + " has its return-button controller.");
        }

        AuditRouterArray(scene, sceneName, errors, passed);

        Transform canvasTransform = FindTransform(scene, "Experience_ReturnCanvas");
        if (canvasTransform == null)
        {
            errors.Add(sceneName + " is missing Experience_ReturnCanvas.");
            return;
        }

        if (!canvasTransform.GetComponentsInChildren<Button>(true).Any())
        {
            errors.Add(sceneName + " return Canvas has no Button.");
        }
        else
        {
            passed.Add(sceneName + " return Canvas contains a Button.");
        }

        bool hasSurface = canvasTransform.GetComponentsInChildren<Transform>(true)
            .Any(transform => transform.name == "Surface");
        if (!hasSurface)
        {
            errors.Add(sceneName + " return Canvas is missing the Meta XR Surface helper.");
        }
        else
        {
            passed.Add(sceneName + " return Canvas has its Meta XR Surface helper.");
        }
    }

    private static void AuditMissingScripts(
        Scene scene,
        string sceneName,
        List<string> warnings,
        List<string> passed)
    {
        int totalMissing = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform item in transforms)
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject);
                if (missing <= 0) continue;

                totalMissing += missing;
                warnings.Add(
                    sceneName + " object '" + GetHierarchyPath(item) +
                    "' has " + missing + " missing script reference(s).");
            }
        }

        if (totalMissing == 0)
        {
            passed.Add(sceneName + " has no missing MonoBehaviour script references.");
        }
    }

    private static string GetHierarchyPath(Transform item)
    {
        string path = item.name;
        Transform parent = item.parent;

        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }

        return path;
    }

    private static void AuditEventSystem(
        Scene scene,
        string sceneName,
        List<string> warnings,
        List<string> passed)
    {
        MonoBehaviour[] behaviours = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
            .Where(component => component != null)
            .ToArray();

        bool hasPointableCanvasModule = behaviours.Any(component =>
            component.GetType().Name == "PointableCanvasModule");

        if (!hasPointableCanvasModule)
        {
            warnings.Add(sceneName + " has no PointableCanvasModule. Check Meta Ray Canvas setup.");
        }
        else
        {
            passed.Add(sceneName + " has PointableCanvasModule.");
        }
    }

    private static void AuditAudioListeners(
        Scene scene,
        string sceneName,
        List<string> warnings,
        List<string> passed)
    {
        AudioListener[] listeners = FindAll<AudioListener>(scene)
            .Where(listener => listener.enabled && listener.gameObject.activeInHierarchy)
            .ToArray();

        if (listeners.Length == 0)
        {
            warnings.Add(sceneName + " has no active AudioListener.");
        }
        else if (listeners.Length > 1)
        {
            warnings.Add(sceneName + " has " + listeners.Length +
                         " active AudioListeners. Keep one listener on the VR center-eye camera.");
        }
        else
        {
            passed.Add(sceneName + " has exactly one active AudioListener.");
        }
    }

    private static void AuditVideoScene(
        string sceneName,
        VideoPlayer[] players,
        Video360ExperienceController[] controllers,
        List<string> errors,
        List<string> warnings,
        List<string> passed,
        string expectedVideoToken)
    {
        if (players.Length != 1)
        {
            errors.Add(sceneName + " must contain exactly one VideoPlayer; found " + players.Length + ".");
            return;
        }

        if (controllers.Length != 1)
        {
            errors.Add(sceneName + " must contain exactly one Video360ExperienceController; found " +
                       controllers.Length + ".");
        }

        VideoPlayer player = players[0];
        if (player.clip == null)
        {
            errors.Add(sceneName + " VideoPlayer has no VideoClip assigned.");
        }
        else
        {
            string clipPath = AssetDatabase.GetAssetPath(player.clip);
            string normalizedClipName = Path.GetFileNameWithoutExtension(clipPath)
                .Replace(" ", "")
                .ToLowerInvariant();
            string normalizedExpectedToken = (expectedVideoToken ?? string.Empty)
                .Replace(" ", "")
                .ToLowerInvariant();

            if (!string.IsNullOrEmpty(normalizedExpectedToken) &&
                !normalizedClipName.Contains(normalizedExpectedToken))
            {
                errors.Add(
                    sceneName + " has clip '" + Path.GetFileName(clipPath) +
                    "', but the expected file token is '" + expectedVideoToken + "'.");
            }
            else
            {
                passed.Add(sceneName + " is assigned to its expected source video.");
            }

            if (player.clip.audioTrackCount == 0)
            {
                errors.Add(sceneName + " VideoClip has no imported audio track.");
            }
            else
            {
                passed.Add(sceneName + " video has " + player.clip.audioTrackCount + " imported audio track(s).");
            }

            if (player.clip.height > 0)
            {
                float aspect = (float)player.clip.width / player.clip.height;
                passed.Add(
                    sceneName + " source dimensions: " + player.clip.width + "x" +
                    player.clip.height + " (aspect " + aspect.ToString("0.###") + ").");
                passed.Add(
                    sceneName + " source frame rate: " +
                    player.clip.frameRate.ToString("0.##") + " fps; audio tracks: " +
                    player.clip.audioTrackCount + ".");

                if (Mathf.Abs(aspect - 2f) > 0.03f)
                {
                    warnings.Add(
                        sceneName + " source aspect ratio is " + aspect.ToString("0.###") +
                        ". A 2:1 ratio is typical for mono 360 equirectangular media; " +
                        "the dimensions alone do not identify stereo layout or projection. " +
                        "Do not force-resize the clip.");
                }
            }
        }

        if (player.renderMode != VideoRenderMode.RenderTexture || player.targetTexture == null)
        {
            errors.Add(sceneName + " VideoPlayer is not assigned to a RenderTexture.");
        }
        else
        {
            passed.Add(sceneName + " VideoPlayer renders to a RenderTexture.");
        }

        if (player.audioOutputMode != VideoAudioOutputMode.AudioSource ||
            player.controlledAudioTrackCount == 0 ||
            player.GetComponent<AudioSource>() == null)
        {
            errors.Add(sceneName + " audio is not fully routed through its AudioSource.");
        }
        else
        {
            AudioSource source = player.GetComponent<AudioSource>();
            if (source.spatialBlend > 0.01f)
            {
                warnings.Add(sceneName + " AudioSource is not 2D. Check the intended spatial audio setup.");
            }
            else
            {
                passed.Add(sceneName + " audio is routed to a 2D AudioSource.");
            }
        }

        if (controllers.Length == 1)
        {
            SerializedObject serializedController = new SerializedObject(controllers[0]);
            SerializedProperty materialProperty =
                serializedController.FindProperty("panoramicSkyboxMaterial");
            SerializedProperty textureProperty =
                serializedController.FindProperty("videoTexture");
            SerializedProperty clipProperty =
                serializedController.FindProperty("videoClip");

            Material material = materialProperty != null
                ? materialProperty.objectReferenceValue as Material
                : null;
            RenderTexture texture = textureProperty != null
                ? textureProperty.objectReferenceValue as RenderTexture
                : null;
            VideoClip assignedClip = clipProperty != null
                ? clipProperty.objectReferenceValue as VideoClip
                : null;

            if (material == null || material.shader == null ||
                material.shader.name != "Skybox/Panoramic")
            {
                errors.Add(sceneName + " has no valid Skybox/Panoramic material.");
            }
            else
            {
                passed.Add(sceneName + " has a Skybox/Panoramic material.");

                if (material.HasProperty("_Mapping"))
                {
                    passed.Add(
                        sceneName + " skybox Mapping raw value: " +
                        material.GetFloat("_Mapping").ToString("0.###") + ".");
                }

                if (material.HasProperty("_ImageType"))
                {
                    passed.Add(
                        sceneName + " skybox Image Type raw value: " +
                        material.GetFloat("_ImageType").ToString("0.###") + ".");
                }

                if (material.HasProperty("_Layout"))
                {
                    float layout = material.GetFloat("_Layout");
                    string layoutName = Mathf.Abs(layout) < 0.001f
                        ? "Mono / None"
                        : Mathf.Abs(layout - 1f) < 0.001f
                            ? "Side by Side"
                            : Mathf.Abs(layout - 2f) < 0.001f
                                ? "Over Under"
                                : "Unknown layout value";

                    passed.Add(
                        sceneName + " skybox 3D Layout: " + layoutName +
                        " (raw value " + layout.ToString("0.###") + ").");
                }

                if (Mathf.Abs(material.GetFloat("_Exposure") - 0.5f) > 0.01f)
                {
                    warnings.Add(sceneName + " skybox exposure is not set to the current 0.5 target.");
                }

                if (texture != null && material.HasProperty("_MainTex") &&
                    material.GetTexture("_MainTex") != texture)
                {
                    errors.Add(sceneName + " skybox material is not using its controller RenderTexture.");
                }

                if (texture != null && assignedClip != null &&
                    assignedClip.height > 0 && texture.height > 0)
                {
                    float clipAspect = (float)assignedClip.width / assignedClip.height;
                    float textureAspect = (float)texture.width / texture.height;
                    if (Mathf.Abs(clipAspect - textureAspect) > 0.03f)
                    {
                        warnings.Add(
                            sceneName + " RenderTexture aspect (" + textureAspect.ToString("0.###") +
                            ") does not match VideoClip aspect (" + clipAspect.ToString("0.###") + ").");
                    }
                }
            }

            if (texture == null || texture.width <= 0 || texture.height <= 0)
            {
                errors.Add(sceneName + " controller has no valid RenderTexture.");
            }
            else
            {
                passed.Add(sceneName + " controller has a valid RenderTexture.");
                passed.Add(
                    sceneName + " RenderTexture dimensions: " +
                    texture.width + "x" + texture.height + ".");
            }

            if (assignedClip == null || assignedClip != player.clip)
            {
                errors.Add(sceneName + " controller VideoClip does not match the VideoPlayer clip.");
            }
        }
    }

    private static Transform FindTransform(Scene scene, string objectName)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(transform => transform.name == objectName);
    }

    private static T[] FindAll<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .Where(component => component != null)
            .ToArray();
    }
}
