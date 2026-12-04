using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

[InitializeOnLoad]
public static class Lab7SetupHelper
{
    private const string PREF_KEY = "Lab7SetupHelper_RunOnce_v2";

    [InitializeOnLoadMethod]
    private static void AutoRun()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorPrefs.GetBool(PREF_KEY, false))
            {
                RunSetup();
                EditorPrefs.SetBool(PREF_KEY, true);
            }
        };
    }

    [MenuItem("Tools/Run Lab 7 Complete Setup")]
    public static void RunSetup()
    {
        Debug.Log("==== Starting Lab 7 Complete Setup ====");

        // 1. Ensure required folders exist (Scenes, Scripts, UI, Audio, Images, Materials)
        string[] requiredFolders = { "Assets/Scenes", "Assets/Scripts", "Assets/UI", "Assets/Audio", "Assets/Images", "Assets/Materials" };
        foreach (var folder in requiredFolders)
        {
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
                Debug.Log("Created folder: " + folder);
            }
        }

        // 2. Generate button click sound in Assets/Audio/button_click.wav if it doesn't exist
        string clickSoundPath = "Assets/Audio/button_click.wav";
        if (!File.Exists(clickSoundPath))
        {
            CreateClickSoundWav(clickSoundPath);
            AssetDatabase.ImportAsset(clickSoundPath, ImportAssetOptions.ForceUpdate);
            Debug.Log("Generated button click sound: " + clickSoundPath);
        }

        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(clickSoundPath);

        // 3. Fix Main Menu: Copy the complete 88KB Main menu into Assets/Scenes/
        string rootMainMenu = "Assets/Main menu.unity";
        string scenesMainMenu = "Assets/Scenes/Main menu.unity";

        if (File.Exists(rootMainMenu))
        {
            // Open the real Main Menu scene
            var menuScene = EditorSceneManager.OpenScene(rootMainMenu, OpenSceneMode.Single);

            // Assign button click sound to MainMenuManager if missing
            var managerObj = GameObject.Find("MainMenuManager");
            if (managerObj != null)
            {
                var controller = managerObj.GetComponent<MainMenuController>();
                if (controller != null && controller.buttonClickSound == null && clickClip != null)
                {
                    controller.buttonClickSound = clickClip;
                    EditorUtility.SetDirty(controller);
                    Debug.Log("Assigned buttonClickSound to MainMenuManager!");
                }
            }

            // Ensure Options Panel is hidden by default
            var optionsPanel = GameObject.Find("Options Panel");
            if (optionsPanel != null && optionsPanel.activeSelf)
            {
                optionsPanel.SetActive(false);
                EditorUtility.SetDirty(optionsPanel);
                Debug.Log("Disabled Options Panel by default.");
            }

            // Save in root and in Assets/Scenes/
            EditorSceneManager.SaveScene(menuScene, rootMainMenu);
            EditorSceneManager.SaveScene(menuScene, scenesMainMenu);
            Debug.Log("Synced complete Main Menu to " + scenesMainMenu);
        }

        // 4. Ensure Level1 is in Assets/Scenes/Level1.unity
        string rootLevel1 = "Assets/Level1.unity";
        string scenesLevel1 = "Assets/Scenes/Level1.unity";
        if (File.Exists(rootLevel1))
        {
            File.Copy(rootLevel1, scenesLevel1, true);
            AssetDatabase.ImportAsset(scenesLevel1);
            Debug.Log("Copied Level1 to " + scenesLevel1);
        }

        // 5. Ensure LoadingScreen is in Assets/Scenes/LoadingScreen.unity
        string scenesLoading = "Assets/Scenes/LoadingScreen.unity";
        string rootLoading = "Assets/LoadingScreen.unity";
        if (File.Exists(scenesLoading))
        {
            File.Copy(scenesLoading, rootLoading, true);
            AssetDatabase.ImportAsset(rootLoading);
            Debug.Log("Synced LoadingScreen between Assets/ and Assets/Scenes/");
        }

        // 6. Update Build Settings with proper scenes in Assets/Scenes/
        EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(scenesMainMenu, true),
            new EditorBuildSettingsScene(scenesLoading, true),
            new EditorBuildSettingsScene(scenesLevel1, true)
        };
        EditorBuildSettings.scenes = scenes;
        Debug.Log("Configured Build Settings: 0: Main menu, 1: LoadingScreen, 2: Level1");

        // 7. Finally open Main menu scene so user sees it right away
        if (File.Exists(scenesMainMenu))
        {
            EditorSceneManager.OpenScene(scenesMainMenu, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("==== Lab 7 Setup Completed Successfully! ====");
    }

    private static void CreateClickSoundWav(string filePath)
    {
        int sampleRate = 44100;
        float duration = 0.07f; // 70ms
        int numSamples = (int)(sampleRate * duration);
        float frequency = 950f;

        using (FileStream fs = new FileStream(filePath, FileMode.Create))
        using (BinaryWriter writer = new BinaryWriter(fs))
        {
            // RIFF header
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + numSamples * 2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16); // Subchunk1Size
            writer.Write((short)1); // PCM
            writer.Write((short)1); // Mono
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2); // ByteRate
            writer.Write((short)2); // BlockAlign
            writer.Write((short)16); // BitsPerSample

            // Data chunk
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(numSamples * 2);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / sampleRate;
                float decay = Mathf.Exp(-t * 40f);
                float sample = Mathf.Sin(2f * Mathf.PI * frequency * t) * decay * 0.75f;
                short shortVal = (short)(sample * 32767f);
                writer.Write(shortVal);
            }
        }
    }
}
