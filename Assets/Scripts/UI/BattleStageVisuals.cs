using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // Separate from cinematic portraits: fixed feet and a shared cell crop prevent
    // frame-by-frame auto-fitting from making the characters change size.
    public sealed class BattleStageVisuals : MonoBehaviour
    {
        public RawImage[] Bosses { get; private set; }
        public bool HasAllAtlases { get; private set; }
        public float FuryIntensity {get;set;}
        private CanvasGroup group;
        private RawImage background;
        private double started;
        private const int Columns = 4, Rows = 2, Count = 8;

        public void Initialize(Texture2D[] fallback)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0; group.blocksRaycasts = false; group.interactable = false;
            background = Picture("Ruined Throne Room", transform);
            background.texture = Resources.Load<Texture2D>("Battle/RuinedThrone_v1");
            background.rectTransform.sizeDelta = new Vector2(1920, 1080);
            var aspect = background.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = 16f / 9;
            background.color = new Color(0.64f, 0.64f, 0.72f, 1);
            Bosses = new RawImage[3];
            string[] names = { "Jheremy", "Marco", "Steven" };
            HasAllAtlases = true;
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject(names[i] + " Idle Loop", typeof(RectTransform), typeof(CanvasRenderer), typeof(BossIdleGraphic));
                go.transform.SetParent(transform, false);
                var image = go.GetComponent<BossIdleGraphic>();
                image.Character = i;
                Bosses[i] = image;
                var atlas = Resources.Load<Texture2D>("Battle/" + names[i] + "_Idle_v1");
                image.texture = atlas != null ? atlas : fallback[i];
                HasAllAtlases &= atlas != null;
                // All generated frames occupy square cells. 460 includes safety
                // margins; the visible silhouettes remain close to 420 units tall.
                image.rectTransform.sizeDelta = new Vector2(460, 460);
                image.rectTransform.anchoredPosition = new Vector2((i - 1) * 470, 270);
                if (atlas != null) image.uvRect = Cell(0);
                var energy = new GameObject(names[i] + " Weapon Energy", typeof(RectTransform), typeof(CanvasRenderer), typeof(WeaponEnergyGraphic));
                energy.transform.SetParent(go.transform, false);
                var energyRect = energy.GetComponent<RectTransform>();
                energyRect.anchorMin = Vector2.zero; energyRect.anchorMax = Vector2.one;
                energyRect.offsetMin = energyRect.offsetMax = Vector2.zero;
                energy.GetComponent<WeaponEnergyGraphic>().Owner = image;
            }
            started = Time.unscaledTimeAsDouble;
            // Desktop/mobile target; actual throughput remains hardware-dependent.
            Application.targetFrameRate = 60;
        }

        public void SetReveal(float amount) { if (group != null) group.alpha = Mathf.Clamp01(amount); }

        private void LateUpdate()
        {
            if (group == null || group.alpha <= 0) return;
            double time = Time.unscaledTimeAsDouble - started;
            // Very small ambient light variation, no camera shake behind the UI.
            float light = 0.68f + 0.012f * Mathf.Sin((float)time * 0.7f);
            background.color = new Color(light * 0.94f, light * 0.94f, light * 1.05f, 1);
            background.color=Color.Lerp(background.color,new Color(.76f,.33f,.26f,1),Mathf.Clamp01(FuryIntensity)*.75f);
        }

        public static Rect Cell(int index)
        {
            // A small texel inset keeps neighboring transparent cells out.
            const float inset = 0.0006f;
            return new Rect((index % Columns) / (float)Columns + inset,
                1 - (index / Columns + 1) / (float)Rows + inset,
                1f / Columns - 2 * inset, 1f / Rows - 2 * inset);
        }

        private static RawImage Picture(string label, Transform parent)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<RawImage>(); image.raycastTarget = false;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            return image;
        }
    }
}
