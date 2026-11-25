using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // One batched UI mesh per weapon owner. Analytic lifetimes avoid particle
    // spawning/Destroy allocations and stay smooth with variable display rates.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WeaponEnergyGraphic : MaskableGraphic
    {
        public BossIdleGraphic Owner { get; set; }
        private float clock;
        private static readonly Color Fire = new Color(1, 0.22f, 0.055f);
        private static readonly Color Ice = new Color(0.1f, 0.8f, 1);

        protected override void Awake() { base.Awake(); raycastTarget = false; }
        private void LateUpdate()
        {
            if (canvasRenderer.cull) return;
            clock = (float)(Time.unscaledTimeAsDouble % 3600);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Owner == null) return;
            if (Owner.Character == 0)
            {
                Emit(vh, new Vector2(.39f,.59f), new Vector2(.30f,.43f), Fire, 28, 0);
                Emit(vh, new Vector2(.59f,.59f), new Vector2(.70f,.43f), Ice, 28, 1);
            }
            else if (Owner.Character == 1)
            {
                Emit(vh, new Vector2(.27f,.72f), new Vector2(.64f,.12f), Ice, 40, 2);
                Emit(vh, new Vector2(.27f,.72f), new Vector2(.64f,.12f), Fire, 20, 3);
            }
            else
            {
                Emit(vh, new Vector2(.49f,.61f), new Vector2(.73f,.47f), Ice, 36, 4);
                Emit(vh, new Vector2(.61f,.54f), new Vector2(.73f,.47f), Fire, 12, 5);
            }
        }

        private void Emit(VertexHelper vh, Vector2 from, Vector2 to, Color tint, int count, int seed)
        {
            Rect rect = GetPixelAdjustedRect();
            for (int i = 0; i < count; i++)
            {
                float hash = Mathf.Repeat(i * .618034f + seed * .271f, 1);
                float age = Mathf.Repeat(clock * (.65f + hash * .4f) + i * .381966f + seed * .19f, 1);
                Vector2 basePoint = Vector2.Lerp(from, to, hash);
                Vector2 point = Owner.AnimatedPoint(basePoint);
                float side = Mathf.Sin(i * 17.13f + seed * 2.1f);
                point += new Vector2(side * (.008f + age * .025f), age * (.045f + hash * .045f));
                point.x += Mathf.Sin(age * 5 + i) * age * .009f;
                Vector2 position = new Vector2(rect.x + point.x * rect.width, rect.y + point.y * rect.height);
                float alpha = Mathf.Sin(age * Mathf.PI) * .85f;
                float size = (2.2f + hash * 2.8f) * (1 - age * .65f);
                Diamond(vh, position, size * 2.4f, new Color(tint.r, tint.g, tint.b, alpha * .12f));
                Diamond(vh, position, size, new Color(tint.r, tint.g, tint.b, alpha));
                if (hash > .72f)
                    Diamond(vh, position, size * .45f, new Color(1, 1, .85f, alpha));
            }
        }

        private static void Diamond(VertexHelper vh, Vector2 p, float radius, Color tint)
        {
            int index = vh.currentVertCount;
            vh.AddVert(p + Vector2.up * radius, tint, Vector2.zero);
            vh.AddVert(p + Vector2.right * radius, tint, Vector2.zero);
            vh.AddVert(p + Vector2.down * radius, tint, Vector2.zero);
            vh.AddVert(p + Vector2.left * radius, tint, Vector2.zero);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
