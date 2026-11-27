using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Crea la escena MainMenu y registra todas las escenas en Build Settings.
/// </summary>
[InitializeOnLoad]
public static class SetupMainMenuAutoRunner
{
    static SetupMainMenuAutoRunner()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool("MainMenu_AutoSetup_v1", false)) return;
            SessionState.SetBool("MainMenu_AutoSetup_v1", true);
            SetupMainMenu.ConfigurarMenuYBuild(false);
        };
    }
}

public static class SetupMainMenu
{
    private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Recolector de Gemas/Configurar Menu Principal y Build")]
    public static void MenuConfigurar()
    {
        ConfigurarMenuYBuild(true);
    }

    public static void ConfigurarMenuYBuild(bool mostrarDialogo = false)
    {
        Directory.CreateDirectory("Assets/Scenes");

        string previousScene = EditorSceneManager.GetActiveScene().path;
        if (!File.Exists(MenuScenePath))
        {
            var menuScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = new Color(1f, 0.92f, 0.95f, 1f);
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
            }
            GameObject go = new GameObject("MainMenuController");
            go.AddComponent<MainMenuController>();
            EditorSceneManager.SaveScene(menuScene, MenuScenePath);

            if (!string.IsNullOrEmpty(previousScene) && File.Exists(previousScene))
            {
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
            }
        }

        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();
        string[] orderedPaths =
        {
            MenuScenePath,
            "Assets/Scenes/Nivel1.unity",
            "Assets/Scenes/BosqueNinja.unity"
        };

        foreach (string path in orderedPaths)
        {
            if (File.Exists(path))
            {
                buildScenes.Add(new EditorBuildSettingsScene(path, true));
            }
        }

        EditorBuildSettings.scenes = buildScenes.ToArray();
        AssetDatabase.SaveAssets();

        Debug.Log("[SetupMainMenu] MainMenu y EditorBuildSettings configurados correctamente.");

        if (mostrarDialogo)
        {
            EditorUtility.DisplayDialog("Menu Principal y Build",
                "Escena MainMenu y Build Settings configurados:\n\n" +
                "0. MainMenu\n1. Nivel1\n2. BosqueNinja\n\n" +
                "Ya puedes compilar (PC o WebGL para itch.io) o presionar Play en MainMenu.", "Aceptar");
        }
    }
}
