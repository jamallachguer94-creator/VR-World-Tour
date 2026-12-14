using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Second pass over the portal hub built by <see cref="WorldTourPortalHubSetup"/>: clearer layout,
/// real destination names, signs, landmarks and portal sounds. Portals keep their indices and Meta
/// ray cards. Safe to run again. Run it after "Create 3D Portal Hub".
/// </summary>
public static class WorldTourHubPolish
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string DecorName = "VRWorldTour_HubDecor";
    private const string Materials = "Assets/VRWorldTour/Generated/Materials";
    private const string Textures = "Assets/VRWorldTour/Art/Backrooms/";
    private const float PortalRadius = 12.5f;
    private const float FirstAngle = -75f;
    private const float AngleStep = 25f;

    private static readonly (string name, string summary, string details, Color color)[] Destinations =
    {
        ("NASA SPACEWALK", "Astronaut training and spacewalk  |  360 video",
            "Follow astronaut training and step outside for a space walk with NASA.", new Color(0.25f, 0.65f, 1f)),
        ("SWISS TRAIN", "Luzern - Interlaken Express  |  360 video",
            "Ride the Luzern-Interlaken Express through the Swiss landscape.", new Color(0.3f, 0.95f, 0.65f)),
        ("THE BACKROOMS", "Meet four creatures, find the exit  |  interactive",
            "Walk the yellow maze, follow the red trail, meet all four creatures, then leave by the exit door.",
            new Color(0.95f, 0.82f, 0.25f)),
        ("BBC SPACEWALK", "Outside the space station  |  360 video",
            "A space walk in 360 degrees, produced by the BBC.", new Color(0.6f, 0.55f, 1f)),
        ("KRUSTY KRAB", "A tour of the Krusty Krab  |  360 video",
            "Take a 360 degree tour of SpongeBob's Krusty Krab.", new Color(1f, 0.55f, 0.3f)),
        ("GRANNY VR", "Horror house  |  360 video",
            "A horror experience seen from inside. Jump scares included.", new Color(1f, 0.3f, 0.35f)),
        ("ANITKABIR", "Ankara, Turkiye  |  360 panorama",
            "A 360 degree visit of Anitkabir, the mausoleum of Ataturk in Ankara.", new Color(0.95f, 0.95f, 0.95f)),
    };

    [MenuItem("VR World Tour/Polish Portal Hub")]
    public static void Polish()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        WorldTourPortalButton[] buttons = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<WorldTourPortalButton>(true))
            .OrderBy(b => b.experienceIndex).ToArray();
        if (buttons.Length != Destinations.Length || buttons.Any(b => b.portalVisual == null))
            throw new InvalidOperationException("Expected seven portals. Run 'Create 3D Portal Hub' first.");

        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == DecorName) UnityEngine.Object.DestroyImmediate(root);
        var decor = new GameObject(DecorName).transform;
        SceneManager.MoveGameObjectToScene(decor.gameObject, scene);

        for (int i = 0; i < buttons.Length; i++) ArrangePortal(buttons[i], i, decor);
        BuildLandmarks(decor);
        BuildSigns(decor);
        SkinArchitecture(scene);

        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (var locomotion in root.GetComponentsInChildren<WorldTourHubLocomotion>(true))
        {
            // Floor-level tracking gives the real eye height; an extra offset would inflate it.
            var serialized = new SerializedObject(locomotion);
            serialized.FindProperty("trackingSpaceHeightOffset").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Portal hub polished.");
    }

    private static void ArrangePortal(WorldTourPortalButton button, int index, Transform decor)
    {
        var destination = Destinations[index];
        Transform portal = button.portalVisual.transform;
        float angle = FirstAngle + index * AngleStep;
        Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

        // Keep each portal's facing relative to the centre, wherever it stood before.
        float oldAngle = Mathf.Atan2(portal.position.x, portal.position.z) * Mathf.Rad2Deg;
        portal.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(oldAngle, angle), Vector3.up) * portal.rotation;
        portal.position = new Vector3(direction.x * PortalRadius, portal.position.y, direction.z * PortalRadius);

        Transform old = portal.Find("Portal_Extras");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var extras = new GameObject("Portal_Extras").transform;
        extras.SetParent(portal, false);

        Transform title = portal.Find("ThreeD_Gate_Name");
        float titleHeight = title != null ? title.localPosition.y : 3.2f;
        float front = title != null ? title.localPosition.z : 0.6f;
        if (title != null)
        {
            TextMesh mesh = title.GetComponent<TextMesh>();
            mesh.text = destination.name;
            mesh.color = destination.color;
            title.localPosition = new Vector3(0f, titleHeight, front);
        }
        WorldTourMeshBuilder.Text(extras, "Portal_Summary", destination.summary,
            new Vector3(0f, titleHeight - 0.28f, front), Quaternion.Euler(0f, 180f, 0f), 0.016f, Color.white);

        TextMesh prompt = WorldTourMeshBuilder.Text(extras, "Portal_Prompt", " ",
            new Vector3(0f, 0.8f, front + 0.55f), Quaternion.Euler(0f, 180f, 0f), 0.014f, Color.white);

        button.prompt = prompt;
        button.autoEnterDistance = 1.7f;
        button.dwellSeconds = 1.5f;
        button.promptDistance = 4f;
        EditorUtility.SetDirty(button);

        foreach (Text label in button.GetComponentsInChildren<Text>(true))
        {
            if (label.name == "PaperTitle") label.text = destination.name;
            else if (label.name == "WorldDescription") label.text = destination.details;
            else if (label.name == "PaperFooter") label.text = "WALK INTO THE PORTAL TO ENTER";
            EditorUtility.SetDirty(label);
        }

        var hum = new GameObject("Portal_Hum").AddComponent<AudioSource>();
        hum.transform.SetParent(extras, false);
        hum.transform.localPosition = Vector3.up * 1.5f;
        hum.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/VRWorldTour/Resources/Backrooms/portal_idle.wav");
        hum.loop = true;
        hum.playOnAwake = true;
        hum.spatialBlend = 1f;
        hum.rolloffMode = AudioRolloffMode.Linear;
        hum.minDistance = 1f;
        hum.maxDistance = 6f;
        hum.volume = 0.3f;
        hum.pitch = 0.85f + index * 0.06f;
        hum.dopplerLevel = 0f;

        // Coloured runway and platform lead the eye from the centre to each gate.
        Material glow = Glow("Hub_Runway_" + (index + 1), destination.color * 0.75f);
        for (float d = 4.5f; d < PortalRadius - 1.6f; d += 1.1f)
            Primitive(decor, PrimitiveType.Cube, "Runway", direction * d + Vector3.up * 0.012f,
                Quaternion.Euler(0f, angle, 0f), new Vector3(0.12f, 0.012f, 0.6f), glow);
        for (int k = 0; k < 24; k++)
        {
            float a = k * 15f;
            Vector3 offset = Quaternion.Euler(0f, a, 0f) * Vector3.forward * 1.7f;
            Primitive(decor, PrimitiveType.Cube, "Platform_Ring", direction * PortalRadius + offset + Vector3.up * 0.012f,
                Quaternion.Euler(0f, a, 0f), new Vector3(0.36f, 0.012f, 0.07f), glow);
        }
    }

    private static void BuildLandmarks(Transform decor)
    {
        // A slowly turning armillary globe high above the centre.
        var globe = new GameObject("Hub_Globe").transform;
        globe.SetParent(decor, false);
        globe.localPosition = new Vector3(0f, 7.2f, 6f);
        var float1 = globe.gameObject.AddComponent<WorldTourHubSpin>();
        float1.degreesPerSecond = new Vector3(0f, 6f, 0f);
        float1.bobHeight = 0.15f;

        Material ring = Glow("Hub_Globe_Ring", new Color(0.35f, 0.75f, 1f));
        Material gold = Glow("Hub_Globe_Gold", new Color(1f, 0.78f, 0.35f));
        for (int r = 0; r < 4; r++)
        {
            var orbit = new GameObject("Orbit_" + r).transform;
            orbit.SetParent(globe, false);
            orbit.localRotation = Quaternion.Euler(r == 3 ? 0f : 90f, r * 60f, 0f);
            for (int k = 0; k < 36; k++)
            {
                float a = k * 10f * Mathf.Deg2Rad;
                Primitive(orbit, PrimitiveType.Cube, "Segment",
                    new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.3f,
                    Quaternion.Euler(0f, -k * 10f, 0f), new Vector3(0.035f, 0.035f, 0.2f), r == 3 ? gold : ring);
            }
        }
        Primitive(globe, PrimitiveType.Sphere, "Core", Vector3.zero, Quaternion.identity, Vector3.one * 0.55f,
            Glow("Hub_Globe_Core", new Color(0.12f, 0.35f, 0.65f)));

        // Welcome disc at the spawn point.
        Material disc = Glow("Hub_Welcome_Ring", new Color(0.3f, 0.6f, 0.9f));
        for (int k = 0; k < 48; k++)
        {
            float a = k * 7.5f;
            Primitive(decor, PrimitiveType.Cube, "Welcome_Ring",
                Quaternion.Euler(0f, a, 0f) * Vector3.forward * 2.2f + Vector3.up * 0.012f,
                Quaternion.Euler(0f, a, 0f), new Vector3(0.22f, 0.012f, 0.05f), disc);
        }
    }

    private static void BuildSigns(Transform decor)
    {
        var signs = new GameObject("Hub_Signs").transform;
        signs.SetParent(decor, false);

        WorldTourMeshBuilder.Text(signs, "Project_Title", "VR WORLD TOUR",
            new Vector3(0f, 5.2f, 12f), Quaternion.identity, 0.13f, new Color(0.9f, 0.96f, 1f));
        WorldTourMeshBuilder.Text(signs, "Project_Subtitle", "Seven destinations  -  choose a portal",
            new Vector3(0f, 4.45f, 12f), Quaternion.identity, 0.045f, new Color(0.55f, 0.82f, 1f));

        Stand(signs, "Sign_Controls", -105f, "HOW TO MOVE",
            "Left stick: walk (click: sprint)\nRight stick: turn (click: snap / smooth)\n" +
            "Right controller A: teleport\nStand in a portal, or press trigger");
        Stand(signs, "Sign_About", 105f, "ABOUT",
            "A virtual reality world tour\nfor Meta Quest.\nSix 360 videos and one\ninteractive maze.");
    }

    private static void Stand(Transform parent, string name, float angle, string heading, string body)
    {
        var stand = new GameObject(name).transform;
        stand.SetParent(parent, false);
        Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
        stand.localPosition = direction * 3.2f;
        stand.localRotation = Quaternion.LookRotation(direction, Vector3.up);

        Material panel = Glow("Hub_Sign_Panel", new Color(0.05f, 0.08f, 0.14f));
        Material edge = Glow("Hub_Welcome_Ring", new Color(0.3f, 0.6f, 0.9f));
        Primitive(stand, PrimitiveType.Cube, "Board", new Vector3(0f, 1.4f, 0.05f), Quaternion.identity,
            new Vector3(1.7f, 1f, 0.05f), panel);
        Primitive(stand, PrimitiveType.Cube, "Edge", new Vector3(0f, 1.91f, 0.05f), Quaternion.identity,
            new Vector3(1.74f, 0.03f, 0.07f), edge);
        Primitive(stand, PrimitiveType.Cube, "Post", new Vector3(0f, 0.4f, 0.05f), Quaternion.identity,
            new Vector3(0.09f, 1.1f, 0.09f), edge);
        WorldTourMeshBuilder.Text(stand, "Heading", heading, new Vector3(0f, 1.72f, 0f), Quaternion.identity,
            0.022f, new Color(0.55f, 0.85f, 1f));
        WorldTourMeshBuilder.Text(stand, "Body", body, new Vector3(0f, 1.3f, 0f), Quaternion.identity,
            0.0125f, Color.white);
    }

    /// <summary>Textured copies of the hub floor and column materials; the originals stay.</summary>
    private static void SkinArchitecture(Scene scene)
    {
        Material floor = Textured("Hub_Floor_Polished", "Hub_Stone", new Color(0.55f, 0.62f, 0.75f), new Vector2(14f, 14f));
        Material column = Textured("Hub_Column_Polished", "Hub_Panel", new Color(0.55f, 0.65f, 0.85f), new Vector2(1f, 4f));
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.name == "Hub_Floor") renderer.sharedMaterial = floor;
            else if (renderer.name.IndexOf("Pilaster", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     renderer.name.IndexOf("Column", StringComparison.OrdinalIgnoreCase) >= 0)
                renderer.sharedMaterial = column;
        }
    }

    private static Material Textured(string name, string texture, Color color, Vector2 tiling)
    {
        Material material = WorldTourMeshBuilder.Material(Materials, name, "Standard",
            WorldTourMeshBuilder.Texture(Textures + texture + ".png"), color);
        material.mainTextureScale = tiling;
        material.SetFloat("_Glossiness", 0.35f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static readonly Dictionary<string, Material> GlowCache = new Dictionary<string, Material>();

    private static Material Glow(string name, Color color)
    {
        if (GlowCache.TryGetValue(name, out Material cached) && cached != null) return cached;
        color.a = 1f;
        Material material = WorldTourMeshBuilder.Material(Materials, name, "Unlit/Color", null, color);
        GlowCache[name] = material;
        return material;
    }

    private static void Primitive(Transform parent, PrimitiveType type, string name, Vector3 position,
        Quaternion rotation, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        go.transform.localScale = scale;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        GameObjectUtility.SetStaticEditorFlags(go, parent.GetComponent<WorldTourHubSpin>() != null ||
            parent.name.StartsWith("Orbit") ? 0 : StaticEditorFlags.BatchingStatic);
    }
}
