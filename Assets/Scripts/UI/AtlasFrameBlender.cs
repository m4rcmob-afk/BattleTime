using System;
using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // One lightweight material per image. Interpolates at display refresh rate,
    // independently of how many authored keyframes the texture contains.
    public sealed class AtlasFrameBlender : IDisposable
    {
        private static readonly int FrameA = Shader.PropertyToID("_FrameA");
        private static readonly int FrameB = Shader.PropertyToID("_FrameB");
        private static readonly int Blend = Shader.PropertyToID("_FrameBlend");
        private readonly RawImage image;
        private readonly Material material;
        private readonly Material previousMaterial;
        private readonly Rect previousUV;

        public AtlasFrameBlender(RawImage target, bool removeBlack = false)
        {
            image = target;
            previousMaterial = target.material;
            previousUV = target.uvRect;
            var shader = Resources.Load<Shader>("UI/AtlasBlend");
            if (shader == null || !shader.isSupported)
            {
                Debug.LogError("AtlasBlend shader is missing or unsupported.", target);
                return;
            }
            material = new Material(shader) { name = target.name + " Frame Interpolation", hideFlags = HideFlags.DontSave };
            material.SetFloat("_RemoveBlack", removeBlack ? 1 : 0);
            image.material = material;
            image.uvRect = new Rect(0, 0, 1, 1);
        }

        public void SetFrames(Rect current, Rect next, float weight)
        {
            if (material == null) { image.uvRect = current; return; }
            material.SetVector(FrameA, new Vector4(current.x, current.y, current.width, current.height));
            material.SetVector(FrameB, new Vector4(next.x, next.y, next.width, next.height));
            material.SetFloat(Blend, Mathf.Clamp01(weight));
        }

        public void Dispose()
        {
            if (image != null) { image.material = previousMaterial; image.uvRect = previousUV; }
            if (material != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(material);
                else UnityEngine.Object.DestroyImmediate(material);
            }
        }
    }
}
