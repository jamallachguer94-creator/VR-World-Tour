using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Enables embedded audio import for all video clips in the VR World Tour
/// 360 video folder, then verifies that Unity exposes an audio track.
/// </summary>
public static class WorldTourVideoAudioSetup
{
    private const string VideoFolder = "Assets/VRWorldTour/Media/360Videos";

    [MenuItem("VR World Tour/Repair Audio Import for All 360 Videos")]
    public static void RepairAudioImportForAllVideos()
    {
        if (!AssetDatabase.IsValidFolder(VideoFolder))
        {
            EditorUtility.DisplayDialog(
                "360 video folder not found",
                "Unity could not find: " + VideoFolder + "\n\n" +
                "Make sure the converted videos are inside the project's Assets folder.",
                "OK");
            return;
        }

        string[] videoGuids = AssetDatabase.FindAssets("t:VideoClip", new[] { VideoFolder });
        if (videoGuids.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "No video clips found",
                "No imported VideoClip assets were found in " + VideoFolder + ".\n\n" +
                "Wait for Unity to finish importing the MP4 files, then run this command again.",
                "OK");
            return;
        }

        int updated = 0;
        int alreadyEnabled = 0;
        int clipsWithAudio = 0;
        int clipsWithoutAudio = 0;
        int importersNotFound = 0;

        try
        {
            for (int i = 0; i < videoGuids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(videoGuids[i]);
                EditorUtility.DisplayProgressBar(
                    "Repairing 360 video audio",
                    "Checking " + System.IO.Path.GetFileName(assetPath),
                    (float)i / videoGuids.Length);

                VideoClipImporter importer = AssetImporter.GetAtPath(assetPath) as VideoClipImporter;
                if (importer == null)
                {
                    importersNotFound++;
                    continue;
                }

                if (!importer.importAudio)
                {
                    importer.importAudio = true;
                    importer.SaveAndReimport();
                    updated++;
                }
                else
                {
                    alreadyEnabled++;
                }

                VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(assetPath);
                if (clip != null && clip.audioTrackCount > 0)
                {
                    clipsWithAudio++;
                    Debug.Log(
                        "Audio import verified: " + assetPath +
                        " (" + clip.audioTrackCount + " track(s)).");
                }
                else
                {
                    clipsWithoutAudio++;
                    Debug.LogWarning(
                        "No audio track was imported for " + assetPath +
                        ". Check whether the source file contains an audio stream.");
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.SaveAssets();

        string message =
            "Video clips checked: " + videoGuids.Length + "\n" +
            "Import Audio enabled now: " + updated + "\n" +
            "Already enabled: " + alreadyEnabled + "\n" +
            "Clips with an imported audio track: " + clipsWithAudio + "\n" +
            "Clips without an imported audio track: " + clipsWithoutAudio;

        if (importersNotFound > 0)
        {
            message += "\nImporters not found: " + importersNotFound;
        }

        EditorUtility.DisplayDialog("360 video audio check", message, "OK");
        Debug.Log("VR World Tour audio import check completed.\n" + message);
    }
}
