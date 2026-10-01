using UnityEngine;
using UnityEngine.UI;

namespace Atlas.Dialogue
{
    // A small rounded speech surface built from UI geometry, with no texture dependency.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SpeechBubbleGraphic : MaskableGraphic
    {
        public float radius = 16f;
        public bool showTail = true;
        public bool tailOnRight;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float corner = Mathf.Min(radius, Mathf.Min(r.width, r.height) * 0.5f);
            mesh.AddVert(r.center, color, Vector2.zero);
            for (int c = 0; c < 4; c++)
            {
                Vector2 center = new Vector2(c < 2 ? r.xMax - corner : r.xMin + corner,
                    c == 0 || c == 3 ? r.yMax - corner : r.yMin + corner);
                for (int step = 0; step <= 6; step++)
                {
                    float angle = (90f - c * 90f - step * 15f) * Mathf.Deg2Rad;
                    mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * corner, color, Vector2.zero);
                }
            }
            for (int i = 1; i <= 28; i++) mesh.AddTriangle(0, i, i == 28 ? 1 : i + 1);
            if (!showTail) return;
            float edge = tailOnRight ? r.xMax : r.xMin;
            float direction = tailOnRight ? 1f : -1f;
            float height = Mathf.Lerp(r.yMin, r.yMax, 0.38f);
            mesh.AddVert(new Vector2(edge, height + 9f), color, Vector2.zero);
            mesh.AddVert(new Vector2(edge + direction * 17f, height - 6f), color, Vector2.zero);
            mesh.AddVert(new Vector2(edge, height - 9f), color, Vector2.zero);
            mesh.AddTriangle(29, 30, 31);
        }
    }
}
