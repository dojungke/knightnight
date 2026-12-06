using System.Collections;
using UnityEngine;

namespace TurnBattle
{
    // Animates the PSD Importer's weighted skeleton; rotations are relative to its bind pose.
    public sealed class IseinRigAnimation : MonoBehaviour
    {
        Transform torso, head, leftArm, leftForearm, rightArm, rightForearm, tail, hair;
        Quaternion[] rest;
        Transform[] bones;
        SpriteRenderer aimingArm, otherArm;
        SpriteRenderer bodyRenderer, scarfRenderer;
        SpriteRenderer[] rigLayers;
        int armRestOrder, armRestLayer, otherArmRestOrder, foregroundOffset;
        public SpriteRenderer sword;
        bool preparing;
        bool focused;
        float aimBlend, focusBlend;
        float actionStart, actionDuration, hitUntil;
        SkillTag action;
        int hitIndex;
        void Awake()
        {
            var rig = transform.Find("Rig");
            if (rig == null) return;
            // bone_3/bone_4 carry the weapon and deform layer 7. The copied
            // layer belongs to bone_5/bone_6, the other arm.
            var armPart = rig.Find("레이어 7");
            var otherArmPart = rig.Find("레이어 7 복사");
            var bodyPart = rig.Find("레이어 16");
            var scarfPart = rig.Find("레이어 20");
            aimingArm = armPart != null ? armPart.GetComponent<SpriteRenderer>() : null;
            otherArm = otherArmPart != null ? otherArmPart.GetComponent<SpriteRenderer>() : null;
            bodyRenderer = bodyPart != null ? bodyPart.GetComponent<SpriteRenderer>() : null;
            scarfRenderer = scarfPart != null ? scarfPart.GetComponent<SpriteRenderer>() : null;
            var layers = new System.Collections.Generic.List<SpriteRenderer>();
            foreach (Transform child in rig)
            {
                var renderer = child.GetComponent<SpriteRenderer>();
                if (renderer != null && renderer != aimingArm && renderer != otherArm) layers.Add(renderer);
            }
            rigLayers = layers.ToArray();
            if (aimingArm != null) { armRestOrder = aimingArm.sortingOrder; armRestLayer = aimingArm.sortingLayerID; }
            if (otherArm != null) otherArmRestOrder = otherArm.sortingOrder;
            torso = rig.Find("bone_1");
            if (torso == null) return;
            head = torso.Find("bone_2"); leftArm = torso.Find("bone_3"); rightArm = torso.Find("bone_5");
            leftForearm = leftArm != null ? leftArm.Find("bone_4") : null;
            rightForearm = rightArm != null ? rightArm.Find("bone_6") : null;
            tail = torso.Find("bone_11"); hair = head != null ? head.Find("bone_13") : null;
            bones = new[] { torso, head, leftArm, leftForearm, rightArm, rightForearm, tail, hair };
            rest = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null) rest[i] = bones[i].localRotation;
        }
        public void SetScale(Vector3 scale) { transform.localScale = scale; }
        public void SetForegroundOffset(int value) { foregroundOffset = value; }
        public void SetPreparing(bool value) { preparing = value; }
        public void SetFocused(bool value) { focused = value; }
        public void PlayAttack() { PlaySkill(SkillTag.Suppress, 0, null, .38f); }
        public void PlayHit() { hitUntil = Time.unscaledTime + .28f; }
        public void PlaySkill(SkillTag tag, int hit, Transform target, float duration)
        {
            preparing = false; action = tag; hitIndex = hit; actionStart = Time.unscaledTime; actionDuration = duration;
            if (sword != null && target != null && (tag == SkillTag.Snipe || (tag == SkillTag.Burst && hit == 0)))
                StartCoroutine(FlySword(sword, target, duration * .55f, tag == SkillTag.Burst));
        }
        IEnumerator FlySword(SpriteRenderer source, Transform target, float duration, bool spin)
        {
            var projectile = new GameObject("이세인 칼 투사체", typeof(SpriteRenderer));
            var render = projectile.GetComponent<SpriteRenderer>(); render.sprite = source.sprite;
            render.sortingLayerID = source.sortingLayerID; render.sortingOrder = source.sortingOrder + 10;
            projectile.transform.position = source.transform.position; projectile.transform.rotation = source.transform.rotation;
            projectile.transform.localScale = source.transform.lossyScale;
            Vector3 start = projectile.transform.position;
            source.enabled = false;
            float elapsed = 0;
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
            if (bones == null) return;
            float idle = Mathf.Sin(Time.unscaledTime * 2.2f);
            float t = actionDuration > 0 ? (Time.unscaledTime - actionStart) / actionDuration : 1f;
            float swing = t < 1f ? Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) : 0f;
            float arm = action == SkillTag.Suppress ? -55f : action == SkillTag.Burst && hitIndex > 0 ? 70f : -38f;
            float hit = Mathf.Clamp01((hitUntil - Time.unscaledTime) / .28f);
            aimBlend = Mathf.MoveTowards(aimBlend, preparing ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            if (aimingArm != null)
            {
                if (aimBlend > 0f)
                {
                    aimingArm.sortingLayerID = bodyRenderer != null ? bodyRenderer.sortingLayerID : armRestLayer;
                    int front = foregroundOffset + armRestOrder;
                    foreach (var layer in rigLayers)
                        if (layer != null && layer.sortingLayerID == aimingArm.sortingLayerID) front = Mathf.Max(front, layer.sortingOrder + 1);
                    aimingArm.sortingOrder = front;
                }
                else { aimingArm.sortingLayerID = armRestLayer; aimingArm.sortingOrder = foregroundOffset + armRestOrder; }
            }
            if (otherArm != null) otherArm.sortingOrder = foregroundOffset + otherArmRestOrder;
            focusBlend = Mathf.MoveTowards(focusBlend, focused && !preparing && t >= 1f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            float[] angles = { idle * (.7f + focusBlend) + hit * 5f, idle * (-1.2f - focusBlend) - hit * 5f,
                Mathf.Lerp(arm * swing + focusBlend * (3f + idle), 38f, aimBlend), Mathf.Lerp(-arm * .4f * swing + focusBlend * 2f, 4f, aimBlend),
                Mathf.Lerp(-arm * .25f * swing - focusBlend * 3f, 0f, aimBlend), Mathf.Lerp(arm * .2f * swing, 0f, aimBlend),
                idle * (3f + focusBlend * 2f), -idle * (2f + focusBlend) };
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null)
                bones[i].localRotation = rest[i] * Quaternion.Euler(0, 0, angles[i]);
        }
    }
}
