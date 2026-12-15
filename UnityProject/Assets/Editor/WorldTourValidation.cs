using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Read-only checks of every scene in the Build Profile: missing scripts, broken prefabs, missing materials.</summary>
public static class WorldTourValidation
{
    [MenuItem("VR World Tour/Validate All Scenes")]
    public static void ValidateAllScenes()
    {
        var report = new StringBuilder();
        int problems = 0;
        foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
        {
            report.AppendLine($"=== {entry.path} enabled={entry.enabled}");
            Scene scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();
            int missingScripts = 0, missingPrefabs = 0, badMaterials = 0;
            foreach (Transform t in all)
            {
                int m = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (m > 0) { missingScripts += m; report.AppendLine("  missing script on " + PathOf(t)); }
                if (PrefabUtility.IsPrefabAssetMissing(t.gameObject)) { missingPrefabs++; report.AppendLine("  missing prefab " + PathOf(t)); }
                var renderer = t.GetComponent<Renderer>();
                if (renderer != null && !(renderer is ParticleSystemRenderer) &&
                    renderer.sharedMaterials.Any(x => x == null || x.shader == null || x.shader.name == "Hidden/InternalErrorShader"))
                { badMaterials++; report.AppendLine("  bad material on " + PathOf(t)); }
            }
            int listeners = all.Count(t => t.GetComponent<AudioListener>() != null);
            int cameras = all.Count(t => t.GetComponent<Camera>() != null);
            report.AppendLine($"  objects={all.Count} missingScripts={missingScripts} missingPrefabs={missingPrefabs} badMaterials={badMaterials} listeners={listeners} cameras={cameras}");
            problems += missingScripts + missingPrefabs + badMaterials;

            foreach (GameObject root in scene.GetRootGameObjects())
                Dump(root.transform, 0, report, 3);
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/validation.txt", report.ToString());
        Debug.Log($"WORLDTOUR_VALIDATION problems={problems} (details in Logs/validation.txt)");
    }

    private static void Dump(Transform t, int depth, StringBuilder sb, int maxDepth)
    {
        var comps = t.GetComponents<Component>().Where(c => c != null && !(c is Transform))
            .Select(c => c.GetType().Name);
        sb.AppendLine($"{new string(' ', 4 + depth * 2)}{t.name} {Round(t.position)} [{string.Join(",", comps)}]{(t.gameObject.activeSelf ? "" : " OFF")}");
        if (depth >= maxDepth) return;
        int shown = 0;
        var seen = new Dictionary<string, int>();
        foreach (Transform child in t)
        {
            string key = System.Text.RegularExpressions.Regex.Replace(child.name, "[0-9_]+$", "");
            seen.TryGetValue(key, out int n);
            seen[key] = n + 1;
            if (n < 2 && shown++ < 40) Dump(child, depth + 1, sb, maxDepth);
        }
    }

    private static string Round(Vector3 v) => $"({v.x:0.##},{v.y:0.##},{v.z:0.##})";

    private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
}
