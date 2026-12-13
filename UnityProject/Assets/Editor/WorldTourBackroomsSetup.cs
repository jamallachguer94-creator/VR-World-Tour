using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Replaces the video-only Experience03 content with a seated Backrooms maze.
/// The existing OVRCameraRig, hand/controller visuals, router and Meta UI are preserved.
/// </summary>
public static class WorldTourBackroomsSetup
{
    private const string ScenePath = "Assets/Scenes/Experience03.unity";
    private const string MaterialsFolder = "Assets/VRWorldTour/Generated/Backrooms/Materials";
    private const string EntityAssetsFolder = "Assets/VRWorldTour/Art/BackroomsEntities";
    private const int Size = 7;
    private const float Cell = 5f;
    private const float Height = 3.2f;
    private const float Thickness = 0.18f;
    private const int StartX = 3;
    private const int ExitX = 3;

    [MenuItem("VR World Tour/Replace Experience03 With Backrooms")]
    public static void ReplaceExperience03WithBackrooms()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene scene;
        try
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        catch (Exception ex)
        {
            EditorUtility.DisplayDialog("Backrooms setup failed", ex.Message, "OK");
            return;
        }

        Transform rig = FindTransform(scene, "OVRCameraRig");
        Camera head = FindHead(scene);
        ExperienceSceneRouter router = FindAll<ExperienceSceneRouter>(scene).FirstOrDefault();
        if (rig == null || head == null || router == null)
        {
            EditorUtility.DisplayDialog(
                "Backrooms setup stopped",
                "OVRCameraRig, CenterEyeAnchor or ExperienceSceneRouter is missing. " +
                "Nothing was deleted. Open the latest project scene setup first.",
                "OK");
            return;
        }

