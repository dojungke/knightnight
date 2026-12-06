using UnityEngine;
using UnityEngine.EventSystems;

namespace TurnBattle
{
    public sealed class StatusHoverTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ICanvasRaycastFilter
    {
        public BattleView view;
        public StatusKind kind;
        public int value;
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) => !BattleCardDrag.IsDragging;
        public void OnPointerEnter(PointerEventData eventData) { if (view != null && !BattleCardDrag.IsDragging) view.ShowStatusTooltip(this); }
        public void OnPointerExit(PointerEventData eventData) { if (view != null) view.HideStatusTooltip(this); }
        void OnDisable() { if (view != null) view.HideStatusTooltip(this); }
    }
}
