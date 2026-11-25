using System;
using System.Linq;
using System.Reflection;
using BattleTime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class MenuAudioValidation
{
    private static int choice;
    private static int step;
    private static double deadline;
    private static int snapshot;
    private static bool blackCaptured;
    private static readonly double[] CaptureTimes = { 1, 3, 5, 7, 9, 11, 12.8 };
    static MenuAudioValidation() { EditorApplication.update += Update; }

    [MenuItem("BattleTime/Validate button audio flow")]
    public static void Start()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Stop Play Mode before starting audio validation."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(MainMenuSceneBuilder.ScenePath);
        choice = 0; step = 0; snapshot = 0; blackCaptured=false; deadline = EditorApplication.timeSinceStartup + 90;
        SessionState.SetBool("BattleTime.ValidateAudio", true);
        EditorApplication.isPlaying = true;
    }

    private static void Update()
    {
        if (!SessionState.GetBool("BattleTime.ValidateAudio", false) || !EditorApplication.isPlaying) return;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Audio transition validation timed out.");
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuSequence>();
            if (menu == null) return;
            if (choice == 0 && menu.Phase == "Cinematic" && menu.TryGetComponent<BattleIntroSequence>(out var preview))
            {
                double elapsed = AudioSettings.dspTime - preview.ScheduledStart;
                if(elapsed<0 && preview.IsBlackReady && !blackCaptured)
                {
                    System.IO.Directory.CreateDirectory("Temp/BattleIntroValidation");
                    ScreenCapture.CaptureScreenshot("Temp/BattleIntroValidation/0_black.png");
                    blackCaptured=true;
                }
                if (snapshot < CaptureTimes.Length && elapsed >= CaptureTimes[snapshot])
                {
                    System.IO.Directory.CreateDirectory("Temp/BattleIntroValidation");
                    ScreenCapture.CaptureScreenshot($"Temp/BattleIntroValidation/{snapshot + 1}_intro.png");
                    snapshot++;
                }
            }
            var effect = (AudioSource)typeof(MainMenuSequence).GetField("effectSource", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(menu);
            if (step == 0 && menu.Phase == "Menu")
            {
                Require(menu.buttonSounds.Length == 3 && menu.buttonSounds[choice] != null, "Confirmation clip missing.");
                Require(menu.MusicSource.isPlaying, "Menu soundtrack not playing.");
                menu.SelectSection(choice);
                menu.SelectSection((choice + 1) % 3); // Must be ignored while transitioning.
                step = 1;
            }
            else if (step == 1 && (menu.Phase == "Section" || menu.Phase == "Battle"))
            {
                Require(effect.clip == menu.buttonSounds[choice], "Wrong button confirmation or double-click guard failed.");
                var destination = menu.sectionMusic != null && choice < menu.sectionMusic.Length ? menu.sectionMusic[choice] : null;
                if (destination != null)
                    Require(menu.MusicSource.clip == destination && menu.MusicSource.isPlaying && menu.MusicSource.loop, "Destination music did not start or loop.");
                else Require(!menu.MusicSource.isPlaying && menu.MusicSource.volume <= 0.001f, "Menu music was not paused/faded out.");
                if (choice == 0 && menu.TryGetComponent<BattleIntroSequence>(out var cinematic))
                {
                    Require(cinematic.IsBattleReady, "Battle view was not activated.");
                    Require(Math.Abs(cinematic.CompletedAt - cinematic.ScheduledStart - 13) < 0.00001, "Cinematic timeline is not 13 seconds.");
                    Require(cinematic.ScheduledStart >= cinematic.BlackReadyAt, "Music/cinematic started before the fully black hold finished.");
                    Require(cinematic.CompletionOvershoot >= 0 && cinematic.CompletionOvershoot < 0.15, "Cinematic completion exceeded the next display frame budget.");
                    Require(!cinematic.PlayerPortraitVisible && cinematic.SoulRect.gameObject.activeInHierarchy, "Alessandro was not replaced by the soul.");
                    var storyboard = cinematic.GetComponentInChildren<ThroneCinematic>();
                    Require(storyboard != null && storyboard.AssetsReady, "New cinematic action sheets are missing.");
                    Require(storyboard.GetComponentsInChildren<BossIdleGraphic>(true).All(actor => actor.DeformationStrength == 0), "Battle breathing deformation leaked into the cinematic.");
                    var animatedSoul = cinematic.SoulRect.GetComponent<SoulSpriteGraphic>();
                    Require(animatedSoul != null && animatedSoul.texture == cinematic.soulAtlas && cinematic.soulAtlas != null,
                        "The supplied golden soul atlas was not assigned.");
                    Require(animatedSoul.State == SoulSpriteGraphic.SoulState.Idle, "Soul did not enter its idle loop.");
                    Canvas.ForceUpdateCanvases();
                    var soulRenderer = cinematic.SoulRect.GetComponent<CanvasRenderer>();
                    Require(soulRenderer != null, "Soul is missing its CanvasRenderer.");
                    var soulMesh = soulRenderer.GetMesh();
                    Require(soulMesh != null && soulMesh.vertexCount > 0, "Soul has no visible geometry.");
                    Require(Mathf.Abs(menu.MusicSource.time - 13) < 0.4f, "Music and cinematic clocks diverged.");
                    var bosses = cinematic.BossPortraits;
                    var stage = cinematic.GetComponentInChildren<BattleStageVisuals>();
                    Require(stage != null && stage.HasAllAtlases, "Battle idle atlases are missing.");
                    Require(bosses[0].texture.name.StartsWith("Jheremy_") && bosses[1].texture.name.StartsWith("Marco_") && bosses[2].texture.name.StartsWith("Steven_"), "Boss order changed.");
                    Require(cinematic.GetComponentsInChildren<UnityEngine.UI.Text>().All(text => !text.name.EndsWith(" Battle Name")), "Battle boss names are still visible.");
                    Require(bosses[0].rectTransform.anchoredPosition.x < bosses[1].rectTransform.anchoredPosition.x &&
                        bosses[1].rectTransform.anchoredPosition.x < bosses[2].rectTransform.anchoredPosition.x, "Boss positions changed.");
                    System.IO.Directory.CreateDirectory("Temp/BattleIntroValidation");
                    ScreenCapture.CaptureScreenshot("Temp/BattleIntroValidation/8_battle.png");
                    Debug.Log($"BATTLETIME_CINEMATIC_VALIDATION_PASS duration=13 music={menu.MusicSource.time:F3} overshoot={cinematic.CompletionOvershoot:F4}");
                }
                menu.ReturnToMenu();
                menu.ReturnToMenu(); // Duplicate return must also be ignored.
                step = 2;
            }
            else if (step == 2 && menu.Phase == "Menu")
            {
                Require(menu.MusicSource.clip == menu.menuMusic && menu.MusicSource.isPlaying, "Menu music did not resume.");
                Require(Mathf.Abs(menu.MusicSource.volume - menu.musicVolume) < 0.01f, "Menu volume was not restored.");
                Debug.Log("BATTLETIME_BUTTON_AUDIO_PASS " + menu.buttonSounds[choice].name);
                choice++; step = 0;
                if (choice == 3)
                {
                    SessionState.SetBool("BattleTime.ValidateAudio", false);
                    Debug.Log("BATTLETIME_AUDIO_FLOW_PASS: 3 mapped confirmations, music fade-out, destination handoff, resume and duplicate-input guards.");
                }
            }
        }
        catch (Exception e)
        {
            SessionState.SetBool("BattleTime.ValidateAudio", false);
            Debug.LogException(e);
        }
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new Exception(message); }
}