        try
        {
            ClearOldContent(scene, rig, router);
            RemoveOldReturnHud(head);
            ConfigureRig(rig, head);
            int loadedEntityModels = BuildWorld(scene, rig, head);

            RenderSettings.skybox = null;
            RenderSettings.ambientLight = new Color(0.28f, 0.26f, 0.19f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.30f, 0.27f, 0.19f, 1f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 42f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Experience03 — THE BACKROOMS",
                "The old video content was replaced.\n\n" +
                "• 7 × 7 procedural maze with interconnected rooms\n" +
                "• Seated first-person controller movement and snap turning\n" +
                "• Existing Meta XR rig and controller/hand visuals preserved\n" +
                "• Passive watchers observe the player; Sketchfab models loaded: " + loadedEntityModels + " / 3\n" +
                "• Walk through EXIT to return; A/B or E also works nearby\n" +
                "• Original procedural fluorescent hum\n" +
                "• Exit prompt: press A on the right controller to return to the hub\n\n" +
                "Editor preview: WASD, hold right mouse button to look, E near the exit.\n" +
                "A physical Meta Quest 3 build is still required for final device validation.",
                "OK");
            Debug.Log("Experience03 was replaced with THE BACKROOMS.");
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorUtility.DisplayDialog(
                "Backrooms setup error",
                "The editor setup did not finish. Inspect the Console before continuing.\n\n" + ex.Message,
                "OK");
        }
    }

    private static void ClearOldContent(Scene scene, Transform rig, ExperienceSceneRouter router)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root == null || root.transform == rig || root.transform.IsChildOf(rig) ||
                IsInfrastructureRoot(root, router))
                continue;

            Undo.DestroyObjectImmediate(root);
        }

        foreach (Video360ExperienceController controller in FindAll<Video360ExperienceController>(scene))
            if (controller != null) Undo.DestroyObjectImmediate(controller.gameObject);

        foreach (VideoPlayer player in FindAll<VideoPlayer>(scene))
            if (player != null) Undo.DestroyObjectImmediate(player.gameObject);
    }

    private static bool IsInfrastructureRoot(GameObject root, ExperienceSceneRouter router)
    {
        if (root.GetComponentInChildren<ExperienceSceneRouter>(true) == router) return true;
        if (root.GetComponentInChildren<EventSystem>(true) != null) return true;

        MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
        return behaviours.Any(c => c != null &&
            (c.GetType().Name == "PointableCanvasModule" ||
             c.GetType().Name.IndexOf("InteractionManager", StringComparison.OrdinalIgnoreCase) >= 0));
    }

    private static void RemoveOldReturnHud(Camera head)
    {
        ExperienceSceneReturnUI ui = head.GetComponent<ExperienceSceneReturnUI>();
        if (ui != null) Undo.DestroyObjectImmediate(ui);
        Transform canvas = head.transform.Find("Experience_ReturnCanvas");
        if (canvas != null) Undo.DestroyObjectImmediate(canvas.gameObject);
    }

    private static void ConfigureRig(Transform rig, Camera head)
    {
        UnityEngine.CharacterController character = rig.GetComponent<UnityEngine.CharacterController>();
        if (character == null) Undo.AddComponent<UnityEngine.CharacterController>(rig.gameObject);

        WorldTourHubTeleport teleport = rig.GetComponent<WorldTourHubTeleport>();
        if (teleport != null) Undo.DestroyObjectImmediate(teleport);

        WorldTourHubLocomotion locomotion = rig.GetComponent<WorldTourHubLocomotion>();
        if (locomotion == null)
            locomotion = Undo.AddComponent<WorldTourHubLocomotion>(rig.gameObject);
        locomotion.ConfigureForBackrooms(head.transform);
        EditorUtility.SetDirty(locomotion);

        if (rig.GetComponent<BackroomsAmbientHum>() == null)
            Undo.AddComponent<BackroomsAmbientHum>(rig.gameObject);

        rig.SetPositionAndRotation(CellCenter(StartX, 0), Quaternion.identity);
        head.tag = "MainCamera";
        head.clearFlags = CameraClearFlags.SolidColor;
        head.backgroundColor = new Color(0.13f, 0.12f, 0.09f, 1f);

        AudioListener[] listeners = FindAll<AudioListener>(head.gameObject.scene);
        if (listeners.Length == 0) Undo.AddComponent<AudioListener>(head.gameObject);
        else if (listeners.Length > 1)
            Debug.LogWarning("Experience03 has multiple active AudioListeners; keep one on CenterEyeAnchor.");
    }

    private static int BuildWorld(Scene scene, Transform rig, Camera head)
    {
        EnsureFolder("Assets/VRWorldTour/Generated");
        EnsureFolder("Assets/VRWorldTour/Generated/Backrooms");
        EnsureFolder(MaterialsFolder);
        EnsureFolder(EntityAssetsFolder);

        Material wall = MaterialAsset("Backrooms_Wall_Yellow", new Color(0.72f, 0.66f, 0.42f, 1f), false);
        Material trim = MaterialAsset("Backrooms_Wall_Trim", new Color(0.39f, 0.34f, 0.21f, 1f), false);
        Material carpet = MaterialAsset("Backrooms_Carpet", new Color(0.29f, 0.25f, 0.15f, 1f), false);
        Material ceiling = MaterialAsset("Backrooms_Ceiling", new Color(0.60f, 0.57f, 0.43f, 1f), false);
        Material lamp = MaterialAsset("Backrooms_Fluorescent", new Color(0.94f, 0.91f, 0.70f, 1f), true);
        Material dark = MaterialAsset("Backrooms_Entity", new Color(0.035f, 0.034f, 0.032f, 1f), false);
        Material eyes = MaterialAsset("Backrooms_Entity_Eyes", new Color(0.55f, 0.43f, 0.22f, 1f), true);
        Material wood = MaterialAsset("Backrooms_Old_Wood", new Color(0.28f, 0.20f, 0.12f, 1f), false);
        Material door = MaterialAsset("Backrooms_Exit_Door", new Color(0.25f, 0.29f, 0.20f, 1f), false);
        Material prompt = MaterialAsset("Backrooms_Prompt", new Color(0.025f, 0.035f, 0.025f, 0.98f), true);

        GameObject level = new GameObject("Backrooms_Level_0");
        SceneManager.MoveGameObjectToScene(level, scene);

        float extent = Size * Cell + 0.8f;
        Cube(level.transform, "Hub_Floor", new Vector3(0f, -0.13f, 0f),
            new Vector3(extent, 0.26f, extent), carpet, true);
        Cube(level.transform, "Backrooms_Ceiling", new Vector3(0f, Height + 0.10f, 0f),
            new Vector3(extent, 0.20f, extent), ceiling, false);

        bool[,] east = new bool[Size, Size];
        bool[,] north = new bool[Size, Size];
        List<Vector2Int> route = GenerateMaze(east, north);
        BuildWalls(level.transform, east, north, wall, trim);
        BuildLights(level.transform, lamp);
        BuildRoomProps(level.transform, wood, trim);
        int loadedEntities = BuildWatchers(level.transform, route, dark, eyes, head.transform);
        BuildExit(level.transform, rig, head.transform, door, trim, prompt);
        return loadedEntities;
    }

    private static List<Vector2Int> GenerateMaze(bool[,] east, bool[,] north)
    {
        bool[,] visited = new bool[Size, Size];
        int[,] parentX = new int[Size, Size];
        int[,] parentY = new int[Size, Size];
        for (int x = 0; x < Size; x++)
        for (int y = 0; y < Size; y++)
        {
            east[x, y] = true;
            north[x, y] = true;
            parentX[x, y] = -1;
            parentY[x, y] = -1;
        }

        System.Random random = new System.Random(39127);
        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        Vector2Int start = new Vector2Int(StartX, 0);
        Vector2Int finish = new Vector2Int(ExitX, Size - 1);
        visited[start.x, start.y] = true;
        stack.Push(start);

        while (stack.Count > 0)
        {
            Vector2Int current = stack.Peek();
            List<Vector2Int> neighbours = new List<Vector2Int>(4);
            AddNeighbour(neighbours, visited, current.x - 1, current.y);
            AddNeighbour(neighbours, visited, current.x + 1, current.y);
            AddNeighbour(neighbours, visited, current.x, current.y - 1);
            AddNeighbour(neighbours, visited, current.x, current.y + 1);

            if (neighbours.Count == 0) { stack.Pop(); continue; }
            Vector2Int next = neighbours[random.Next(neighbours.Count)];

            if (next.x > current.x) east[current.x, current.y] = false;
            else if (next.x < current.x) east[next.x, current.y] = false;
            else if (next.y > current.y) north[current.x, current.y] = false;
            else north[current.x, next.y] = false;

            visited[next.x, next.y] = true;
            parentX[next.x, next.y] = current.x;
            parentY[next.x, next.y] = current.y;
            stack.Push(next);
        }

        // Extra openings turn the corridor network into a maze with small open rooms.
        for (int x = 0; x < Size; x++)
        for (int y = 0; y < Size; y++)
        {
            if (x < Size - 1 && east[x, y] && random.NextDouble() < 0.16) east[x, y] = false;
            if (y < Size - 1 && north[x, y] && random.NextDouble() < 0.16) north[x, y] = false;
        }

        List<Vector2Int> route = new List<Vector2Int>();
        Vector2Int cursor = finish;
        route.Add(cursor);
        while (cursor != start && parentX[cursor.x, cursor.y] >= 0)
        {
            cursor = new Vector2Int(parentX[cursor.x, cursor.y], parentY[cursor.x, cursor.y]);
            route.Add(cursor);
        }
        route.Reverse();
        return route;
    }

    private static void AddNeighbour(List<Vector2Int> list, bool[,] visited, int x, int y)
    {
        if (x >= 0 && x < Size && y >= 0 && y < Size && !visited[x, y])
            list.Add(new Vector2Int(x, y));
    }

    private static void BuildWalls(Transform root, bool[,] east, bool[,] north,
        Material wall, Material trim)
    {
        for (int bx = 0; bx <= Size; bx++)
        for (int y = 0; y < Size; y++)
        {
            bool open = bx > 0 && bx < Size && !east[bx - 1, y];
            float opening = open ? ((bx == 2 && y == 2) ? 3.25f : 1.95f) : 0f;
            AddVerticalWall(root, (bx - Size * 0.5f) * Cell, CellCenter(0, y).z,
                opening, wall, trim, "Wall_V_" + bx + "_" + y);
        }

        for (int by = 0; by <= Size; by++)
        for (int x = 0; x < Size; x++)
        {
            bool open = (by == 0 && x == StartX) ||
                        (by == Size && x == ExitX) ||
                        (by > 0 && by < Size && !north[x, by - 1]);
            float opening = open ? ((by == 3 && x == 1) ? 3.25f : 1.95f) : 0f;
            AddHorizontalWall(root, CellCenter(x, 0).x, (by - Size * 0.5f) * Cell,
                opening, wall, trim, "Wall_H_" + by + "_" + x);
        }
    }

    private static void AddVerticalWall(Transform root, float x, float z, float opening,
        Material wall, Material trim, string name)
    {
        float length = opening <= 0f ? Cell : (Cell - opening) * 0.5f;
        if (length <= 0.05f) return;
        int count = opening <= 0f ? 1 : 2;
        float offset = opening <= 0f ? 0f : opening * 0.5f + length * 0.5f;
        for (int i = 0; i < count; i++)
        {
            float centerZ = opening <= 0f ? z : z + (i == 0 ? -offset : offset);
            Cube(root, name + "_" + i, new Vector3(x, Height * 0.5f, centerZ),
                new Vector3(Thickness, Height, length), wall, true);
            Cube(root, name + "_Trim_" + i, new Vector3(x, 0.12f, centerZ),
                new Vector3(Thickness + 0.04f, 0.24f, length), trim, false);
        }
    }

    private static void AddHorizontalWall(Transform root, float x, float z, float opening,
        Material wall, Material trim, string name)
    {
        float length = opening <= 0f ? Cell : (Cell - opening) * 0.5f;
        if (length <= 0.05f) return;
        int count = opening <= 0f ? 1 : 2;
        float offset = opening <= 0f ? 0f : opening * 0.5f + length * 0.5f;
        for (int i = 0; i < count; i++)
        {
            float centerX = opening <= 0f ? x : x + (i == 0 ? -offset : offset);
            Cube(root, name + "_" + i, new Vector3(centerX, Height * 0.5f, z),
                new Vector3(length, Height, Thickness), wall, true);
            Cube(root, name + "_Trim_" + i, new Vector3(centerX, 0.12f, z),
                new Vector3(length, 0.24f, Thickness + 0.04f), trim, false);
        }
    }

    private static void BuildLights(Transform root, Material lamp)
    {
        Vector2Int[] cells = {
            new Vector2Int(1,1), new Vector2Int(5,1), new Vector2Int(1,3),
            new Vector2Int(5,3), new Vector2Int(1,5), new Vector2Int(5,5),
            new Vector2Int(3,2), new Vector2Int(3,4), new Vector2Int(3,6)
        };
        for (int i = 0; i < cells.Length; i++)
        {
            Vector3 center = CellCenter(cells[i].x, cells[i].y);
            Cube(root, "Fluorescent_Panel_" + i,
                new Vector3(center.x, Height - 0.015f, center.z),
                new Vector3(1.75f, 0.045f, 0.42f), lamp, false);
            GameObject lightObject = new GameObject("Fluorescent_Light_" + i);
            lightObject.transform.SetParent(root, false);
            lightObject.transform.localPosition = new Vector3(center.x, Height - 0.35f, center.z);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.91f, 0.69f, 1f);
            light.intensity = 0.88f;
            light.range = 8.25f;
            light.shadows = LightShadows.None;
        }
    }

    private static void BuildRoomProps(Transform root, Material wood, Material trim)
    {
        Vector3 office = CellCenter(1, 2);
        Cube(root, "Office_Desk_Top", office + new Vector3(0f, 0.78f, 0.1f),
            new Vector3(1.45f, 0.12f, 0.75f), wood, true);
        Cube(root, "Office_Desk_Leg_L", office + new Vector3(-0.58f, 0.36f, 0.1f),
            new Vector3(0.10f, 0.72f, 0.10f), trim, true);
        Cube(root, "Office_Desk_Leg_R", office + new Vector3(0.58f, 0.36f, 0.1f),
            new Vector3(0.10f, 0.72f, 0.10f), trim, true);
        Cube(root, "Office_Cabinet", office + new Vector3(1.35f, 0.82f, -1.15f),
            new Vector3(0.62f, 1.64f, 0.62f), trim, true);

        Vector3 storage = CellCenter(5, 4);
        Cube(root, "Storage_Crate_A", storage + new Vector3(-0.9f, 0.42f, 0.8f),
            new Vector3(0.85f, 0.84f, 0.85f), wood, true);
        Cube(root, "Storage_Crate_B", storage + new Vector3(0.9f, 0.32f, -0.7f),
            new Vector3(0.62f, 0.64f, 0.62f), trim, true);
    }

    private static int BuildWatchers(Transform root, List<Vector2Int> route,
        Material body, Material eyes, Transform target)
    {
        string[] folders = { "Smiler", "BacteriaLifeform", "LibraryEntity" };
        string[] watcherNames = { "Backrooms_Smiler", "Backrooms_Bacteria", "Backrooms_LibraryEntity" };
        float[] targetHeights = { 2.0f, 2.55f, 2.15f };
        int[] indices = {
            Mathf.Clamp(route.Count / 4, 2, route.Count - 2),
            Mathf.Clamp(route.Count / 2, 2, route.Count - 2),
            Mathf.Clamp((route.Count * 3) / 4, 2, route.Count - 2)
        };

        int loadedModels = 0;
        for (int i = 0; i < indices.Length; i++)
        {
            Vector2Int cell = route[indices[i]];
            Vector3 position = CellCenter(cell.x, cell.y) +
                               new Vector3(i % 2 == 0 ? -1.25f : 1.25f, 0f, 0.25f);

            GameObject model = FindEntityModel(folders[i]);
            if (model != null)
            {
                BuildModelWatcher(root, watcherNames[i], position, model, target, targetHeights[i]);
                loadedModels++;
            }
            else
            {
                BuildWatcher(root, "Backrooms_Watcher_Placeholder_" + (i + 1),
                    position, body, eyes, target);
                Debug.LogWarning(
                    "Backrooms entity model not found. Import it under " +
                    EntityAssetsFolder + "/" + folders[i] +
                    " and run Replace Experience03 With Backrooms again.");
            }
        }

        return loadedModels;
    }

    private static GameObject FindEntityModel(string folderName)
    {
        string folder = EntityAssetsFolder + "/" + folderName;
        if (!AssetDatabase.IsValidFolder(folder)) return null;

        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
        if (guids == null || guids.Length == 0)
            guids = AssetDatabase.FindAssets(string.Empty, new[] { folder });

        Array.Sort(guids, StringComparer.Ordinal);
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.IsNullOrEmpty(path)) continue;

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model != null) return model;
        }

        return null;
    }

    private static void BuildModelWatcher(Transform root, string name, Vector3 position,
        GameObject sourceModel, Transform target, float targetHeight)
    {
        GameObject watcher = new GameObject(name);
        watcher.transform.SetParent(root, false);
        watcher.transform.localPosition = position;

        GameObject model = UnityEngine.Object.Instantiate(sourceModel);
        model.name = sourceModel.name;
        model.transform.SetParent(watcher.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        Undo.RegisterCreatedObjectUndo(watcher, "Create Sketchfab Backrooms entity");

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            float sourceHeight = Mathf.Max(bounds.size.y, 0.01f);
            float scaleFactor = targetHeight / sourceHeight;
            model.transform.localScale *= scaleFactor;

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            model.transform.position += Vector3.up * (watcher.transform.position.y - bounds.min.y);
        }
        else
        {
            Debug.LogWarning("Backrooms entity has no Renderer: " + sourceModel.name, sourceModel);
        }

        Collider[] colliders = model.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        Rigidbody[] rigidbodies = model.GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < rigidbodies.Length; i++)
        {
            rigidbodies[i].isKinematic = true;
            rigidbodies[i].useGravity = false;
        }

        BackroomsWatcherLookAt look = Undo.AddComponent<BackroomsWatcherLookAt>(watcher);
        SerializedObject serialized = new SerializedObject(look);
        serialized.FindProperty("target").objectReferenceValue = target;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(look);
    }

    private static void BuildWatcher(Transform root, string name, Vector3 position,
        Material body, Material eyes, Transform target)
    {
        GameObject watcher = new GameObject(name);
        watcher.transform.SetParent(root, false);
        watcher.transform.localPosition = position;

        Primitive(watcher.transform, "Torso", PrimitiveType.Capsule,
            new Vector3(0f, 1.08f, 0f), new Vector3(0.34f, 0.62f, 0.25f), body);
        Primitive(watcher.transform, "Leg_Left", PrimitiveType.Capsule,
            new Vector3(-0.14f, 0.42f, 0f), new Vector3(0.13f, 0.42f, 0.13f), body);
        Primitive(watcher.transform, "Leg_Right", PrimitiveType.Capsule,
            new Vector3(0.14f, 0.42f, 0f), new Vector3(0.13f, 0.42f, 0.13f), body);
        GameObject armL = Primitive(watcher.transform, "Arm_Left", PrimitiveType.Capsule,
            new Vector3(-0.39f, 1.13f, 0f), new Vector3(0.11f, 0.54f, 0.11f), body);
        armL.transform.localRotation = Quaternion.Euler(0f, 0f, -7f);
        GameObject armR = Primitive(watcher.transform, "Arm_Right", PrimitiveType.Capsule,
            new Vector3(0.39f, 1.13f, 0f), new Vector3(0.11f, 0.54f, 0.11f), body);
        armR.transform.localRotation = Quaternion.Euler(0f, 0f, 7f);

        GameObject pivot = new GameObject("Head_Pivot");
        pivot.transform.SetParent(watcher.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 1.95f, 0f);
        Primitive(pivot.transform, "Head", PrimitiveType.Sphere, Vector3.zero,
            new Vector3(0.36f, 0.40f, 0.34f), body);
        Primitive(pivot.transform, "Eye_Left", PrimitiveType.Sphere,
            new Vector3(-0.085f, 0.035f, 0.155f), new Vector3(0.055f, 0.055f, 0.035f), eyes);
        Primitive(pivot.transform, "Eye_Right", PrimitiveType.Sphere,
            new Vector3(0.085f, 0.035f, 0.155f), new Vector3(0.055f, 0.055f, 0.035f), eyes);

        BackroomsWatcherLookAt look = Undo.AddComponent<BackroomsWatcherLookAt>(watcher);
        SerializedObject so = new SerializedObject(look);
        so.FindProperty("headPivot").objectReferenceValue = pivot.transform;
        so.FindProperty("target").objectReferenceValue = target;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(look);
    }

    private static void BuildExit(Transform root, Transform rig, Transform head,
        Material door, Material frame, Material promptMat)
    {
        float exitZ = Size * Cell * 0.5f - 0.16f;
        GameObject exitRoot = new GameObject("Backrooms_Exit_Door");
        exitRoot.transform.SetParent(root, false);
        exitRoot.transform.localPosition = new Vector3(CellCenter(ExitX, Size - 1).x, 0f, exitZ);

        // Keep the door visually solid, but let the player pass through to trigger the hub return.
        Cube(exitRoot.transform, "Exit_Door_Panel", new Vector3(0f, 1.18f, 0f),
            new Vector3(1.72f, 2.36f, 0.13f), door, false);
        BoxCollider exitTrigger = Undo.AddComponent<BoxCollider>(exitRoot);
        exitTrigger.isTrigger = true;
        exitTrigger.center = new Vector3(0f, 1.05f, -0.55f);
        exitTrigger.size = new Vector3(1.70f, 2.10f, 1.10f);
        Rigidbody triggerBody = Undo.AddComponent<Rigidbody>(exitRoot);
        triggerBody.isKinematic = true;
        triggerBody.useGravity = false;
        triggerBody.constraints = RigidbodyConstraints.FreezeAll;
        Cube(exitRoot.transform, "Exit_Frame_Left", new Vector3(-0.96f, 1.30f, 0f),
            new Vector3(0.16f, 2.60f, 0.22f), frame, false);
        Cube(exitRoot.transform, "Exit_Frame_Right", new Vector3(0.96f, 1.30f, 0f),
            new Vector3(0.16f, 2.60f, 0.22f), frame, false);
        Cube(exitRoot.transform, "Exit_Frame_Top", new Vector3(0f, 2.58f, 0f),
            new Vector3(2.08f, 0.18f, 0.22f), frame, false);
        WorldText(exitRoot.transform, "Exit_Label", "EXIT",
            new Vector3(0f, 2.90f, -0.04f), Quaternion.Euler(0f, 180f, 0f),
            0.10f, Color.white);

        GameObject prompt = new GameObject("Backrooms_Back_Prompt");
        prompt.transform.SetParent(exitRoot.transform, false);
        prompt.transform.localPosition = new Vector3(0f, 2.05f, -1.10f);
        Cube(prompt.transform, "Prompt_Background", Vector3.zero,
            new Vector3(1.90f, 0.72f, 0.08f), promptMat, false);
        WorldText(prompt.transform, "Prompt_Back", "BACK",
            new Vector3(0f, 0.13f, 0.055f), Quaternion.identity, 0.115f, Color.white);
        WorldText(prompt.transform, "Prompt_Hint", "WALK THROUGH / A, B OR E",
            new Vector3(0f, -0.20f, 0.055f), Quaternion.identity, 0.038f,
            new Color(0.78f, 0.84f, 0.72f, 1f));
        prompt.SetActive(false);

        BackroomsExitInteraction interaction = Undo.AddComponent<BackroomsExitInteraction>(exitRoot);
        SerializedObject serialized = new SerializedObject(interaction);
        serialized.FindProperty("playerRoot").objectReferenceValue = rig;
        serialized.FindProperty("headTransform").objectReferenceValue = head;
        serialized.FindProperty("promptRoot").objectReferenceValue = prompt.transform;
        serialized.FindProperty("activationDistance").floatValue = 3.1f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(interaction);
    }

    private static GameObject Primitive(Transform parent, string name, PrimitiveType type,
        Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = localPosition;
        item.transform.localScale = localScale;
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        Collider collider = item.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        Undo.RegisterCreatedObjectUndo(item, "Create Backrooms entity");
        return item;
    }

    private static GameObject Cube(Transform parent, string name, Vector3 pos,
        Vector3 scale, Material material, bool withCollider)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = pos;
        item.transform.localScale = scale;
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        Collider collider = item.GetComponent<Collider>();
        if (collider != null) collider.enabled = withCollider;
        Undo.RegisterCreatedObjectUndo(item, "Create Backrooms environment");
        return item;
    }

    private static TextMesh WorldText(Transform parent, string name, string value,
        Vector3 pos, Quaternion rotation, float size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localRotation = rotation;
        TextMesh text = obj.AddComponent<TextMesh>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 64;
        text.characterSize = size;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
        text.richText = false;
        Undo.RegisterCreatedObjectUndo(obj, "Create Backrooms sign");
        return text;
    }

    private static Material MaterialAsset(string name, Color color, bool emission)
    {
        string path = MaterialsFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("No supported Lit shader found.");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (emission && material.HasProperty("_EmissionColor"))
        {
            material.SetColor("_EmissionColor", color * 1.3f);
            material.EnableKeyword("_EMISSION");
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = System.IO.Path.GetDirectoryName(folder).Replace("\\", "/");
        EnsureFolder(parent);
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
    }

    private static Vector3 CellCenter(int x, int y) =>
        new Vector3((x - (Size - 1) * 0.5f) * Cell, 0f, (y - (Size - 1) * 0.5f) * Cell);

    private static Transform FindTransform(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].name == name) return all[i];
        }
        return null;
    }

    private static Camera FindHead(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Camera[] cameras = root.GetComponentsInChildren<Camera>(true);
            Camera found = cameras.FirstOrDefault(c => c != null && c.gameObject.name == "CenterEyeAnchor");
            if (found != null) return found;
        }
        return null;
    }

    private static T[] FindAll<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .Where(component => component != null)
            .ToArray();
}
