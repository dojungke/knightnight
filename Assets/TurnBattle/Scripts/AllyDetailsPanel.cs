using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TurnBattle
{
    // Read-only roster window shared by the map and battle canvases.
    public sealed class AllyDetailsPanel : MonoBehaviour
    {
        Font font;
        RunState run;
        EquipmentSlot? equipmentSelection;
        Action equipmentChanged;
        AllyState initialAlly;
        IReadOnlyList<AllyState> allies;
        RectTransform namesRoot, bodyRoot;
        ScrollRect scroll;
        Text title, tooltipText;
        RectTransform tooltip;
        AllyDetailHover hovered;

        public static AllyDetailsPanel Show(Transform parent, Font font, IReadOnlyList<AllyState> allies, RunState run = null, AllyState initialAlly = null, Action onEquipmentChanged = null)
        {
            var go = new GameObject("Ally Details", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform; rect.SetParent(parent, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var panel = go.AddComponent<AllyDetailsPanel>(); panel.font = font; panel.allies = allies; panel.run = run; panel.initialAlly = initialAlly; panel.equipmentChanged = onEquipmentChanged; panel.Build(); return panel;
        }
        void Build()
        {
            GetComponent<Image>().color = new Color(.015f, .025f, .04f, .88f);
            var box = Image(transform, "Window", new Vector2(.10f, .07f), new Vector2(.90f, .93f), StorybookTheme.Paper); StorybookTheme.Frame(box);
            title = Label(box.transform, "Title", "동료 정보", 31, TextAnchor.MiddleLeft, new Vector2(.04f, .91f), new Vector2(.72f, .99f));
            MakeButton(box.transform, "Close", "닫기", new Vector2(.83f, .915f), new Vector2(.97f, .985f), () => Destroy(gameObject));
            namesRoot = Rect(box.transform, "Allies", new Vector2(.035f, .08f), new Vector2(.26f, .89f));
            var viewport = Image(box.transform, "Details Viewport", new Vector2(.29f, .075f), new Vector2(.945f, .89f), new Color(.99f, .99f, .99f, 1));
            viewport.gameObject.AddComponent<RectMask2D>(); scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.vertical = true; scroll.scrollSensitivity = 36f; scroll.movementType = ScrollRect.MovementType.Clamped;
            var track = Image(box.transform, "Scrollbar", new Vector2(.95f, .075f), new Vector2(.97f, .89f), StorybookTheme.Cream);
            var handle = Image(track.transform, "Handle", new Vector2(.12f, 0), new Vector2(.88f, 1), StorybookTheme.Brown);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>(); scrollbar.direction = Scrollbar.Direction.BottomToTop; scrollbar.handleRect = handle.rectTransform; scrollbar.targetGraphic = handle;
            scroll.verticalScrollbar = scrollbar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            bodyRoot = Rect(viewport.transform, "Content", new Vector2(0, 1), Vector2.one); bodyRoot.pivot = new Vector2(.5f, 1); bodyRoot.sizeDelta = Vector2.zero;
            var layout = bodyRoot.gameObject.AddComponent<VerticalLayoutGroup>(); layout.padding = new RectOffset(24, 24, 20, 24); layout.spacing = 12; layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var fitter = bodyRoot.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport.rectTransform; scroll.content = bodyRoot;
            for (int i = 0; i < allies.Count; i++)
            {
                var ally = allies[i]; float top = 1f - i * .16f;
                MakeButton(namesRoot, "Ally " + i, ally.definition.name + (ally.Alive ? "" : "  (쓰러짐)"), new Vector2(0, top - .13f), new Vector2(1, top), () => { equipmentSelection = null; Select(ally); });
            }
            var popup = Image(transform, "Detail Tooltip", new Vector2(.5f, .5f), new Vector2(.5f, .5f), StorybookTheme.Paper);
            popup.raycastTarget = false; StorybookTheme.Frame(popup); tooltip = popup.rectTransform;
            tooltip.sizeDelta = new Vector2(440, 120);
            tooltipText = Label(tooltip, "Tooltip Text", "", 20, TextAnchor.UpperLeft, new Vector2(.05f, .08f), new Vector2(.95f, .92f));
            tooltipText.resizeTextForBestFit = false; tooltipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tooltip.gameObject.SetActive(false);
            if (allies.Count > 0) Select(initialAlly != null && allies.Contains(initialAlly) ? initialAlly : allies[0]);
        }
        void Select(AllyState ally)
        {
            HideTooltip(null); title.text = ally.definition.name + "  ·  동료 정보";
            for (int i = bodyRoot.childCount - 1; i >= 0; i--) { var child = bodyRoot.GetChild(i); child.SetParent(null); Destroy(child.gameObject); }
            var equipmentRow = NewHorizontalRow("Character and Equipment", 200);
            var portrait = Image(equipmentRow, "Ally Portrait", Vector2.zero, Vector2.one, Color.white);
            portrait.preserveAspect = true; portrait.raycastTarget = false;
            var portraitLayout = portrait.gameObject.AddComponent<LayoutElement>(); portraitLayout.preferredWidth = 200; portraitLayout.preferredHeight = 200;
            var visual = ally.definition.battlePrefab != null ? ally.definition.battlePrefab.GetComponentInChildren<SpriteRenderer>(true) : null;
            portrait.sprite = ally.definition.portrait != null ? ally.definition.portrait : visual != null ? visual.sprite : null;
            portrait.enabled = portrait.sprite != null;
            var info = Rect(equipmentRow, "Character Details", Vector2.zero, Vector2.one);
            var infoSize = info.gameObject.AddComponent<LayoutElement>(); infoSize.flexibleWidth = 1; infoSize.preferredHeight = 200;
            var infoLayout = info.gameObject.AddComponent<VerticalLayoutGroup>(); infoLayout.spacing = 8;
            infoLayout.childControlWidth = true; infoLayout.childControlHeight = true;
            infoLayout.childForceExpandWidth = true; infoLayout.childForceExpandHeight = false;
            var stats = Label(info, "Stats", "체력  " + ally.Health + " / " + ally.MaxHealth + "    레벨  " + ally.Level + "    경험치  " + ally.Experience + " / 5", 23, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one);
            stats.gameObject.AddComponent<LayoutElement>().preferredHeight = 32;
            var equipmentTitle = Label(info, "Equipment Title", "장비", 24, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one);
            equipmentTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 30;
            var gear = Rect(info, "Equipment Buttons", Vector2.zero, Vector2.one);
            gear.gameObject.AddComponent<LayoutElement>().preferredHeight = 96;
            var gearLayout = gear.gameObject.AddComponent<HorizontalLayoutGroup>(); gearLayout.spacing = 12;
            gearLayout.childControlWidth = true; gearLayout.childControlHeight = true;
            gearLayout.childForceExpandWidth = false; gearLayout.childForceExpandHeight = false;
            AddHoverButton(gear, "무기  ·  " + (ally.Weapon == null ? "없음" : ally.Weapon.name), (ally.Weapon == null ? "무기가 없습니다." : ally.Weapon.Effect) + (run != null && run.Stage == RunStage.Map ? "\n클릭하여 장비 변경" : ""), run == null || run.Stage != RunStage.Map ? (Action)null : () => { equipmentSelection = equipmentSelection == EquipmentSlot.Weapon ? (EquipmentSlot?)null : EquipmentSlot.Weapon; Select(ally); });
            AddHoverButton(gear, "방어구  ·  " + (ally.Armor == null ? "없음" : ally.Armor.name), (ally.Armor == null ? "장착한 방어구가 없습니다." : ally.Armor.Effect) + (run != null && run.Stage == RunStage.Map ? "\n클릭하여 변경" : ""), run == null || run.Stage != RunStage.Map ? (Action)null : () => { equipmentSelection = equipmentSelection == EquipmentSlot.Armor ? (EquipmentSlot?)null : EquipmentSlot.Armor; Select(ally); });
            if (run != null && run.Stage == RunStage.Map && equipmentSelection.HasValue)
            {
                var slot = equipmentSelection.Value;
                if (slot == EquipmentSlot.Weapon)
                {
                    var others = run.Party.Where(other => other != ally).ToList();
                    if (others.Count > 0)
                    {
                        AddBlock("무기 교환", 24, Color.white);
                        var swaps = NewGrid("Weapon Swap Choices", others.Count);
                        foreach (var other in others)
                            AddHoverButton(swaps, other.definition.name + "\n" + (other.Weapon != null ? other.Weapon.name : "무기 없음"), "무기를 서로 교체합니다.", ally.Weapon == null && other.Weapon == null ? (Action)null : () => { if (run.SwapWeapons(ally, other)) { equipmentSelection = null; equipmentChanged?.Invoke(); Select(ally); } });
                    }
                }
                if (run.Stage == RunStage.Map)
                {
                    AddBlock("장비 보관함", 24, Color.white);
                    var available = run.Inventory.Select((item, index) => new { item, index }).Where(entry => entry.item.slot == slot).ToList();
                    bool equipped = slot == EquipmentSlot.Weapon ? ally.Weapon != null : ally.Armor != null;
                    if (available.Count == 0 && !equipped) AddBlock("보관함에 장비가 없습니다.", 20, Color.white);
                    else
                    {
                        var choices = NewGrid("Equipment Choices", available.Count + (equipped ? 1 : 0));
                        if (equipped) AddHoverButton(choices, "장착 해제", "장비를 보관함으로 옮깁니다.", () => { if (run.Unequip(ally, slot)) { equipmentSelection = null; equipmentChanged?.Invoke(); Select(ally); } });
                        foreach (var entry in available)
                        {
                            int index = entry.index; var item = entry.item;
                            AddHoverButton(choices, item.name + "\n" + item.Effect, "장착할 장비: " + item.name + "\n" + item.Effect, () => { if (run.Equip(ally, index)) { equipmentSelection = null; equipmentChanged?.Invoke(); Select(ally); } });
                        }
                    }
                }
            }
            AddBlock("보유 스킬  (" + ally.OwnedSkills.Count + "장)", 26, new Color(1f, .83f, .44f));
            var skillGroups = ally.OwnedSkills.Where(s => s != null).GroupBy(s => new { s.name, s.description, s.kind, s.tag }).ToList();
            var skillGrid = NewGrid("Skills", skillGroups.Count);
            foreach (var group in skillGroups)
            {
                var skill = group.First(); var card = new SkillCard(ally, skill);
                string detail = string.IsNullOrWhiteSpace(skill.description) ? "설명이 없습니다." : skill.description;
                if (skill.kind == AllySkillKind.SwordSlash && ally.HasEnchantment(AllyEnchantment.Fire)) detail += "\n현재 불 부여: 화상 3";
                if (skill.kind == AllySkillKind.SwordSlash && ally.HasEnchantment(AllyEnchantment.Lightning)) detail += "\n현재 전기 부여: 대상의 모든 스킬 슬롯에 배기 피해";
                if (skill.manaCost > 0) detail += "\n마나 부족 시 지팡이 치기로 발동";
                string current = card.IsManaFallback ? "\n현재: 지팡이 치기  ·  피해 " + card.EffectiveDamage : card.TargetsAlly ? "" : "\n현재 기본 피해: " + card.EffectiveDamage + (card.EffectiveTargetMode == AllyTargetMode.AllEnemies ? "  ·  광역" : "");
                AddHoverButton(skillGrid, skill.name + "  ×" + group.Count(), detail + current);
            }
            AddBlock("보유 패시브", 26, new Color(1f, .83f, .44f));
            var passives = ally.Passives.OrderBy(p => p.id).ToList();
            if (passives.Count == 0) AddBlock("없음", 20, new Color(.8f, .84f, .88f));
            else { var passiveGrid = NewGrid("Passives", passives.Count); foreach (var passive in passives) AddHoverButton(passiveGrid, passive.DisplayName, passive.description, null, StorybookTheme.PassiveColor(passive.rarity)); }
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition = 1;
        }
        RectTransform NewHorizontalRow(string name, float height)
        {
            var row = Rect(bodyRoot, name, Vector2.zero, Vector2.one);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12; layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;
            return row;
        }
        RectTransform NewGrid(string name, int count)
        {
            var grid = Rect(bodyRoot, name, Vector2.zero, Vector2.one);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(96, 96); layout.spacing = new Vector2(12, 12);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount; layout.constraintCount = 4;
            grid.gameObject.AddComponent<LayoutElement>().preferredHeight = Mathf.Max(1, (count + 3) / 4) * 108 - 12;
            return grid;
        }
        void AddHoverButton(Transform parent, string name, string detail, Action action = null, Color? color = null)
        {
            var go = new GameObject("Detail Button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(AllyDetailHover));
            go.transform.SetParent(parent, false);
            var size = go.GetComponent<LayoutElement>(); size.preferredWidth = 96; size.preferredHeight = 96;
            var image = go.GetComponent<Image>(); image.color = color ?? StorybookTheme.Cream; StorybookTheme.Frame(image, false);
            var button = go.GetComponent<Button>(); button.targetGraphic = image; StorybookTheme.ButtonColors(button); if (action != null) button.onClick.AddListener(() => action());
            Label(go.transform, "Name", name, 19, TextAnchor.MiddleCenter, new Vector2(.06f, .06f), new Vector2(.94f, .94f));
            var hover = go.GetComponent<AllyDetailHover>(); hover.panel = this; hover.heading = name; hover.detail = detail;
        }
        internal void ShowTooltip(AllyDetailHover source)
        {
            if (source == null || tooltip == null) return;
            hovered = source;
            tooltipText.text = source.heading + "\n" + source.detail;
            float height = Mathf.Clamp(tooltipText.preferredHeight + 36f, 90f, 420f);
            tooltip.sizeDelta = new Vector2(440, height);
            tooltip.gameObject.SetActive(true); tooltip.SetAsLastSibling(); PositionTooltip();
        }
        internal void HideTooltip(AllyDetailHover source)
        {
            if (source != null && source != hovered) return;
            hovered = null; if (tooltip != null) tooltip.gameObject.SetActive(false);
        }
        void PositionTooltip()
        {
            if (hovered == null || tooltip == null) return;
            var parent = (RectTransform)tooltip.parent;
            var canvas = GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Input.mousePosition, camera, out var point)) return;
            float halfW = tooltip.rect.width * .5f, halfH = tooltip.rect.height * .5f;
            var rect = parent.rect;
            float x = Mathf.Clamp(point.x + halfW + 18, rect.xMin + halfW, rect.xMax - halfW);
            float y = Mathf.Clamp(point.y - halfH - 18, rect.yMin + halfH, rect.yMax - halfH);
            tooltip.anchoredPosition = new Vector2(x, y);
        }
        void AddBlock(string value, int size, Color color)
        {
            var go = new GameObject("Detail", typeof(RectTransform), typeof(Text)); go.transform.SetParent(bodyRoot, false);
            var text = go.GetComponent<Text>(); text.font = font; text.fontSize = size; text.text = value; text.color = size >= 26 ? StorybookTheme.Brown : StorybookTheme.Ink; text.alignment = TextAnchor.UpperLeft; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow; text.raycastTarget = false;
        }
        void Update() { if (Input.GetKeyDown(KeyCode.Escape)) Destroy(gameObject); else if (hovered != null) PositionTooltip(); }
        static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }
        static Image Image(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var image = Rect(parent, name, min, max).gameObject.AddComponent<Image>(); image.color = color; return image;
        }
        Text Label(Transform parent, string name, string value, int size, TextAnchor alignment, Vector2 min, Vector2 max)
        {
            var text = Rect(parent, name, min, max).gameObject.AddComponent<Text>(); text.font = font; text.text = value; text.fontSize = size; text.color = StorybookTheme.Ink; text.alignment = alignment; text.resizeTextForBestFit = true; text.resizeTextMinSize = 14; text.resizeTextMaxSize = size; text.raycastTarget = false; return text;
        }
        void MakeButton(Transform parent, string name, string value, Vector2 min, Vector2 max, Action action)
        {
            var image = Image(parent, name, min, max, StorybookTheme.Sage); StorybookTheme.Frame(image); var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; StorybookTheme.ButtonColors(button); button.onClick.AddListener(() => action()); Label(image.transform, "Label", value, 21, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
        }
    }
    internal sealed class AllyDetailHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public AllyDetailsPanel panel;
        public string heading, detail;
        public void OnPointerEnter(PointerEventData eventData) { if (panel != null) panel.ShowTooltip(this); }
        public void OnPointerExit(PointerEventData eventData) { if (panel != null) panel.HideTooltip(this); }
        void OnDisable() { if (panel != null) panel.HideTooltip(this); }
    }
}
