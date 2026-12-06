using System.Collections.Generic;
using UnityEngine;

namespace TurnBattle
{
    // A stable world object: visual prefabs can animate independently of the Canvas.
    public sealed class BattleActor : MonoBehaviour
    {
        Camera battleCamera;
        Vector2 viewportPosition;
        GameObject visual;
        SpriteRenderer characterRenderer;
        Sprite idleSprite, prepareSprite, attackSprite;
        IseinPartsAnimation iseinParts;
        IseinRigAnimation iseinRig;
        SpellbladePartsAnimation spellbladeParts;
        bool preparing;
        float attackUntil;
        float hitUntil, attackDirection = 1f, hitDirection = 1f;
        float skillStart, skillDuration;
        Vector3 skillOffset;
        Vector3 visualBasePosition;
        Vector3 visualBaseScale;
        bool emphasizeSkills;
        bool presentingCast;
        bool hoverFocus;
        float presentationAmount;
        float skillEmphasis = 1f;
        float depthScale = 1f;
        readonly Dictionary<SpriteRenderer, int> originalSortingOrders = new Dictionary<SpriteRenderer, int>();
        readonly List<SpriteRenderer> boundsRenderers = new List<SpriteRenderer>();
        int foregroundOrder;
        bool alive = true, presentationHidden;
        BattleActor previewAnchor;
        int previewSlot;
        float previewAmount;
        Vector3 lastPreviewOffset;
        Vector3 frozenPreviewPosition;
        bool previewFrozen;
        bool previewCastDim;
        public bool PresentationHidden => presentationHidden;
        public bool IsTargetPreviewVisible => previewAnchor != null || previewAmount > .01f;
        public bool IsPresenting => emphasizeSkills && (hoverFocus || preparing || presentingCast || Time.unscaledTime < attackUntil || (skillDuration > 0f && Time.unscaledTime < skillStart + skillDuration));
        public Vector3 VisualWorldPosition => visual != null ? visual.transform.position : transform.position;
        public bool TryGetVisualBounds(out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            if (visual == null || !visual.activeInHierarchy) return false;
            visual.GetComponentsInChildren(false, boundsRenderers);
            foreach (var renderer in boundsRenderers)
            {
                if (!renderer.enabled || renderer.sprite == null) continue;
                if (!found) { bounds = renderer.bounds; found = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            return found;
        }
        public float PresentationScale => skillEmphasis * depthScale;
        float spriteHeight = 1.3f;
        float viewportSlotWidth;
        Vector3 formationCameraPosition;
        Vector3 formationOffset;
        float formationCameraSize;
        readonly Dictionary<SpriteRenderer, Color> originalSpriteColors = new Dictionary<SpriteRenderer, Color>();
        bool targetingDim;
        float targetingDimAmount;
        public static BattleActor Create(Transform parent, Camera camera, Vector2 position, GameObject prefab, Sprite sprite, Color color, string actorName, float desiredSpriteHeight = 1.3f, float maximumViewportWidth = 0f)
        {
            var actor = new GameObject(actorName + " Actor").AddComponent<BattleActor>();
            actor.transform.SetParent(parent, false); actor.battleCamera = camera; actor.viewportPosition = position; actor.spriteHeight = desiredSpriteHeight; actor.viewportSlotWidth = maximumViewportWidth;
            if (camera != null) { actor.formationCameraPosition = camera.transform.position; actor.formationCameraSize = camera.orthographicSize; }
            if (prefab != null) actor.visual = Instantiate(prefab, actor.transform, false);
            else
            {
                actor.visual = new GameObject("Placeholder Visual"); actor.visual.transform.SetParent(actor.transform, false);
                if (sprite != null)
                {
                    var art = new GameObject("Character Sprite", typeof(SpriteRenderer)); art.transform.SetParent(actor.visual.transform, false);
                    var renderer = art.GetComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sortingOrder = 1;
                    actor.characterRenderer = renderer; actor.idleSprite = sprite;
                    float height = Mathf.Max(.001f, renderer.sprite.bounds.size.y); art.transform.localScale = Vector3.one * (actor.spriteHeight / height);
                }
                else
                {
                    var body = Shape("Body", actor.visual.transform, color, new Vector3(0, -.15f, 0), new Vector3(.75f, .9f, 1));
                    Shape("Head", actor.visual.transform, Color.Lerp(color, Color.white, .3f), new Vector3(0, .52f, 0), new Vector3(.43f, .43f, 1));
                }
            }
            if (actor.characterRenderer == null) actor.FitPrefabVisual();
            actor.visualBasePosition = actor.visual.transform.localPosition;
            actor.visualBaseScale = actor.visual.transform.localScale;
            actor.UpdatePosition(); actor.UpdatePose(); return actor;
        }
        public void EnableSkillEmphasis()
        {
            emphasizeSkills = true;
            if (characterRenderer == null && visual != null)
            {
                FitPrefabVisual();
                visualBaseScale = visual.transform.localScale;
            }
        }
        public void SetSkillPresentation(bool active) { presentingCast = active; }
        public void ReverseFacing()
        {
            visualBaseScale.x = -visualBaseScale.x;
            UpdatePose();
        }
        public void SetFormationOffset(Vector3 offset)
        {
            formationOffset = offset;
            UpdatePosition();
        }
        public void SetHoverFocus(bool active)
        {
            hoverFocus = active;
            if (iseinRig != null) iseinRig.SetFocused(active);
        }
        public void SetTargetPreview(BattleActor anchor, int slot = 0)
        {
            previewAnchor = anchor; previewSlot = slot; previewFrozen = false; previewCastDim = false;
            if (anchor != null) CaptureSpriteColors();
        }
        public void FreezeTargetPreviewPosition(bool dimDuringCast)
        {
            if (previewAnchor == null || visual == null) return;
            frozenPreviewPosition = visual.transform.position;
            lastPreviewOffset = frozenPreviewPosition - transform.position - visualBasePosition;
            previewAmount = 1f;
            previewFrozen = true;
            previewCastDim = dimDuringCast;
        }
        void FitPrefabVisual()
        {
            var renderers = visual.GetComponentsInChildren<SpriteRenderer>();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            if (bounds.size.y <= .001f) return;
            float scale = spriteHeight / bounds.size.y;
            if (!emphasizeSkills && battleCamera != null && viewportSlotWidth > 0f && battleCamera.orthographic && bounds.size.x > .001f)
            {
                float available = formationCameraSize * 2f * battleCamera.aspect * viewportSlotWidth * .9f;
                scale = Mathf.Min(scale, available / bounds.size.x);
            }
            visual.transform.localScale *= scale;
        }
        static GameObject Shape(string name, Transform parent, Color color, Vector3 position, Vector3 size)
        {
            var shape = new GameObject(name, typeof(SpriteRenderer)); shape.transform.SetParent(parent, false); shape.transform.localPosition = position; shape.transform.localScale = size;
            var renderer = shape.GetComponent<SpriteRenderer>(); renderer.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(.5f, .5f), Texture2D.whiteTexture.height); renderer.color = color; renderer.sortingOrder = 1; return shape;
        }
        public void ConfigureIseinParts()
        {
            if (characterRenderer == null) return;
            var rigPrefab = Resources.Load<GameObject>("Allies/IseinRigPrefab");
            if (rigPrefab != null)
            {
                iseinRig = Instantiate(rigPrefab, visual.transform, false).GetComponent<IseinRigAnimation>();
                if (iseinRig != null) { characterRenderer.enabled = false; return; }
            }
            var prefab = Resources.Load<GameObject>("Allies/IseinPartsPrefab");
            var parts = prefab != null ? Instantiate(prefab, visual.transform, false).GetComponent<IseinPartsAnimation>() : IseinPartsAnimation.Create(visual.transform);
            if (parts == null) return;
            iseinParts = parts;
            iseinParts.InitializeSorting();
            characterRenderer.enabled = false;
        }
        public void ConfigurePoses(Sprite preparation, Sprite attack)
        {
            prepareSprite = preparation; attackSprite = attack;
        }
        public void ConfigureSpellbladeParts()
        {
            if (characterRenderer == null) return;
            spellbladeParts = SpellbladePartsAnimation.Create(visual.transform);
            if (spellbladeParts != null) characterRenderer.enabled = false;
        }
        public void SetPreparing(bool value)
        {
            preparing = value;
            if (iseinRig != null) iseinRig.SetPreparing(value);
            if (iseinParts != null) iseinParts.SetPreparing(value);
            if (value) attackUntil = 0f;
            UpdatePose();
        }
        public void PlayAttack(float direction = 1f)
        {
            preparing = false;
            if (iseinRig != null) { iseinRig.SetPreparing(false); iseinRig.PlayAttack(); }
            if (iseinParts != null) { iseinParts.SetPreparing(false); iseinParts.PlayAttack(); }
            attackDirection = Mathf.Sign(direction);
            attackUntil = Time.unscaledTime + .38f;
            UpdatePose();
        }
        public float PlaySkillAttack(SkillTag tag, int hitNumber, BattleActor target)
        {
            if (spellbladeParts != null && tag == SkillTag.Slash)
            {
                preparing = false; skillStart = Time.unscaledTime; skillDuration = .8f; skillOffset = Vector3.zero;
                if (target != null)
                {
                    var delta = target.transform.position - transform.position - GetPresentationOffset(); delta.z = 0f;
                    const float stopDistance = 1.25f;
                    if (delta.sqrMagnitude > stopDistance * stopDistance) skillOffset = delta.normalized * (delta.magnitude - stopDistance);
                }
                return skillDuration * .55f;
            }
            if ((iseinParts == null && iseinRig == null) || (tag != SkillTag.Suppress && tag != SkillTag.Burst && tag != SkillTag.Snipe))
            {
                PlayAttack();
                return .16f;
            }
            preparing = false;
            if (iseinParts != null) iseinParts.SetPreparing(false);
            if (iseinRig != null) iseinRig.SetPreparing(false);
            skillStart = Time.unscaledTime;
            skillDuration = tag == SkillTag.Suppress || (tag == SkillTag.Burst && hitNumber > 0) ? .6f : .42f;
            skillOffset = Vector3.zero;
            if (target != null && (tag == SkillTag.Suppress || (tag == SkillTag.Burst && hitNumber > 0)))
            {
                var delta = target.transform.position - transform.position - GetPresentationOffset();
                delta.z = 0f;
                const float stopDistance = 1.25f;
                skillOffset = delta.sqrMagnitude > stopDistance * stopDistance ? delta.normalized * (delta.magnitude - stopDistance) : Vector3.zero;
            }
            if (iseinRig != null) iseinRig.PlaySkill(tag, hitNumber, target != null ? target.transform : null, skillDuration);
            else iseinParts.PlaySkill(tag, hitNumber, target != null ? target.transform : null, skillDuration);
            return skillDuration * .55f;
        }
        public float PlayEnchantment()
        {
            if (spellbladeParts == null) { PlayAttack(); return .38f; }
            preparing = false;
            attackUntil = Time.unscaledTime + .8f;
            UpdatePose(); return .8f;
        }
        public void PlayHit(float direction)
        {
            if (iseinRig != null) iseinRig.PlayHit();
            if (iseinParts != null) iseinParts.PlayHit();
            hitDirection = Mathf.Sign(direction); hitUntil = Time.unscaledTime + .28f;
            CaptureSpriteColors(); UpdatePose(); UpdateTargetingDim();
        }
        void UpdatePose()
        {
            if (visual == null) return;
            bool attacking = !preparing && Time.unscaledTime < attackUntil;
            if (characterRenderer != null)
            {
                Sprite pose = preparing && prepareSprite != null ? prepareSprite : attacking && attackSprite != null ? attackSprite : idleSprite;
                if (pose != null && characterRenderer.sprite != pose)
                {
                    characterRenderer.sprite = pose;
                }
                FitSprite();
            }
            float lunge = attacking ? Mathf.Sin((1f - Mathf.Clamp01((attackUntil - Time.unscaledTime) / .38f)) * Mathf.PI) * .25f * attackDirection : 0f;
            float recoil = Time.unscaledTime < hitUntil ? Mathf.Sin((1f - Mathf.Clamp01((hitUntil - Time.unscaledTime) / .28f)) * Mathf.PI) * .18f * hitDirection : 0f;
            float breathing = preparing ? Mathf.Sin(Time.unscaledTime * 5f) * .025f : 0f;
            float skillProgress = skillDuration > 0f ? (Time.unscaledTime - skillStart) / skillDuration : 1f;
            float approach = skillProgress < 1f ? Mathf.Sin(Mathf.Clamp01(skillProgress) * Mathf.PI) : 0f;
            bool skillActive = hoverFocus || preparing || presentingCast || attacking || (skillProgress >= 0f && skillProgress < 1f);
            float desiredEmphasis = emphasizeSkills && skillActive ? 3.535f : previewAnchor != null ? 2.694f : 1f;
            skillEmphasis = Mathf.MoveTowards(skillEmphasis, desiredEmphasis, Time.unscaledDeltaTime * 14f);
            presentationAmount = Mathf.MoveTowards(presentationAmount, emphasizeSkills && skillActive ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            previewAmount = Mathf.MoveTowards(previewAmount, previewAnchor != null ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            SetForeground(emphasizeSkills && skillActive ? 20000 : previewAmount > .01f ? 10000 : 0);
            depthScale = skillOffset.sqrMagnitude > .0001f ? Mathf.Lerp(1f, .65f, approach) : 1f;
            float restingAllyScale = emphasizeSkills ? Mathf.Lerp(1.25f, 1f, presentationAmount) : 1f;
            visual.transform.localScale = visualBaseScale * (skillEmphasis * depthScale * restingAllyScale);
            if (previewAnchor != null)
                lastPreviewOffset = (previewFrozen ? frozenPreviewPosition : previewAnchor.VisualWorldPosition + new Vector3(2.05f + previewSlot * 1.5f, 0, 0)) - transform.position - visualBasePosition;
            float sway = emphasizeSkills && skillActive ? Mathf.Sin(Time.unscaledTime * 2.8f) * .025f : 0f;
            visual.transform.localPosition = visualBasePosition + GetPresentationOffset() * presentationAmount + lastPreviewOffset * previewAmount + skillOffset * approach + new Vector3(lunge + recoil + sway, breathing, 0f);
            if (iseinParts != null && characterRenderer != null) iseinParts.SetScale(characterRenderer.transform.localScale);
            if (iseinRig != null && characterRenderer != null) iseinRig.SetScale(characterRenderer.transform.localScale);
            if (spellbladeParts != null && characterRenderer != null && idleSprite != null) spellbladeParts.SetScale(characterRenderer.transform.localScale, idleSprite.bounds.size.y);
        }
        Vector3 GetPresentationOffset()
        {
            if (!emphasizeSkills || battleCamera == null) return Vector3.zero;
            var point = battleCamera.ViewportToWorldPoint(new Vector3(.12f, .46f, -battleCamera.transform.position.z));
            return new Vector3(point.x - transform.position.x, point.y - transform.position.y, 0f);
        }
        void SetForeground(int order)
        {
            if (foregroundOrder == order) return;
            if (foregroundOrder == 0 && order != 0)
            {
                originalSortingOrders.Clear();
                foreach (var renderer in visual.GetComponentsInChildren<SpriteRenderer>(true))
                    originalSortingOrders[renderer] = renderer.sortingOrder;
            }
            foregroundOrder = order;
            foreach (var entry in originalSortingOrders)
                if (entry.Key != null) entry.Key.sortingOrder = order == 0 ? entry.Value : order + Mathf.Clamp(entry.Value, -999, 999);
            if (iseinRig != null) iseinRig.SetForegroundOffset(order);
            if (iseinParts != null) iseinParts.SetForegroundOffset(order);
            if (order == 0)
            {
                originalSortingOrders.Clear();
            }
        }
        void FitSprite()
        {
            if (characterRenderer == null || characterRenderer.sprite == null) return;
            var bounds = characterRenderer.sprite.bounds.size;
            float height = Mathf.Max(.001f, bounds.y), width = Mathf.Max(.001f, bounds.x);
            float scale = spriteHeight / height;
            if (!emphasizeSkills && battleCamera != null && viewportSlotWidth > 0f && battleCamera.orthographic)
            {
                float availableWorldWidth = formationCameraSize * 2f * battleCamera.aspect * viewportSlotWidth * .9f;
                scale = Mathf.Min(scale, availableWorldWidth / width);
            }
            characterRenderer.transform.localScale = Vector3.one * scale;
        }
        public void SetTargetingDim(bool dim)
        {
            targetingDim = dim;
            if (dim) CaptureSpriteColors();
        }
        void CaptureSpriteColors()
        {
            if (visual == null || originalSpriteColors.Count > 0) return;
            foreach (var renderer in visual.GetComponentsInChildren<SpriteRenderer>(true))
                originalSpriteColors[renderer] = renderer.color;
        }
        void UpdateTargetingDim()
        {
            if (originalSpriteColors.Count == 0) return;
            bool dim = targetingDim || (previewAnchor != null && previewCastDim);
            targetingDimAmount = Mathf.MoveTowards(targetingDimAmount, dim ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            float hit = Time.unscaledTime < hitUntil ? Mathf.Sin((1f - Mathf.Clamp01((hitUntil - Time.unscaledTime) / .28f)) * Mathf.PI) : 0f;
            foreach (var pair in originalSpriteColors)
            {
                if (pair.Key == null) continue;
                var original = pair.Value;
                var dark = new Color(original.r * .48f, original.g * .48f, original.b * .48f, original.a);
                pair.Key.color = Color.Lerp(Color.Lerp(original, dark, targetingDimAmount), new Color(1f, .3f, .25f, original.a), hit * .8f);
            }
            if (!targetingDim && previewAnchor == null && targetingDimAmount <= 0f && Time.unscaledTime >= hitUntil) originalSpriteColors.Clear();
        }
        void LateUpdate() { UpdatePosition(); UpdatePose(); UpdateTargetingDim(); }
        void UpdatePosition()
        {
            if (battleCamera == null) return;
            float height = formationCameraSize * 2f;
            transform.position = new Vector3(formationCameraPosition.x + (viewportPosition.x - .5f) * height * battleCamera.aspect,
                formationCameraPosition.y + (viewportPosition.y - .5f) * height, 0f) + formationOffset;
        }
        public void SetPresentationHidden(bool hidden)
        {
            if (presentationHidden == hidden) return;
            presentationHidden = hidden;
            if (visual != null) visual.SetActive(alive && !presentationHidden);
        }
        public void SetAlive(bool value)
        {
            alive = value;
            if (!alive) { hoverFocus = false; preparing = false; presentingCast = false; attackUntil = 0f; skillDuration = 0f; skillEmphasis = 1f; presentationAmount = 0f; }
            if (visual != null) visual.SetActive(alive && !presentationHidden);
        }
    }
}

