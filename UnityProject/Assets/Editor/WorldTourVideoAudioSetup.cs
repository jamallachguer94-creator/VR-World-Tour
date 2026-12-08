using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Enables embedded audio import only for the seven mapped project videos,
/// leaving unrelated MP4 files in the media folder untouched.
/// </summary>
public static class WorldTourVideoAudioSetup
{
    private const string VideoFolder = "Assets/VRWorldTour/Media/360Videos";

    private static readonly string[] ProjectVideoTokens =
    {
        "nasa", "nxvqgq7vsns", "3v15ib3pc94", "hedzv7d4cbq",
        "msi5vfpm mse", "w4vpgzjixui", "anitkabir360"
    };

    [MenuItem("VR World Tour/Repair Audio Import for 7 Project Videos")]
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

        string[] allVideoGuids = AssetDatabase.FindAssets("t:VideoClip", new[] { VideoFolder });
        if (allVideoGuids.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "No video clips found",
                "No imported VideoClip assets were found in " + VideoFolder + ".\n\n" +
                "Wait for Unity to finish importing the MP4 files, then run this command again.",
                "OK");
            return;
        }

        List<string> mappedPaths = new List<string>();
        List<string> mappingProblems = new List<string>();

        foreach (string token in ProjectVideoTokens)
        {
            string normalizedToken = token.Replace(" ", "").ToLowerInvariant();
            List<string> matches = allVideoGuids
                .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                .Where(assetPath =>
                    Path.GetFileNameWithoutExtension(assetPath)
                        .Replace(" ", "")
                        .ToLowerInvariant()
                        .Contains(normalizedToken))
                .ToList();

            if (matches.Count == 1)
            {
                mappedPaths.Add(matches[0]);
            }
            else
            {
                mappingProblems.Add(
                    token + " → " + matches.Count + " matching imported clip(s).");
            }
        }

        if (mappedPaths.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "No mapped project videos found",
                "None of the seven configured video tokens matched an imported VideoClip. " +
                "Check file names and wait for Unity to finish importing.",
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
            for (int i = 0; i < mappedPaths.Count; i++)
            {
                string assetPath = mappedPaths[i];
                EditorUtility.DisplayProgressBar(
                    "Repairing 360 video audio",
                    "Checking " + System.IO.Path.GetFileName(assetPath),
                    (float)i / mappedPaths.Count);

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
            "Video assets found in folder: " + allVideoGuids.Length + "\n" +
            "Mapped project videos checked: " + mappedPaths.Count + " / " + ProjectVideoTokens.Length + "\n" +
            "Import Audio enabled now: " + updated + "\n" +
            "Already enabled: " + alreadyEnabled + "\n" +
            "Clips with an imported audio track: " + clipsWithAudio + "\n" +
            "Clips without an imported audio track: " + clipsWithoutAudio;

        if (mappingProblems.Count > 0)
        {
            message += "\n\nMapping problems:\n- " + string.Join("\n- ", mappingProblems);
        }

        if (importersNotFound > 0)
        {
            message += "\nImporters not found: " + importersNotFound;
        }

        EditorUtility.DisplayDialog("360 video audio check", message, "OK");
        Debug.Log("VR World Tour audio import check completed.\n" + message);
    }
}
