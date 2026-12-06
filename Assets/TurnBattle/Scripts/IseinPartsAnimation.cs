using UnityEngine;
using System.Collections;

namespace TurnBattle
{
    // PSB group coordinates are kept in source pixels so all parts reconstruct the original pose.
    public sealed class IseinPartsAnimation : MonoBehaviour
    {
        static readonly Vector4[] Bounds = {
            new Vector4(73, 236, 562, 928), new Vector4(29, 712, 315, 1080),
            new Vector4(324, 725, 473, 1226), new Vector4(196, 721, 379, 1207),
            new Vector4(396, 426, 528, 801), new Vector4(226, 433, 506, 837),
            new Vector4(174, 423, 343, 815), new Vector4(260, 418, 473, 780),
            new Vector4(57, 140, 510, 544), new Vector4(249, 315, 453, 408),
            new Vector4(147, 80, 525, 278)
        };
        static readonly Vector2[] Joints = {
            new Vector2(300, 410), new Vector2(245, 765), new Vector2(350, 750),
            new Vector2(310, 750), new Vector2(445, 460), new Vector2(350, 630),
            new Vector2(285, 455), new Vector2(350, 445), new Vector2(320, 465),
            new Vector2(320, 465), new Vector2(320, 465)
        };
        [SerializeField] Transform[] pivots = new Transform[11];
        static readonly string[] PartNames = { "뒷머리", "꼬리", "오른다리", "왼다리", "오른팔", "몸", "왼팔", "목도리", "머리", "얼굴", "귀" };
        const float ImageCenterX = 295.5f, ImageCenterY = 653f;

        public static IseinPartsAnimation Create(Transform parent)
        {
            var sprites = new Sprite[Bounds.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i] = Resources.Load<Sprite>("Allies/IseinParts/Part" + i.ToString("00"));
                if (sprites[i] == null)
                {
                    Debug.LogWarning("Missing Isein animation part " + i + "; using the full sprite.");
                    return null;
                }
            }
            var root = new GameObject("Isein Parts"); root.transform.SetParent(parent, false);
            var animation = root.AddComponent<IseinPartsAnimation>();
            for (int i = 0; i < sprites.Length; i++)
            {
                var joint = new GameObject(PartNames[i]).transform; joint.SetParent(root.transform, false);
                joint.localPosition = new Vector3((Joints[i].x - ImageCenterX) / 100f, (ImageCenterY - Joints[i].y) / 100f, 0);
                var part = new GameObject("Sprite", typeof(SpriteRenderer)); part.transform.SetParent(joint, false);
                var bounds = Bounds[i];
                part.transform.localPosition = new Vector3(((bounds.x + bounds.z) * .5f - Joints[i].x) / 100f, (Joints[i].y - (bounds.y + bounds.w) * .5f) / 100f, 0);
                var renderer = part.GetComponent<SpriteRenderer>(); renderer.sprite = sprites[i]; renderer.sortingOrder = 1 + i;
                animation.pivots[i] = joint;
            }
            return animation;
        }

