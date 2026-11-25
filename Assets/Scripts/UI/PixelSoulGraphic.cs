using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // Code-native heart silhouette; no external texture or character sprite.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PixelSoulGraphic : MaskableGraphic
    {
        private static readonly string[] Rows = { "01100110", "11111111", "11111111", "01111110", "00111100", "00011000" };
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float unit = Mathf.Min(r.width / 8, r.height / 6);
            for (int y = 0; y < Rows.Length; y++)
                for (int x = 0; x < 8; x++)
                {
                    if (Rows[y][x] != '1') continue;
                    float left = (x - 4) * unit, top = (3 - y) * unit;
                    int n = vh.currentVertCount;
                    vh.AddVert(new Vector3(left, top - unit), color, Vector2.zero);
                    vh.AddVert(new Vector3(left, top), color, Vector2.zero);
                    vh.AddVert(new Vector3(left + unit, top), color, Vector2.zero);
                    vh.AddVert(new Vector3(left + unit, top - unit), color, Vector2.zero);
                    vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n + 2, n + 3, n);
                }
        }
    }
}
