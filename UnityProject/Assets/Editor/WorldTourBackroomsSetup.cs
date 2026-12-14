using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Builds Experience03, "THE BACKROOMS": a 7 x 7 maze with four monster rooms. Everything is
/// generated from the <see cref="BackroomsMaze"/> data that the runtime also reads.
/// The existing OVRCameraRig, hand/controller visuals, router and Meta UI are preserved.
/// </summary>
public static class WorldTourBackroomsSetup
{
    private const string ScenePath = "Assets/Scenes/Experience03.unity";
    private const string Generated = "Assets/VRWorldTour/Generated/Backrooms";
    private const string MaterialsFolder = Generated + "/Materials";
    private const string TextureFolder = "Assets/VRWorldTour/Art/Backrooms/";
    private const string Imported = "Assets/VRWorldTour/Monsters/Imported/";
    private const int Size = 7;
    private const float Cell = 5f;
    private const float Height = 3.2f;
    private const float HallHeight = 6f;   // Siren Head room
    private const float Thickness = 0.18f;
    private const float Opening = 1.95f;
    private const float DoorHeight = 2.85f;
    private const int Seed = 39127;

    private static readonly BackroomsMaze.Zone[] Zones =
    {
        new BackroomsMaze.Zone { title = "THE ARCHIVE", min = new Vector2Int(1, 1), size = new Vector2Int(2, 2) },
        new BackroomsMaze.Zone { title = "STORAGE", min = new Vector2Int(4, 1), size = new Vector2Int(2, 2) },
        new BackroomsMaze.Zone { title = "DARK OFFICE", min = new Vector2Int(0, 4), size = new Vector2Int(2, 2) },
        new BackroomsMaze.Zone { title = "BROADCAST HALL", min = new Vector2Int(4, 4), size = new Vector2Int(2, 2) },
    };

    private sealed class Materials
    {
        public Material stripes, chevron, stained, carpet, ceiling, wood, metal, trim, lamp, lampOff,
            stain, door, blood, black;
    }

    private struct MonsterSpec
    {
        public string name, model, sound;
        public BackroomsMonster.Kind kind;
        public float height, walk, chase, sight, keep, stride, range;
        public Vector2 vocals;
    }

    private static readonly MonsterSpec[] Monsters =
    {
        new MonsterSpec { name = "Backrooms_Library_Entity", model = Imported + "backrooms_liblary_entity.glb",
            sound = "entity", kind = BackroomsMonster.Kind.Entity, height = 2.35f, walk = 0.65f, chase = 1.15f,
            sight = 11f, keep = 2.3f, stride = 0.75f, range = 20f, vocals = new Vector2(10f, 20f) },
        new MonsterSpec { name = "Backrooms_Bacteria",
            model = Imported + "bacteria-kane-pixels-backrooms/source/Bacteria.fbx",
            sound = "bacteria", kind = BackroomsMonster.Kind.Bacteria, height = 2.75f, walk = 0.6f, chase = 1.05f,
            sight = 10f, keep = 2.4f, stride = 1.0f, range = 20f, vocals = new Vector2(8f, 16f) },
        new MonsterSpec { name = "Backrooms_Smiler",
            model = Imported + "smiler-backrooms/source/Zombie Scream.fbx",
            sound = "smiler", kind = BackroomsMonster.Kind.Smiler, height = 2.15f, walk = 0.95f, chase = 1.35f,
            sight = 10f, keep = 2.2f, stride = 0.6f, range = 17f, vocals = new Vector2(6f, 14f) },
        new MonsterSpec { name = "Backrooms_Siren_Head", model = Imported + "siren_head.glb",
            sound = "siren", kind = BackroomsMonster.Kind.SirenHead, height = 4.7f, walk = 0.55f, chase = 0.85f,
            sight = 13f, keep = 3f, stride = 1.3f, range = 30f, vocals = new Vector2(14f, 24f) },
    };

    [MenuItem("VR World Tour/Replace Experience03 With Backrooms")]
    public static void ReplaceExperience03WithBackrooms()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform rig = FindTransform(scene, "OVRCameraRig");
        Camera head = FindHead(scene);
        ExperienceSceneRouter router = FindAll<ExperienceSceneRouter>(scene).FirstOrDefault();
        if (rig == null || head == null || router == null)
            throw new InvalidOperationException(
                "OVRCameraRig, CenterEyeAnchor or ExperienceSceneRouter is missing. Nothing was deleted.");

