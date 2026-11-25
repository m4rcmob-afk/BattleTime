using BattleTime.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class TitleIntroSetup
{
    [MenuItem("BattleTime/Create synchronized title")]
    public static void CreateTitle()
    {
        const string texturePath = "Assets/Art/UI/Title/BattleTime_Title_Intro_v1.png";
        const string audioPath = "Assets/Audio/UI/BattleTime_Title_Appear.mp3";
        AssetDatabase.Refresh();
        var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        var audio = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath);
        if (texture == null || audio == null)
        {
            Debug.LogError("Title sheet or audio missing. Wait for asset import and retry.");
            return;
        }

        var canvasObject = new GameObject("BattleTime Title Intro", typeof(Canvas),
            typeof(CanvasScaler));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Create synchronized title");
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var logo = new GameObject("Animated Title", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(RawImage), typeof(AudioSource), typeof(TitleIntroPlayer));
        logo.transform.SetParent(canvasObject.transform, false);
        var rect = logo.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1448, 362);
        var image = logo.GetComponent<RawImage>();
        image.texture = texture;
        image.uvRect = new Rect(0.5f, 0, 0.5f, 1f / 6f);
        image.raycastTarget = false;
        var player = logo.GetComponent<TitleIntroPlayer>();
        player.sheet = texture;
        player.appearanceSound = audio;
        logo.GetComponent<AudioSource>().playOnAwake = false;
        if (Object.FindFirstObjectByType<AudioListener>() == null)
            canvasObject.AddComponent<AudioListener>();
        Selection.activeGameObject = logo;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log($"Title intro created: {audio.length:F3} seconds, 12 frames. Save the scene.");
    }
}
