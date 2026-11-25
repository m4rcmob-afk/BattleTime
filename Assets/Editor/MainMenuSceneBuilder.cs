using System;
using System.IO;
using System.Linq;
using BattleTime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public static class MainMenuSceneBuilder
{
    public const string ScenePath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("BattleTime/Build main menu scene")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.Refresh();
        string art = "Assets/Art/UI/";
        string[] textures = {
            art + "Title/BattleTime_Title_Intro_v1.png",
            art + "Menu/Loops/Pelear_Loop_v1.png", art + "Menu/Loops/Opciones_Loop_v1.png",
            art + "Menu/Loops/Creditos_Loop_v1.png",
            art + "Menu/Backgrounds/Waterfall_Loop_v3.png",
            art + "Menu/Backgrounds/LastCorridor_Loop_v3.png",
            art + "Menu/Backgrounds/ThroneRoom_Loop_v3.png" };
        foreach (var path in textures)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException(path);
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.SaveAndReimport();
        }
        string[] audioPaths = { "Assets/Audio/UI/BattleTime_Title_Appear.mp3", "Assets/Audio/Music/Silver_Lining_Menu.mp3" };
        foreach (var path in audioPaths)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new FileNotFoundException(path);
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camera.tag = "MainCamera";
        camera.transform.position = new Vector3(0, 0, -10);
        var cam = camera.GetComponent<Camera>();
        cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var root = new GameObject("BattleTime Menu Sequence", typeof(MainMenuSequence));
        var sequence = root.GetComponent<MainMenuSequence>();
        sequence.titleSheet = AssetDatabase.LoadAssetAtPath<Texture2D>(textures[0]);
        sequence.buttonSheets = textures.Skip(1).Take(3).Select(AssetDatabase.LoadAssetAtPath<Texture2D>).ToArray();
        sequence.backgroundSheets = textures.Skip(4).Select(AssetDatabase.LoadAssetAtPath<Texture2D>).ToArray();
        sequence.titleSound = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPaths[0]);
        sequence.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPaths[1]);
        sequence.buttonSounds = new[] {
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/Fight_Confirm.mp3"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/Options_Confirm.mp3"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/Credits_Confirm.mp3") };
        sequence.sectionMusic = new[] {
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/Final_Save_Battle.mp3"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/Shop_3_Options.mp3"),
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/Last_Goodbye_Credits.mp3") };
        var cinematic = root.AddComponent<BattleIntroSequence>();
        BattleIntroSetup.AssignCharacters(cinematic);
        EditorSceneManager.SaveScene(scene, ScenePath);
        var otherScenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(otherScenes).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("BATTLETIME_MENU_BUILD_OK titleSeconds=" + sequence.titleSound.length);
    }

    // Run separately without -quit, as entering Play Mode reloads the domain.
    public static void ValidatePlayMode()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool("BattleTime.ValidateMenu", true);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    private static void ResumeValidation()
    {
        if (!SessionState.GetBool("BattleTime.ValidateMenu", false)) return;
        EditorApplication.update += CheckPlayback;
    }

    private static string lastPhase;
    private static double began;
    private static int snapshots;
    private static void CheckPlayback()
    {
        if (!EditorApplication.isPlaying) return;
        if (began == 0) began = EditorApplication.timeSinceStartup;
        var menu = UnityEngine.Object.FindFirstObjectByType<MainMenuSequence>();
        if (menu == null) return;
        if (menu.Phase != lastPhase)
        {
            lastPhase = menu.Phase;
            Debug.Log("BATTLETIME_PHASE " + lastPhase);
            Directory.CreateDirectory("Temp/MenuValidation");
            ScreenCapture.CaptureScreenshot("Temp/MenuValidation/" + (++snapshots) + "_" + lastPhase + ".png");
        }
        if (menu.Phase == "Menu" && EditorApplication.timeSinceStartup - began > 10)
        {
            bool playing = menu.MusicSource.isPlaying;
            Debug.Log("BATTLETIME_PLAY_VALIDATION " + (playing ? "PASS" : "FAIL") + " music=" + playing);
            SessionState.SetBool("BattleTime.ValidateMenu", false);
            EditorApplication.update -= CheckPlayback;
            EditorApplication.Exit(playing ? 0 : 1);
        }
        else if (EditorApplication.timeSinceStartup - began > 40)
        {
            Debug.LogError("Menu playback timed out in phase " + menu.Phase);
            SessionState.SetBool("BattleTime.ValidateMenu", false);
            EditorApplication.Exit(1);
        }
    }
}
