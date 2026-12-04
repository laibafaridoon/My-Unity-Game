using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

[InitializeOnLoad]
public static class ThemeMainMenu
{
    private const string PREF_KEY = "ThemeMainMenu_Applied_v1";

    [InitializeOnLoadMethod]
    private static void AutoRun()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorPrefs.GetBool(PREF_KEY, false))
            {
                ApplyTheme();
                EditorPrefs.SetBool(PREF_KEY, true);
            }
        };
    }

    [MenuItem("Tools/Apply Whisper Woods Theme to Main Menu")]
    public static void ApplyTheme()
    {
        Debug.Log("==== Applying Whisper Woods Theme to Main Menu ====");

        // 1. Ensure all images are imported as Sprite (2D and UI)
        string bgPath = "Assets/Images/MainMenu_Background.jpg";
        string playBtnPath = "Assets/Images/Btn_Play.png";
        string optBtnPath = "Assets/Images/Btn_Options.png";
        string quitBtnPath = "Assets/Images/Btn_Quit.png";

        SetTextureAsSprite(bgPath);
        SetTextureAsSprite(playBtnPath);
        SetTextureAsSprite(optBtnPath);
        SetTextureAsSprite(quitBtnPath);

        AssetDatabase.Refresh();

        Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(bgPath);
        Sprite playSprite = AssetDatabase.LoadAssetAtPath<Sprite>(playBtnPath);
        Sprite optSprite = AssetDatabase.LoadAssetAtPath<Sprite>(optBtnPath);
        Sprite quitSprite = AssetDatabase.LoadAssetAtPath<Sprite>(quitBtnPath);

        // 2. Open Main Menu scene
        string scenePath = "Assets/Scenes/Main menu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // 3. Configure CanvasScaler for 1920x1080 Match Height (or 0.5)
        var canvasObj = GameObject.Find("Canvas");
        if (canvasObj != null)
        {
            var scaler = canvasObj.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                EditorUtility.SetDirty(scaler);
            }
        }

        // 4. Configure Background Image
        var bgObj = GameObject.Find("Background");
        if (bgObj != null && bgSprite != null)
        {
            var img = bgObj.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = bgSprite;
                img.color = Color.white;
                img.type = Image.Type.Simple;
                img.preserveAspect = false; // Stretch to fill
                EditorUtility.SetDirty(img);
                Debug.Log("Set Background sprite to Whisper Woods background!");
            }
        }

        // Button dimensions and positions matching 1920x1080 canvas
        Vector2 btnSize = new Vector2(468, 100);
        float playY = -24f;
        float optY = -130f;
        float quitY = -237f;

        ColorBlock customColors = ColorBlock.defaultColorBlock;
        customColors.normalColor = Color.white;
        customColors.highlightedColor = new Color(1.18f, 1.15f, 0.95f, 1f); // Warm hover glow
        customColors.pressedColor = new Color(0.82f, 0.78f, 0.68f, 1f);     // Tactile press
        customColors.selectedColor = Color.white;
        customColors.colorMultiplier = 1f;

        // 5. Configure Play Button
        ConfigureButton("Play Button", playSprite, new Vector2(0, playY), btnSize, customColors);

        // 6. Configure Options Button
        ConfigureButton("Options Button", optSprite, new Vector2(0, optY), btnSize, customColors);

        // 7. Configure Quit Button
        ConfigureButton("Quit Button", quitSprite, new Vector2(0, quitY), btnSize, customColors);

        // 8. Style Options Panel
        var optionsPanel = GameObject.Find("Options Panel");
        if (optionsPanel != null)
        {
            var panelImg = optionsPanel.GetComponent<Image>();
            if (panelImg != null)
            {
                // Semi-transparent deep forest green/brown
                panelImg.color = new Color(0.08f, 0.14f, 0.10f, 0.96f);
                EditorUtility.SetDirty(panelImg);
            }

            var rect = optionsPanel.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.sizeDelta = new Vector2(500, 320);
                rect.anchoredPosition = Vector2.zero;
                EditorUtility.SetDirty(rect);
            }

            // Style close button
            var closeBtnObj = GameObject.Find("Close Options Button");
            if (closeBtnObj != null)
            {
                var closeBtn = closeBtnObj.GetComponent<Button>();
                var closeImg = closeBtnObj.GetComponent<Image>();
                if (closeImg != null && quitSprite != null)
                {
                    closeImg.sprite = quitSprite;
                    closeImg.color = Color.white;
                    closeBtnObj.GetComponent<RectTransform>().sizeDelta = new Vector2(250, 60);
                }
                var closeTxt = closeBtnObj.GetComponentInChildren<TMP_Text>();
                if (closeTxt != null)
                {
                    closeTxt.text = "Close";
                    closeTxt.color = new Color(0.2f, 0.12f, 0.05f, 1f);
                    closeTxt.fontStyle = FontStyles.Bold;
                }
            }

            // Hide Options Panel initially
            optionsPanel.SetActive(false);
            EditorUtility.SetDirty(optionsPanel);
        }

        // 9. Save scenes in both locations
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorSceneManager.SaveScene(scene, "Assets/Main menu.unity");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("==== Whisper Woods Theme Applied Successfully! ====");
    }

    private static void ConfigureButton(string gameObjectName, Sprite sprite, Vector2 pos, Vector2 size, ColorBlock colors)
    {
        var btnObj = GameObject.Find(gameObjectName);
        if (btnObj == null)
        {
            Debug.LogWarning("Could not find button: " + gameObjectName);
            return;
        }

        // Set RectTransform
        var rect = btnObj.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            EditorUtility.SetDirty(rect);
        }

        // Set Image Sprite
        var img = btnObj.GetComponent<Image>();
        if (img != null && sprite != null)
        {
            img.sprite = sprite;
            img.color = Color.white;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            EditorUtility.SetDirty(img);
        }

        // Set Button colors
        var btn = btnObj.GetComponent<Button>();
        if (btn != null)
        {
            btn.transition = Selectable.Transition.ColorTint;
            btn.colors = colors;
            EditorUtility.SetDirty(btn);
        }

        // Hide the default TMP text so it doesn't double-render over the sprite text
        var tmp = btnObj.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            tmp.text = ""; // clear text
            EditorUtility.SetDirty(tmp);
        }

        Debug.Log("Styled button: " + gameObjectName);
    }

    private static void SetTextureAsSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            bool needReimport = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                needReimport = true;
            }
            if (importer.maxTextureSize < 2048)
            {
                importer.maxTextureSize = 2048;
                needReimport = true;
            }
            if (needReimport)
            {
                importer.SaveAndReimport();
                Debug.Log("Converted to Sprite: " + path);
            }
        }
    }
}
