using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

    [MenuItem("VR World Tour/Prepare Triangular Trip Animation (Sketchfab)")]
    public static void Prepare()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (!File.Exists(ScenePath) || !File.Exists(ModelPath))
        {
            EditorUtility.DisplayDialog("Triangular Trip setup",
                "MainMenu.unity or triangular_trip.glb could not be found. No changes were made.", "OK");
            return;
        }

        if (SceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject model = GameObject.Find("triangular_trip");
        if (model == null)
        {
            EditorUtility.DisplayDialog("Triangular Trip setup",
                "The MainMenu scene has no GameObject named triangular_trip.", "OK");
            return;
        }

        AnimationClip source = AssetDatabase.LoadAllAssetsAtPath(ModelPath)
            .OfType<AnimationClip>()
            .Where(c => c != null && !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(c => c.length)
            .FirstOrDefault();

        if (source == null)
        {
            EditorUtility.DisplayDialog("Triangular Trip setup",
                "Unity did not expose an AnimationClip from the GLB. Check the model Import Settings > Animation.", "OK");
            return;
        }

        if (!TryGetRange(source, out float start, out float end) || end - start < 0.25f)
        {
            EditorUtility.DisplayDialog("Triangular Trip setup",
                "The imported Sketchfab clip has no usable animated key range.", "OK");
            return;
        }

        AssetDatabase.DeleteAsset(ControllerPath);
        AssetDatabase.DeleteAsset(ClipPath);

        AnimationClip trimmed = TrimClip(source, start, end);
        trimmed.name = "TriangularTrip_Transition";
        AssetDatabase.CreateAsset(trimmed, ClipPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState state = machine.AddState("TriangularTrip");
        state.motion = trimmed;
        state.speed = 1f;
        state.writeDefaultValues = true;
        machine.defaultState = state;

        Animator animator = model.GetComponentInChildren<Animator>(true);
        if (animator == null)
            animator = Undo.AddComponent<Animator>(model);

        Undo.RecordObject(animator, "Assign Sketchfab Triangular Trip animation");
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.enabled = true;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        EditorUtility.SetDirty(animator);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "Prepared original Sketchfab Triangular Trip animation. Source: " + source.name +
            ", animated range: " + start.ToString("F3") + "–" + end.ToString("F3") +
            " s, trimmed clip: " + trimmed.length.ToString("F3") + " s.",
            model);

        EditorUtility.DisplayDialog("Triangular Trip animation prepared",
            "The original Sketchfab animation is now assigned to the MainMenu model.\n\n" +
            "Animated source range: " + start.ToString("F2") + "–" + end.ToString("F2") +
            " seconds\nTransition clip: " + trimmed.length.ToString("F2") +
            " seconds\n\nMainMenu has been saved.", "OK");
    }

    private static bool TryGetRange(AnimationClip clip, out float start, out float end)
    {
        start = float.MaxValue;
        end = float.MinValue;
        bool found = false;

        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
            if (curve == null) continue;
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
            if (keys == null) continue;
            foreach (ObjectReferenceKeyframe key in keys)
            {
                start = Mathf.Min(start, key.time);
                end = Mathf.Max(end, key.time);
                found = true;
            }
        }

        if (!found) { start = 0f; end = 0f; }
        return found;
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
            if (curve == null) continue;

            List<Keyframe> keys = new List<Keyframe>();
            foreach (Keyframe original in curve.keys)
            {
                if (original.time < start - 0.0001f || original.time > end + 0.0001f)
                    continue;
                Keyframe shifted = original;
                shifted.time -= start;
                keys.Add(shifted);
            }

            if (keys.Count == 0) continue;
            AnimationCurve trimmed = new AnimationCurve(keys.ToArray())
            {
                preWrapMode = curve.preWrapMode,
                postWrapMode = curve.postWrapMode
            };
            AnimationUtility.SetEditorCurve(result, binding, trimmed);
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(source))
        {
            ObjectReferenceKeyframe[] originals = AnimationUtility.GetObjectReferenceCurve(source, binding);
            if (originals == null) continue;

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
                if (original.time < start || original.time > end) continue;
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
