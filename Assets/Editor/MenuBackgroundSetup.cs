using BattleTime.UI;
using UnityEditor;
using UnityEngine;

public static class MenuBackgroundSetup
{
    [MenuItem("BattleTime/Create cycling menu background")]
    public static void Create()
    {
        string root = "Assets/Art/UI/Menu/Backgrounds/";
        string[] names = { "Waterfall_Loop_v3.png", "LastCorridor_Loop_v3.png", "ThroneRoom_Loop_v3.png" };
        var sheets = new Texture2D[names.Length];
        AssetDatabase.Refresh();
        for (int i = 0; i < names.Length; i++)
        {
            string path = root + names[i];
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogError("Missing background: " + path); return; }
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.SaveAndReimport();
            sheets[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        var existing = Object.FindFirstObjectByType<MenuBackgroundCycle>();
        var go = existing != null ? existing.gameObject :
            new GameObject("Animated Menu Backgrounds", typeof(Canvas), typeof(MenuBackgroundCycle));
        if (existing == null) Undo.RegisterCreatedObjectUndo(go, "Create cycling menu background");
        else Undo.RecordObject(existing, "Update menu backgrounds");
        go.GetComponent<Canvas>().sortingOrder = -100;
        var cycle = go.GetComponent<MenuBackgroundCycle>();
        cycle.backgrounds = sheets;
        cycle.gridColumns = 2;
        cycle.gridRows = 3;
        cycle.framesPerSecond = 3;
        EditorUtility.SetDirty(cycle);
        Selection.activeGameObject = go;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
