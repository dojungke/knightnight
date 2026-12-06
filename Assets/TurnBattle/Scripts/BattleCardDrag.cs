using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TurnBattle
{
    public class BattleDropTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [HideInInspector] public BattleView view;
        [HideInInspector] public EnemyState enemy;
        [HideInInspector] public AllyState ally;
        [HideInInspector] public EnemyAction action;
        UnityEngine.UI.Graphic image;
        Color baseColor;
        BattleTargetFeedback feedback;
        bool validForDrag;
        void Awake() { image = GetComponent<UnityEngine.UI.Graphic>(); baseColor = image.color; }
        public void OnPointerEnter(PointerEventData data)
        {
            if (enemy != null) view.ShowHoveredEnemy(enemy, this);
            if (action == null) view.ShowHoveredCharacter(this);
            if (BattleCardDrag.IsDragging && validForDrag && action != null) image.color = Color.Lerp(baseColor, Color.white, .25f);
            if (action != null) view.ShowHoveredEnemyTarget(action, (RectTransform)transform);
        }
        public void OnPointerExit(PointerEventData data)
        {
            image.color = baseColor;
            if (enemy != null) view.HideHoveredEnemy(this);
            if (action == null) view.HideHoveredCharacter(this);
            if (action != null) view.HideHoveredEnemyTarget(action, (RectTransform)transform);
        }
        public void ShowTargetFeedback(bool owner, bool valid)
        {
            validForDrag = valid;
            if (feedback == null)
            {
                var go = new GameObject("Target Feedback", typeof(RectTransform));
                var rect = (RectTransform)go.transform; rect.SetParent(transform, false);
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
                feedback = go.AddComponent<BattleTargetFeedback>();
            }
            feedback.Show(owner, valid, action != null);
        }
        public void HideTargetFeedback()
        {
            validForDrag = false;
            if (feedback != null) feedback.Hide();
            if (image != null) image.color = baseColor;
        }
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || BattleCardDrag.IsDragging) return;
            if (action != null) view.ToggleEnemyTarget(action, (RectTransform)transform);
            else
            {
                if (enemy != null) view.ToggleEnemyName(enemy);
                view.ToggleCharacterInfo(this);
            }
        }
    }
    public class BattleCardDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        [HideInInspector] public BattleView view;
        [HideInInspector] public SkillCard card;
        public static bool IsDragging { get; private set; }
        TargetArrowGraphic arrow;
        CanvasGroup group;
        bool addedGroup;
        bool previousBlocksRaycasts;
        bool activeDrag;
        bool hovered;
        bool holding;
        UnityEngine.UI.Image cardImage;
        Color baseColor;
        readonly List<RaycastResult> dragHits = new List<RaycastResult>();

        void Awake() { cardImage = GetComponent<UnityEngine.UI.Image>(); if (cardImage != null) baseColor = cardImage.color; }
        void Update() { if (cardImage != null) cardImage.color = Color.Lerp(cardImage.color, hovered && !activeDrag ? Color.Lerp(baseColor, Color.white, .35f) : baseColor, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime)); }
        public void OnPointerEnter(PointerEventData data) { hovered = true; if (view != null) view.ShowHoveredAllySkill(this); }
        public void OnPointerExit(PointerEventData data) { hovered = false; if (view != null) view.HideHoveredAllySkill(this); }
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || IsDragging || view == null || !view.CanDrag(card)) return;
            holding = true;
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (!holding || activeDrag) return;
            holding = false;
        }
        public void OnPointerClick(PointerEventData data)
        {
            if (view != null && data.button == PointerEventData.InputButton.Left && !IsDragging) view.ToggleAllySkill(card);
        }
        public void OnBeginDrag(PointerEventData data)
        {
            if (IsDragging || view == null || !view.CanDrag(card)) return;
            IsDragging = activeDrag = true;
            view.BeginAllySkillTargeting(this);
            view.BeginTargetFeedback(card);
            group = GetComponent<CanvasGroup>();
            addedGroup = group == null;
            if (addedGroup) group = gameObject.AddComponent<CanvasGroup>();
            previousBlocksRaycasts = group.blocksRaycasts;
            group.blocksRaycasts = false;
            var go = new GameObject("Target Arrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(TargetArrowGraphic));
            var rect = (RectTransform)go.transform;
            rect.SetParent(view.DragLayer, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            arrow = go.GetComponent<TargetArrowGraphic>();
            arrow.color = new Color(.96f, .82f, .40f, .95f);
            arrow.raycastTarget = false;
            Move(data);
        }
        public void OnDrag(PointerEventData data) { if (activeDrag) Move(data); }
        void Move(PointerEventData data)
        {
            if (arrow == null) return;
            var cardRect = (RectTransform)transform;
            var cardTop = cardRect.TransformPoint(new Vector3(cardRect.rect.center.x, cardRect.rect.yMax, 0));
            var cardScreen = RectTransformUtility.WorldToScreenPoint(view.Canvas.worldCamera, cardTop);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(view.DragLayer, cardScreen, view.Canvas.worldCamera, out var start) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(view.DragLayer, data.position, view.Canvas.worldCamera, out var end))
            {
                arrow.SetPoints(start, end);
                dragHits.Clear();
                if (EventSystem.current != null) EventSystem.current.RaycastAll(data, dragHits);
                BattleDropTarget target = null;
                foreach (var hit in dragHits) { target = hit.gameObject.GetComponentInParent<BattleDropTarget>(); if (target != null) break; }
                view.UpdateSelectedAllyTarget(card, target);
                view.UpdateEnemyActionAllyPreview(card, target);
                view.UpdateAllyAreaPreview(card, target, start);
                view.UpdateDamagePreview(card, target);
            }
        }
        public void OnEndDrag(PointerEventData data)
        {
            if (!activeDrag) return;
            var hits = new List<RaycastResult>();
            if (EventSystem.current != null) EventSystem.current.RaycastAll(data, hits);
            BattleDropTarget target = null;
            foreach (var hit in hits) { target = hit.gameObject.GetComponentInParent<BattleDropTarget>(); if (target != null) break; }
            if (target != null) target.OnPointerExit(data);
            bool willPlay = view != null && view.CanPlayOnTarget(card, target);
            Cleanup(willPlay);
            if (willPlay) view.DelayAllyPreviewReturn(false);
            if (target != null && target.view == view) view.PlayOnTarget(card, target);
        }
        void OnDisable()
        {
            hovered = false;
            if (cardImage != null) cardImage.color = baseColor;
            if (activeDrag) Cleanup();
            else holding = false;
            if (view != null) view.HideHoveredAllySkill(this);
        }
        void Cleanup(bool keepPreview = false)
        {
            holding = false;
            activeDrag = false;
            IsDragging = false;
            if (view != null) { if (!keepPreview) view.ClearEnemyActionAllyPreview(); view.HideAllyAreaPreview(); view.ClearDamagePreview(); view.EndTargetFeedback(); view.EndAllySkillTargeting(this); }
            if (arrow != null) { Destroy(arrow.gameObject); arrow = null; }
            if (group != null)
            {
                group.blocksRaycasts = previousBlocksRaycasts;
                if (addedGroup) Destroy(group);
                group = null;
            }
        }
    }
}


