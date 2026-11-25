using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // A stable sprite pose on a deformable mesh. Sampling distinct painted poses
    // with a crossfade made faces/limbs ghost; this keeps one crisp silhouette.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BossIdleGraphic : RawImage
    {
        public int Character { get; set; }
        public const int Columns = 24, Rows = 40;
        private double start;
        private float phase;
        public bool ManualMotion { get; set; }
        public float DeformationStrength { get; set; } = 1;
        public void SetMotionTime(float seconds) { phase = seconds * Mathf.PI * 2 / Periods[Character] + Character * 1.7f; SetVerticesDirty(); }
        private static readonly float[] Periods = { 2.0f, 2.6f, 2.2f };
        public Vector2 AnimatedPoint(Vector2 point) => point + Displacement(point, phase, Character);

        protected override void Awake()
        {
            base.Awake(); start = Time.unscaledTimeAsDouble;
            raycastTarget = false;
        }

        private void LateUpdate()
        {
            if (ManualMotion) return;
            if (canvasRenderer.cull) return;
            phase = (float)((Time.unscaledTimeAsDouble - start) % Periods[Character]) / Periods[Character] * Mathf.PI * 2;
            phase += Character * 1.7f;
            SetVerticesDirty();
        }

        // Normalized coordinates are in the square atlas cell (feet around y=.05).
        // Analytic periodic weights keep the soles still and the head rigid.
        public static Vector2 Displacement(Vector2 p, float time, int character)
        {
            float breath = Mathf.Sin(time);
            float follow = Mathf.Sin(time - 0.4f);
            float body = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.12f, 0.52f, p.y));
            float head = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.76f, 0.84f, p.y));
            float side = Mathf.Abs(p.x - 0.5f) * 2;
            float cloth = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.2f, 0.55f, side));
            // Cloth wave tapers at the fur collar and below the knee. Marco's
            // cape has a wider region and a stronger, delayed secondary motion.
            cloth *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.14f, 0.30f, p.y));
            cloth *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.69f, 0.82f, p.y));
            float ripple = Mathf.Sin(time - p.y * 3.2f) * Mathf.Sin(time - p.y * 3.2f + 1.2f) * 0.5f;
            float dx = body * follow * 0.006f;
            dx += cloth * (character == 1 ? 0.027f : 0.012f) * (Mathf.Sin(time - p.y * 2.4f) + ripple * 0.25f);
            float dy = body * breath * (character == 1 ? 0.014f : 0.012f);
            // Independent hands/weapon settling, not a whole-character bounce.
            float hands = Mathf.Exp(-Mathf.Pow((p.y - 0.57f) / 0.17f, 2));
            hands *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.12f, 0.38f, side));
            dy += hands * Mathf.Sin(time + (p.x < 0.5f ? -0.45f : 0.55f)) * (character == 2 ? 0.008f : 0.012f);
            // Keep facial features coherent; fade out local deformation on head.
            dx = Mathf.Lerp(dx, follow * 0.006f, head);
            dy = Mathf.Lerp(dy, breath * (character == 1 ? 0.014f : 0.012f), head);
            return new Vector2(dx, dy);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            for (int y = 0; y <= Rows; y++)
                for (int x = 0; x <= Columns; x++)
                {
                    var p = new Vector2(x / (float)Columns, y / (float)Rows);
                    Vector2 d = Displacement(p, phase, Character) * DeformationStrength;
                    vh.AddVert(new Vector3(rect.x + (p.x + d.x) * rect.width,
                        rect.y + (p.y + d.y) * rect.height), color,
                        new Vector2(uvRect.x + p.x * uvRect.width, uvRect.y + p.y * uvRect.height));
                }
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    int a = y * (Columns + 1) + x;
                    vh.AddTriangle(a, a + Columns + 1, a + 1);
                    vh.AddTriangle(a + 1, a + Columns + 1, a + Columns + 2);
                }
        }
    }
}
