using System;
using UnityEditor;
using UnityEngine;

public static class AtlasBlendValidation
{
    [MenuItem("BattleTime/Validate animation blending")]
    public static void Validate()
    {
        var shader = Resources.Load<Shader>("UI/AtlasBlend");
        if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
            throw new Exception("Atlas interpolation shader failed to compile or is unsupported.");

        var texture = new Texture2D(2, 1, TextureFormat.RGBAFloat, false, true);
        texture.filterMode = FilterMode.Point;
        var material = new Material(shader);
        var target = new RenderTexture(1, 1, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        var result = new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true);
        var previous = RenderTexture.active;
        target.Create();
        try
        {
            material.SetVector("_FrameA", new Vector4(0, 0, 0.5f, 1));
            material.SetVector("_FrameB", new Vector4(0.5f, 0, 0.5f, 1));
            texture.SetPixels(new[] { Color.red, Color.blue }); texture.Apply();
            Check(0, new Color(1, 0, 0, 1));
            Check(0.5f, new Color(0.5f, 0, 0.5f, 1));
            Check(1, new Color(0, 0, 1, 1));
            // Transparent hidden RGB must not create white or dark fringes.
            texture.SetPixels(new[] { new Color(1, 1, 1, 0), Color.red }); texture.Apply();
            Check(0.5f, new Color(0.5f, 0, 0, 0.5f));
            material.SetColor("_Color", new Color(1, 1, 1, 0.5f));
            Check(0.5f, new Color(0.25f, 0, 0, 0.25f));
            material.SetColor("_Color", Color.white);
            material.SetFloat("_RemoveBlack", 1);
            texture.SetPixels(new[] { Color.black, new Color(1, 0.7f, 0, 1) }); texture.Apply();
            Check(0, Color.clear);
            Check(1, new Color(1, 0.7f, 0, 1));
            Check(0.5f, new Color(0.5f, 0.35f, 0, 0.5f));
            Debug.Log("BATTLETIME_ATLAS_BLEND_PASS: endpoints, midpoint, transparent edges, group fade and soul black-background removal validated on GPU.");
        }
        finally
        {
            RenderTexture.active = previous;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(result);
            UnityEngine.Object.DestroyImmediate(material);
            UnityEngine.Object.DestroyImmediate(texture);
        }

        void Check(float weight, Color expected)
        {
            material.SetFloat("_FrameBlend", weight);
            RenderTexture.active = target;
            GL.Clear(true, true, Color.clear);
            Graphics.Blit(texture, target, material);
            result.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); result.Apply();
            Color actual = result.GetPixel(0, 0);
            float error = Mathf.Max(Mathf.Abs(actual.r - expected.r), Mathf.Abs(actual.g - expected.g),
                Mathf.Abs(actual.b - expected.b), Mathf.Abs(actual.a - expected.a));
            if (error > 0.03f) throw new Exception($"Atlas interpolation test weight={weight}: expected {expected}, got {actual}.");
        }
    }
}
