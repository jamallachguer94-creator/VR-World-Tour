using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Creates one dedicated 360 VideoPlayer, AudioSource, RenderTexture and
/// panoramic skybox reference in each populated experience scene.
/// Existing Meta XR rigs and canvases are left untouched.
/// </summary>
public static class WorldTour360VideoSceneSetup
{
    private const string VideoFolder = "Assets/VRWorldTour/Media/360Videos";
    private const string GeneratedFolder = "Assets/VRWorldTour/Generated/360";
    private const string PlayerObjectName = "WorldTour_360VideoPlayer";
    private const int TargetTextureWidth = 2048;

    private sealed class SceneVideo
    {
        public string ScenePath;
        public string SceneName;
        public string VideoToken;
        public int ExpectedWidth;
        public int ExpectedHeight;
        public double ExpectedFrameRate;

        public SceneVideo(
            string sceneName,
            string videoToken,
            int expectedWidth,
            int expectedHeight,
            double expectedFrameRate)
        {
            SceneName = sceneName;
            ScenePath = "Assets/Scenes/" + sceneName + ".unity";
            VideoToken = videoToken;
            ExpectedWidth = expectedWidth;
            ExpectedHeight = expectedHeight;
            ExpectedFrameRate = expectedFrameRate;
        }
    }

    // Expected dimensions and frame rates copied from the user's Windows Properties screenshots.
    // Runtime setup still uses the dimensions imported by Unity; expected values are validation only.
    private static readonly SceneVideo[] SceneVideos =
    {
        new SceneVideo("Experience01", "nasa", 3840, 2048, 30.00),
        new SceneVideo("Experience02", "nxvqgq7vsns", 3840, 2160, 59.94),
        new SceneVideo("Experience04", "hedzv7d4cbq", 3840, 1920, 29.97),
        new SceneVideo("Experience05", "msi5vfpm mse", 1920, 1080, 24.00),
        new SceneVideo("Experience06", "w4vpgzjixui", 3840, 2048, 24.00),
        new SceneVideo("Experience07", "anitkabir360", 3840, 2048, 25.00)
    };

    [MenuItem("VR World Tour/Configure 360 Video Players in 6 Video Scenes")]
    public static void ConfigureAllExperienceScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (!AssetDatabase.IsValidFolder(VideoFolder))
        {
            EditorUtility.DisplayDialog(
                "360 video folder not found",
                "Unity could not find " + VideoFolder + ".\n\n" +
                "Make sure the six mapped MP4 files are inside this folder. Experience03 is a Backrooms level and has no video.",
                "OK");
            return;
        }

        Shader panoramicShader = Shader.Find("Skybox/Panoramic");
        if (panoramicShader == null)
        {
            EditorUtility.DisplayDialog(
                "Panoramic shader not found",
                "Unity could not find the built-in Skybox/Panoramic shader. " +
                "No experience scenes were changed. Check the active render pipeline and shader stripping settings.",
                "OK");
            return;
        }

        EnsureFolder("Assets/VRWorldTour/Generated");
        EnsureFolder(GeneratedFolder);

        string originalScenePath = SceneManager.GetActiveScene().path;
        int configured = 0;
        int missingAudio = 0;
        int failed = 0;
        List<string> details = new List<string>();

