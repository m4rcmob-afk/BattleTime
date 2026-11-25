using System.IO;
using BattleTime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BattleIntroSetup
{
    [MenuItem("BattleTime/Configure battle introduction")]
    public static void Configure()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Stop Play Mode before configuring the introduction."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (EditorSceneManager.GetActiveScene().path != MainMenuSceneBuilder.ScenePath)
            EditorSceneManager.OpenScene(MainMenuSceneBuilder.ScenePath);
        var menu = Object.FindAnyObjectByType<MainMenuSequence>();
        if (menu == null) throw new System.Exception("MainMenuSequence was not found.");
        var intro = menu.GetComponent<BattleIntroSequence>();
        if (intro == null) intro = Undo.AddComponent<BattleIntroSequence>(menu.gameObject);
        else Undo.RecordObject(intro, "Configure battle introduction");
        AssignCharacters(intro);
        EditorUtility.SetDirty(intro);
        EditorSceneManager.SaveScene(menu.gameObject.scene);
        Selection.activeGameObject = menu.gameObject;
        Debug.Log("BATTLETIME_INTRO_CONFIGURED: Alessandro / Jheremy-left / Marco-centre / Steven-right; timeline 13 seconds.");
    }

    public static void AssignCharacters(BattleIntroSequence intro)
    {
        AssetDatabase.Refresh();
        string[] names = { "Alessandro", "Jheremy", "Marco", "Steven" };
        var textures = new Texture2D[4];
        intro.portraitUV = new Rect[4];
        for (int i = 0; i < names.Length; i++)
        {
            string path = "Assets/Art/Characters/" + names[i] + "_Cutout_v1.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.isReadable = true;
            importer.SaveAndReimport();
            textures[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            // Fit the alpha silhouette via UVs, without rewriting image pixels.
            intro.portraitUV[i] = VisibleBounds(textures[i]);
            importer.isReadable = false;
            importer.SaveAndReimport();
        }
        intro.alessandro = textures[0]; intro.jheremy = textures[1];
        intro.marco = textures[2]; intro.steven = textures[3];
        intro.soulAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Soul/Golden_Soul_Atlas_v1.jpg");
    }

    private static Rect VisibleBounds(Texture2D texture)
    {
        var pixels = texture.GetPixels32();
        int w = texture.width, h = texture.height;
        int left = w, right = -1, bottom = h, top = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (pixels[y * w + x].a > 128)
                { left = Mathf.Min(left, x); right = Mathf.Max(right, x); bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y); }
        if (right < left) throw new System.Exception("Character image is fully transparent: " + texture.name);
        left = Mathf.Max(0, left - 4); right = Mathf.Min(w, right + 5);
        bottom = Mathf.Max(0, bottom - 4); top = Mathf.Min(h, top + 5);
        return new Rect((float)left / w, (float)bottom / h, (float)(right - left) / w, (float)(top - bottom) / h);
    }
}