        Animator animator;
        SpriteRenderer aimingArm, otherArm;
        SpriteRenderer bodyRenderer, scarfRenderer;
        int armRestOrder, armRestLayer, otherArmRestOrder, foregroundOffset;
        bool preparing;
        float skillStart, skillDuration;
        SkillTag skillTag;
        int skillHit;
        void Awake() { animator = GetComponent<Animator>(); }
        void UpdateArmOrder(bool preparing)
        {
            if (aimingArm == null)
            {
                var arm = transform.Find("오른팔/Sprite");
                var oppositeArm = transform.Find("왼팔/Sprite");
                var body = transform.Find("몸/Sprite");
                var scarf = transform.Find("목도리/Sprite");
                aimingArm = arm != null ? arm.GetComponent<SpriteRenderer>() : null;
                if (aimingArm == null) return;
                otherArm = oppositeArm != null ? oppositeArm.GetComponent<SpriteRenderer>() : null;
                bodyRenderer = body != null ? body.GetComponent<SpriteRenderer>() : null;
                scarfRenderer = scarf != null ? scarf.GetComponent<SpriteRenderer>() : null;
                armRestOrder = aimingArm.sortingOrder;
                armRestLayer = aimingArm.sortingLayerID;
                if (otherArm != null) otherArmRestOrder = otherArm.sortingOrder;
            }
            if (preparing)
            {
                aimingArm.sortingLayerID = bodyRenderer != null ? bodyRenderer.sortingLayerID : armRestLayer;
                int front = foregroundOffset + armRestOrder;
                if (bodyRenderer != null && bodyRenderer.sortingLayerID == aimingArm.sortingLayerID) front = Mathf.Max(front, bodyRenderer.sortingOrder + 1);
                if (scarfRenderer != null && scarfRenderer.sortingLayerID == aimingArm.sortingLayerID) front = Mathf.Max(front, scarfRenderer.sortingOrder + 1);
                aimingArm.sortingOrder = front;
            }
            else { aimingArm.sortingLayerID = armRestLayer; aimingArm.sortingOrder = foregroundOffset + armRestOrder; }
            if (otherArm != null) otherArm.sortingOrder = foregroundOffset + otherArmRestOrder;
        }
        public void InitializeSorting() { UpdateArmOrder(false); }
        public void SetForegroundOffset(int value) { foregroundOffset = value; UpdateArmOrder(preparing); }
        public void SetScale(Vector3 scale) { transform.localScale = scale; }
        public void SetPreparing(bool value) { preparing = value; UpdateArmOrder(value); if (animator != null && animator.runtimeAnimatorController != null) animator.SetBool("Preparing", value); }
        public void PlayAttack() { if (animator != null && animator.runtimeAnimatorController != null) animator.SetTrigger("Attack"); }
        public void PlayHit() { if (animator != null && animator.runtimeAnimatorController != null) animator.SetTrigger("Hit"); }
        public void PlaySkill(SkillTag tag, int hit, Transform target, float duration)
        {
            preparing = false; UpdateArmOrder(false);
            skillTag = tag; skillHit = hit; skillStart = Time.unscaledTime; skillDuration = duration;
            if (animator != null && animator.runtimeAnimatorController != null) { animator.SetBool("Preparing", false); animator.SetTrigger("Attack"); }
            var swordTransform = transform.Find("왼팔/무기/칼");
            var sword = swordTransform != null ? swordTransform.GetComponent<SpriteRenderer>() : null;
            if (sword != null && target != null && (tag == SkillTag.Snipe || (tag == SkillTag.Burst && hit == 0)))
                StartCoroutine(FlySword(sword, target, duration * .55f, tag == SkillTag.Burst));
        }
        IEnumerator FlySword(SpriteRenderer source, Transform target, float duration, bool spin)
        {
            var projectile = new GameObject("이세인 칼 투사체", typeof(SpriteRenderer));
            var renderer = projectile.GetComponent<SpriteRenderer>(); renderer.sprite = source.sprite;
            renderer.sortingLayerID = source.sortingLayerID; renderer.sortingOrder = source.sortingOrder + 10;
            projectile.transform.position = source.transform.position;
            projectile.transform.rotation = source.transform.rotation;
            projectile.transform.localScale = source.transform.lossyScale;
            var start = projectile.transform.position;
            source.enabled = false;
            float elapsed = 0f;
            while (elapsed < duration && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                projectile.transform.position = Vector3.Lerp(start, target.position, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .06f;
                if (spin) projectile.transform.Rotate(0, 0, 900f * Time.unscaledDeltaTime);
                yield return null;
            }
            if (source != null) source.enabled = true;
            Destroy(projectile);
        }
        void LateUpdate()
        {
            UpdateArmOrder(preparing);
            if (skillDuration <= 0f) return;
            float t = (Time.unscaledTime - skillStart) / skillDuration;
            if (t >= 1f) { skillDuration = 0f; return; }
            float swing = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            if (pivots == null || pivots.Length < 7) return;
            float arm = skillTag == SkillTag.Suppress ? -75f : skillTag == SkillTag.Burst && skillHit > 0 ? 95f : -35f;
            if (pivots[6] != null) pivots[6].localRotation *= Quaternion.Euler(0, 0, arm * swing);
            if (pivots[4] != null) pivots[4].localRotation *= Quaternion.Euler(0, 0, -arm * .35f * swing);
        }
    }
}