        try
        {
            for (int i = 0; i < SceneVideos.Length; i++)
            {
                SceneVideo definition = SceneVideos[i];
                EditorUtility.DisplayProgressBar(
                    "Configuring VR World Tour 360 videos",
                    "Preparing " + definition.SceneName,
                    (float)i / SceneVideos.Length);

                try
                {
                    if (!File.Exists(definition.ScenePath))
                    {
                        throw new FileNotFoundException("Scene file not found: " + definition.ScenePath);
                    }

                    VideoClip clip = FindVideoClip(definition.VideoToken);
                    if (clip == null)
                    {
                        throw new InvalidOperationException(
                            "Could not find a unique imported VideoClip matching '" +
                            definition.VideoToken + "' in " + VideoFolder);
                    }

                    bool dimensionsMatch =
                        clip.width == definition.ExpectedWidth &&
                        clip.height == definition.ExpectedHeight;
                    bool frameRateMatches =
                        Math.Abs(clip.frameRate - definition.ExpectedFrameRate) <= 0.15;

                    if (!dimensionsMatch || !frameRateMatches)
                    {
                        Debug.LogWarning(
                            definition.SceneName + " source metadata differs from the user's Windows Properties: " +
                            "expected " + definition.ExpectedWidth + "x" + definition.ExpectedHeight +
                            " @ " + definition.ExpectedFrameRate.ToString("0.##") + " fps, " +
                            "Unity imported " + clip.width + "x" + clip.height +
                            " @ " + clip.frameRate.ToString("0.##") +
                            " fps. The imported native dimensions will be used; no stretching is applied.",
                            clip);
                    }

                    Scene scene = EditorSceneManager.OpenScene(
                        definition.ScenePath,
                        OpenSceneMode.Single);

                    RenderTexture texture = CreateOrUpdateRenderTexture(definition, clip);
                    Material skybox = CreateOrUpdatePanoramicMaterial(
                        definition,
                        panoramicShader,
                        texture);

                    GameObject playerObject = FindOrCreatePlayerObject(scene);
                    VideoPlayer videoPlayer = GetOrAdd<VideoPlayer>(playerObject);
                    AudioSource audioSource = GetOrAdd<AudioSource>(playerObject);
                    Video360ExperienceController controller =
                        GetOrAdd<Video360ExperienceController>(playerObject);

                    Undo.RecordObject(playerObject, "Configure 360 video player");
                    playerObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                    audioSource.playOnAwake = false;
                    audioSource.loop = false;
                    audioSource.spatialBlend = 0f;
                    audioSource.volume = 1f;
                    audioSource.mute = false;

                    videoPlayer.playOnAwake = false;
                    videoPlayer.source = VideoSource.VideoClip;
                    videoPlayer.clip = clip;
                    videoPlayer.renderMode = VideoRenderMode.RenderTexture;
                    videoPlayer.targetTexture = texture;
                    videoPlayer.aspectRatio = VideoAspectRatio.Stretch;
                    videoPlayer.isLooping = true;
                    videoPlayer.waitForFirstFrame = true;
                    videoPlayer.skipOnDrop = true;
                    videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
                    videoPlayer.controlledAudioTrackCount = (ushort)(clip.audioTrackCount > 0 ? 1 : 0);

                    if (clip.audioTrackCount > 0)
                    {
                        videoPlayer.EnableAudioTrack(0, true);
                        videoPlayer.SetTargetAudioSource(0, audioSource);
                    }
                    else
                    {
                        missingAudio++;
                        videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
                        Debug.LogWarning(
                            definition.SceneName + " clip has no imported audio track: " + clip.name,
                            playerObject);
                    }

                    SerializedObject serializedController = new SerializedObject(controller);
                    SetObjectReference(serializedController, "videoPlayer", videoPlayer);
                    SetObjectReference(serializedController, "videoClip", clip);
                    SetBool(serializedController, "playOnStart", true);
                    SetBool(serializedController, "loopVideo", true);
                    SetObjectReference(serializedController, "audioSource", audioSource);
                    SetFloat(serializedController, "audioVolume", 1f);
                    SetObjectReference(serializedController, "videoTexture", texture);
                    SetObjectReference(serializedController, "panoramicSkyboxMaterial", skybox);
                    serializedController.ApplyModifiedProperties();

                    EnsureAudioListener(scene);

                    EditorUtility.SetDirty(videoPlayer);
                    EditorUtility.SetDirty(audioSource);
                    EditorUtility.SetDirty(controller);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);

                    configured++;
                    string layoutValue = skybox.HasProperty("_Layout")
                        ? skybox.GetFloat("_Layout").ToString("0.###")
                        : "n/a";
                    string imageTypeValue = skybox.HasProperty("_ImageType")
                        ? skybox.GetFloat("_ImageType").ToString("0.###")
                        : "n/a";
                    details.Add(
                        definition.SceneName + " → " + clip.name +
                        " [" + clip.width + "x" + clip.height +
                        ", " + clip.frameRate.ToString("0.##") + " fps" +
                        ", audioTracks=" + clip.audioTrackCount +
                        ", imageType=" + imageTypeValue +
                        ", 3DLayout=" + layoutValue + "]");
                }
                catch (Exception exception)
                {
                    failed++;
                    Debug.LogError(
                        "Could not configure " + definition.SceneName + ": " + exception,
                        null);
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();

            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        string result =
            "Scenes configured: " + configured + " / " + SceneVideos.Length + "\n" +
            "Clips without audio: " + missingAudio + "\n" +
            "Scenes with errors: " + failed + "\n\n" +
            string.Join("\n", details);

        EditorUtility.DisplayDialog("VR World Tour — 360 setup", result, "OK");
        Debug.Log("VR World Tour 360 scene setup completed.\n" + result);
    }

    private static VideoClip FindVideoClip(string token)
    {
        string normalizedToken = token.Replace(" ", "").ToLowerInvariant();
        string[] guids = AssetDatabase.FindAssets("t:VideoClip", new[] { VideoFolder });

        List<VideoClip> matches = new List<VideoClip>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string normalizedPath = Path.GetFileNameWithoutExtension(path)
                .Replace(" ", "")
                .ToLowerInvariant();

            if (normalizedPath.Contains(normalizedToken))
            {
                VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(path);
                if (clip != null)
                {
                    matches.Add(clip);
                }
            }
        }

        if (matches.Count != 1)
        {
            Debug.LogError(
                "Expected one video matching '" + token + "', found " + matches.Count + ".");
            return null;
        }

        return matches[0];
    }

