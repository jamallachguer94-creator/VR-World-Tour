using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor entry point for previewing the runtime-generated psychedelic passage.
/// It does not load another scene or require any imported animation assets.
/// </summary>
public static class WorldTourPsychedelicTransitionSetup
{
    [MenuItem("VR World Tour/Test Psychedelic Gate Passage (Play Mode)")]
    public static void TestPassageInPlayMode()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Psychedelic Gate Passage preview",
                "Enter Play Mode in MainMenu first, then run this command again. " +
                "The colourful vortex is generated at runtime entirely by C# scripts.",
                "OK");
            return;
        }

        WorldTourSceneTransitionOverlay overlay =
            Object.FindAnyObjectByType<WorldTourSceneTransitionOverlay>();

        if (overlay == null)
        {
            EditorUtility.DisplayDialog(
                "Psychedelic Gate Passage preview",
                "No WorldTourSceneTransitionOverlay was found. Make sure MainMenu contains the ExperienceSceneRouter.",
                "OK");
            return;
        }

        if (overlay.IsManualPassageTestRunning)
        {
            EditorUtility.DisplayDialog(
                "Psychedelic Gate Passage preview",
                "The isolated passage preview is already running.",
                "OK");
            return;
        }

        overlay.TestPsychedelicPassageInPlayMode();
    }
}
