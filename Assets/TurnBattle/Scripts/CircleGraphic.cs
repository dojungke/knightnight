using UnityEngine;
using UnityEngine.UI;

namespace TurnBattle
{
    // A generated circle keeps the visual and drop area circular at any UI scale.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CircleGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        public bool hexagon;
        int Segments => hexagon ? 6 : 48;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            var vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = center;
            mesh.AddVert(vertex);
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                vertex.position = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                mesh.AddVert(vertex);
            }
            for (int i = 1; i <= Segments; i++) mesh.AddTriangle(0, i, i + 1);
        }
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var point)) return false;
            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            Vector2 local = point - rect.center;
            if (!hexagon) return local.sqrMagnitude <= radius * radius;
            float x = Mathf.Abs(local.x), y = Mathf.Abs(local.y);
            return x <= radius && y <= radius * .8660254f && .8660254f * x + .5f * y <= radius * .8660254f;
        }
    }
}