    private static RenderTexture CreateOrUpdateRenderTexture(
        SceneVideo definition,
        VideoClip clip)
    {
        string assetPath = GeneratedFolder + "/" + definition.SceneName + "_360VideoTexture.renderTexture";
        int sourceWidth = clip.width > 0 ? (int)clip.width : TargetTextureWidth;
        int sourceHeight = clip.height > 0 ? (int)clip.height : 1024;
        float scale = Mathf.Min(1f, 4096f / Mathf.Max(sourceWidth, sourceHeight));
        int width = Mathf.Max(512, Mathf.RoundToInt(sourceWidth * scale));
        int height = Mathf.Max(256, Mathf.RoundToInt(sourceHeight * scale));

        float sourceAspect = sourceHeight > 0 ? (float)sourceWidth / sourceHeight : 0f;
        if (Mathf.Abs(sourceAspect - 2f) > 0.03f)
        {
            Debug.LogWarning(
                definition.SceneName + " source aspect ratio is " + sourceAspect.ToString("0.###") +
                ", not the usual 2:1 mono 360 equirectangular ratio. Native aspect ratio is preserved; " +
                "check whether this source uses a different projection.",
                clip);
        }

        RenderTexture texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(assetPath);
        if (texture == null)
        {
            texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
            {
                name = definition.SceneName + "_360VideoTexture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                useMipMap = false,
                autoGenerateMips = false,
                antiAliasing = 1
            };
            AssetDatabase.CreateAsset(texture, assetPath);
        }
        else
        {
            if (texture.IsCreated())
            {
                texture.Release();
            }

            texture.width = width;
            texture.height = height;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.useMipMap = false;
            texture.autoGenerateMips = false;
            texture.antiAliasing = 1;
            EditorUtility.SetDirty(texture);
        }

        texture.Create();
        return texture;
    }

