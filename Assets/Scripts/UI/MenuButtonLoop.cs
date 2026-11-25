using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BattleTime.UI
{
    [RequireComponent(typeof(RawImage))]
    public sealed class MenuButtonLoop : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler
    {
        public int buttonIndex;
        public float framesPerSecond = 8;
        private RawImage image;
        private bool highlighted;
        private Vector3 baseScale;
        private AtlasFrameBlender frameBlender;

        private void Awake()
        {
            image = GetComponent<RawImage>(); baseScale = transform.localScale;
            frameBlender = new AtlasFrameBlender(image);
        }
        private void Update()
        {
            double position = Time.unscaledTimeAsDouble * Mathf.Max(0.1f, framesPerSecond);
            int frame = (int)(position % 8);
            float weight = (float)(position - System.Math.Floor(position));
            frameBlender.SetFrames(FrameRect(frame), FrameRect((frame + 1) % 8), weight);
            transform.localScale = Vector3.Lerp(transform.localScale,
                baseScale * (highlighted ? 1.035f : 1), 1 - Mathf.Exp(-15 * Time.unscaledDeltaTime));
            image.color = highlighted ? Color.white : new Color(0.9f, 0.9f, 0.9f, 1);
        }

        private Rect FrameRect(int frame)
        {
            int row = frame / 2;
            // Generated sheets have slightly different row spacing. Crop each
            // button's actual frame centre rather than shifting the whole UI.
            float centerY = buttonIndex == 1 ? 154 + row * 235 : 141 + row * 256;
            float cellX = frame % 2 * 768;
            return new Rect((cellX + 16) / 1536f,
                1 - (centerY + 96) / 1024f, 736 / 1536f, 192 / 1024f);
        }
        private void OnDestroy() { frameBlender?.Dispose(); }
        public void OnPointerEnter(PointerEventData e) { highlighted = true; }
        public void OnPointerExit(PointerEventData e) { highlighted = false; }
        public void OnSelect(BaseEventData e) { highlighted = true; }
        public void OnDeselect(BaseEventData e) { highlighted = false; }
    }
}
