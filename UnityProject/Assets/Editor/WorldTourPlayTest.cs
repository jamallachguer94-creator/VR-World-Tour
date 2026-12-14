using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

/// <summary>
/// Desktop Play Mode smoke test of the whole loop, driven through the real locomotion code with a
/// virtual keyboard. Run from the menu, or in batch mode with
/// -executeMethod WorldTourPlayTest.Run (without -quit). Writes Logs/playtest.txt and screenshots.
/// </summary>
[InitializeOnLoad]
public static class WorldTourPlayTest
{
    private const string Flag = "WorldTourPlayTest.Running";
    private static readonly StringBuilder Report = new StringBuilder();
    private static readonly List<string> Errors = new List<string>();
    private static Keyboard keyboard;
    private static int failures;
    private static double deadline;

    static WorldTourPlayTest()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false)) Begin();
        };
    }

    [MenuItem("VR World Tour/Run Play Mode Smoke Test")]
    public static void Run()
    {
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        EditorApplication.EnterPlaymode();
    }

    private static void Begin()
    {
        Report.Clear();
        Errors.Clear();
        failures = 0;
        Application.logMessageReceived += OnLog;
        Application.targetFrameRate = 60;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard = InputSystem.AddDevice<Keyboard>();
        deadline = EditorApplication.timeSinceStartup + 420;
        EditorApplication.update += Watchdog;
        var host = UnityEngine.Object.FindAnyObjectByType<ExperienceSceneRouter>();
        if (host == null) { Check("router exists in MainMenu", false); Finish(); return; }
        host.StartCoroutine(Guard(Scenario()));
    }

    private static void Watchdog()
    {
        if (EditorApplication.timeSinceStartup < deadline) return;
        Check("finished before the time limit", false);
        Finish();
    }

    private static IEnumerator Guard(IEnumerator routine)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(routine);
        while (stack.Count > 0)
        {
            object current;
            try
            {
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                current = stack.Peek().Current;
            }
            catch (Exception exception)
            {
                Check("test ran without exception: " + exception, false);
                break;
            }
            if (current is IEnumerator inner) stack.Push(inner);
            else yield return current;
        }
        Finish();
    }

    private static void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            if (!stack.Contains("UnityEditor.Search")) Errors.Add(message.Split('\n')[0]);
        if (message.StartsWith("Backrooms encounter")) Report.AppendLine("      " + message);
    }

    private static void Check(string name, bool passed, string detail = "")
    {
        if (!passed) failures++;
        Report.AppendLine((passed ? "PASS  " : "FAIL  ") + name + (detail.Length > 0 ? "  (" + detail + ")" : ""));
        Flush();
    }

    private static void Flush()
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/playtest.txt", Report.ToString());
    }

    private static void Finish()
    {
        EditorApplication.update -= Watchdog;
        Application.logMessageReceived -= OnLog;
        foreach (var group in Errors.GroupBy(e => e).Take(20))
            Report.AppendLine($"ERRORLOG x{group.Count()}  {group.Key}");
        Report.AppendLine($"RESULT failures={failures}");
        Flush();
        SessionState.SetBool(Flag, false);
        Debug.Log("WORLDTOUR_PLAYTEST failures=" + failures);
        if (Application.isBatchMode) EditorApplication.Exit(failures == 0 ? 0 : 2);
        else EditorApplication.ExitPlaymode();
    }

    // ------------------------------------------------------------------ helpers

    private static Transform Rig => GameObject.Find("OVRCameraRig").transform;
    private static Transform Head => Camera.main.transform;

    private static void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

    private static IEnumerator Wait(float seconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end) yield return null;
    }

    private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    private static void Face(Vector3 point)
    {
        Vector3 wanted = point - Head.position;
        wanted.y = 0f;
        Vector3 current = Vector3.ProjectOnPlane(Head.forward, Vector3.up);
        if (wanted.sqrMagnitude < 0.01f) return;
        Rig.RotateAround(Head.position, Vector3.up, Vector3.SignedAngle(current, wanted, Vector3.up));
    }

    private static IEnumerator Walk(Vector3 target, float tolerance, float timeout, Func<bool> stop = null)
    {
        float end = Time.time + timeout;
        while (Time.time < end && Flat(Head.position, target) > tolerance && (stop == null || !stop()))
        {
            Face(target);
            Press(Key.W);
            yield return null;
        }
        Press();
        yield return null;
    }

    private static void Shot(string name, Vector3? lookAt = null)
    {
        Camera camera = Camera.main;
        Quaternion rotation = camera.transform.rotation;
        if (lookAt.HasValue) camera.transform.rotation = Quaternion.LookRotation(lookAt.Value - camera.transform.position);
        var target = new RenderTexture(1280, 800, 24);
        var previous = camera.targetTexture;
        float fov = camera.fieldOfView;
        camera.stereoTargetEye = StereoTargetEyeMask.None;
        camera.fieldOfView = 75f;
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
        image.Apply();
        Directory.CreateDirectory("Logs/Shots");
        File.WriteAllBytes("Logs/Shots/" + name + ".png", image.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = previous;
        camera.fieldOfView = fov;
        camera.stereoTargetEye = StereoTargetEyeMask.Both;
        camera.transform.rotation = rotation;
        UnityEngine.Object.Destroy(image);
        target.Release();
    }

    // ------------------------------------------------------------------ scenario

    private static IEnumerator Scenario()
    {
        yield return Wait(2f);
        yield return Hub();
        yield return Backrooms();
    }

    private static IEnumerator Hub()
    {
        var portals = UnityEngine.Object.FindObjectsByType<WorldTourPortalButton>(FindObjectsSortMode.None)
            .OrderBy(p => p.experienceIndex).ToArray();
        Check("hub has seven portals with indices 0-6",
            portals.Length == 7 && portals.Select(p => p.experienceIndex).SequenceEqual(Enumerable.Range(0, 7)));
        float closest = portals.SelectMany((a, i) => portals.Skip(i + 1)
            .Select(b => Flat(a.portalVisual.transform.position, b.portalVisual.transform.position))).DefaultIfEmpty(0f).Min();
        Check("portals are at least 4 m apart", closest >= 4f, $"closest {closest:F1} m");

        var controller = Rig.GetComponent<CharacterController>();
        float eye = Head.position.y - controller.bounds.min.y;
        Check("player stands on the hub floor", controller.isGrounded || Mathf.Abs(controller.bounds.min.y) < 0.4f,
            $"feet y={controller.bounds.min.y:F2}, eye height {eye:F2}");
        Check("no portal entered at spawn", SceneManager.GetActiveScene().name == "MainMenu");
        Shot("hub_spawn");

        // Walk to every portal from the middle without entering it.
        Vector3 spawn = Head.position;
        foreach (WorldTourPortalButton portal in portals)
        {
            Vector3 gate = portal.portalVisual.transform.position;
            Vector3 front = gate + (spawn - gate).normalized * 3f;
            yield return Walk(front, 0.4f, 12f);
            Check($"can walk up to portal {portal.experienceIndex + 1}", Flat(Head.position, front) < 0.6f,
                $"{Flat(Head.position, front):F2} m short");
            Face(gate);
            yield return null;
            if (portal.experienceIndex == 3) Shot("hub_portal", gate + Vector3.up * 1.6f);
            yield return Walk(spawn, 0.6f, 12f);
        }

        // Enter the Backrooms (portal 3) by walking into it and standing still.
        WorldTourPortalButton target = portals[2];
        Vector3 centre = target.portalVisual.transform.position;
        yield return Walk(centre + (spawn - centre).normalized * 3f, 0.4f, 12f);
        yield return Walk(centre, 1.3f, 8f);
        Face(centre);
        float end = Time.time + 20f;
        while (Time.time < end && SceneManager.GetActiveScene().name != "Experience03") yield return null;
        Check("standing in portal 3 loads Experience03", SceneManager.GetActiveScene().name == "Experience03");
        yield return Wait(7f);
    }

    private static IEnumerator Backrooms()
    {
        var maze = UnityEngine.Object.FindAnyObjectByType<BackroomsMaze>();
        var encounters = UnityEngine.Object.FindAnyObjectByType<BackroomsEncounters>();
        var monsters = UnityEngine.Object.FindObjectsByType<BackroomsMonster>(FindObjectsSortMode.None)
            .OrderBy(m => m.ZoneIndex).ToArray();
        var map = UnityEngine.Object.FindAnyObjectByType<BackroomsMap>();
        var trail = UnityEngine.Object.FindAnyObjectByType<BackroomsTrail>();
        Check("Backrooms has maze data, four monsters, map and trail",
            maze && encounters && map && trail && monsters.Length == 4);
        Check("one AudioListener and one rig",
            UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 1 &&
            UnityEngine.Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length == 1);
        Check("every cell is reachable from the start", Enumerable.Range(0, maze.size * maze.size)
            .All(i => maze.FindPath(maze.startCell, new Vector2Int(i % maze.size, i / maze.size)).Count > 0));
        Check("trail arrows are shown", trail.VisibleArrows > 0, trail.VisibleArrows + " arrows");
        Check("player spawns at the maze start, not at the hub pose",
            Flat(Head.position, maze.CellCenter(maze.startCell)) < 0.6f,
            $"{Flat(Head.position, maze.CellCenter(maze.startCell)):F2} m");
        Shot("backrooms_start");

        foreach (BackroomsMonster monster in monsters)
        {
            var renderers = monster.GetComponentsInChildren<Renderer>();
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            float off = Flat(b.center, monster.transform.position);
            Check($"{monster.name} has a visible life-size body", b.size.y > 1.6f && b.size.y < 7f && off < 1.5f,
                $"height {b.size.y:F2} m, offset {off:F2} m");
        }

        // Wall crossing watch for all monsters.
        var last = monsters.Select(m => maze.CellAt(m.transform.position)).ToArray();
        int crossings = 0;
        void Watch()
        {
            if (monsters[0] == null) return;
            for (int i = 0; i < monsters.Length; i++)
            {
                Vector2Int cell = maze.CellAt(monsters[i].transform.position);
                Vector2Int was = last[i];
                if (cell != was && !maze.Connected(was, cell) &&
                    !(maze.Connected(was, new Vector2Int(cell.x, was.y)) && maze.Connected(new Vector2Int(cell.x, was.y), cell)) &&
                    !(maze.Connected(was, new Vector2Int(was.x, cell.y)) && maze.Connected(new Vector2Int(was.x, cell.y), cell)))
                    crossings++;
                last[i] = cell;
            }
        }
        EditorApplication.update += Watch;

        // Walls stop the player.
        Vector3 start = Head.position;
        yield return Walk(start + Vector3.back * 6f, 0.2f, 3f);
        Check("south wall behind the start is solid", Mathf.Abs(Head.position.z - maze.CellCenter(maze.startCell).z) < 2.5f,
            $"z={Head.position.z:F2}");
        yield return Walk(maze.CellCenter(maze.startCell), 0.3f, 6f);

        Press(Key.M);
        yield return null;
        yield return null;
        Press();
        yield return Wait(0.4f);
        Check("M opens the map", map.IsOpen);
        Shot("backrooms_map");
        Press(Key.M);
        yield return null;
        yield return null;
        Press();
        yield return null;
        Check("M closes the map", !map.IsOpen);

        // The exit must be locked before any encounter.
        yield return Route(maze, maze.exitCell);
        Vector3 door = maze.CellCenter(maze.exitCell) + Vector3.forward * 2.4f;
        yield return Walk(door, 0.1f, 4f);
        yield return Wait(1f);
        Check("exit is locked before 4/4", SceneManager.GetActiveScene().name == "Experience03" && !encounters.Complete,
            $"{encounters.Count}/4");
        Check("locked door blocks the player", Head.position.z < door.z - 0.15f, $"z={Head.position.z:F2}");
        Shot("backrooms_exit_locked", door + Vector3.up * 1.3f);

        for (int zone = 0; zone < 4; zone++)
        {
            BackroomsMonster monster = monsters[zone];
            float travelled = monster.DistanceTravelled;
            if (!encounters.IsSeen(zone))
            {
                yield return Route(maze, maze.zones[zone].min);
                float end = Time.time + 25f;
                while (Time.time < end && !encounters.IsSeen(zone))
                {
                    Face(monster.transform.position);
                    yield return null;
                }
            }
            Check($"encounter {zone + 1} registers ({monster.name})", encounters.IsSeen(zone));
            Face(monster.transform.position);
            yield return Wait(1.2f);
            Face(monster.transform.position);
            Shot("monster_" + (zone + 1), monster.transform.position + Vector3.up * (zone == 3 ? 2.4f : 1.3f));
            yield return Wait(3f);
            var audio = monster.GetComponents<AudioSource>();
            Check($"{monster.name}: moves, has 3D audio", monster.DistanceTravelled > 0.3f && audio.Length == 3 &&
                audio.All(a => a.spatialBlend > 0.99f) && audio[0].clip != null,
                $"walked {monster.DistanceTravelled:F1} m, legs driven {monster.LimbCount}, {audio[0].clip?.name}");
        }

        Check("counter reaches 4/4 and exit unlocks", encounters.Complete, $"{encounters.Count}/4");
        yield return Route(maze, maze.exitCell);
        Shot("backrooms_exit_open", door + Vector3.up * 1.3f);
        EditorApplication.update -= Watch;
        Check("monsters never crossed a wall", crossings == 0, crossings + " crossings");

        yield return Walk(door, 0.1f, 6f, () => SceneManager.GetActiveScene().name != "Experience03");
        float limit = Time.time + 20f;
        while (Time.time < limit && SceneManager.GetActiveScene().name != "MainMenu") yield return null;
        Check("open exit returns to MainMenu", SceneManager.GetActiveScene().name == "MainMenu");
        yield return Wait(8f);
        Check("hub does not re-enter a portal after returning", SceneManager.GetActiveScene().name == "MainMenu");
        var savedPortal = UnityEngine.Object.FindObjectsByType<WorldTourPortalButton>(FindObjectsSortMode.None)
            .First(p => p.experienceIndex == 2);
        float distance = Flat(Head.position, savedPortal.portalVisual.transform.position);
        Check("player is back at the portal used to leave", distance < 2.2f, $"{distance:F2} m from portal 3");
        Vector3 before = Head.position;
        yield return Walk(Vector3.up * before.y, 0.5f, 3f);
        Check("locomotion works right after returning", Flat(before, Head.position) > 1f);
        Shot("hub_returned");
    }

    private static IEnumerator Route(BackroomsMaze maze, Vector2Int goal)
    {
        List<Vector2Int> path = maze.FindPath(maze.CellAt(Head.position), goal);
        foreach (Vector2Int cell in path)
        {
            Vector3 point = maze.CellCenter(cell);
            yield return Walk(point, 0.35f, 8f);
            if (Flat(Head.position, point) > 0.6f) Check("player reaches cell " + cell, false);
        }
    }
}
