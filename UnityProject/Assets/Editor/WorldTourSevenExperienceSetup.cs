using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WorldTourSevenExperienceSetup
{
    private const string SourceScenePath = "Assets/Scenes/Experience05.unity";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private static readonly string[] SceneNames =
    {
        "Experience01", "Experience02", "Experience03", "Experience04",
        "Experience05", "Experience06", "Experience07"
    };
    private static readonly string[] AddedScenePaths =
    {
        "Assets/Scenes/Experience06.unity",
        "Assets/Scenes/Experience07.unity"
    };

    [MenuItem("VR World Tour/Create Experience06-07 and Update Seven-Experience Menu")]
    public static void CreateTwoMoreExperiences()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (!File.Exists(SourceScenePath))
        {
            EditorUtility.DisplayDialog("Source scene not found",
                "Experience05.unity was not found. No new scenes were created.", "OK");
            return;
        }

        string originalPath = SceneManager.GetActiveScene().path;
        int created = 0;
        int alreadyExisted = 0;
        bool menuUpdated = false;
        string issue = null;

        try
        {
            for (int i = 0; i < AddedScenePaths.Length; i++)
            {
                string destination = AddedScenePaths[i];
                if (File.Exists(destination))
                {
                    alreadyExisted++;
                    continue;
                }

                // Copy the scene only. Unity generates a new meta GUID on import.
                File.Copy(SourceScenePath, destination, false);
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
                created++;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            UpdateBuildSettings();

            // Experience07 is a placeholder: remove the copied old video player.
            Scene placeholder = EditorSceneManager.OpenScene(
                AddedScenePaths[1], OpenSceneMode.Single);
            foreach (GameObject root in placeholder.GetRootGameObjects())
            {
                Transform player = root.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "WorldTour_360VideoPlayer");
                if (player != null)
                {
                    UnityEngine.Object.DestroyImmediate(player.gameObject);
                }
            }
            EditorSceneManager.MarkSceneDirty(placeholder);
            EditorSceneManager.SaveScene(placeholder);

            // Every scene contains a fallback router. Keep all serialized arrays in sync
            // so whichever scene is used to start Play Mode can return to a working menu.
            for (int i = 0; i < SceneNames.Length; i++)
            {
                string experiencePath = "Assets/Scenes/" + SceneNames[i] + ".unity";
                ConfigureRouterInScene(experiencePath);
            }

            Scene menuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            ExperienceSceneRouter router = menuScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ExperienceSceneRouter>(true))
                .FirstOrDefault();
            if (router == null) throw new InvalidOperationException("ExperienceSceneRouter was not found in MainMenu.");

            ConfigureRouter(router);

            MainMenuUIController menu = menuScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MainMenuUIController>(true))
                .FirstOrDefault();
            if (menu == null) throw new InvalidOperationException("MainMenuUIController was not found.");

            menu.BuildMenuForEditor();
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene);
            menuUpdated = true;
        }
        catch (Exception exception)
        {
            issue = exception.Message;
            Debug.LogException(exception);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalPath) && File.Exists(originalPath))
                EditorSceneManager.OpenScene(originalPath, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        string message =
            "New scenes created: " + created + " / 2\n" +
            "Scenes already existed: " + alreadyExisted + "\n" +
            "Seven-experience menu updated: " + (menuUpdated ? "Yes" : "No") + "\n" +
            "Experience07: Coming Soon placeholder (no video assigned).";

        if (!string.IsNullOrEmpty(issue)) message += "\n\nIssue: " + issue;

        message += "\n\nExperience06 is copied from Experience05 to preserve Meta XR and the return button. " +
                   "Add Experience06 and Experience07 to the active Meta Quest Build Profile Scene List if missing.";

        EditorUtility.DisplayDialog("VR World Tour — seven experiences", message, "OK");
        Debug.Log(message);
    }

    private static void ConfigureRouterInScene(string scenePath)
    {
        if (!File.Exists(scenePath))
        {
            throw new FileNotFoundException("Experience scene not found while updating its router.", scenePath);
        }

        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        ExperienceSceneRouter[] routers = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<ExperienceSceneRouter>(true))
            .ToArray();

        if (routers.Length == 0)
        {
            throw new InvalidOperationException("No ExperienceSceneRouter was found in " + scenePath + ".");
        }

        for (int i = 0; i < routers.Length; i++)
        {
            ConfigureRouter(routers[i]);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureRouter(ExperienceSceneRouter router)
    {
        SerializedObject serializedRouter = new SerializedObject(router);
        SerializedProperty names = serializedRouter.FindProperty("experienceSceneNames");
        if (names == null)
        {
            throw new InvalidOperationException("Router scene-name array was not found.");
        }

        names.arraySize = SceneNames.Length;
        for (int i = 0; i < SceneNames.Length; i++)
        {
            names.GetArrayElementAtIndex(i).stringValue = SceneNames[i];
        }

        serializedRouter.ApplyModifiedProperties();
        EditorUtility.SetDirty(router);
    }

    private static void UpdateBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        for (int i = 0; i < AddedScenePaths.Length; i++)
        {
            string path = AddedScenePaths[i];
            int index = scenes.FindIndex(scene => scene.path == path);
            if (index >= 0)
                scenes[index] = new EditorBuildSettingsScene(path, true);
            else
                scenes.Add(new EditorBuildSettingsScene(path, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
