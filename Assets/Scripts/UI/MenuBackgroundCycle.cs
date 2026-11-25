using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // All sheets use the same grid, in reading order.
    [RequireComponent(typeof(Canvas))]
    public sealed class MenuBackgroundCycle : MonoBehaviour
    {
        public Texture2D[] backgrounds;
        [Min(1)] public int gridColumns = 2;
        [Min(1)] public int gridRows = 3;
        [Min(1)] public float secondsPerBackground = 12;
        [Min(0.1f)] public float fadeSeconds = 2;
        [Min(0.1f)] public float framesPerSecond = 3;
        [Range(0, 0.8f)] public float darken = 0.2f;
        private RawImage current;
        private RawImage incoming;
        private AtlasFrameBlender currentFrames;
        private AtlasFrameBlender incomingFrames;
        private double start;

        private void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100;
            current = MakeLayer("Current Background");
            incoming = MakeLayer("Incoming Background");
            currentFrames = new AtlasFrameBlender(current);
            incomingFrames = new AtlasFrameBlender(incoming);
        }

        private RawImage MakeLayer(string label)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }

        private void OnEnable() { start = Time.unscaledTimeAsDouble; }

        private void Update()
        {
            if (backgrounds == null || backgrounds.Length == 0) return;
            double elapsed = Time.unscaledTimeAsDouble - start;
            float period = Mathf.Max(1, secondsPerBackground);
            int index = (int)(elapsed / period) % backgrounds.Length;
            float local = (float)(elapsed % period);
            float fade = Mathf.Clamp(fadeSeconds, 0.1f, period);
            float blend = backgrounds.Length > 1 ? Mathf.Clamp01((local - period + fade) / fade) : 0;
            int count = Mathf.Max(1, gridColumns) * Mathf.Max(1, gridRows);
            double position = elapsed * Mathf.Max(0.1f, framesPerSecond);
            int frame = (int)(position % count);
            float weight = (float)(position - System.Math.Floor(position));
            Draw(current, currentFrames, backgrounds[index], frame, (frame + 1) % count, weight, 1);
            Draw(incoming, incomingFrames, backgrounds[(index + 1) % backgrounds.Length], frame,
                (frame + 1) % count, weight, blend);
        }

        private void Draw(RawImage image, AtlasFrameBlender frames, Texture2D texture,
            int frame, int next, float weight, float alpha)
        {
            image.enabled = texture != null && alpha > 0;
            if (!image.enabled) return;
            image.texture = texture;
            float brightness = 1 - darken;
            image.color = new Color(brightness, brightness, brightness, alpha);
            frames.SetFrames(FrameRect(image, texture, frame), FrameRect(image, texture, next), weight);
        }

        private Rect FrameRect(RawImage image, Texture2D texture, int frame)
        {
            // Cover the display without stretching; crop within this cell only.
            int columns = Mathf.Max(1, gridColumns);
            int rows = Mathf.Max(1, gridRows);
            float cellWidth = 1f / columns;
            float cellHeight = 1f / rows;
            float sourceAspect = (texture.width / (float)columns) / (texture.height / (float)rows);
            var rect = image.rectTransform.rect;
            float displayAspect = rect.width / Mathf.Max(1, rect.height);
            float width = cellWidth;
            float height = cellHeight;
            if (sourceAspect > displayAspect) width *= displayAspect / sourceAspect;
            else height *= sourceAspect / displayAspect;
            // One-pixel inset avoids sampling a neighbouring frame at edges.
            float insetX = 1f / texture.width;
            float insetY = 1f / texture.height;
            float x = (frame % columns) * cellWidth + (cellWidth - width) / 2;
            float y = 1 - (frame / columns + 1) * cellHeight + (cellHeight - height) / 2;
            return new Rect(x + insetX, y + insetY,
                Mathf.Max(insetX, width - 2 * insetX), Mathf.Max(insetY, height - 2 * insetY));
        }
        private void OnDestroy() { currentFrames?.Dispose(); incomingFrames?.Dispose(); }
    }
}
