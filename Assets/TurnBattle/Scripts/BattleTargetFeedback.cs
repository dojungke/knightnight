using UnityEngine;
using UnityEngine.UI;

namespace TurnBattle
{
    // Visual feedback never intercepts the pointer used by the drop targets.
    public sealed class BattleTargetFeedback : MonoBehaviour
    {
        CanvasGroup group;
        GameObject ownerGlow, validGlow, mutedOverlay;
        float visibility;
        bool wanted, built;

        public void Show(bool owner, bool valid, bool circle)
        {
            if (!built) Build(circle);
            if (ownerGlow != null) ownerGlow.SetActive(owner);
            if (validGlow != null) validGlow.SetActive(valid && !owner);
            if (mutedOverlay != null) mutedOverlay.SetActive(!valid);
            wanted = true;
            gameObject.SetActive(true);
        }
        public void Hide() { wanted = false; }
        void LateUpdate()
        {
            if (group == null) return;
            visibility = Mathf.MoveTowards(visibility, wanted ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            group.alpha = visibility * (.9f + .1f * Mathf.Sin(Time.unscaledTime * 3f));
            if (!wanted && visibility <= 0f) gameObject.SetActive(false);
        }
        void Build(bool circle)
        {
            built = true;
            group = gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false; group.alpha = 0;
            if (circle)
            {
                var ring = NewRect(transform, "Available glow", Vector2.zero, Vector2.one).gameObject.AddComponent<TargetFeedbackRing>();
                ring.color = new Color(1f, .86f, .35f, .85f); ring.raycastTarget = false; validGlow = ring.gameObject;
                var dim = NewRect(transform, "Unavailable shade", Vector2.zero, Vector2.one).gameObject.AddComponent<CircleGraphic>();
                dim.color = new Color(.02f, .025f, .035f, .42f); dim.raycastTarget = false; mutedOverlay = dim.gameObject;
                return;
            }
            var owner = NewRect(transform, "Owner glow", new Vector2(.02f, -.05f), new Vector2(.98f, .13f)).gameObject.AddComponent<TargetSoftGlow>();
            owner.color = new Color(.38f, 1f, .55f, .8f); owner.raycastTarget = false; ownerGlow = owner.gameObject;
            var available = NewRect(transform, "Available glow", new Vector2(-.13f, -.1f), new Vector2(1.13f, .18f)).gameObject.AddComponent<TargetSoftGlow>();
            available.color = new Color(1f, .83f, .3f, .7f); available.raycastTarget = false; validGlow = available.gameObject;

        }
        static RectTransform NewRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rect.SetParent(parent, false);
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TargetFeedbackRing : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); const int segments = 48;
            Rect rect = GetPixelAdjustedRect(); Vector2 center = rect.center;
            float outer = Mathf.Min(rect.width, rect.height) * .5f, inner = Mathf.Max(0, outer - 2.5f);
            var vertex = UIVertex.simpleVert; vertex.color = color;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments; var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vertex.position = center + direction * outer; mesh.AddVert(vertex);
                vertex.position = center + direction * inner; mesh.AddVert(vertex);
                if (i == 0) continue;
                int index = (i - 1) * 2; mesh.AddTriangle(index, index + 1, index + 3); mesh.AddTriangle(index, index + 3, index + 2);
            }
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TargetSoftGlow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); const int segments = 48;
            Rect rect = GetPixelAdjustedRect(); Vector2 center = rect.center;
            var vertex = UIVertex.simpleVert; Color transparent = color; transparent.a = 0f;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector2 ellipse = new Vector2(Mathf.Cos(angle) * rect.width * .5f, Mathf.Sin(angle) * rect.height * .5f);
                vertex.position = center + ellipse * .35f; vertex.color = transparent; mesh.AddVert(vertex);
                vertex.position = center + ellipse * .68f; vertex.color = color; mesh.AddVert(vertex);
                vertex.position = center + ellipse; vertex.color = transparent; mesh.AddVert(vertex);
                if (i == 0) continue;
                int index = (i - 1) * 3;
                mesh.AddTriangle(index, index + 1, index + 4); mesh.AddTriangle(index, index + 4, index + 3);
                mesh.AddTriangle(index + 1, index + 2, index + 5); mesh.AddTriangle(index + 1, index + 5, index + 4);
            }
        }
    }
}
