using UnityEngine;
using UnityEngine.UI;

namespace TurnBattle
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TargetArrowGraphic : MaskableGraphic
    {
        const int Segments = 24;
        Vector2 start;
        Vector2 end;
        bool dashed;
        public bool Dashed { get => dashed; set { if (dashed != value) { dashed = value; SetVerticesDirty(); } } }
        public void SetPoints(Vector2 from, Vector2 to)
        {
            start = from;
            end = to;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 delta = end - start;
            float length = delta.magnitude;
            if (length < 1f) return;

            Vector2 control = (start + end) * .5f + Vector2.up * Mathf.Min(length * .12f, 80f);
            float headLength = Mathf.Min(26f, length * .35f);
            float endT = Mathf.Clamp01(1f - headLength / (2f * (end - control).magnitude));
            var vertex = UIVertex.simpleVert;
            vertex.color = color;
            for (int i = 0; i <= Segments; i++)
            {
                float t = endT * i / Segments;
                float u = 1f - t;
                Vector2 point = u * u * start + 2f * u * t * control + t * t * end;
                Vector2 tangent = (u * (control - start) + t * (end - control)).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x);
                vertex.position = point - normal * 3f; mesh.AddVert(vertex);
                vertex.position = point + normal * 3f; mesh.AddVert(vertex);
                if (i > 0 && (!dashed || (i - 1) % 4 < 2))
                {
                    int previous = (i - 1) * 2;
                    mesh.AddTriangle(previous, previous + 1, previous + 3);
                    mesh.AddTriangle(previous, previous + 3, previous + 2);
                }
            }
            float remaining = 1f - endT;
            Vector2 neck = remaining * remaining * start + 2f * remaining * endT * control + endT * endT * end;
            Vector2 headDirection = (end - neck).normalized;
            Vector2 headNormal = new Vector2(-headDirection.y, headDirection.x);
            int head = (Segments + 1) * 2;
            vertex.position = neck - headNormal * 10f; mesh.AddVert(vertex);
            vertex.position = neck + headNormal * 10f; mesh.AddVert(vertex);
            vertex.position = end; mesh.AddVert(vertex);
            mesh.AddTriangle(head, head + 1, head + 2);
        }
    }
}


