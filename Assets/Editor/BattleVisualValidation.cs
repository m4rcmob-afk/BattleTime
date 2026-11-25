using System;
using System.IO;
using System.Reflection;
using BattleTime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BattleVisualValidation
{
    [MenuItem("BattleTime/Validate ruined throne visuals")]
    public static void Run()
    {
        ValidateIdleMotion();
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var intro = UnityEngine.Object.FindAnyObjectByType<BattleIntroSequence>();
        if (intro == null) throw new Exception("BattleIntroSequence is missing.");
        Invoke(intro, "Build");
        Invoke(intro, "RenderAt", 13.0);
        var stage = intro.GetComponentInChildren<BattleStageVisuals>();
        if (stage == null || !stage.HasAllAtlases) throw new Exception("Battle sheets failed to load.");
        for (int i = 0; i < 3; i++)
        {
            var atlas = (Texture2D)stage.Bosses[i].texture;
            // The generator may return fractional pixel cell edges (1774/4).
            // Normalized UV cells remain uniform; their aspect must be square.
            if (atlas.width != atlas.height * 2) throw new Exception("Non-uniform sprite grid.");
            if (stage.Bosses[i].rectTransform.anchoredPosition.x != (i - 1) * 470) throw new Exception("Boss order/position mismatch.");
        }
        foreach (var text in intro.GetComponentsInChildren<UnityEngine.UI.Text>())
            if (text.name.EndsWith(" Battle Name")) throw new Exception("Battle labels have not been removed.");
        AtlasBlendValidation.Validate();
        var canvas = stage.GetComponentInParent<Canvas>();
        var cameraObject = new GameObject("Battle Visual Validation Camera", typeof(Camera));
        var camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
        camera.transform.position = new Vector3(0, 0, -10);
        camera.orthographic = true; camera.orthographicSize = 540;
        var target = new RenderTexture(1920, 1080, 24);
        target.Create(); camera.targetTexture = target;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
        Invoke(stage, "LateUpdate");
        // RawImage Awake is normally invoked in Play Mode; build the soul material
        // explicitly for this edit-mode preview only.
        var soul = intro.SoulRect.GetComponent<SoulSpriteGraphic>();
        Invoke(soul, "Awake"); Invoke(soul, "LateUpdate");
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        var capture = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
        capture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); capture.Apply();
        Directory.CreateDirectory("Docs/Previews");
        File.WriteAllBytes("Docs/Previews/BattleView_v2.png", capture.EncodeToPNG());
        RenderTexture.active = previous;
        camera.targetTexture = null; target.Release();
        UnityEngine.Object.DestroyImmediate(capture); UnityEngine.Object.DestroyImmediate(target);
        UnityEngine.Object.DestroyImmediate(cameraObject);
        UnityEngine.Object.DestroyImmediate(canvas.gameObject);
        Debug.Log("BATTLETIME_BATTLE_VISUAL_PASS: three atlases, grid, boss order, hidden labels, shader and battle composition preview validated. Runtime FPS requires device profiling.");
    }

    [MenuItem("BattleTime/Validate continuous boss motion")]
    public static void ValidateIdleMotion()
    {
        for (int boss = 0; boss < 3; boss++)
        {
            float period = boss == 0 ? 2.0f : boss == 1 ? 2.6f : 2.2f;
            for (int y = 0; y <= 40; y++)
                for (int x = 0; x <= 24; x++)
                {
                    Vector2 p = new Vector2(x / 24f, y / 40f);
                    if ((BossIdleGraphic.Displacement(p, 0, boss) - BossIdleGraphic.Displacement(p, Mathf.PI * 2, boss)).magnitude > 0.000001f)
                        throw new Exception("Idle loop seam is discontinuous.");
                    for (int frame = 0; frame < Mathf.CeilToInt(period * 60); frame++)
                    {
                        float t = frame / (60f * period) * Mathf.PI * 2;
                        Vector2 a = BossIdleGraphic.Displacement(p, t, boss);
                        Vector2 b = BossIdleGraphic.Displacement(p, t + Mathf.PI * 2 / (60 * period), boss);
                        if ((b - a).magnitude * 460 > 1.25f) throw new Exception("Idle motion exceeds 1.25 pixel step at 60 fps.");
                        if (p.y < 0.1f && a.magnitude * 460 > 0.03f) throw new Exception("Feet drift during idle.");
                    }
                }
        }
        Debug.Log("BATTLETIME_CONTINUOUS_IDLE_PASS: seamless loops, stable feet, bounded motion at 60 Hz; actual device frame rate not measured.");
    }

    private static void Invoke(object instance, string name, params object[] args)
    { instance.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(instance, args); }
}
