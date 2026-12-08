using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds a walkable portal hub inside the existing MainMenu scene.
/// Assign the Ancient Portal Frame prefab in the wizard. When no prefab is
/// assigned, the tool builds a simple stone-frame placeholder instead.
/// </summary>
public sealed class WorldTourPortalHubSetup : ScriptableWizard
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string HubRootName = "VRWorldTour_PortalHub";
    private const string MenuCanvasName = "WorldTour_MainMenuCanvas";
    private const string GeneratedFolder = "Assets/VRWorldTour/Generated";
    private const string MaterialsFolder = GeneratedFolder + "/Materials";

    private static readonly string[] WorldNames =
    {
        "NASA SPACEWALK",
        "SWISS TRAIN",
        "IT 360",
        "BBC SPACEWALK",
        "KRUSTY KRAB",
        "GRANNY VR",
        "ANITKABIR 360"
    };

    private static readonly string[] WorldDescriptions =
    {
        "Discover the universe and experience a spacewalk.",
        "Travel through the Swiss Alps aboard a scenic train.",
        "Step into a mysterious 360-degree world.",
        "Experience another journey beyond Earth.",
        "Explore the underwater world of the Krusty Krab.",
        "Enter a mysterious virtual reality experience.",
        "Discover the historic Anitkabir monument."
    };

    private static readonly Color[] WorldColors =
    {
        new Color(0.20f, 0.62f, 1.00f),
        new Color(0.20f, 0.85f, 0.55f),
        new Color(1.00f, 0.25f, 0.28f),
        new Color(0.15f, 0.85f, 0.95f),
        new Color(1.00f, 0.48f, 0.12f),
        new Color(0.68f, 0.40f, 1.00f),
        new Color(1.00f, 0.78f, 0.25f)
    };

    [Header("Portal model")]
    public GameObject portalPrefab;
    [Range(0.25f, 3f)] public float portalModelScale = 1f;
    public bool buildProceduralGateWhenPrefabIsEmpty = true;

    [Header("Hub layout")]
    [Range(7f, 14f)] public float portalRingRadius = 9.5f;
    [Range(0.2f, 1f)] public float hubDecorationAmount = 1f;

    [MenuItem("VR World Tour/Create 3D Portal Hub")]
    public static void ShowWizard()
    {
        DisplayWizard<WorldTourPortalHubSetup>(
            "Create 3D Portal Hub",
            "Generate Hub");
    }

    private void OnWizardUpdate()
    {
        helpString =
            "Open the MainMenu scene first. Download the Ancient Portal Frame from Sketchfab, " +
            "import it into Unity, make it a prefab, then drag it into Portal Prefab. " +
            "Leave it empty to generate temporary stone gates.";
    }

    private void OnWizardCreate()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (SceneManager.GetActiveScene().name != "MainMenu")
        {
            if (!System.IO.File.Exists(MainMenuScenePath))
            {
                EditorUtility.DisplayDialog(
                    "MainMenu scene not found",
                    "Expected scene: " + MainMenuScenePath,
                    "OK");
                return;
            }

            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
        }

        Scene scene = SceneManager.GetActiveScene();
        Camera centerEyeCamera = FindCenterEyeCamera(scene);
        if (centerEyeCamera == null)
        {
            EditorUtility.DisplayDialog(
                "Meta XR camera not found",
                "The MainMenu scene needs its OVRCameraRig / CenterEyeAnchor camera. " +
                "Run the existing Meta XR setup tool first.",
                "OK");
            return;
        }

        GameObject oldCanvas = FindRootObject(scene, MenuCanvasName);
        GameObject surfaceTemplate = null;
        if (oldCanvas != null)
        {
            Transform surface = oldCanvas.transform.Find("Surface");
            if (surface != null)
            {
                surfaceTemplate = surface.gameObject;
            }
        }

        GameObject oldHub = FindRootObject(scene, HubRootName);
        if (oldHub != null)
        {
            Undo.DestroyObjectImmediate(oldHub);
        }

        MainMenuUIController oldMenuController = centerEyeCamera.GetComponent<MainMenuUIController>();
        if (oldMenuController != null)
        {
            Undo.DestroyObjectImmediate(oldMenuController);
        }

        EnsureRouterHasSevenScenes(scene);
        EnsureGeneratedFolders();

        Material stoneMaterial = GetOrCreateMaterial(
            "Hub_Stone.mat",
            new Color(0.18f, 0.21f, 0.25f, 1f),
            0f);
        Material trimMaterial = GetOrCreateMaterial(
            "Hub_Trim.mat",
            new Color(0.34f, 0.38f, 0.43f, 1f),
            0f);
        Material pathMaterial = GetOrCreateMaterial(
            "Hub_Path.mat",
            new Color(0.09f, 0.13f, 0.18f, 1f),
            0f);
        Material glowMaterial = GetOrCreateMaterial(
            "Portal_Glow.mat",
            Color.white,
            1.5f);

        GameObject hubRoot = new GameObject(HubRootName);
        Undo.RegisterCreatedObjectUndo(hubRoot, "Create VR World Tour Portal Hub");

        BuildEnvironment(hubRoot.transform, stoneMaterial, trimMaterial, pathMaterial, hubDecorationAmount);

        Transform rigRoot = FindCameraRigRoot(centerEyeCamera.transform);
        if (rigRoot != null)
        {
            WorldTourHubLocomotion locomotion = rigRoot.GetComponent<WorldTourHubLocomotion>();
            if (locomotion == null)
            {
                locomotion = Undo.AddComponent<WorldTourHubLocomotion>(rigRoot.gameObject);
            }

            SerializedObject locomotionObject = new SerializedObject(locomotion);
            SerializedProperty headProperty = locomotionObject.FindProperty("headTransform");
            if (headProperty != null)
            {
                headProperty.objectReferenceValue = centerEyeCamera.transform;
            }
            locomotionObject.ApplyModifiedPropertiesWithoutUndo();
        }

        for (int i = 0; i < WorldNames.Length; i++)
        {
            BuildPortal(
                hubRoot.transform,
                i,
                centerEyeCamera,
                surfaceTemplate,
                stoneMaterial,
                trimMaterial,
                glowMaterial);
        }

        // Remove the old head-locked card menu only after its Meta Surface
        // template has been cloned for the seven new world-space plaques.
        if (oldCanvas != null)
        {
            Undo.DestroyObjectImmediate(oldCanvas);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string modelMessage = portalPrefab != null
            ? "Assigned portal prefab: " + portalPrefab.name
            : "Procedural placeholder gates were generated. Re-run this tool with the Sketchfab prefab assigned to replace them.";

        EditorUtility.DisplayDialog(
            "VR World Tour portal hub created",
            "The MainMenu scene now contains a walkable hub and seven portal positions.\n\n" +
            modelMessage + "\n\n" +
            "Next: enter Play Mode, test controller-ray selection, and check the portal scale/materials on the Quest target.",
            "OK");
    }

    private static Transform FindCameraRigRoot(Transform cameraTransform)
    {
        Transform current = cameraTransform;
        while (current != null)
        {
            if (current.name == "OVRCameraRig")
            {
                return current;
            }

            current = current.parent;
        }

        return null;
    }

    private static Camera FindCenterEyeCamera(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Camera[] cameras = root.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null && cameras[i].gameObject.name == "CenterEyeAnchor")
                {
                    return cameras[i];
                }
            }
        }

        return null;
    }

    private static GameObject FindRootObject(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] != null && transforms[i].name == objectName)
                {
                    return transforms[i].gameObject;
                }
            }
        }

        return null;
    }

    private static void EnsureRouterHasSevenScenes(Scene scene)
    {
        ExperienceSceneRouter router = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            router = root.GetComponentInChildren<ExperienceSceneRouter>(true);
            if (router != null)
            {
                break;
            }
        }

        if (router == null)
        {
            GameObject routerObject = new GameObject("ExperienceSceneRouter");
            router = Undo.AddComponent<ExperienceSceneRouter>(routerObject);
        }

        SerializedObject serializedRouter = new SerializedObject(router);
        SerializedProperty menuName = serializedRouter.FindProperty("mainMenuSceneName");
        if (menuName != null)
        {
            menuName.stringValue = "MainMenu";
        }

        SerializedProperty names = serializedRouter.FindProperty("experienceSceneNames");
        if (names != null)
        {
            string[] sceneNames =
            {
                "Experience01", "Experience02", "Experience03", "Experience04",
                "Experience05", "Experience06", "Experience07"
            };

            names.arraySize = sceneNames.Length;
            for (int i = 0; i < sceneNames.Length; i++)
            {
                names.GetArrayElementAtIndex(i).stringValue = sceneNames[i];
            }
        }

        serializedRouter.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureGeneratedFolders()
    {
        EnsureFolder("Assets/VRWorldTour", "Generated");
        EnsureFolder(GeneratedFolder, "Materials");
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    private static Material GetOrCreateMaterial(string fileName, Color color, float emission)
    {
        string path = MaterialsFolder + "/" + fileName;
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader == null)
            {
                throw new InvalidOperationException(
                    "No supported shader was found for the generated hub materials.");
            }

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }
        if (material.HasProperty("_EmissionColor"))
        {
            material.SetColor("_EmissionColor", color * emission);
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
            }
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static void BuildEnvironment(
        Transform parent,
        Material stone,
        Material trim,
        Material path,
        float decorationAmount)
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "Hub_Floor";
        floor.transform.SetParent(parent, false);
        floor.transform.localPosition = new Vector3(0f, -0.17f, 0f);
        floor.transform.localScale = new Vector3(27f, 0.17f, 27f);
        floor.GetComponent<Renderer>().sharedMaterial = stone;

        GameObject innerDisk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        innerDisk.name = "Hub_Central_Pattern";
        innerDisk.transform.SetParent(parent, false);
        innerDisk.transform.localPosition = new Vector3(0f, 0.005f, 0f);
        innerDisk.transform.localScale = new Vector3(9.5f, 0.035f, 9.5f);
        innerDisk.GetComponent<Renderer>().sharedMaterial = path;
        UnityEngine.Object.DestroyImmediate(innerDisk.GetComponent<Collider>());

        GameObject innerTrim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        innerTrim.name = "Hub_Central_Trim";
        innerTrim.transform.SetParent(parent, false);
        innerTrim.transform.localPosition = new Vector3(0f, 0.045f, 0f);
        innerTrim.transform.localScale = new Vector3(8.5f, 0.025f, 8.5f);
        innerTrim.GetComponent<Renderer>().sharedMaterial = trim;
        UnityEngine.Object.DestroyImmediate(innerTrim.GetComponent<Collider>());

        // Low stone walkways lead from the central platform toward each portal.
        for (int i = 0; i < WorldNames.Length; i++)
        {
            float angle = PortalStartAngle + i * PortalStepAngle;
            Vector3 direction = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad), 0f,
                Mathf.Cos(angle * Mathf.Deg2Rad));
            Vector3 midpoint = direction * 5.0f;

            GameObject walkway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walkway.name = "Walkway_" + (i + 1).ToString("00");
            walkway.transform.SetParent(parent, false);
            walkway.transform.localPosition = midpoint + new Vector3(0f, 0.035f, 0f);
            walkway.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            walkway.transform.localScale = new Vector3(1.35f, 0.07f, 5.4f);
            walkway.GetComponent<Renderer>().sharedMaterial = path;
            UnityEngine.Object.DestroyImmediate(walkway.GetComponent<Collider>());
        }

        int columnCount = Mathf.RoundToInt(10f * Mathf.Clamp01(decorationAmount));
        for (int i = 0; i < columnCount; i++)
        {
            float angle = i * (360f / Mathf.Max(1, columnCount));
            float radians = angle * Mathf.Deg2Rad;
            Vector3 position = new Vector3(Mathf.Sin(radians) * 12.3f, 0f,
                Mathf.Cos(radians) * 12.3f);

            GameObject column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            column.name = "Outer_Column_" + (i + 1).ToString("00");
            column.transform.SetParent(parent, false);
            column.transform.localPosition = position + new Vector3(0f, 1.55f, 0f);
            column.transform.localScale = new Vector3(0.42f, 1.55f, 0.42f);
            column.GetComponent<Renderer>().sharedMaterial = trim;
            UnityEngine.Object.DestroyImmediate(column.GetComponent<Collider>());

            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "Outer_Column_Cap_" + (i + 1).ToString("00");
            cap.transform.SetParent(parent, false);
            cap.transform.localPosition = position + new Vector3(0f, 3.2f, 0f);
            cap.transform.localScale = new Vector3(0.8f, 0.22f, 0.8f);
            cap.GetComponent<Renderer>().sharedMaterial = stone;
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        // Keep the existing directional light; add a modest hub fill only if needed.
        if (UnityEngine.Object.FindFirstObjectByType<Light>() == null)
        {
            GameObject lightObject = new GameObject("Hub_Directional_Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.8f;
            light.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        }
    }

    // Seven portals span the forward half of the hub, all visible from the entry point.
    private const float PortalStartAngle = -77.1f;
    private const float PortalStepAngle = 25.7f;

    private void BuildPortal(
        Transform hub,
        int index,
        Camera centerEyeCamera,
        GameObject surfaceTemplate,
        Material stone,
        Material trim,
        Material glowMaterial)
    {
        float angle = PortalStartAngle + index * PortalStepAngle;
        Vector3 position = new Vector3(
            Mathf.Sin(angle * Mathf.Deg2Rad) * portalRingRadius,
            0f,
            Mathf.Cos(angle * Mathf.Deg2Rad) * portalRingRadius);

        // Face each portal toward the hub center.
        Quaternion rotation = Quaternion.LookRotation(-position.normalized, Vector3.up);

        GameObject portalRoot = new GameObject("Portal_" + (index + 1).ToString("00") + "_" + WorldNames[index].Replace(" ", ""));
        portalRoot.transform.SetParent(hub, false);
        portalRoot.transform.localPosition = position;
        portalRoot.transform.localRotation = rotation;

        if (portalPrefab != null)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(portalPrefab) as GameObject;
            if (instance != null)
            {
                Undo.RegisterCreatedObjectUndo(instance, "Place Portal Model");

                // Keep the imported prefab's authored orientation and scale.
                // GLB imports often use a root correction (for example X = -90
                // degrees) and a non-unit scale. Resetting those values here can
                // make the portal lie down or become unexpectedly large.
                Quaternion authoredRotation = instance.transform.localRotation;
                Vector3 authoredScale = instance.transform.localScale;

                instance.transform.SetParent(portalRoot.transform, false);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = authoredRotation;
                instance.transform.localScale = authoredScale * portalModelScale;
            }
            else
            {
                BuildFallbackGate(portalRoot.transform, stone, trim);
            }
        }
        else if (buildProceduralGateWhenPrefabIsEmpty)
        {
            BuildFallbackGate(portalRoot.transform, stone, trim);
        }

        WorldTourPortalVisual visual = portalRoot.AddComponent<WorldTourPortalVisual>();
        visual.glowColor = WorldColors[index];

        Transform[] rings;
        LineRenderer[] lines;
        BuildPortalEnergy(portalRoot.transform, glowMaterial, WorldColors[index], out rings, out lines);
        visual.animatedRings = rings;
        visual.glowLines = lines;

        BuildPortalPlaque(
            portalRoot.transform,
            index,
            centerEyeCamera,
            surfaceTemplate,
            visual,
            WorldColors[index]);
    }

    private static void BuildFallbackGate(Transform parent, Material stone, Material trim)
    {
        CreateBlock(parent, "Placeholder_Base", new Vector3(0f, 0.15f, 0f),
            new Vector3(2.35f, 0.3f, 0.65f), stone);
        CreateBlock(parent, "Placeholder_Left_Pillar", new Vector3(-0.82f, 1.25f, 0f),
            new Vector3(0.32f, 2.2f, 0.42f), trim);
        CreateBlock(parent, "Placeholder_Right_Pillar", new Vector3(0.82f, 1.25f, 0f),
            new Vector3(0.32f, 2.2f, 0.42f), trim);
        CreateBlock(parent, "Placeholder_Lintel", new Vector3(0f, 2.32f, 0f),
            new Vector3(1.95f, 0.34f, 0.48f), stone);
        CreateBlock(parent, "Placeholder_Crown", new Vector3(0f, 2.57f, 0f),
            new Vector3(1.25f, 0.18f, 0.52f), trim);
    }

    private static void CreateBlock(
        Transform parent,
        string objectName,
        Vector3 localPosition,
        Vector3 localScale,
        Material material)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = objectName;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = localPosition;
        block.transform.localScale = localScale;
        block.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(block.GetComponent<Collider>());
    }

    private static void BuildPortalEnergy(
        Transform portal,
        Material lineMaterial,
        Color color,
        out Transform[] animatedRings,
        out LineRenderer[] lines)
    {
        GameObject swirl = new GameObject("Colored_Energy_Swirl");
        swirl.transform.SetParent(portal, false);
        swirl.transform.localPosition = new Vector3(0f, 1.22f, 0.20f);

        List<Transform> ringTransforms = new List<Transform>();
        List<LineRenderer> lineRenderers = new List<LineRenderer>();

        float[] radii = { 0.48f, 0.38f, 0.28f };
        float[] tilts = { 0f, 27f, -35f };

        for (int ringIndex = 0; ringIndex < radii.Length; ringIndex++)
        {
            GameObject ringObject = new GameObject("Energy_Ring_" + (ringIndex + 1));
            ringObject.transform.SetParent(swirl.transform, false);
            ringObject.transform.localRotation = Quaternion.Euler(0f, 0f, tilts[ringIndex]);

            LineRenderer line = ringObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 65;
            line.numCornerVertices = 4;
            line.numCapVertices = 4;
            line.sharedMaterial = lineMaterial;
            line.startWidth = 0.025f;
            line.endWidth = 0.025f;
            line.startColor = color;
            line.endColor = color;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            float radius = radii[ringIndex];
            for (int point = 0; point < line.positionCount; point++)
            {
                float t = point / 64f * Mathf.PI * 2f;
                line.SetPosition(point, new Vector3(
                    Mathf.Cos(t) * radius,
                    Mathf.Sin(t) * radius,
                    0f));
            }

            ringTransforms.Add(ringObject.transform);
            lineRenderers.Add(line);
        }

        animatedRings = ringTransforms.ToArray();
        lines = lineRenderers.ToArray();
    }

    private static void BuildPortalPlaque(
        Transform portalRoot,
        int index,
        Camera viewCamera,
        GameObject surfaceTemplate,
        WorldTourPortalVisual visual,
        Color accent)
    {
        GameObject canvasObject = new GameObject(
            "WorldPlaque_" + (index + 1).ToString("00"),
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.SetParent(portalRoot, false);
        canvasRect.localPosition = new Vector3(1.45f, 1.18f, 0.42f);
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one * 0.0024f;
        canvasRect.sizeDelta = new Vector2(650f, 210f);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = viewCamera;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.dynamicPixelsPerUnit = 20f;

        GameObject buttonObject = new GameObject(
            "EnterWorldButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button));

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.SetParent(canvasRect, false);
        buttonRect.anchorMin = Vector2.zero;
        buttonRect.anchorMax = Vector2.one;
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        Image background = buttonObject.GetComponent<Image>();
        background.color = new Color(0.025f, 0.045f, 0.065f, 0.94f);
        background.raycastTarget = true;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.Lerp(accent, Color.white, 0.3f);
        colors.pressedColor = Color.Lerp(accent, Color.black, 0.2f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.1f;
        button.colors = colors;

        WorldTourPortalButton portalButton = buttonObject.AddComponent<WorldTourPortalButton>();
        portalButton.experienceIndex = index;
        portalButton.portalVisual = visual;

        CreateLabel(buttonRect, "WorldTitle", WorldNames[index],
            new Vector2(0f, 56f), new Vector2(610f, 54f), 31, accent, FontStyle.Bold);
        CreateLabel(buttonRect, "WorldDescription", WorldDescriptions[index],
            new Vector2(0f, 3f), new Vector2(600f, 56f), 19, Color.white, FontStyle.Normal);
        CreateLabel(buttonRect, "SelectLabel", "SELECT DESTINATION  >",
            new Vector2(0f, -66f), new Vector2(600f, 36f), 16,
            new Color(0.72f, 0.82f, 0.9f), FontStyle.Bold);

        if (surfaceTemplate != null)
        {
            GameObject surface = UnityEngine.Object.Instantiate(surfaceTemplate, canvasRect, false);
            surface.name = "Surface";

            RectTransform surfaceRect = surface.GetComponent<RectTransform>();
            if (surfaceRect != null)
            {
                surfaceRect.anchorMin = Vector2.zero;
                surfaceRect.anchorMax = Vector2.one;
                surfaceRect.offsetMin = Vector2.zero;
                surfaceRect.offsetMax = Vector2.zero;
                surfaceRect.localPosition = Vector3.zero;
            }

            ResizeMetaSurface(surface, canvasRect.sizeDelta);
        }
        else
        {
            Debug.LogWarning(
                "Meta Ray Canvas Surface template was not found. Run Interaction SDK > Add Ray Interaction to Canvas for each generated plaque.",
                canvasObject);
        }
    }

    private static void ResizeMetaSurface(GameObject surface, Vector2 size)
    {
        MonoBehaviour[] components = surface.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < components.Length; i++)
        {
            MonoBehaviour component = components[i];
            if (component == null)
            {
                continue;
            }

            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty position = serialized.FindProperty("_position");
            SerializedProperty bounds = serialized.FindProperty("_size");

            if (position != null && position.propertyType == SerializedPropertyType.Vector3)
            {
                position.vector3Value = Vector3.zero;
            }

            if (bounds != null && bounds.propertyType == SerializedPropertyType.Vector3)
            {
                bounds.vector3Value = new Vector3(size.x, size.y, 0.01f);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void CreateLabel(
        RectTransform parent,
        string objectName,
        string value,
        Vector2 position,
        Vector2 size,
        int fontSize,
        Color color,
        FontStyle style)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
    }
}
