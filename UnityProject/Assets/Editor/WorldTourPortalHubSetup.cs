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
    private const string PrefabsFolder = GeneratedFolder + "/Prefabs";
    private const string MetaRayCanvasPrefabPath =
        PrefabsFolder + "/WorldTour_MetaRayCanvasInteraction.prefab";

    private static readonly string[] WorldNames =
    {
        "NASA SPACEWALK",
        "SWISS TRAIN",
        "THE BACKROOMS",
        "BBC SPACEWALK",
        "KRUSTY KRAB",
        "GRANNY VR",
        "ANITKABIR 360"
    };

    private static readonly string[] PortalDisplayNames =
    {
        "DESTINATION 01",
        "DESTINATION 02",
        "DESTINATION 03",
        "DESTINATION 04",
        "DESTINATION 05",
        "DESTINATION 06",
        "DESTINATION 07"
    };

    private static readonly string[] WorldDescriptions =
    {
        "A new world is waiting beyond this gateway. Replace this note with a short introduction to the destination.",
        "Discover a different place, its atmosphere and remarkable views. Add your own destination story here.",
        "Find your way through endless yellow corridors, quiet rooms and distant watchers. Reach the exit to return to the portal hub.",
        "A new perspective is just beyond the portal. Replace this placeholder with your own description.",
        "Explore somewhere extraordinary. Add a few lines about the location, its highlights and its story.",
        "Every destination has a story. Replace this note with the details you want visitors to discover.",
        "Your next 360-degree adventure begins here. Add the final destination name and description when ready."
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
    [Range(0.5f, 2f)] public float portalModelScale = 1f;
    public bool autoFitPortalHeight = true;
    [Range(2.2f, 4.2f)] public float targetPortalHeight = 3.2f;
    public bool buildProceduralGateWhenPrefabIsEmpty = true;

    [Header("Hub layout")]
    [Range(8f, 15f)] public float portalRingRadius = 11.4f;
    [Range(0.2f, 1f)] public float hubDecorationAmount = 1f;

    [Header("Immersive dome")]
    [Range(15f, 22f)] public float domeRadius = 18f;
    [Range(4f, 8f)] public float domeWallHeight = 5.5f;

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
            "Creates seven spaced portals with 3D titles, parchment description cards, unique animated colors, " +
            "an enclosed LED dome and ambient music. Assign your imported Ancient Portal Frame prefab.";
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

        EnsureGeneratedFolders();

        GameObject oldCanvas = FindRootObject(scene, MenuCanvasName);
        GameObject rayInteractionTemplate = null;
        if (oldCanvas != null)
        {
            // The actual Meta Interaction SDK wrapper is nested below the
            // menu Canvas; its child named "Surface" is not a direct Canvas child.
            Transform[] descendants = oldCanvas.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < descendants.Length; i++)
            {
                if (descendants[i] != null &&
                    descendants[i].name == "ISDK_RayCanvasInteraction")
                {
                    rayInteractionTemplate = descendants[i].gameObject;
                    break;
                }
            }
        }

        // Persist the complete Meta Interaction SDK wrapper before deleting
        // the head-locked menu Canvas. Later generator runs reuse this prefab.
        if (rayInteractionTemplate != null)
        {
            GameObject savedTemplate = PrefabUtility.SaveAsPrefabAsset(
                rayInteractionTemplate, MetaRayCanvasPrefabPath);

            if (savedTemplate != null)
            {
                rayInteractionTemplate = savedTemplate;
            }
        }

        if (rayInteractionTemplate == null)
        {
            rayInteractionTemplate = AssetDatabase.LoadAssetAtPath<GameObject>(
                MetaRayCanvasPrefabPath);
        }

        if (rayInteractionTemplate == null)
        {
            EditorUtility.DisplayDialog(
                "Meta ray interaction template missing",
                "The original MainMenu Canvas is no longer present and no saved " +
                "WorldTour_MetaRayCanvasInteraction prefab was found.\n\n" +
                "In GitHub Desktop, discard only the local modification to " +
                "UnityProject/Assets/Scenes/MainMenu.unity to restore the original " +
                "menu scene, pull the latest feature branch, reopen MainMenu, and " +
                "run this tool again. Do not delete your imported Portal prefab.",
                "OK");
            return;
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
        Material paperMaterial = GetOrCreateMaterial(
            "WorldPlaque_Paper.mat",
            new Color(0.84f, 0.77f, 0.62f, 1f),
            0f);
        Material paperEdgeMaterial = GetOrCreateMaterial(
            "WorldPlaque_Edge.mat",
            new Color(0.24f, 0.17f, 0.12f, 1f),
            0f);
        Texture2D domePattern = GetOrCreateDomePatternTexture();
        Material domeMaterial = GetOrCreateDomeMaterial(domePattern);
        Material domeProjectionMaterial = GetOrCreateMaterial(
            "Dome_Projection_Glow.mat",
            Color.white,
            2.2f);

        GameObject hubRoot = new GameObject(HubRootName);
        Undo.RegisterCreatedObjectUndo(hubRoot, "Create VR World Tour Portal Hub");

        // Add a generated ambient soundtrack. The runtime script synthesizes
        // its own calm 24-second loop, so no audio file needs to be downloaded.
        WorldTourAmbientMusic ambientMusic =
            Undo.AddComponent<WorldTourAmbientMusic>(hubRoot);
        AudioSource ambientSource = hubRoot.GetComponent<AudioSource>();
        if (ambientSource != null)
        {
            ambientSource.playOnAwake = false;
            ambientSource.loop = true;
            ambientSource.spatialBlend = 0f;
            ambientSource.volume = 0.24f;
        }

        BuildEnvironment(
            hubRoot.transform,
            stoneMaterial,
            trimMaterial,
            pathMaterial,
            domeMaterial,
            domeProjectionMaterial,
            domeRadius,
            domeWallHeight,
            portalRingRadius,
            hubDecorationAmount);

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
            SerializedProperty trackingOffset = locomotionObject.FindProperty("trackingSpaceHeightOffset");
            if (trackingOffset != null)
            {
                trackingOffset.floatValue = 0.22f;
            }
            locomotionObject.ApplyModifiedPropertiesWithoutUndo();

            // Serialize the body collider in edit mode as well as configuring
            // it at runtime. Keep its bottom aligned to the hub floor (Y = 0).
            CharacterController playerCollider = rigRoot.GetComponent<CharacterController>();
            if (playerCollider == null)
            {
                playerCollider = Undo.AddComponent<CharacterController>(rigRoot.gameObject);
            }

            playerCollider.height = 1.75f;
            playerCollider.radius = 0.28f;
            playerCollider.center = new Vector3(0f, 0.875f, 0f);
            playerCollider.skinWidth = 0.04f;
            playerCollider.stepOffset = 0.25f;
            playerCollider.slopeLimit = 45f;
            playerCollider.minMoveDistance = 0f;

            WorldTourHubTeleport teleport = rigRoot.GetComponent<WorldTourHubTeleport>();
            if (teleport == null)
            {
                teleport = Undo.AddComponent<WorldTourHubTeleport>(rigRoot.gameObject);
            }

            SerializedObject teleportObject = new SerializedObject(teleport);
            SerializedProperty teleportHead = teleportObject.FindProperty("headTransform");
            if (teleportHead != null)
            {
                teleportHead.objectReferenceValue = centerEyeCamera.transform;
            }
            SerializedProperty teleportCharacter = teleportObject.FindProperty("characterController");
            if (teleportCharacter != null)
            {
                teleportCharacter.objectReferenceValue = rigRoot.GetComponent<CharacterController>();
            }
            teleportObject.ApplyModifiedPropertiesWithoutUndo();
        }

        for (int i = 0; i < WorldNames.Length; i++)
        {
            BuildPortal(
                hubRoot.transform,
                i,
                centerEyeCamera,
                rayInteractionTemplate,
                stoneMaterial,
                trimMaterial,
                glowMaterial,
                paperMaterial,
                paperEdgeMaterial);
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
        EnsureFolder(GeneratedFolder, "Prefabs");
        EnsureFolder(GeneratedFolder, "Textures");
        EnsureFolder(GeneratedFolder, "Meshes");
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
        Material domeMaterial,
        Material projectionMaterial,
        float radius,
        float wallHeight,
        float gateRingRadius,
        float decorationAmount)
    {
        // Continuous dark floor, central dais and subtle luminous navigation rings.
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "Hub_Floor";
        floor.transform.SetParent(parent, false);
        floor.transform.localPosition = new Vector3(0f, -0.17f, 0f);
        floor.transform.localScale = new Vector3(radius * 2f, 0.17f, radius * 2f);
        floor.GetComponent<Renderer>().sharedMaterial = stone;

        // CreatePrimitive(Cylinder) adds a CapsuleCollider. Under this very
        // flat, wide transform (36 x 0.17 x 36 by default), that capsule is
        // not a reliable walkable floor. Replace it with the actual cylinder
        // mesh collider so the collision surface matches the visible platform.
        CapsuleCollider primitiveCapsule = floor.GetComponent<CapsuleCollider>();
        if (primitiveCapsule != null)
        {
            UnityEngine.Object.DestroyImmediate(primitiveCapsule);
        }

        MeshFilter floorMeshFilter = floor.GetComponent<MeshFilter>();
        if (floorMeshFilter == null || floorMeshFilter.sharedMesh == null)
        {
            throw new InvalidOperationException(
                "The generated Hub_Floor has no mesh to use for its floor collider.");
        }

        MeshCollider floorMeshCollider = floor.AddComponent<MeshCollider>();
        floorMeshCollider.sharedMesh = floorMeshFilter.sharedMesh;
        floorMeshCollider.convex = false;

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

        List<LineRenderer> allProjectionLines = new List<LineRenderer>();

        // Neon floor rings make the hub feel like a purpose-built immersive venue.
        float[] floorRadii = { 4.5f, 8.45f, 13.2f, radius - 0.8f };
        Color[] floorColors =
        {
            new Color(0.12f, 0.72f, 1f),
            new Color(0.25f, 0.35f, 1f),
            new Color(0.65f, 0.22f, 1f),
            new Color(0.06f, 0.55f, 0.72f)
        };

        for (int i = 0; i < floorRadii.Length; i++)
        {
            LineRenderer ring = BuildCircularLine(
                parent,
                "Floor_LED_Ring_" + (i + 1).ToString("00"),
                floorRadii[i],
                0.035f,
                projectionMaterial,
                floorColors[i]);
            allProjectionLines.Add(ring);
        }

        // Seven approach paths align with the portal arc and remain walkable.
        for (int i = 0; i < WorldNames.Length; i++)
        {
            float angle = PortalStartAngle + i * PortalStepAngle;
            Vector3 direction = new Vector3(
                Mathf.Sin(angle * Mathf.Deg2Rad), 0f,
                Mathf.Cos(angle * Mathf.Deg2Rad));
            Vector3 midpoint = direction * (gateRingRadius * 0.5f);

            GameObject walkway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walkway.name = "Walkway_" + (i + 1).ToString("00");
            walkway.transform.SetParent(parent, false);
            walkway.transform.localPosition = midpoint + new Vector3(0f, 0.035f, 0f);
            walkway.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            walkway.transform.localScale = new Vector3(1.35f, 0.07f, gateRingRadius + 1.0f);
            walkway.GetComponent<Renderer>().sharedMaterial = path;
            UnityEngine.Object.DestroyImmediate(walkway.GetComponent<Collider>());
        }

        // Enclosed cylindrical lower wall plus an inward-facing hemispherical roof.
        Mesh domeMesh = CreateInteriorDomeMeshAsset(radius, wallHeight);
        GameObject dome = new GameObject("Immersive_LED_Dome");
        dome.transform.SetParent(parent, false);
        MeshFilter domeFilter = dome.AddComponent<MeshFilter>();
        domeFilter.sharedMesh = domeMesh;
        MeshRenderer domeRenderer = dome.AddComponent<MeshRenderer>();
        domeRenderer.sharedMaterial = domeMaterial;
        domeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        domeRenderer.receiveShadows = false;

        // A continuous structural rim hides the wall/roof joint.
        GameObject domeRim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        domeRim.name = "Dome_Rim";
        domeRim.transform.SetParent(parent, false);
        domeRim.transform.localPosition = new Vector3(0f, wallHeight - 0.05f, 0f);
        domeRim.transform.localScale = new Vector3(radius * 2f + 0.25f, 0.12f, radius * 2f + 0.25f);
        domeRim.GetComponent<Renderer>().sharedMaterial = trim;
        UnityEngine.Object.DestroyImmediate(domeRim.GetComponent<Collider>());

        // Segment colliders keep joystick locomotion inside the enclosed lower room.
        const int wallColliderSegments = 32;
        float wallSegmentLength = (Mathf.PI * 2f * radius / wallColliderSegments) + 0.18f;
        for (int i = 0; i < wallColliderSegments; i++)
        {
            float angle = (i + 0.5f) * (360f / wallColliderSegments);
            float radians = angle * Mathf.Deg2Rad;
            Vector3 radial = new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));

            GameObject wallCollider = new GameObject(
                "Dome_Wall_Collider_" + (i + 1).ToString("00"));
            wallCollider.transform.SetParent(parent, false);
            wallCollider.transform.localPosition = radial * (radius - 0.22f) +
                                                   new Vector3(0f, wallHeight * 0.5f, 0f);
            wallCollider.transform.localRotation = Quaternion.LookRotation(-radial, Vector3.up);

            BoxCollider box = wallCollider.AddComponent<BoxCollider>();
            box.size = new Vector3(wallSegmentLength, wallHeight, 0.75f);
        }

        // Interior columns/pilasters sit close to the wall, not among the portals.
        int columnCount = Mathf.RoundToInt(16f * Mathf.Clamp01(decorationAmount));
        for (int i = 0; i < columnCount; i++)
        {
            float angle = i * (360f / Mathf.Max(1, columnCount));
            float radians = angle * Mathf.Deg2Rad;
            Vector3 position = new Vector3(
                Mathf.Sin(radians) * (radius - 1.15f), 0f,
                Mathf.Cos(radians) * (radius - 1.15f));
            Quaternion facing = Quaternion.LookRotation(-position.normalized, Vector3.up);

            GameObject column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            column.name = "Dome_Pilaster_" + (i + 1).ToString("00");
            column.transform.SetParent(parent, false);
            column.transform.localPosition = position + new Vector3(0f, wallHeight * 0.5f, 0f);
            column.transform.localRotation = facing;
            column.transform.localScale = new Vector3(0.44f, wallHeight * 0.5f, 0.44f);
            column.GetComponent<Renderer>().sharedMaterial = trim;
            UnityEngine.Object.DestroyImmediate(column.GetComponent<Collider>());

            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "Dome_Pilaster_Cap_" + (i + 1).ToString("00");
            cap.transform.SetParent(parent, false);
            cap.transform.localPosition = position + new Vector3(0f, wallHeight - 0.2f, 0f);
            cap.transform.localRotation = facing;
            cap.transform.localScale = new Vector3(0.85f, 0.22f, 0.85f);
            cap.GetComponent<Renderer>().sharedMaterial = stone;
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        // Two independently moving projection layers create visible motion overhead.
        Transform projectionLayerA = new GameObject("Dome_Projection_Latitude_Layer").transform;
        projectionLayerA.SetParent(parent, false);
        Transform projectionLayerB = new GameObject("Dome_Projection_Meridian_Layer").transform;
        projectionLayerB.SetParent(parent, false);

        BuildDomeLatitudeLines(
            projectionLayerA, projectionMaterial, radius, wallHeight, allProjectionLines);
        BuildDomeWallLines(
            projectionLayerA, projectionMaterial, radius, wallHeight, allProjectionLines);
        BuildDomeMeridianLines(
            projectionLayerB, projectionMaterial, radius, wallHeight, allProjectionLines);

        WorldTourDomeAnimation animation = parent.gameObject.AddComponent<WorldTourDomeAnimation>();
        animation.domeRenderer = domeRenderer;
        animation.projectionLayerA = projectionLayerA;
        animation.projectionLayerB = projectionLayerB;
        animation.projectionLines = allProjectionLines.ToArray();

        // A restrained crown light anchors the apex of the ceiling.
        GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crown.name = "Dome_Crown_Light";
        crown.transform.SetParent(parent, false);
        crown.transform.localPosition = new Vector3(0f, wallHeight + radius - 0.45f, 0f);
        crown.transform.localScale = Vector3.one * 0.8f;
        crown.GetComponent<Renderer>().sharedMaterial = projectionMaterial;
        UnityEngine.Object.DestroyImmediate(crown.GetComponent<Collider>());

        // Preserve the scene's existing directional light; add one only if absent.
        if (UnityEngine.Object.FindFirstObjectByType<Light>() == null)
        {
            GameObject lightObject = new GameObject("Hub_Directional_Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.8f;
            light.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        }
    }

    private static Mesh CreateInteriorDomeMeshAsset(float radius, float wallHeight)
    {
        string path = GeneratedFolder + "/Meshes/VRWorldTour_InteriorDome.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            AssetDatabase.DeleteAsset(path);
        }

        const int segments = 96;
        const int wallRows = 5;
        const int domeRows = 32;

        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> triangles = new List<int>();

        // Lower cylindrical room: vertices run from floor to the spring line.
        for (int row = 0; row <= wallRows; row++)
        {
            float y = wallHeight * row / wallRows;
            for (int segment = 0; segment < segments; segment++)
            {
                float u = (float)segment / segments;
                float phi = u * Mathf.PI * 2f;
                float x = Mathf.Cos(phi) * radius;
                float z = Mathf.Sin(phi) * radius;

                vertices.Add(new Vector3(x, y, z));
                normals.Add(new Vector3(-Mathf.Cos(phi), 0f, -Mathf.Sin(phi)));
                uv.Add(new Vector2(u, 0.28f * row / wallRows));
            }
        }

        // Domed cap: the surface curves inward over the player's head.
        for (int row = 1; row <= domeRows; row++)
        {
            float progress = (float)row / domeRows;
            float theta = (1f - progress) * Mathf.PI * 0.5f;

            for (int segment = 0; segment < segments; segment++)
            {
                float u = (float)segment / segments;
                float phi = u * Mathf.PI * 2f;
                float horizontal = Mathf.Sin(theta) * radius;
                float vertical = wallHeight + Mathf.Cos(theta) * radius;
                Vector3 radial = new Vector3(
                    Mathf.Cos(phi) * Mathf.Sin(theta),
                    Mathf.Cos(theta),
                    Mathf.Sin(phi) * Mathf.Sin(theta));

                vertices.Add(new Vector3(
                    Mathf.Cos(phi) * horizontal,
                    vertical,
                    Mathf.Sin(phi) * horizontal));
                normals.Add(-radial.normalized);
                uv.Add(new Vector2(u, 0.28f + 0.72f * progress));
            }
        }

        int ringCount = wallRows + domeRows + 1;
        for (int row = 0; row < ringCount - 1; row++)
        {
            int current = row * segments;
            int next = (row + 1) * segments;

            for (int segment = 0; segment < segments; segment++)
            {
                int nextSegment = (segment + 1) % segments;
                int a = current + segment;
                int b = current + nextSegment;
                int c = next + segment;
                int d = next + nextSegment;

                // Winding faces inward so the material is visible from inside.
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
                triangles.Add(b);
                triangles.Add(d);
                triangles.Add(c);
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "VRWorldTour_InteriorDome";
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static Texture2D GetOrCreateDomePatternTexture()
    {
        const string assetPath = GeneratedFolder + "/Textures/Dome_LED_Waves.png";
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (existing != null)
        {
            return existing;
        }

        const int width = 1024;
        const int height = 512;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, true, true);
        texture.name = "Dome_LED_Waves";
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[width * height];

        Color deepBlue = new Color(0.004f, 0.009f, 0.035f, 1f);
        Color cyan = new Color(0.015f, 0.42f, 0.78f, 1f);
        Color violet = new Color(0.32f, 0.035f, 0.62f, 1f);
        Color magenta = new Color(0.68f, 0.035f, 0.36f, 1f);
        float twoPi = Mathf.PI * 2f;

        for (int y = 0; y < height; y++)
        {
            float v = (float)y / height;
            for (int x = 0; x < width; x++)
            {
                float u = (float)x / width;
                float curve = Mathf.Sin(u * twoPi * 3f) * 0.085f +
                              Mathf.Sin(u * twoPi * 7f + 0.8f) * 0.035f;

                float waveA = Mathf.Sin((v * 8.5f + curve) * twoPi);
                float waveB = Mathf.Sin((v * 5.1f - u * 1.7f +
                                         Mathf.Sin(u * twoPi * 2f) * 0.055f) * twoPi);
                float waveC = Mathf.Sin((v * 13f + u * 2.8f +
                                         Mathf.Sin(u * twoPi * 5f) * 0.025f) * twoPi);

                float bandA = Mathf.Pow(Mathf.Clamp01(waveA * 0.5f + 0.5f), 15f);
                float bandB = Mathf.Pow(Mathf.Clamp01(waveB * 0.5f + 0.5f), 19f);
                float bandC = Mathf.Pow(Mathf.Clamp01(waveC * 0.5f + 0.5f), 23f);

                float shimmer = 0.82f + 0.18f * Mathf.Sin(
                    u * twoPi * 11f + v * 24f);
                Color color = Color.Lerp(
                    deepBlue,
                    new Color(0.018f, 0.012f, 0.075f, 1f),
                    v * 0.8f);

                color += cyan * (bandA * 0.9f * shimmer);
                color += violet * (bandB * 0.8f);
                color += magenta * (bandC * 0.65f);

                float starField = Mathf.Sin(u * twoPi * 47f + Mathf.Sin(v * 31f) * 2f) *
                                  Mathf.Sin(v * twoPi * 37f + Mathf.Sin(u * 19f) * 2f);
                float stars = Mathf.Pow(Mathf.Clamp01(starField), 28f) * 0.35f;
                color += new Color(0.22f, 0.50f, 1f, 1f) * stars;

                pixels[y * width + x] = new Color(
                    Mathf.Clamp01(color.r),
                    Mathf.Clamp01(color.g),
                    Mathf.Clamp01(color.b),
                    1f);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(true, false);

        string absolutePath = System.IO.Path.GetFullPath(assetPath);
        System.IO.File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    private static Material GetOrCreateDomeMaterial(Texture2D texture)
    {
        const string path = MaterialsFolder + "/Dome_LED_Surface.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            Shader shader = Shader.Find("Unlit/Texture");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                throw new InvalidOperationException("No compatible shader was found for the dome surface.");
            }

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        if (material.HasProperty("_MainTex"))
        {
            material.SetTexture("_MainTex", texture);
        }
        if (material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", texture);
        }
        material.mainTexture = texture;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void BuildDomeLatitudeLines(
        Transform parent,
        Material material,
        float radius,
        float wallHeight,
        List<LineRenderer> output)
    {
        const int points = 160;
        float[] angles = { 0.18f, 0.34f, 0.52f, 0.72f, 0.93f, 1.15f, 1.36f };

        for (int i = 0; i < angles.Length; i++)
        {
            float theta = angles[i];
            float ringRadius = Mathf.Sin(theta) * (radius - 0.10f);
            float y = wallHeight + Mathf.Cos(theta) * (radius - 0.10f);
            Vector3[] positions = new Vector3[points];

            for (int point = 0; point < points; point++)
            {
                float phi = (float)point / (points - 1) * Mathf.PI * 2f;
                positions[point] = new Vector3(
                    Mathf.Cos(phi) * ringRadius,
                    y,
                    Mathf.Sin(phi) * ringRadius);
            }

            output.Add(BuildDomeLine(
                parent,
                "Dome_Latitude_" + (i + 1).ToString("00"),
                material,
                positions,
                (i % 2 == 0) ? new Color(0.08f, 0.65f, 1f, 0.92f) :
                               new Color(0.55f, 0.22f, 1f, 0.88f),
                (i % 2 == 0) ? new Color(0.75f, 0.16f, 1f, 0.85f) :
                               new Color(0.05f, 0.75f, 0.95f, 0.88f),
                0.026f));
        }
    }

    private static void BuildDomeWallLines(
        Transform parent,
        Material material,
        float radius,
        float wallHeight,
        List<LineRenderer> output)
    {
        float[] heights = { 0.65f, 1.8f, 3.25f, 4.7f, wallHeight - 0.18f };

        for (int i = 0; i < heights.Length; i++)
        {
            output.Add(BuildCircularLine(
                parent,
                "Dome_Wall_LED_Ring_" + (i + 1).ToString("00"),
                radius - 0.11f,
                heights[i],
                0.027f,
                material,
                (i % 2 == 0) ? new Color(0.12f, 0.52f, 1f) :
                               new Color(0.62f, 0.18f, 1f)));
        }
    }

    private static void BuildDomeMeridianLines(
        Transform parent,
        Material material,
        float radius,
        float wallHeight,
        List<LineRenderer> output)
    {
        const int meridians = 24;
        const int samples = 72;

        for (int i = 0; i < meridians; i++)
        {
            float phi = (float)i / meridians * Mathf.PI * 2f;
            Vector3[] positions = new Vector3[samples];

            for (int sample = 0; sample < samples; sample++)
            {
                float theta = 0.035f +
                    (Mathf.PI * 0.5f - 0.07f) * sample / (samples - 1);
                float ringRadius = Mathf.Sin(theta) * (radius - 0.10f);
                float y = wallHeight + Mathf.Cos(theta) * (radius - 0.10f);

                positions[sample] = new Vector3(
                    Mathf.Cos(phi) * ringRadius,
                    y,
                    Mathf.Sin(phi) * ringRadius);
            }

            Color color = (i % 3 == 0)
                ? new Color(0.05f, 0.68f, 1f, 0.78f)
                : new Color(0.36f, 0.20f, 0.92f, 0.60f);

            output.Add(BuildDomeLine(
                parent,
                "Dome_Meridian_" + (i + 1).ToString("00"),
                material,
                positions,
                color,
                Color.Lerp(color, new Color(1f, 0.18f, 0.72f, color.a), 0.55f),
                0.018f));
        }
    }

    private static LineRenderer BuildCircularLine(
        Transform parent,
        string objectName,
        float radius,
        float width,
        Material material,
        Color color)
    {
        return BuildCircularLine(parent, objectName, radius, 0.04f, width, material, color);
    }

    private static LineRenderer BuildCircularLine(
        Transform parent,
        string objectName,
        float radius,
        float height,
        float width,
        Material material,
        Color color)
    {
        const int points = 160;
        Vector3[] positions = new Vector3[points];

        for (int i = 0; i < points; i++)
        {
            float angle = (float)i / (points - 1) * Mathf.PI * 2f;
            positions[i] = new Vector3(
                Mathf.Cos(angle) * radius,
                height,
                Mathf.Sin(angle) * radius);
        }

        return BuildDomeLine(
            parent, objectName, material, positions, color,
            Color.Lerp(color, Color.white, 0.22f), width);
    }

    private static LineRenderer BuildDomeLine(
        Transform parent,
        string objectName,
        Material material,
        Vector3[] positions,
        Color startColor,
        Color endColor,
        float width)
    {
        GameObject lineObject = new GameObject(objectName);
        lineObject.transform.SetParent(parent, false);

        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = false;
        line.positionCount = positions.Length;
        line.SetPositions(positions);
        line.sharedMaterial = material;
        line.startWidth = width;
        line.endWidth = width;
        line.startColor = startColor;
        line.endColor = endColor;
        line.numCapVertices = 3;
        line.numCornerVertices = 3;
        line.textureMode = LineTextureMode.Stretch;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    // Seven destination stations span a wider 168-degree arc with extra breathing room.
    private const float PortalStartAngle = -84f;
    private const float PortalStepAngle = 28f;

    private void BuildPortal(
        Transform hub,
        int index,
        Camera centerEyeCamera,
        GameObject rayInteractionTemplate,
        Material stone,
        Material trim,
        Material glowMaterial,
        Material paperMaterial,
        Material paperEdgeMaterial)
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

        float modelWidth = 2.4f;
        float modelHeight = targetPortalHeight;
        float modelDepth = 0.7f;

        if (portalPrefab != null)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(portalPrefab) as GameObject;
            if (instance != null)
            {
                Undo.RegisterCreatedObjectUndo(instance, "Place Portal Model");

                // Keep the GLB prefab's authored orientation and scale, then fit
                // the visible renderers to a consistent real-world gate height.
                Quaternion authoredRotation = instance.transform.localRotation;
                Vector3 authoredScale = instance.transform.localScale;

                instance.transform.SetParent(portalRoot.transform, false);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = authoredRotation;
                instance.transform.localScale = authoredScale;

                Bounds bounds;
                if (TryGetCombinedRendererBounds(instance, out bounds))
                {
                    float fitMultiplier = portalModelScale;
                    if (autoFitPortalHeight && bounds.size.y > 0.01f)
                    {
                        fitMultiplier *= targetPortalHeight / bounds.size.y;
                    }

                    instance.transform.localScale = authoredScale * fitMultiplier;

                    // Recalculate after fitting. Center the visible mesh over the
                    // portal anchor and lift its lowest visible point onto y = 0.
                    if (TryGetCombinedRendererBounds(instance, out bounds))
                    {
                        Vector3 correction = portalRoot.transform.position - bounds.center;
                        correction.y = portalRoot.transform.position.y - bounds.min.y;
                        instance.transform.position += correction;

                        modelWidth = Mathf.Max(1.2f, bounds.size.x);
                        modelHeight = Mathf.Max(2.2f, bounds.size.y);
                        modelDepth = Mathf.Max(0.25f, bounds.size.z);
                    }
                }
                else
                {
                    Debug.LogWarning(
                        "No Renderer was found under the portal prefab. Check the imported GLB hierarchy.",
                        instance);
                }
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
        BuildPortalEnergy(
            portalRoot.transform,
            glowMaterial,
            WorldColors[index],
            modelWidth,
            modelHeight,
            modelDepth,
            out rings,
            out lines);
        visual.animatedRings = rings;
        visual.glowLines = lines;

        BuildPortalTitle(portalRoot.transform, index, modelHeight, modelDepth, WorldColors[index]);

        BuildPortalPlaque(
            portalRoot.transform,
            index,
            centerEyeCamera,
            rayInteractionTemplate,
            visual,
            WorldColors[index],
            modelWidth,
            modelHeight,
            modelDepth,
            paperMaterial,
            paperEdgeMaterial);
    }

    private static bool TryGetCombinedRendererBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        bounds = new Bounds(root.transform.position, Vector3.zero);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.enabled)
            {
                continue;
            }

            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return found;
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

    private static GameObject CreateBlock(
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
        return block;
    }

    private static void BuildPortalEnergy(
        Transform portal,
        Material lineMaterial,
        Color color,
        float modelWidth,
        float modelHeight,
        float modelDepth,
        out Transform[] animatedRings,
        out LineRenderer[] lines)
    {
        GameObject swirl = new GameObject("Colored_Energy_Halo");
        swirl.transform.SetParent(portal, false);
        swirl.transform.localPosition = new Vector3(
            0f,
            modelHeight * 0.50f,
            modelDepth * 0.5f + 0.06f);

        List<Transform> ringTransforms = new List<Transform>();
        List<LineRenderer> lineRenderers = new List<LineRenderer>();

        float[] widthFactors = { 0.43f, 0.36f, 0.29f };
        float[] heightFactors = { 0.43f, 0.36f, 0.29f };
        float[] tilts = { 0f, 24f, -31f };

        for (int ringIndex = 0; ringIndex < widthFactors.Length; ringIndex++)
        {
            GameObject ringObject = new GameObject("Energy_Ring_" + (ringIndex + 1));
            ringObject.transform.SetParent(swirl.transform, false);
            ringObject.transform.localRotation = Quaternion.Euler(0f, 0f, tilts[ringIndex]);

            LineRenderer line = ringObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 97;
            line.numCornerVertices = 5;
            line.numCapVertices = 5;
            line.sharedMaterial = lineMaterial;
            line.startWidth = 0.045f - ringIndex * 0.008f;
            line.endWidth = line.startWidth;
            Color ringColor = Color.Lerp(color, Color.white, ringIndex * 0.15f);
            line.startColor = ringColor;
            line.endColor = ringColor;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            float radiusX = Mathf.Max(0.35f, modelWidth * widthFactors[ringIndex]);
            float radiusY = Mathf.Max(0.65f, modelHeight * heightFactors[ringIndex]);

            for (int point = 0; point < line.positionCount; point++)
            {
                float t = point / 96f * Mathf.PI * 2f;
                line.SetPosition(point, new Vector3(
                    Mathf.Cos(t) * radiusX,
                    Mathf.Sin(t) * radiusY,
                    0f));
            }

            ringTransforms.Add(ringObject.transform);
            lineRenderers.Add(line);
        }

        animatedRings = ringTransforms.ToArray();
        lines = lineRenderers.ToArray();
    }

    private static void BuildPortalTitle(
        Transform portalRoot,
        int index,
        float modelHeight,
        float modelDepth,
        Color accent)
    {
        GameObject titleObject = new GameObject("ThreeD_Gate_Name");
        titleObject.transform.SetParent(portalRoot, false);
        titleObject.transform.localPosition = new Vector3(
            0f,
            modelHeight + 0.18f,
            modelDepth * 0.5f + 0.16f);
        // TextMesh's front face points back toward the inward-facing player.
        titleObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        TextMesh title = titleObject.AddComponent<TextMesh>();
        title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        title.text = PortalDisplayNames[index];
        title.anchor = TextAnchor.MiddleCenter;
        title.alignment = TextAlignment.Center;
        title.fontSize = 76;
        title.characterSize = 0.045f;
        title.fontStyle = FontStyle.Bold;
        title.color = accent;
        title.richText = false;
        title.lineSpacing = 1f;

        MeshRenderer titleRenderer = titleObject.GetComponent<MeshRenderer>();
        if (titleRenderer != null)
        {
            titleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            titleRenderer.receiveShadows = false;
            titleRenderer.sortingOrder = 10;
        }

        GameObject underline = GameObject.CreatePrimitive(PrimitiveType.Cube);
        underline.name = "Title_Accent_Underline";
        underline.transform.SetParent(titleObject.transform, false);
        underline.transform.localPosition = new Vector3(0f, -0.11f, 0f);
        underline.transform.localScale = new Vector3(0.62f, 0.012f, 0.012f);
        Renderer underlineRenderer = underline.GetComponent<Renderer>();
        if (underlineRenderer != null)
        {
            underlineRenderer.sharedMaterial = GetTitleAccentMaterial(accent);
        }
        UnityEngine.Object.DestroyImmediate(underline.GetComponent<Collider>());
    }

    private static Material GetTitleAccentMaterial(Color color)
    {
        string colorKey = ColorUtility.ToHtmlStringRGB(color);
        return GetOrCreateMaterial(
            "Portal_Title_Accent_" + colorKey + ".mat",
            color,
            1.4f);
    }

    private static void BuildPortalPlaque(
        Transform portalRoot,
        int index,
        Camera viewCamera,
        GameObject rayInteractionTemplate,
        WorldTourPortalVisual visual,
        Color accent,
        float modelWidth,
        float modelHeight,
        float modelDepth,
        Material paperMaterial,
        Material paperEdgeMaterial)
    {
        float paperWidth = 1.52f;
        float paperHeight = 1.72f;
        float paperX = Mathf.Max(1.45f, modelWidth * 0.58f + 0.55f);
        float paperY = Mathf.Clamp(modelHeight * 0.52f, 1.25f, 1.85f);
        float paperZ = modelDepth * 0.5f + 0.12f;

        // The card is dormant until the controller ray enters its invisible
        // interaction surface. Its renderers are enabled only during hover.
        GameObject infoCardRoot = new GameObject("Information_Card_Group");
        infoCardRoot.transform.SetParent(portalRoot, false);
        infoCardRoot.transform.localPosition = Vector3.zero;
        infoCardRoot.transform.localRotation = Quaternion.identity;
        infoCardRoot.transform.localScale = Vector3.one * 0.94f;

        GameObject paperShadow = CreateBlock(
            infoCardRoot.transform,
            "Description_Paper_Shadow",
            new Vector3(paperX, paperY, paperZ - 0.07f),
            new Vector3(paperWidth + 0.10f, paperHeight + 0.10f, 0.10f),
            paperEdgeMaterial);

        GameObject paper = CreateBlock(
            infoCardRoot.transform,
            "Description_Paper",
            new Vector3(paperX, paperY, paperZ),
            new Vector3(paperWidth, paperHeight, 0.055f),
            paperMaterial);

        GameObject canvasObject = new GameObject(
            "WorldPlaque_" + (index + 1).ToString("00"),
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(CanvasGroup));

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.SetParent(infoCardRoot.transform, false);
        canvasRect.localPosition = new Vector3(paperX, paperY, paperZ + 0.04f);
        canvasRect.localRotation = Quaternion.Euler(0f, 0f, -1.1f);
        canvasRect.localScale = Vector3.one * 0.0021f;
        canvasRect.sizeDelta = new Vector2(700f, 800f);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = viewCamera;
        canvas.sortingOrder = 50;

        CanvasGroup cardGroup = canvasObject.GetComponent<CanvasGroup>();
        cardGroup.alpha = 0f;
        cardGroup.interactable = true;
        cardGroup.blocksRaycasts = true;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.dynamicPixelsPerUnit = 24f;

        GameObject buttonObject = new GameObject(
            "Read_And_Enter_Button",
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
        // Nearly invisible but still raycastable while the paper is hidden.
        background.color = new Color(0.88f, 0.81f, 0.67f, 0.001f);
        background.raycastTarget = true;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        WorldTourPortalButton portalButton = buttonObject.AddComponent<WorldTourPortalButton>();
        portalButton.experienceIndex = index;
        portalButton.portalVisual = visual;
        portalButton.informationCanvasGroup = cardGroup;
        portalButton.informationCardRoot = infoCardRoot.transform;
        portalButton.informationPanelRenderers = new Renderer[]
        {
            paperShadow.GetComponent<Renderer>(),
            paper.GetComponent<Renderer>()
        };
        portalButton.informationFadeDuration = 0.24f;

        // Paper heading and editable placeholder copy.
        CreateLabel(buttonRect, "PaperNumber", "FIELD NOTES  /  " + (index + 1).ToString("00"),
            new Vector2(0f, 330f), new Vector2(630f, 48f), 23,
            new Color(0.38f, 0.27f, 0.17f), FontStyle.Bold);

        CreateLabel(buttonRect, "PaperTitle", "ABOUT THIS WORLD",
            new Vector2(0f, 255f), new Vector2(630f, 62f), 32,
            new Color(0.18f, 0.13f, 0.09f), FontStyle.Bold);

        CreateLabel(buttonRect, "PaperDivider", "━━━━━━━━━━━━━━━━━━━━",
            new Vector2(0f, 205f), new Vector2(620f, 32f), 20,
            accent, FontStyle.Bold);

        CreateLabel(buttonRect, "WorldDescription", WorldDescriptions[index],
            new Vector2(0f, 42f), new Vector2(590f, 270f), 25,
            new Color(0.20f, 0.16f, 0.12f), FontStyle.Normal);

        CreateLabel(buttonRect, "PaperFooter", "PRESS TRIGGER TO ENTER",
            new Vector2(0f, -322f), new Vector2(630f, 48f), 21,
            new Color(0.33f, 0.24f, 0.16f), FontStyle.Bold);

        // A persistent small cue tells the visitor where to aim for the notes.
        GameObject hintObject = new GameObject("Info_Hover_Hint");
        hintObject.transform.SetParent(portalRoot, false);
        hintObject.transform.localPosition = new Vector3(
            paperX,
            paperY,
            paperZ + 0.11f);
        hintObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        TextMesh hint = hintObject.AddComponent<TextMesh>();
        hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hint.text = "AIM HERE  •  INFO";
        hint.anchor = TextAnchor.MiddleCenter;
        hint.alignment = TextAlignment.Center;
        hint.fontSize = 52;
        hint.characterSize = 0.035f;
        hint.fontStyle = FontStyle.Bold;
        hint.color = Color.Lerp(accent, Color.white, 0.24f);
        hint.richText = false;

        MeshRenderer hintRenderer = hintObject.GetComponent<MeshRenderer>();
        if (hintRenderer != null)
        {
            hintRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hintRenderer.receiveShadows = false;
        }

        portalButton.informationHintRenderer = hintRenderer;

        if (rayInteractionTemplate != null)
        {
            // Clone the full Meta wrapper. Its invisible canvas plane remains
            // active and raycastable while the visual card fades in and out.
            GameObject interactionRoot = UnityEngine.Object.Instantiate(
                rayInteractionTemplate, canvasRect, false);
            interactionRoot.name = "ISDK_RayCanvasInteraction";

            RectTransform interactionRect = interactionRoot.GetComponent<RectTransform>();
            if (interactionRect != null)
            {
                interactionRect.anchorMin = Vector2.zero;
                interactionRect.anchorMax = Vector2.one;
                interactionRect.offsetMin = Vector2.zero;
                interactionRect.offsetMax = Vector2.zero;
                interactionRect.anchoredPosition = Vector2.zero;
                interactionRect.localPosition = Vector3.zero;
                interactionRect.localRotation = Quaternion.identity;
                interactionRect.localScale = Vector3.one;
            }

            RewireMetaCanvasReference(interactionRoot, canvas);

            Transform surfaceTransform = FindDescendant(interactionRoot.transform, "Surface");
            if (surfaceTransform != null)
            {
                ResizeMetaSurface(surfaceTransform.gameObject, canvasRect.sizeDelta);
            }
            else
            {
                Debug.LogError(
                    "The cloned Meta Interaction SDK wrapper has no child named Surface.",
                    interactionRoot);
            }
        }
        else
        {
            Debug.LogError(
                "The Meta ray interaction template is missing. Restore MainMenu and rerun the portal hub generator.",
                canvasObject);
        }
    }

    private static Transform FindDescendant(Transform parent, string objectName)
    {
        if (parent == null)
        {
            return null;
        }

        Transform[] descendants = parent.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            if (descendants[i] != null && descendants[i].name == objectName)
            {
                return descendants[i];
            }
        }

        return null;
    }

    private static void RewireMetaCanvasReference(GameObject interactionRoot, Canvas targetCanvas)
    {
        MonoBehaviour[] components = interactionRoot.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < components.Length; i++)
        {
            MonoBehaviour component = components[i];
            if (component == null)
            {
                continue;
            }

            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty canvasProperty = serialized.FindProperty("_canvas");

            // PointableCanvas stores a direct reference to the source Canvas.
            // The cloned wrapper must target the newly generated plaque Canvas.
            if (canvasProperty != null &&
                canvasProperty.propertyType == SerializedPropertyType.ObjectReference)
            {
                canvasProperty.objectReferenceValue = targetCanvas;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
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
