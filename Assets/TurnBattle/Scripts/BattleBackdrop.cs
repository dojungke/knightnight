using UnityEngine;

namespace TurnBattle
{
    public sealed class BattleBackdrop : MonoBehaviour
    {
        public Camera battleCamera;
        void LateUpdate()
        {
            var renderer = GetComponent<SpriteRenderer>();
            if (battleCamera == null || renderer == null || renderer.sprite == null) return;
            Vector2 size = renderer.sprite.bounds.size;
            if (size.x <= 0 || size.y <= 0) return;
            float scale = Mathf.Max(2 * battleCamera.orthographicSize * battleCamera.aspect / size.x, 2 * battleCamera.orthographicSize / size.y);
            transform.localScale = new Vector3(scale, scale, 1);
        }
    }
}