        // Check every input before deleting existing scene content.
        foreach (MonsterSpec spec in Monsters)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(spec.model) == null)
                throw new InvalidOperationException("Required monster model is missing: " + spec.model);
        PrepareModelImports();
        Materials materials = CreateMaterials();

        ClearOldContent(scene, rig, router);
        RemoveOldReturnHud(head);
        ConfigureRig(rig, head);
        BuildWorld(scene, rig, head, materials);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.46f, 0.42f, 0.32f, 1f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.20f, 0.17f, 0.09f, 1f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 9f;
        RenderSettings.fogEndDistance = 34f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Experience03 was rebuilt as THE BACKROOMS with four monster rooms.");
    }

    // ------------------------------------------------------------------ scene preparation

    private static void ClearOldContent(Scene scene, Transform rig, ExperienceSceneRouter router)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root == null || root.transform == rig || root.transform.IsChildOf(rig) ||
                IsInfrastructureRoot(root, router))
                continue;
            UnityEngine.Object.DestroyImmediate(root);
        }
        foreach (Video360ExperienceController controller in FindAll<Video360ExperienceController>(scene))
            if (controller != null) UnityEngine.Object.DestroyImmediate(controller.gameObject);
        foreach (VideoPlayer player in FindAll<VideoPlayer>(scene))
            if (player != null) UnityEngine.Object.DestroyImmediate(player.gameObject);
    }

    private static bool IsInfrastructureRoot(GameObject root, ExperienceSceneRouter router)
    {
        if (root.GetComponentInChildren<ExperienceSceneRouter>(true) == router) return true;
        if (root.GetComponentInChildren<EventSystem>(true) != null) return true;
        return root.GetComponentsInChildren<MonoBehaviour>(true).Any(c => c != null &&
            (c.GetType().Name == "PointableCanvasModule" ||
             c.GetType().Name.IndexOf("InteractionManager", StringComparison.OrdinalIgnoreCase) >= 0));
    }

    private static void RemoveOldReturnHud(Camera head)
    {
        ExperienceSceneReturnUI ui = head.GetComponent<ExperienceSceneReturnUI>();
        if (ui != null) UnityEngine.Object.DestroyImmediate(ui);
        Transform canvas = head.transform.Find("Experience_ReturnCanvas");
        if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas.gameObject);
    }

    private static void ConfigureRig(Transform rig, Camera head)
    {
        if (rig.GetComponent<CharacterController>() == null) rig.gameObject.AddComponent<CharacterController>();
        WorldTourHubTeleport teleport = rig.GetComponent<WorldTourHubTeleport>();
        if (teleport != null) UnityEngine.Object.DestroyImmediate(teleport);
        WorldTourHubLocomotion locomotion = rig.GetComponent<WorldTourHubLocomotion>();
        if (locomotion == null) locomotion = rig.gameObject.AddComponent<WorldTourHubLocomotion>();
        locomotion.ConfigureForBackrooms(head.transform);
        EditorUtility.SetDirty(locomotion);
        if (rig.GetComponent<BackroomsAmbientHum>() == null) rig.gameObject.AddComponent<BackroomsAmbientHum>();

        rig.SetPositionAndRotation(CellCenter(3, 0), Quaternion.identity);
        head.tag = "MainCamera";
        foreach (Camera camera in rig.GetComponentsInChildren<Camera>(true))
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.10f, 0.09f, 0.05f, 1f);
            camera.farClipPlane = 80f;
            camera.nearClipPlane = 0.05f;
        }
        if (FindAll<AudioListener>(head.gameObject.scene).Length == 0) head.gameObject.AddComponent<AudioListener>();
    }

    private static void PrepareModelImports()
    {
        foreach (MonsterSpec spec in Monsters)
        {
            var importer = AssetImporter.GetAtPath(spec.model) as ModelImporter;
            if (importer == null) continue;   // glTF files use the glTFast importer
            if (!importer.importCameras && !importer.importLights) continue;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
        }
    }

    private static Materials CreateMaterials()
    {
        Material M(string name, string texture, Color color) => WorldTourMeshBuilder.Material(
            MaterialsFolder, name, "VRWorldTour/VertexLit",
            WorldTourMeshBuilder.Texture(TextureFolder + texture + ".png"), color);

        return new Materials
        {
            stripes = M("Backrooms_Wall_Yellow", "Wallpaper_Stripes", Color.white),
            chevron = M("Backrooms_Wall_Chevron", "Wallpaper_Chevron", Color.white),
            stained = M("Backrooms_Wall_Stained", "Wallpaper_Stained", Color.white),
            carpet = M("Backrooms_Carpet", "Carpet_Old", Color.white),
            ceiling = M("Backrooms_Ceiling", "Ceiling_Tile", Color.white),
            wood = M("Backrooms_Old_Wood", "Wood_Old", Color.white),
            metal = M("Backrooms_Metal", "Metal_Dull", Color.white),
            trim = M("Backrooms_Wall_Trim", "White", new Color(0.42f, 0.36f, 0.20f)),
            lamp = M("Backrooms_Fluorescent", "White", new Color(1f, 0.97f, 0.82f)),
            lampOff = M("Backrooms_Fluorescent_Off", "White", new Color(0.33f, 0.31f, 0.24f)),
            stain = M("Backrooms_Stain", "Carpet_Old", new Color(0.42f, 0.36f, 0.3f)),
            door = M("Backrooms_Exit_Door", "White", Color.white),
            blood = M("Backrooms_Trail", "White", new Color(0.42f, 0.035f, 0.025f)),
            black = M("Backrooms_Black", "White", new Color(0.04f, 0.035f, 0.025f)),
        };
    }

    // ------------------------------------------------------------------ world

    private static void BuildWorld(Scene scene, Transform rig, Camera head, Materials m)
    {
        var level = new GameObject("Backrooms_Level_0");
        SceneManager.MoveGameObjectToScene(level, scene);
        BackroomsMaze maze = level.AddComponent<BackroomsMaze>();
        GenerateMaze(maze);
        level.AddComponent<BackroomsFlicker>();

        var geometry = Child(level.transform, "Geometry");
        var colliders = Child(level.transform, "Colliders");
        var builder = new WorldTourMeshBuilder { Ambient = new Color(0.31f, 0.28f, 0.19f) };

        CollectOccluders(maze, builder);
        List<(Vector3 position, bool on)> panels = PlaceLamps(maze, builder);
        BuildFloorAndCeiling(maze, builder, m, level.transform);
        BuildWalls(maze, builder, m, colliders);
        foreach ((Vector3 position, bool on) in panels)
            builder.Quad(on ? m.lamp : m.lampOff, position + new Vector3(-0.85f, 0f, -0.22f),
                Vector3.right * 1.7f, Vector3.forward * 0.44f, 0f, true);
        BuildProps(maze, builder, m, colliders);
        builder.Emit(geometry, Generated + "/Backrooms_Geometry.asset");
        BuildSigns(maze, level.transform);

        var fill = Child(level.transform, "Backrooms_Fill").gameObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.transform.rotation = Quaternion.Euler(52f, 25f, 0f);
        fill.color = new Color(1f, 0.93f, 0.72f);
        fill.intensity = 0.55f;
        fill.shadows = LightShadows.None;

        BackroomsMonster[] monsters = BuildMonsters(maze, level.transform);
        BuildGameplay(scene, maze, level.transform, rig, head, m, monsters, colliders);
        Debug.Log($"Backrooms geometry: {builder.TriangleCount} triangles.");
    }

    private static void GenerateMaze(BackroomsMaze maze)
    {
        maze.size = Size;
        maze.cellSize = Cell;
        maze.startCell = new Vector2Int(3, 0);
        maze.exitCell = new Vector2Int(3, Size - 1);
        maze.zones = Zones;
        maze.eastWalls = Enumerable.Repeat(true, Size * Size).ToArray();
        maze.northWalls = Enumerable.Repeat(true, Size * Size).ToArray();

        var visited = new bool[Size, Size];
        var random = new System.Random(Seed);
        var stack = new Stack<Vector2Int>();
        visited[maze.startCell.x, maze.startCell.y] = true;
        stack.Push(maze.startCell);
        while (stack.Count > 0)
        {
            Vector2Int current = stack.Peek();
            var next = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up }
                .Select(d => current + d)
                .Where(c => maze.InBounds(c) && !visited[c.x, c.y]).ToList();
            if (next.Count == 0) { stack.Pop(); continue; }
            Vector2Int chosen = next[random.Next(next.Count)];
            Open(maze, current, chosen);
            visited[chosen.x, chosen.y] = true;
            stack.Push(chosen);
        }

        // Extra openings create loops.
        for (int x = 0; x < Size; x++)
        for (int y = 0; y < Size; y++)
        {
            if (x < Size - 1 && random.NextDouble() < 0.14) Open(maze, new Vector2Int(x, y), new Vector2Int(x + 1, y));
            if (y < Size - 1 && random.NextDouble() < 0.14) Open(maze, new Vector2Int(x, y), new Vector2Int(x, y + 1));
        }

        // Monster rooms have no inner walls.
        foreach (BackroomsMaze.Zone zone in Zones)
        for (int x = zone.min.x; x < zone.min.x + zone.size.x; x++)
        for (int y = zone.min.y; y < zone.min.y + zone.size.y; y++)
        {
            var c = new Vector2Int(x, y);
            if (zone.Contains(c + Vector2Int.right)) Open(maze, c, c + Vector2Int.right);
            if (zone.Contains(c + Vector2Int.up)) Open(maze, c, c + Vector2Int.up);
        }
    }

    private static void Open(BackroomsMaze maze, Vector2Int a, Vector2Int b)
    {
        if (a.x != b.x) maze.eastWalls[a.y * Size + Mathf.Min(a.x, b.x)] = false;
        else maze.northWalls[Mathf.Min(a.y, b.y) * Size + a.x] = false;
    }

    private static float CeilingAt(Vector2Int c) => Zones[3].Contains(c) ? HallHeight : Height;

    private static int ZoneOf(BackroomsMaze maze, Vector2Int c)
    {
        for (int i = 0; i < maze.zones.Length; i++)
            if (maze.zones[i].Contains(c)) return i;
        return -1;
    }

    /// <summary>One wall between two cells (one of them may be outside the maze).</summary>
    private struct Edge
    {
        public Vector2Int a, b;
        public Vector3 centre, along, normalToA;
        public bool solid, opening, inRoom;
    }

    private static IEnumerable<Edge> Edges(BackroomsMaze maze)
    {
        for (int axis = 0; axis < 2; axis++)
        for (int line = 0; line <= Size; line++)
        for (int i = 0; i < Size; i++)
        {
            Vector2Int a = axis == 0 ? new Vector2Int(line - 1, i) : new Vector2Int(i, line - 1);
            Vector2Int b = axis == 0 ? new Vector2Int(line, i) : new Vector2Int(i, line);
            var edge = new Edge { a = a, b = b };
            float boundary = (line - Size * 0.5f) * Cell;
            float middle = (i - (Size - 1) * 0.5f) * Cell;
            edge.centre = axis == 0 ? new Vector3(boundary, 0f, middle) : new Vector3(middle, 0f, boundary);
            edge.along = axis == 0 ? Vector3.forward : Vector3.right;
            edge.normalToA = axis == 0 ? Vector3.left : Vector3.back;
            // The outer boundary is always closed; the exit is a door, not a hole.
            edge.solid = !maze.Connected(a, b);
            edge.inRoom = ZoneOf(maze, a) >= 0 && ZoneOf(maze, a) == ZoneOf(maze, b);
            edge.opening = !edge.solid && !edge.inRoom;
            yield return edge;
        }
    }

    private static void CollectOccluders(BackroomsMaze maze, WorldTourMeshBuilder builder)
    {
        foreach (Edge e in Edges(maze))
        {
            if (e.solid) AddOccluder(builder, e.centre, e.along, -Cell * 0.5f, Cell * 0.5f);
            else if (e.opening)
            {
                AddOccluder(builder, e.centre, e.along, -Cell * 0.5f, -Opening * 0.5f);
                AddOccluder(builder, e.centre, e.along, Opening * 0.5f, Cell * 0.5f);
            }
        }
    }

    private static void AddOccluder(WorldTourMeshBuilder builder, Vector3 centre, Vector3 along, float from, float to)
    {
        Vector3 a = centre + along * from, b = centre + along * to;
        builder.Occluders.Add(new Vector4(a.x, a.z, b.x, b.z));
    }

    private static List<(Vector3, bool)> PlaceLamps(BackroomsMaze maze, WorldTourMeshBuilder builder)
    {
        var panels = new List<(Vector3, bool)>();
        var random = new System.Random(Seed + 7);
        for (int x = 0; x < Size; x++)
        for (int y = 0; y < Size; y++)
        {
            var cell = new Vector2Int(x, y);
            int zone = ZoneOf(maze, cell);
            Vector3 centre = CellCenter(x, y) + Vector3.up * (CeilingAt(cell) - 0.02f);
            double roll = random.NextDouble();
            bool important = cell == maze.startCell || cell == maze.exitCell;
            float intensity = roll < 0.14 && !important ? 0f : roll < 0.3 && !important ? 0.5f : 0.95f;
            var color = new Color(1f, 0.92f, 0.66f);
            if (zone == 2) { intensity *= 0.45f; color = new Color(0.75f, 0.8f, 0.75f); }
            if (zone == 3) { intensity = 1.5f; color = new Color(1f, 0.72f, 0.55f); }
            if (zone >= 0 && zone < 2 && intensity == 0f) intensity = 0.8f;
            panels.Add((centre, intensity > 0f));
            if (intensity <= 0f) continue;
            builder.Lamps.Add(new WorldTourMeshBuilder.Lamp
            {
                position = centre + Vector3.down * 0.35f,
                color = color,
                intensity = intensity,
                flicker = !important && (roll > 0.82 || (zone == 2 && roll > 0.5))
            });
        }
        return panels;
    }

    private static void BuildFloorAndCeiling(BackroomsMaze maze, WorldTourMeshBuilder builder, Materials m,
        Transform level)
    {
        for (int x = 0; x < Size; x++)
        for (int y = 0; y < Size; y++)
        {
            Vector3 corner = CellCenter(x, y) - new Vector3(Cell, 0f, Cell) * 0.5f;
            builder.Quad(m.carpet, corner, Vector3.right * Cell, Vector3.forward * Cell, 2.5f);
            float h = CeilingAt(new Vector2Int(x, y));
            builder.Quad(m.ceiling, corner + new Vector3(0f, h, Cell), Vector3.right * Cell, Vector3.back * Cell, 2.5f);
        }

        // The locomotion script grounds the player on this named collider.
        var floor = new GameObject("Hub_Floor");
        floor.transform.SetParent(level, false);
        var box = floor.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, -0.13f, 0f);
        box.size = new Vector3(Size * Cell + 1f, 0.26f, Size * Cell + 1f);
    }

    private static void BuildWalls(BackroomsMaze maze, WorldTourMeshBuilder builder, Materials m, Transform colliders)
    {
        foreach (Edge e in Edges(maze))
        {
            if (e.inRoom) continue;
            float heightA = maze.InBounds(e.a) ? CeilingAt(e.a) : 0f;
            float heightB = maze.InBounds(e.b) ? CeilingAt(e.b) : 0f;
            var spans = new List<(float from, float to, float bottom)>();
            if (e.solid) spans.Add((-Cell * 0.5f, Cell * 0.5f, 0f));
            else
            {
                spans.Add((-Cell * 0.5f, -Opening * 0.5f, 0f));
                spans.Add((Opening * 0.5f, Cell * 0.5f, 0f));
                spans.Add((-Opening * 0.5f, Opening * 0.5f, DoorHeight));
                builder.Box(m.trim, e.centre + Vector3.up * DoorHeight,
                    Abs(e.along) * Opening + Abs(e.normalToA) * (Thickness + 0.04f) + Vector3.up * 0.05f, 0f);
            }

            foreach ((float from, float to, float bottom) in spans)
            {
                Face(maze, builder, m, e, e.a, e.normalToA, from, to, bottom, heightA);
                Face(maze, builder, m, e, e.b, -e.normalToA, from, to, bottom, heightB);
                if (bottom > 0f) continue;

                // Door jambs at the ends of an opening.
                if (e.opening)
                {
                    float jamb = Mathf.Abs(from) < Mathf.Abs(to) ? from : to;
                    Vector3 position = e.centre + e.along * jamb;
                    float height = Mathf.Min(heightA, heightB);
                    builder.Box(m.trim, position + Vector3.up * height * 0.5f,
                        Abs(e.along) * 0.08f + Abs(e.normalToA) * (Thickness + 0.06f) + Vector3.up * height, 0f);
                }

                var collider = new GameObject("Wall").AddComponent<BoxCollider>();
                collider.transform.SetParent(colliders, false);
                float length = to - from;
                float tall = Mathf.Max(heightA, heightB);
                collider.transform.localPosition = e.centre + e.along * (from + length * 0.5f) + Vector3.up * tall * 0.5f;
                collider.size = Abs(e.along) * length + Abs(e.normalToA) * Thickness + Vector3.up * tall;
            }
        }
    }

    private static void Face(BackroomsMaze maze, WorldTourMeshBuilder builder, Materials m, Edge e,
        Vector2Int cell, Vector3 normal, float from, float to, float bottom, float ceiling)
    {
        if (!maze.InBounds(cell) || ceiling <= bottom) return;
        int zone = ZoneOf(maze, cell);
        int hash = (cell.x * 7 + cell.y * 13) % 9;
        Material paper = zone == 1 ? m.chevron : zone == 2 ? m.stained : hash == 2 ? m.chevron : hash == 5 ? m.stained : m.stripes;

        Vector3 right = Vector3.Cross(normal, Vector3.up);   // makes the quad face along the normal
        float sign = Vector3.Dot(right, e.along);
        Vector3 origin = e.centre + e.along * (sign > 0f ? from : to) + normal * (Thickness * 0.5f) +
                         Vector3.up * bottom;
        builder.Quad(paper, origin, right * (to - from), Vector3.up * (ceiling - bottom), 1.6f);
        if (bottom == 0f)
            builder.Quad(m.trim, origin + normal * 0.012f, right * (to - from), Vector3.up * 0.14f, 0f);
    }

    private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    // ------------------------------------------------------------------ props and landmarks

    private static void BuildProps(BackroomsMaze maze, WorldTourMeshBuilder builder, Materials m, Transform colliders)
    {
        var random = new System.Random(Seed + 99);

        // Solid props only go into cell corners, so the line between two cell centres stays clear.
        void Solid(Material material, Vector3 centre, Vector3 size)
        {
            builder.Box(material, centre, size, 1f);
            var box = new GameObject("Prop").AddComponent<BoxCollider>();
            box.transform.SetParent(colliders, false);
            box.transform.localPosition = centre;
            box.size = size;
        }
        Vector3 Corner(int x, int y, float sx, float sz) => CellCenter(x, y) + new Vector3(sx * 1.85f, 0f, sz * 1.85f);

        void Desk(Vector3 p)
        {
            builder.Box(m.wood, p + Vector3.up * 0.76f, new Vector3(1.2f, 0.07f, 0.65f), 1f);
            foreach (float x in new[] { -0.54f, 0.54f })
            foreach (float z in new[] { -0.27f, 0.27f })
                builder.Box(m.metal, p + new Vector3(x, 0.37f, z), new Vector3(0.06f, 0.73f, 0.06f), 1f);
            builder.Box(m.black, p + new Vector3(0.1f, 1f, 0.05f), new Vector3(0.45f, 0.36f, 0.3f), 0f);
            var box = new GameObject("Prop").AddComponent<BoxCollider>();
            box.transform.SetParent(colliders, false);
            box.transform.localPosition = p + Vector3.up * 0.4f;
            box.size = new Vector3(1.2f, 0.8f, 0.65f);
        }
        void Chair(Vector3 p)
        {
            builder.Box(m.wood, p + Vector3.up * 0.45f, new Vector3(0.45f, 0.06f, 0.45f), 1f);
            builder.Box(m.wood, p + new Vector3(0f, 0.75f, -0.2f), new Vector3(0.45f, 0.55f, 0.05f), 1f);
            builder.Box(m.metal, p + Vector3.up * 0.22f, new Vector3(0.08f, 0.44f, 0.08f), 1f);
        }

        // Zone 1: the archive - filing cabinets.
        foreach (float sx in new[] { -1f, 1f })
        {
            for (int i = 0; i < 3; i++)
            {
                Solid(m.metal, Corner(1, 2, -1, 1) + new Vector3(i * 0.62f, 0.7f, 0.2f), new Vector3(0.58f, 1.4f, 0.55f));
                Solid(m.metal, Corner(2, 1, 1, -1) + new Vector3(sx * 0.3f, 0.55f, i * 0.62f), new Vector3(0.55f, 1.1f, 0.58f));
            }
        }
        Desk(Corner(1, 1, -0.9f, -0.9f));

        // Zone 2: storage - crate stacks and ceiling pipes.
        foreach (Vector3 p in new[] { Corner(4, 1, -1, -1), Corner(5, 2, 1, 1), Corner(5, 1, 1, -1) })
        {
            Solid(m.wood, p + Vector3.up * 0.45f, new Vector3(0.9f, 0.9f, 0.9f));
            Solid(m.wood, p + new Vector3(0.1f, 1.2f, -0.05f), new Vector3(0.6f, 0.6f, 0.6f));
        }
        for (int i = 0; i < 3; i++)
            builder.Box(m.metal, CellCenter(4, 1) + new Vector3(2.5f, Height - 0.18f - i * 0.04f, -1.6f + i * 1.4f + 2.5f),
                new Vector3(9.6f, 0.12f, 0.12f), 1f);

        // Zone 3: dark office - abandoned desks.
        Desk(Corner(0, 5, -0.9f, 0.9f));
        Desk(Corner(1, 4, 0.9f, -0.9f));
        Chair(Corner(0, 4, -0.8f, -0.8f));
        Chair(Corner(1, 5, 0.7f, 0.9f));
        builder.Box(m.wood, Corner(0, 4, -0.5f, -0.3f) + Vector3.up * 0.06f, new Vector3(0.45f, 0.06f, 0.55f), 1f);

        // Zone 4: broadcast hall - speaker masts and hazard posts.
        foreach (Vector3 p in new[] { Corner(4, 5, -1, 1), Corner(5, 4, 1, -1) })
        {
            Solid(m.metal, p + Vector3.up * 2.6f, new Vector3(0.22f, 5.2f, 0.22f));
            builder.Box(m.black, p + new Vector3(0.35f, 5f, 0f), new Vector3(0.55f, 0.45f, 0.45f), 0f);
            builder.Box(m.black, p + new Vector3(-0.3f, 4.6f, 0.2f), new Vector3(0.45f, 0.38f, 0.38f), 0f);
        }
        Solid(m.wood, Corner(4, 4, -1, -1) + Vector3.up * 0.3f, new Vector3(1f, 0.6f, 0.7f));

        // Corridors: sparse furniture, stains, fallen tiles and hanging cables.
        for (int x = 0; x < Size; x++)
        for (int y = 0; y < Size; y++)
        {
            var cell = new Vector2Int(x, y);
            if (ZoneOf(maze, cell) >= 0) continue;
            double roll = random.NextDouble();
            float sx = random.Next(2) * 2 - 1, sz = random.Next(2) * 2 - 1;
            if (cell != maze.startCell && cell != maze.exitCell)
            {
                if (roll < 0.12) Desk(Corner(x, y, sx * 0.9f, sz));
                else if (roll < 0.22) Chair(Corner(x, y, sx, sz));
                else if (roll < 0.32)
                {
                    Solid(m.wood, Corner(x, y, sx, sz) + Vector3.up * 0.25f, new Vector3(0.6f, 0.5f, 0.6f));
                    Solid(m.wood, Corner(x, y, sx, sz) + Vector3.up * 0.65f, new Vector3(0.45f, 0.3f, 0.45f));
                }
                else if (roll < 0.38) // water cooler
                {
                    Solid(m.metal, Corner(x, y, sx, sz) + Vector3.up * 0.5f, new Vector3(0.4f, 1f, 0.4f));
                    builder.Box(m.lampOff, Corner(x, y, sx, sz) + Vector3.up * 1.2f, new Vector3(0.3f, 0.4f, 0.3f), 0f);
                }
                else if (roll < 0.46)
                {
                    Vector3 p = CellCenter(x, y) + new Vector3(sx * 1.2f, Height - 0.006f, sz * 1.2f);
                    builder.Quad(m.black, p + new Vector3(-0.6f, 0f, 0.6f), Vector3.right * 1.2f, Vector3.back * 1.2f, 0f, true);
                    builder.Box(m.black, p + new Vector3(0.2f, -0.45f, 0.1f), new Vector3(0.025f, 0.9f, 0.025f), 0f);
                }
            }
            if (random.NextDouble() < 0.5)
            {
                float w = 0.5f + (float)random.NextDouble() * 1.2f;
                Vector3 p = CellCenter(x, y) + new Vector3((float)random.NextDouble() * 2f - 1f, 0.006f,
                    (float)random.NextDouble() * 2f - 1f);
                builder.Quad(m.stain, p - new Vector3(w, 0f, w * 0.6f) * 0.5f, Vector3.right * w, Vector3.forward * w * 0.6f, 1f);
            }
        }

        // Warning marks on the floor in front of every monster room door.
        foreach (Edge e in Edges(maze))
        {
            if (!e.opening) continue;
            int a = ZoneOf(maze, e.a), b = ZoneOf(maze, e.b);
            if ((a < 0) == (b < 0)) continue;
            Vector3 outward = a < 0 ? e.normalToA : -e.normalToA;
            for (int i = -1; i <= 1; i++)
            {
                Vector3 p = e.centre + outward * 0.55f + e.along * (i * 0.45f) + Vector3.up * 0.012f;
                builder.Quad(m.blood, p + new Vector3(-0.13f, 0f, -0.13f), Vector3.right * 0.26f, Vector3.forward * 0.26f, 0f, true);
                builder.Quad(m.black, p + new Vector3(-0.03f, 0.002f, -0.07f), Vector3.right * 0.06f, Vector3.forward * 0.14f, 0f, true);
            }
        }
    }

    private static void BuildSigns(BackroomsMaze maze, Transform level)
    {
        // A sign above every entrance of a monster room, readable from the corridor.
        Transform signs = Child(level, "Signs");
        foreach (Edge e in Edges(maze))
        {
            if (!e.opening) continue;
            int a = ZoneOf(maze, e.a), b = ZoneOf(maze, e.b);
            if ((a < 0) == (b < 0)) continue;
            int zone = Mathf.Max(a, b);
            Vector3 outward = a < 0 ? e.normalToA : -e.normalToA;
            WorldTourMeshBuilder.Text(signs, "Sign_Zone" + (zone + 1),
                $"{zone + 1}  {maze.zones[zone].title}",
                e.centre + outward * (Thickness * 0.5f + 0.02f) + Vector3.up * 3.02f,
                Quaternion.LookRotation(-outward), 0.028f, new Color(0.35f, 0.03f, 0.02f));
        }
    }

    // ------------------------------------------------------------------ monsters

    private static BackroomsMonster[] BuildMonsters(BackroomsMaze maze, Transform level)
    {
        var result = new BackroomsMonster[Monsters.Length];
        for (int i = 0; i < Monsters.Length; i++)
        {
            MonsterSpec spec = Monsters[i];
            BackroomsMaze.Zone zone = maze.zones[i];
            var root = new GameObject(spec.name);
            root.transform.SetParent(level, false);
            root.transform.position = (maze.CellCenter(zone.min) + maze.CellCenter(zone.min + zone.size - Vector2Int.one)) * 0.5f;
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Transform body = Child(root.transform, "Body");

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.model);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(source, root.scene);
            visual.name = spec.name + "_Visual";
            visual.transform.SetParent(body, false);

            foreach (Collider c in visual.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (Camera c in visual.GetComponentsInChildren<Camera>(true)) c.gameObject.SetActive(false);
            foreach (Light c in visual.GetComponentsInChildren<Light>(true)) c.enabled = false;

            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(spec.model).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview"));
            Animator animator = null;
            bool legsFromClip = false;
            if (clip != null)
            {
                legsFromClip = ClipMovesLegs(visual, clip);
                animator = visual.GetComponent<Animator>();
                if (animator == null) animator = visual.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                animator.runtimeAnimatorController = Controller(spec.name, clip);
                clip.SampleAnimation(visual, 0f);
            }

            FitToHeight(visual, root.transform, spec.height);
            if (spec.kind == BackroomsMonster.Kind.Bacteria) Darken(visual);
            if (spec.kind == BackroomsMonster.Kind.SirenHead) Optimise(visual);
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                if (r is SkinnedMeshRenderer skinned)
                {
                    skinned.updateWhenOffscreen = false;
                    skinned.quality = SkinQuality.Bone2;
                }
            }

            var audio = root.AddComponent<BackroomsMonsterAudio>();
            audio.Configure(spec.sound, spec.range, spec.vocals);
            var monster = root.AddComponent<BackroomsMonster>();
            monster.Configure(spec.kind, i, maze, body, animator, !legsFromClip || spec.kind == BackroomsMonster.Kind.Smiler, spec.walk, spec.chase,
                spec.sight, spec.keep, spec.stride);
            result[i] = monster;
            Debug.Log($"Backrooms monster {spec.name}: clip={(clip != null ? clip.name : "none")}, " +
                      $"legsFromClip={legsFromClip}");
        }
        return result;
    }

    /// <summary>True when the imported clip already swings the thighs (a real walk cycle).</summary>
    private static bool ClipMovesLegs(GameObject visual, AnimationClip clip)
    {
        Transform thigh = visual.GetComponentsInChildren<Transform>(true).FirstOrDefault(t =>
            t.name.Contains("LeftUpLeg") || t.name.StartsWith("CATRigLLeg1_"));
        if (thigh == null) return false;
        clip.SampleAnimation(visual, 0f);
        Quaternion start = thigh.localRotation;
        float most = 0f;
        for (int i = 1; i <= 8; i++)
        {
            clip.SampleAnimation(visual, clip.length * i / 8f);
            most = Mathf.Max(most, Quaternion.Angle(start, thigh.localRotation));
        }
        Debug.Log($"Clip '{clip.name}' moves {thigh.name} by {most:F1} degrees.");
        return most > 15f;
    }

    private static AnimatorController Controller(string name, AnimationClip source)
    {
        string folder = Generated + "/Animation";
        WorldTourMeshBuilder.EnsureFolder(folder);
        string clipPath = folder + "/" + name + "_Loop.anim";
        AssetDatabase.DeleteAsset(clipPath);
        AnimationClip loop = UnityEngine.Object.Instantiate(source);
        loop.name = name + "_Loop";
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(loop);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(loop, settings);
        AssetDatabase.CreateAsset(loop, clipPath);

        string path = folder + "/" + name + ".controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = "AnimSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f
        });
        AnimatorState state = controller.layers[0].stateMachine.AddState("Clip");
        state.motion = loop;
        state.speedParameterActive = true;
        state.speedParameter = "AnimSpeed";
        return controller;
    }

    private static Bounds VertexBounds(GameObject visual)
    {
        var bounds = new Bounds();
        bool first = true;
        void Add(Vector3 p)
        {
            if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
            else bounds.Encapsulate(p);
        }
        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
            {
                // Skin by hand: BakeMesh scale conventions differ between these rigs.
                Transform[] bones = skinned.bones;
                Matrix4x4[] bind = skinned.sharedMesh.bindposes;
                BoneWeight[] weights = skinned.sharedMesh.boneWeights;
                Vector3[] vertices = skinned.sharedMesh.vertices;
                if (weights.Length != vertices.Length) continue;
                var pose = new Matrix4x4[bind.Length];
                for (int i = 0; i < bind.Length; i++)
                    pose[i] = i < bones.Length && bones[i] != null ? bones[i].localToWorldMatrix * bind[i] : Matrix4x4.identity;
                for (int i = 0; i < vertices.Length; i++)
                {
                    BoneWeight w = weights[i];
                    Vector3 p = pose[w.boneIndex0].MultiplyPoint3x4(vertices[i]) * w.weight0;
                    if (w.weight1 > 0f) p += pose[w.boneIndex1].MultiplyPoint3x4(vertices[i]) * w.weight1;
                    if (w.weight2 > 0f) p += pose[w.boneIndex2].MultiplyPoint3x4(vertices[i]) * w.weight2;
                    if (w.weight3 > 0f) p += pose[w.boneIndex3].MultiplyPoint3x4(vertices[i]) * w.weight3;
                    Add(p / (w.weight0 + w.weight1 + w.weight2 + w.weight3));
                }
            }
            else if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
            {
                foreach (Vector3 v in filter.sharedMesh.vertices)
                    Add(renderer.transform.localToWorldMatrix.MultiplyPoint3x4(v));
            }
        }
        if (first) throw new InvalidOperationException("Monster model has no mesh: " + visual.name);
        return bounds;
    }

    private static void FitToHeight(GameObject visual, Transform root, float height)
    {
        Bounds bounds = VertexBounds(visual);
        visual.transform.localScale *= height / bounds.size.y;
        bounds = VertexBounds(visual);
        Vector3 correction = root.position - bounds.center;
        correction.y = root.position.y - bounds.min.y;
        visual.transform.position += correction;
        PrefabUtility.RecordPrefabInstancePropertyModifications(visual.transform);
    }

    private static void Darken(GameObject visual)
    {
        // The FBX references textures that were never committed; the creature is near-black.
        string path = MaterialsFolder + "/Backrooms_Bacteria_Skin.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = new Color(0.055f, 0.045f, 0.038f);
        material.SetFloat("_Glossiness", 0.45f);
        material.SetFloat("_Metallic", 0.1f);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterials = r.sharedMaterials.Select(_ => material).ToArray();
    }

    /// <summary>Lighter copies of very dense skinned meshes (vertex clustering). Source files stay untouched.</summary>
    private static void Optimise(GameObject visual)
    {
        var skinned = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        int before = skinned.Sum(s => s.sharedMesh.triangles.Length / 3);
        if (before <= 45000) return;
        string path = Generated + "/SirenHead_Quest.asset";
        AssetDatabase.DeleteAsset(path);
        Mesh container = null;
        int after = 0;
        foreach (SkinnedMeshRenderer renderer in skinned)
        {
            Mesh source = renderer.sharedMesh;
            // Grid fineness relative to the whole model; small props keep their detail.
            float cell = source.triangles.Length / 3 > 9000 ? Mathf.Max(0.0001f, source.bounds.size.magnitude) / 62f : 0f;
            Mesh mesh = cell > 0f ? Cluster(source, cell) : UnityEngine.Object.Instantiate(source);
            mesh.name = source.name + "_Quest";
            after += mesh.triangles.Length / 3;
            if (container == null) { container = mesh; AssetDatabase.CreateAsset(mesh, path); }
            else AssetDatabase.AddObjectToAsset(mesh, container);
            renderer.sharedMesh = mesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        Debug.Log($"Siren Head triangles {before} -> {after} (generated copy).");
    }

    private static Mesh Cluster(Mesh source, float cell)
    {
        Vector3[] v = source.vertices, n = source.normals;
        Vector2[] uv = source.uv;
        BoneWeight[] weights = source.boneWeights;
        var map = new int[v.Length];
        var lookup = new Dictionary<(Vector3Int, Vector3Int, Vector2Int, int), int>();
        var keep = new List<int>();
        for (int i = 0; i < v.Length; i++)
        {
            var key = (
                Vector3Int.FloorToInt(v[i] / cell),
                n.Length > 0 ? Vector3Int.RoundToInt(n[i]) : Vector3Int.zero,
                uv.Length > 0 ? Vector2Int.FloorToInt(uv[i] * 24f) : Vector2Int.zero,
                weights.Length > 0 ? weights[i].boneIndex0 : 0);
            if (!lookup.TryGetValue(key, out int index))
            {
                lookup[key] = index = keep.Count;
                keep.Add(i);
            }
            map[i] = index;
        }

        var mesh = new Mesh();
        if (keep.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.vertices = keep.Select(i => v[i]).ToArray();
        if (n.Length > 0) mesh.normals = keep.Select(i => n[i]).ToArray();
        if (uv.Length > 0) mesh.uv = keep.Select(i => uv[i]).ToArray();
        if (source.tangents.Length > 0) { Vector4[] t = source.tangents; mesh.tangents = keep.Select(i => t[i]).ToArray(); }
        if (weights.Length > 0) mesh.boneWeights = keep.Select(i => weights[i]).ToArray();
        mesh.bindposes = source.bindposes;

        var triangles = new List<int>();
        int[] src = source.triangles;
        for (int i = 0; i < src.Length; i += 3)
        {
            int a = map[src[i]], b = map[src[i + 1]], c = map[src[i + 2]];
            if (a != b && b != c && a != c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }
        }
        mesh.SetTriangles(triangles, 0);
        mesh.bounds = source.bounds;
        return mesh;
    }

    // ------------------------------------------------------------------ gameplay objects

    private static void BuildGameplay(Scene scene, BackroomsMaze maze, Transform level, Transform rig, Camera head,
        Materials m, BackroomsMonster[] monsters, Transform colliders)
    {
        // Exit door on the north wall of the exit cell.
        var exit = Child(level, "Backrooms_Exit_Door").gameObject;
        exit.transform.position = maze.CellCenter(maze.exitCell) + Vector3.forward * (Cell * 0.5f - Thickness * 0.5f - 0.05f);

        Mesh panelMesh = SaveMesh(WorldTourMeshBuilder.PanelMesh(1.6f, 2.4f), Generated + "/Exit_Panel.asset");
        var door = new GameObject("Exit_Door_Panel", typeof(MeshFilter), typeof(MeshRenderer));
        door.transform.SetParent(exit.transform, false);
        door.transform.localPosition = new Vector3(0f, 1.2f, -0.02f);
        door.GetComponent<MeshFilter>().sharedMesh = panelMesh;
        door.GetComponent<MeshRenderer>().sharedMaterial = m.door;

        foreach ((string name, Vector3 position, Vector3 size) in new[]
        {
            ("Exit_Frame_Left", new Vector3(-0.92f, 1.3f, -0.08f), new Vector3(0.2f, 2.6f, 0.2f)),
            ("Exit_Frame_Right", new Vector3(0.92f, 1.3f, -0.08f), new Vector3(0.2f, 2.6f, 0.2f)),
            ("Exit_Frame_Top", new Vector3(0f, 2.56f, -0.08f), new Vector3(2.04f, 0.2f, 0.2f)),
        })
        {
            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = name;
            frame.transform.SetParent(exit.transform, false);
            frame.transform.localPosition = position;
            frame.transform.localScale = size;
            UnityEngine.Object.DestroyImmediate(frame.GetComponent<Collider>());
            frame.GetComponent<MeshRenderer>().sharedMaterial = m.black;
            // Built-in cubes have no vertex colours, so use the lit-independent lamp tint.
            frame.GetComponent<MeshRenderer>().enabled = false;
            var visible = new GameObject(name + "_Face", typeof(MeshFilter), typeof(MeshRenderer));
            visible.transform.SetParent(exit.transform, false);
            visible.transform.localPosition = position + Vector3.back * 0.11f;
            visible.GetComponent<MeshFilter>().sharedMesh =
                SaveMesh(WorldTourMeshBuilder.PanelMesh(size.x, size.y), Generated + "/" + name + ".asset");
            visible.GetComponent<MeshRenderer>().sharedMaterial = m.black;
            UnityEngine.Object.DestroyImmediate(frame);
        }
        WorldTourMeshBuilder.Text(exit.transform, "Exit_Label", "EXIT", new Vector3(0f, 2.88f, -0.05f),
            Quaternion.identity, 0.06f, new Color(0.35f, 1f, 0.5f));

        var blocker = new GameObject("Exit_Blocker").AddComponent<BoxCollider>();
        blocker.transform.SetParent(exit.transform, false);
        blocker.transform.localPosition = new Vector3(0f, 1.3f, -0.06f);
        blocker.size = new Vector3(2.1f, 2.6f, 0.12f);

        TextMesh hint = WorldTourMeshBuilder.Text(exit.transform, "Backrooms_Back_Prompt",
            "WALK INTO THE DOOR\nTO RETURN TO THE HUB", new Vector3(0f, 1.75f, -0.12f), Quaternion.identity,
            0.018f, Color.white);
        hint.gameObject.SetActive(false);

        // Progress, trail, map and counter.
        var gameplay = Child(level, "Gameplay").gameObject;
        TextMesh counter = WorldTourMeshBuilder.Text(gameplay.transform, "Backrooms_Counter",
            "MONSTERS ENCOUNTERED: 0/4", new Vector3(0f, 1.1f, -13.3f), Quaternion.identity, 0.011f,
            new Color(1f, 0.95f, 0.8f));

        var encounters = gameplay.AddComponent<BackroomsEncounters>();
        encounters.Configure(maze, monsters, blocker, door.GetComponent<MeshRenderer>(), null, counter);

        BackroomsExitInteraction interaction = exit.AddComponent<BackroomsExitInteraction>();
        var serialized = new SerializedObject(interaction);
        serialized.FindProperty("playerRoot").objectReferenceValue = rig;
        serialized.FindProperty("headTransform").objectReferenceValue = head.transform;
        serialized.FindProperty("promptRoot").objectReferenceValue = hint.transform;
        serialized.FindProperty("encounters").objectReferenceValue = encounters;
        serialized.FindProperty("activationDistance").floatValue = 1.0f;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var trail = Child(level, "Trail").gameObject.AddComponent<BackroomsTrail>();
        trail.Configure(maze, encounters, SaveMesh(ArrowMesh(), Generated + "/Trail_Arrow.asset"), m.blood);

        var panel = Child(gameplay.transform, "Backrooms_WristMap");
        var screen = new GameObject("Map_Screen", typeof(MeshFilter), typeof(MeshRenderer));
        screen.transform.SetParent(panel, false);
        screen.GetComponent<MeshFilter>().sharedMesh =
            SaveMesh(WorldTourMeshBuilder.PanelMesh(0.24f, 0.24f), Generated + "/Map_Panel.asset");
        screen.GetComponent<MeshRenderer>().sharedMaterial = WorldTourMeshBuilder.Material(
            MaterialsFolder, "Backrooms_Map", "VRWorldTour/VertexLit",
            WorldTourMeshBuilder.Texture(TextureFolder + "White.png"), Color.white);
        WorldTourMeshBuilder.Text(panel, "Map_Title", "LEVEL 0", new Vector3(0f, 0.14f, 0f), Quaternion.identity,
            0.004f, new Color(1f, 0.92f, 0.6f));
        WorldTourMeshBuilder.Text(panel, "Map_Legend",
            "YELLOW you   GREEN start   RED exit (locked)\nBLUE monster room   BRIGHT explored   Y / M close",
            new Vector3(0f, -0.145f, 0f), Quaternion.identity, 0.0021f, Color.white);

        Transform leftHand = rig.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "LeftHandAnchor");
        var map = gameplay.AddComponent<BackroomsMap>();
        map.Configure(maze, encounters, panel, screen.GetComponent<MeshRenderer>(), leftHand);
    }

    /// <summary>Flat chevron pointing +Z with two drips, lying on the floor.</summary>
    private static Mesh ArrowMesh()
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        void Poly(params Vector2[] p)
        {
            int first = vertices.Count;
            foreach (Vector2 q in p) vertices.Add(new Vector3(q.x, 0f, q.y));
            for (int i = 1; i + 1 < p.Length; i++)
            {
                triangles.Add(first); triangles.Add(first + i); triangles.Add(first + i + 1);
            }
        }
        // Clockwise seen from above so the faces point up.
        Poly(new Vector2(-0.26f, -0.12f), new Vector2(-0.26f, 0.04f), new Vector2(0f, 0.26f), new Vector2(0f, 0.08f));
        Poly(new Vector2(0f, 0.08f), new Vector2(0f, 0.26f), new Vector2(0.26f, 0.04f), new Vector2(0.26f, -0.12f));
        Poly(new Vector2(-0.05f, -0.34f), new Vector2(-0.035f, -0.12f), new Vector2(0.03f, -0.14f), new Vector2(0.015f, -0.36f));
        Poly(new Vector2(0.07f, -0.5f), new Vector2(0.075f, -0.44f), new Vector2(0.125f, -0.45f), new Vector2(0.12f, -0.51f));
        var mesh = new Mesh { name = "Trail_Arrow" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.colors = vertices.Select(_ => new Color(1f, 1f, 1f, 0f)).ToArray();
        mesh.uv = vertices.Select(v => new Vector2(v.x, v.z)).ToArray();
        mesh.RecalculateNormals();
        return mesh;
    }

    private static Mesh SaveMesh(Mesh mesh, string path)
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static Transform Child(Transform parent, string name)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    private static Vector3 CellCenter(int x, int y) =>
        new Vector3((x - (Size - 1) * 0.5f) * Cell, 0f, (y - (Size - 1) * 0.5f) * Cell);

    private static Transform FindTransform(Scene scene, string name) =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == name);

    private static Camera FindHead(Scene scene) =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true))
            .FirstOrDefault(c => c.gameObject.name == "CenterEyeAnchor");

    private static T[] FindAll<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true))
            .Where(component => component != null).ToArray();
}
