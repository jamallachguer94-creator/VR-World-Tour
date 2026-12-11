using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WorldTourTriangularTripSetup
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string ModelPath = "Assets/VRWorldTour/Art/Transitions/TriangularTrip/triangular_trip.glb";
    private const string ClipPath = "Assets/VRWorldTour/Art/Transitions/TriangularTrip/TriangularTrip_Transition.anim";
    private const string ControllerPath = "Assets/VRWorldTour/Art/Transitions/TriangularTrip/TriangularTrip_Transition.controller";
    private const string ModelObjectName = "triangular_trip";
    private const string StateName = "TriangularTrip";

    // Verified directly from the embedded glTF animation sampler input accessors
    // in triangular_trip.glb: every sampler begins at 15.625 s and ends at 20.833 s.
    // Unity's imported AnimationClip exposes a 0 s timeline origin, so using the
    // raw curve minimum would include a long static lead-in in the 5.2 s transition.
    private const float AuthoredMotionStartSeconds = 15.625f;
    private const float AuthoredMotionEndSeconds = 20.833333f;

    [MenuItem("VR World Tour/Diagnose Triangular Trip Animation")]
    public static void Diagnose()
    {
        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            EditorUtility.DisplayDialog(
                "Triangular Trip diagnostics",
                "Open Assets/Scenes/MainMenu.unity first, then run this diagnostic again. " +
                "The diagnostic does not switch scenes or modify project assets.",
                "OK");
            return;
        }

        GameObject model = GameObject.Find(ModelObjectName);
        if (model == null)
        {
            EditorUtility.DisplayDialog(
                "Triangular Trip diagnostics",
                "No active GameObject named triangular_trip was found in MainMenu.",
                "OK");
            return;
        }

        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath)
            .OfType<AnimationClip>()
            .Where(c => c != null && !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Animator[] animators = model.GetComponentsInChildren<Animator>(true);
        Transform[] transforms = model.GetComponentsInChildren<Transform>(true);
        StringBuilder report = new StringBuilder();

        report.AppendLine("TRIANGULAR TRIP — NON-DESTRUCTIVE DIAGNOSTIC");
        report.AppendLine("Scene: " + ScenePath);
        report.AppendLine("Model root: " + model.name);
        report.AppendLine("Hierarchy Transform count: " + transforms.Length);
        report.AppendLine("Embedded AnimationClip count: " + clips.Length);
        report.AppendLine("Animator component count: " + animators.Length);

        if (animators.Length == 0)
            report.AppendLine("Animator root: NONE (the preparation command will add one to triangular_trip).");

        for (int i = 0; i < animators.Length; i++)
        {
            Animator animator = animators[i];
            report.AppendLine(
                "Animator[" + i + "] path: " + GetRelativePath(model.transform, animator.transform) +
                "; controller: " +
                (animator.runtimeAnimatorController != null
                    ? animator.runtimeAnimatorController.name
                    : "<none>"));
        }

        if (clips.Length == 0)
        {
            report.AppendLine("RESULT: FAIL — Unity exposes no AnimationClip sub-asset for this GLB.");
        }
        else
        {
            for (int i = 0; i < clips.Length; i++)
            {
                AnimationClip clip = clips[i];
                EditorCurveBinding[] floatBindings = AnimationUtility.GetCurveBindings(clip);
                EditorCurveBinding[] objectBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                int uniquePaths = floatBindings.Select(b => b.path)
                    .Concat(objectBindings.Select(b => b.path))
                    .Distinct()
                    .Count();

                report.AppendLine("");
                report.AppendLine("Clip[" + i + "]: " + clip.name);
                report.AppendLine("Length: " + clip.length.ToString("F3") + " s; frame rate: " + clip.frameRate.ToString("F3"));
                report.AppendLine("Float curves: " + floatBindings.Length +
                    "; object-reference curves: " + objectBindings.Length +
                    "; unique binding paths: " + uniquePaths);

                List<string> missing = FindMissingBindingPaths(model.transform, floatBindings, objectBindings);
                report.AppendLine("Paths resolved from triangular_trip root: " +
                    (uniquePaths - missing.Count) + "/" + uniquePaths);

                if (missing.Count > 0)
                {
                    report.AppendLine("Missing path examples:");
                    foreach (string item in missing.Take(16))
                        report.AppendLine("  - " + item);
                }

                if (animators.Length > 0)
                {
                    for (int a = 0; a < animators.Length; a++)
                    {
                        List<string> animatorMissing = FindMissingBindingPaths(
                            animators[a].transform,
                            floatBindings,
                            objectBindings);

                        report.AppendLine(
                            "Paths resolved from Animator[" + a + "] root: " +
                            (uniquePaths - animatorMissing.Count) + "/" + uniquePaths);
                    }
                }
            }

            report.AppendLine("");
            report.AppendLine("RESULT: Diagnostic only. No assets or scene objects were changed.");
        }

        string fullReport = report.ToString();
        Debug.Log(fullReport, model);
        EditorGUIUtility.systemCopyBuffer = fullReport;

        string summary = clips.Length == 0
            ? "No imported AnimationClip was found."
            : "Found " + clips.Length + " clip(s) and " +
              AnimationUtility.GetCurveBindings(clips[0]).Length +
              " float bindings in the first clip.";

        EditorUtility.DisplayDialog(
            "Triangular Trip diagnostic copied",
            summary + "\n\nThe full technical report was copied to the clipboard and written to the Unity Console. " +
            "No project assets or scene objects were modified.",
            "OK");
    }

    private static string GetRelativePath(Transform root, Transform target)
    {
        if (root == target)
            return "<model root>";

        List<string> names = new List<string>();
        Transform current = target;
        while (current != null && current != root)
        {
            names.Add(current.name);
            current = current.parent;
        }

        if (current != root)
            return "<outside model hierarchy>";

        names.Reverse();
        return string.Join("/", names);
    }

    [MenuItem("VR World Tour/Test Triangular Trip Passage (Play Mode)")]
    public static void TestPassageInPlayMode()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Triangular Trip passage preview",
                "Enter Play Mode in MainMenu first. Then run this command again. " +
                "The preview will animate the portal corridor without loading another scene.",
                "OK");
            return;
        }

        WorldTourSceneTransitionOverlay overlay =
            UnityEngine.Object.FindAnyObjectByType<WorldTourSceneTransitionOverlay>();

        if (overlay == null)
        {
            EditorUtility.DisplayDialog(
                "Triangular Trip passage preview",
                "No WorldTourSceneTransitionOverlay was found. Make sure MainMenu contains the ExperienceSceneRouter.",
                "OK");
            return;
        }

        if (overlay.IsManualPassageTestRunning)
        {
            EditorUtility.DisplayDialog(
                "Triangular Trip passage preview",
                "The isolated passage preview is already running.",
                "OK");
            return;
        }

        overlay.TestTriangularTripPassageInPlayMode();
    }

    [MenuItem("VR World Tour/Prepare Triangular Trip Animation (Sketchfab)")]
    public static void Prepare()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) ||
            !AssetDatabase.LoadMainAssetAtPath(ModelPath))
        {
            EditorUtility.DisplayDialog(
                "Triangular Trip setup",
                "MainMenu.unity or triangular_trip.glb could not be found. No changes were made.",
                "OK");
            return;
        }

        if (SceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject model = GameObject.Find(ModelObjectName);
        if (model == null)
        {
            EditorUtility.DisplayDialog(
                "Triangular Trip setup",
                "The MainMenu scene has no active GameObject named triangular_trip.",
                "OK");
            return;
        }

        AnimationClip source = AssetDatabase.LoadAllAssetsAtPath(ModelPath)
            .OfType<AnimationClip>()
            .Where(c => c != null && !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(c => c.length)
            .FirstOrDefault();

        if (source == null)
        {
            EditorUtility.DisplayDialog(
                "Triangular Trip setup",
                "Unity did not expose an AnimationClip from the GLB. Check the model Import Settings > Animation.",
                "OK");
            return;
        }

        if (!TryGetRange(source, out float start, out float end) || end - start < 0.25f)
        {
            EditorUtility.DisplayDialog(
                "Triangular Trip setup",
                "The imported Sketchfab clip has no usable animated key range. No generated assets were changed.",
                "OK");
            return;
        }

        EditorCurveBinding[] floatBindings = AnimationUtility.GetCurveBindings(source);
        EditorCurveBinding[] objectBindings = AnimationUtility.GetObjectReferenceCurveBindings(source);
        int bindingCount = floatBindings.Length + objectBindings.Length;

        if (bindingCount == 0)
        {
            EditorUtility.DisplayDialog(
                "Triangular Trip setup",
                "The imported clip contains no animation curve bindings. No generated assets were changed.",
                "OK");
            return;
        }

        Animator animator = model.GetComponent<Animator>();
        bool addedAnimator = false;
        if (animator == null)
        {
            animator = Undo.AddComponent<Animator>(model);
            addedAnimator = true;
        }

        List<string> missingPaths = FindMissingBindingPaths(
            model.transform,
            floatBindings,
            objectBindings);

        if (missingPaths.Count > 0)
        {
            if (addedAnimator)
                Undo.DestroyObjectImmediate(animator);

            string preview = string.Join("\n", missingPaths.Take(12));
            string suffix = missingPaths.Count > 12
                ? "\n… and " + (missingPaths.Count - 12) + " more."
                : string.Empty;

            EditorUtility.DisplayDialog(
                "Triangular Trip hierarchy mismatch",
                "Unity imported the animation, but " + missingPaths.Count +
                " animated hierarchy path(s) do not exist below the MainMenu model root. " +
                "The existing generated clip/controller were left untouched.\n\n" +
                preview + suffix +
                "\n\nDo not continue with the corridor effect until the GLB hierarchy and clip bindings match.",
                "OK");
            Debug.LogError(
                "Triangular Trip setup stopped: " + missingPaths.Count +
                " animation binding paths are missing. First paths: " + preview);
            return;
        }

        AnimationClip trimmed = TrimClip(source, start, end);
        trimmed.name = "TriangularTrip_Transition";

        AnimationClip transitionClip = SaveOrUpdateClip(trimmed);
        AnimatorController controller = LoadOrCreateController();
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState state = FindState(machine, StateName);

        if (state == null)
            state = machine.AddState(StateName);

        state.motion = transitionClip;
        state.speed = 1f;
        state.writeDefaultValues = true;
        machine.defaultState = state;

        Undo.RecordObject(animator, "Assign Sketchfab Triangular Trip animation");
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.enabled = true;

        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(transitionClip);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        int uniquePaths = floatBindings.Select(b => b.path)
            .Concat(objectBindings.Select(b => b.path))
            .Distinct()
            .Count();

        Debug.Log(
            "Triangular Trip animation prepared and hierarchy-validated. " +
            "Source: " + source.name +
            ", source range: " + start.ToString("F3") + "–" + end.ToString("F3") +
            " s, generated duration: " + transitionClip.length.ToString("F3") +
            " s, bindings: " + bindingCount + ", unique hierarchy paths: " + uniquePaths +
            ", missing paths: 0, Animator root: " + animator.transform.name + ".",
            model);

        EditorUtility.DisplayDialog(
            "Triangular Trip animation prepared",
            "The imported Sketchfab animation has been assigned to the MainMenu model.\n\n" +
            "Source range: " + start.ToString("F2") + "–" + end.ToString("F2") +
            " seconds\nGenerated clip: " + transitionClip.length.ToString("F2") +
            " seconds\nAnimation bindings checked: " + bindingCount +
            "\nMissing hierarchy paths: 0\n\n" +
            "The existing generated assets were updated safely; they were not deleted before validation. " +
            "MainMenu has been saved.\n\nNext: select triangular_trip and preview its Animation clip before testing scene transitions.",
            "OK");
    }

    private static List<string> FindMissingBindingPaths(
        Transform root,
        EditorCurveBinding[] floatBindings,
        EditorCurveBinding[] objectBindings)
    {
        HashSet<string> paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (EditorCurveBinding binding in floatBindings)
            paths.Add(binding.path ?? string.Empty);
        foreach (EditorCurveBinding binding in objectBindings)
            paths.Add(binding.path ?? string.Empty);

        List<string> missing = new List<string>();
        foreach (string path in paths)
        {
            if (ResolveBindingPath(root, path) == null)
                missing.Add(string.IsNullOrEmpty(path) ? "<model root>" : path);
        }

        missing.Sort(StringComparer.Ordinal);
        return missing;
    }

    private static Transform ResolveBindingPath(Transform root, string path)
    {
        if (root == null)
            return null;

        if (string.IsNullOrEmpty(path))
            return root;

        Transform result = root.Find(path);
        if (result != null)
            return result;

        // Some importers retain the scene-root name as the first path segment.
        string rootPrefix = root.name + "/";
        if (path.StartsWith(rootPrefix, StringComparison.Ordinal))
            return root.Find(path.Substring(rootPrefix.Length));

        return null;
    }

    private static AnimatorController LoadOrCreateController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        if (controller.layers == null || controller.layers.Length == 0)
            controller.AddLayer("Base Layer");

        return controller;
    }

    private static AnimatorState FindState(AnimatorStateMachine machine, string stateName)
    {
        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state != null && child.state.name == stateName)
                return child.state;
        }

        return null;
    }

    private static AnimationClip SaveOrUpdateClip(AnimationClip generated)
    {
        AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(generated, ClipPath);
            return generated;
        }

        // Preserve the existing asset GUID so any references elsewhere in the project remain valid.
        EditorUtility.CopySerialized(generated, existing);
        existing.name = "TriangularTrip_Transition";
        EditorUtility.SetDirty(existing);
        UnityEngine.Object.DestroyImmediate(generated);
        return existing;
    }

    private static bool TryGetRange(AnimationClip clip, out float start, out float end)
    {
        start = float.MaxValue;
        end = float.MinValue;
        bool found = false;

        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
            if (curve == null)
                continue;

            foreach (Keyframe key in curve.keys)
            {
                start = Mathf.Min(start, key.time);
                end = Mathf.Max(end, key.time);
                found = true;
            }
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
        {
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            if (keys == null)
                continue;

            foreach (ObjectReferenceKeyframe key in keys)
            {
                start = Mathf.Min(start, key.time);
                end = Mathf.Max(end, key.time);
                found = true;
            }
        }

        if (!found)
        {
            start = 0f;
            end = 0f;
            return false;
        }

        // The GLB source animation stores its animated sampler keys in the
        // absolute interval 15.625–20.833 s. Unity reports AnimationClip.length
        // as 20.833 s and may expose a leading zero-time key, so override the
        // importer-expanded timeline with the verified authored key interval.
        if (string.Equals(clip.name, "Animation", StringComparison.Ordinal) &&
            clip.length >= AuthoredMotionEndSeconds - 0.05f)
        {
            start = AuthoredMotionStartSeconds;
            end = Mathf.Min(AuthoredMotionEndSeconds, clip.length);
        }

        return end > start;
    }

    private static AnimationClip TrimClip(AnimationClip source, float start, float end)
    {
        AnimationClip result = new AnimationClip
        {
            name = "TriangularTrip_Transition",
            frameRate = source.frameRate,
            wrapMode = WrapMode.ClampForever
        };

        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
            if (curve == null)
                continue;

            List<Keyframe> keys = new List<Keyframe>();
            foreach (Keyframe original in curve.keys)
            {
                if (original.time < start - 0.0001f || original.time > end + 0.0001f)
                    continue;

                Keyframe shifted = original;
                shifted.time -= start;
                keys.Add(shifted);
            }

            if (keys.Count == 0)
                continue;

            AnimationCurve trimmed = new AnimationCurve(keys.ToArray())
            {
                preWrapMode = curve.preWrapMode,
                postWrapMode = curve.postWrapMode
            };
            AnimationUtility.SetEditorCurve(result, binding, trimmed);
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(source))
        {
            ObjectReferenceKeyframe[] originals =
                AnimationUtility.GetObjectReferenceCurve(source, binding);
            if (originals == null)
                continue;

            List<ObjectReferenceKeyframe> keys = new List<ObjectReferenceKeyframe>();
            foreach (ObjectReferenceKeyframe original in originals)
            {
                if (original.time < start - 0.0001f || original.time > end + 0.0001f)
                    continue;

                keys.Add(new ObjectReferenceKeyframe
                {
                    time = original.time - start,
                    value = original.value
                });
            }

            if (keys.Count > 0)
                AnimationUtility.SetObjectReferenceCurve(result, binding, keys.ToArray());
        }

        AnimationEvent[] originalEvents = AnimationUtility.GetAnimationEvents(source);
        if (originalEvents != null && originalEvents.Length > 0)
        {
            List<AnimationEvent> events = new List<AnimationEvent>();
            foreach (AnimationEvent original in originalEvents)
            {
                if (original.time < start || original.time > end)
                    continue;

                AnimationEvent shifted = original;
                shifted.time -= start;
                events.Add(shifted);
            }

            AnimationUtility.SetAnimationEvents(result, events.ToArray());
        }

        result.EnsureQuaternionContinuity();
        return result;
    }
}
