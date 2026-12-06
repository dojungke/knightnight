using UnityEngine;

namespace TurnBattle
{
    // Each independently drawn part is skinned to a shared skeleton.
    public sealed class SpellbladePartsAnimation : MonoBehaviour
    {
        static Sprite originalSprite;
        static readonly Vector3 RightHand = new Vector3(.50f, -.89f, 0f);
        static readonly Vector3 SwordGrip = new Vector3(.585f, -1.355f, 0f);
        float spriteHeight;

        public static Sprite LoadOriginalSprite()
        {
            if (originalSprite != null) return originalSprite;
            var image = Resources.Load<Sprite>("Allies/SpellbladeSwordSource");
            if (image == null) return null;
            // Crop transparent margins and exclude the separately drawn sword without altering source pixels.
            var rect = new Rect(image.rect.x + 130f, image.rect.y + 420f, 520f, 1180f);
            if (rect.xMax > image.texture.width || rect.yMax > image.texture.height) return image;
            originalSprite = Sprite.Create(image.texture, rect, new Vector2(.5f, .5f), image.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            originalSprite.name = "Spellblade Original";
            return originalSprite;
        }
        public static SpellbladePartsAnimation Create(Transform parent)
        {
            var prefab = Resources.Load<GameObject>("Allies/SpellbladeRigPrefab");
            if (prefab == null) { Debug.LogWarning("Missing imported spellblade rig prefab."); return null; }
            var instance = Instantiate(prefab, parent, false);
            var animation = instance.GetComponent<SpellbladePartsAnimation>();
            if (animation == null) { Destroy(instance); return null; }
            return animation;
        }
        void Awake()
        {
            var root = transform.Find("Rig/Root");
            if (root == null) { Debug.LogError("Spellblade imported skeleton is missing."); enabled = false; return; }
            var rightElbow = root.Find("RightArm/RightElbow");
            var sword = rightElbow != null ? rightElbow.Find("Sword") : null;
            if (sword != null && rightElbow != null)
            {
                // Its source drawing is beside the character: place the actual grip in the hand.
                Vector3 correction = rightElbow.TransformPoint(RightHand) - sword.TransformPoint(SwordGrip);
                sword.position += correction;
            }
            spriteHeight = 11.8f;
        }
        public void SetScale(Vector3 originalScale, float originalHeight) { transform.localScale = originalScale * (originalHeight / spriteHeight); }
    }
}