    private static Material CreateOrUpdatePanoramicMaterial(
        SceneVideo definition,
        Shader shader,
        RenderTexture texture)
    {
        string assetPath = GeneratedFolder + "/" + definition.SceneName + "_360Skybox.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);

        bool isNewMaterial = material == null;
        if (isNewMaterial)
        {
            material = new Material(shader)
            {
                name = definition.SceneName + "_360Skybox"
            };
            AssetDatabase.CreateAsset(material, assetPath);

            // Safe defaults for a newly-created material only.
            // Existing Mapping / Image Type / 3D Layout / Rotation choices
            // are preserved so a manual projection correction is not erased
            // the next time the seven-player setup tool is run.
            SetMaterialFloat(material, "_Mapping", 1f);      // Latitude / Longitude
            SetMaterialFloat(material, "_ImageType", 0f);    // 360 degrees (verify source)
            SetMaterialFloat(material, "_Layout", 0f);       // Mono / None until source layout is verified
            SetMaterialFloat(material, "_Rotation", 0f);
            SetMaterialFloat(material, "_MirrorOnBack", 0f);
        }
        else
        {
            if (material.shader != shader)
            {
                material.shader = shader;
            }
        }

        float exposure = definition.SceneName == "Experience01" || definition.SceneName == "Experience02"
            ? 0.32f
            : 0.5f;
        SetMaterialFloat(material, "_Exposure", exposure);

        if (material.HasProperty("_Tint"))
        {
            material.SetColor("_Tint", Color.white);
        }

        if (material.HasProperty("_MainTex"))
        {
            material.SetTexture("_MainTex", texture);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject FindOrCreatePlayerObject(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            Transform existing = transforms.FirstOrDefault(
                transform => transform.name == PlayerObjectName);

            if (existing != null)
            {
                return existing.gameObject;
            }
        }

        GameObject playerObject = new GameObject(PlayerObjectName);
        Undo.RegisterCreatedObjectUndo(playerObject, "Create 360 video player");
        SceneManager.MoveGameObjectToScene(playerObject, scene);
        return playerObject;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        if (component == null)
        {
            component = Undo.AddComponent<T>(target);
        }

        return component;
    }

    private static void EnsureAudioListener(Scene scene)
    {
        AudioListener[] listeners = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<AudioListener>(true))
            .Where(listener => listener != null && listener.enabled && listener.gameObject.activeInHierarchy)
            .ToArray();

        if (listeners.Length > 1)
        {
            Debug.LogWarning(
                "More than one active AudioListener exists in " + scene.name +
                ". Keep only the listener attached to the VR center-eye camera.");
            return;
        }

        if (listeners.Length == 1)
        {
            return;
        }

        Camera centerEye = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
            .FirstOrDefault(camera =>
                camera != null &&
                (camera.gameObject.name == "CenterEyeAnchor" ||
                 camera.CompareTag("MainCamera")));

        if (centerEye != null)
        {
            Undo.AddComponent<AudioListener>(centerEye.gameObject);
            Debug.Log("Added an AudioListener to " + centerEye.gameObject.name + " in " + scene.name + ".");
        }
        else
        {
            Debug.LogWarning("No active AudioListener or center-eye camera found in " + scene.name + ".");
        }
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folderPath).Replace("\\", "/");
        string folderName = Path.GetFileName(folderPath);

        EnsureFolder(parent);
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static void SetObjectReference(SerializedObject serializedObject, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.objectReferenceValue = value;
        }
    }

    private static void SetBool(SerializedObject serializedObject, string propertyName, bool value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.boolValue = value;
        }
    }

    private static void SetFloat(SerializedObject serializedObject, string propertyName, float value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.floatValue = value;
        }
    }

    private static void SetMaterialFloat(Material material, string propertyName, float value)
    {
        if (material.HasProperty(propertyName))
        {
            material.SetFloat(propertyName, value);
        }
    }
}
