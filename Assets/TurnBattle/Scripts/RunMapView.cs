using System;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TurnBattle
{
    internal static class StorybookTheme
    {
        public static Color PassiveColor(PassiveRarity rarity)
        {
            switch (rarity)
            {
                case PassiveRarity.Common: return new Color(.91f, .89f, .84f);
                case PassiveRarity.Uncommon: return new Color(.91f, .89f, .84f);
                case PassiveRarity.Rare: return new Color(.68f, .82f, .96f);
                case PassiveRarity.Epic: return new Color(.83f, .72f, .94f);
                case PassiveRarity.Legendary: return new Color(.98f, .82f, .49f);
                default: return Cream;
            }
        }
        public static readonly Color Ink = new Color(.16f, .20f, .23f, 1f);
        public static readonly Color Paper = new Color(.96f, .97f, .97f, .99f);
        public static readonly Color Cream = new Color(.88f, .91f, .91f, 1f);
        public static readonly Color Sage = new Color(.76f, .84f, .82f, 1f);
        public static readonly Color Peach = new Color(.91f, .69f, .57f, 1f);
        public static readonly Color Brown = new Color(.28f, .37f, .37f, 1f);
        public static void Frame(Image image, bool shadow = true)
        {
            var border = image.gameObject.AddComponent<Outline>(); border.effectColor = new Color(.34f, .42f, .42f, .38f); border.effectDistance = new Vector2(1.5f, -1.5f);
            if (shadow) { var shade = image.gameObject.AddComponent<Shadow>(); shade.effectColor = new Color(.12f, .17f, .17f, .12f); shade.effectDistance = new Vector2(0, -4); }
        }
        public static void ButtonColors(Button button)
        {
            var c = button.colors; c.normalColor = Color.white; c.highlightedColor = new Color(1f, .98f, .83f); c.pressedColor = new Color(.82f, .84f, .67f); c.selectedColor = c.highlightedColor; c.disabledColor = new Color(.76f, .75f, .68f, .65f); c.fadeDuration = .12f; button.colors = c;
        }
    }
    public sealed class RunMapView : MonoBehaviour
    {
        RunState run;
        Font font;
        Action beginBattle, restart;
        RectTransform root, content;
        Coroutine travel;
        CanvasGroup travelInput;
        float mapVerticalPosition = .5f;
        float mapHorizontalPosition;
        bool hasMapPosition;
        int displayedChapter;
        bool activeUpgradeMode;
        int activeUpgradePage;
        public void Initialize(RunState state, Font uiFont, Action onBattle, Action onRestart)
        {
            run = state; font = uiFont; beginBattle = onBattle; restart = onRestart;
            var canvasObject = new GameObject("Run Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            root = (RectTransform)canvasObject.transform;
            var bg = Image(root, "Background", Vector2.zero, Vector2.one, new Color(.91f, .88f, .76f, 1)); bg.raycastTarget = true;
            var top = Image(root, "Sky", new Vector2(0, .73f), Vector2.one, new Color(.76f, .86f, .78f, 1)); top.raycastTarget = false;
            var ground = Image(root, "Ground", Vector2.zero, new Vector2(1, .12f), new Color(.75f, .80f, .64f, 1)); ground.raycastTarget = false;
            content = Rect(root, "Content", Vector2.zero, Vector2.one);
            travelInput = content.gameObject.AddComponent<CanvasGroup>();
            run.Changed += Rebuild; Rebuild();
        }
        void OnDestroy() { CancelTravel(); if (run != null) run.Changed -= Rebuild; }
        public void Show() { if (root != null) { root.gameObject.SetActive(true); Rebuild(); } }
        public void Hide() { CancelTravel(); if (root != null) root.gameObject.SetActive(false); }
        void CancelTravel()
        {
            if (travel != null) { StopCoroutine(travel); travel = null; }
            if (travelInput != null) travelInput.blocksRaycasts = true;
        }
        void Clear()
        {
            for (int i = content.childCount - 1; i >= 0; i--) { var child = content.GetChild(i); child.SetParent(null); Destroy(child.gameObject); }
        }
        void Rebuild()
        {
            if (content == null) return; CancelTravel(); Clear();
            if (run.Stage == RunStage.Map) DrawMap();
            else if (run.Stage == RunStage.Rest) DrawRest();
            else if (run.Stage == RunStage.Event) DrawEvent();
            else if (run.Stage == RunStage.Recruit) DrawRecruit();
            else if (run.Stage == RunStage.EventDraft) DrawDraft();
            else if (run.Stage == RunStage.Won || run.Stage == RunStage.Lost) DrawResult();
        }
        static string TileName(TileKind kind)
        {
            switch (kind) { case TileKind.Battle: return "전투"; case TileKind.Elite: return "정예"; case TileKind.Event: return "사건"; case TileKind.Rest: return "휴식"; case TileKind.Recruit: return "모집"; default: return "보스"; }
        }
        void DrawMap()
        {
            Canvas.ForceUpdateCanvases();
            var mapViewport = Image(content, "Map Viewport", Vector2.zero, Vector2.one, new Color(.79f, .86f, .72f, 1f));
            mapViewport.gameObject.AddComponent<RectMask2D>();
            var mapScroll = mapViewport.gameObject.AddComponent<ScrollRect>();
            mapScroll.horizontal = true; mapScroll.vertical = true; mapScroll.scrollSensitivity = 100; mapScroll.movementType = ScrollRect.MovementType.Clamped;
            Canvas.ForceUpdateCanvases();
            Vector2 viewportSize = mapViewport.rectTransform.rect.size;
            Vector2 margin = new Vector2(viewportSize.x * .75f, viewportSize.y * .5f);
            var scrollContent = Rect(mapViewport.transform, "Scroll Content", Vector2.zero, Vector2.zero);
            scrollContent.pivot = Vector2.zero;
            var mapContent = Rect(scrollContent, "Map Content", Vector2.zero, Vector2.zero);
            mapContent.pivot = Vector2.zero;
            mapContent.sizeDelta = new Vector2(MapWidth, Mathf.Max(1600f, viewportSize.y + 400f));
            mapContent.anchoredPosition = margin;
            scrollContent.sizeDelta = mapContent.sizeDelta + margin * 2f;
            mapScroll.viewport = mapViewport.rectTransform; mapScroll.content = scrollContent;
            Canvas.ForceUpdateCanvases(); DrawLandscape(mapContent); DrawMarginTrees(mapContent, margin); DrawConnections(mapContent);
            if (displayedChapter != run.Chapter) { displayedChapter = run.Chapter; hasMapPosition = false; mapVerticalPosition = .5f; }
            float scrollable = Mathf.Max(1, scrollContent.rect.width - viewportSize.x);
            float focus = margin.x + (run.CurrentTile == null ? StartPosition.x : TilePosition(run.CurrentTile).x) * MapWidth - viewportSize.x / 3f;
            mapScroll.horizontalNormalizedPosition = hasMapPosition ? mapHorizontalPosition : Mathf.Clamp01(focus / scrollable);
            mapScroll.verticalNormalizedPosition = mapVerticalPosition;
            mapHorizontalPosition = mapScroll.horizontalNormalizedPosition; hasMapPosition = true;
            mapScroll.onValueChanged.AddListener(value => { mapHorizontalPosition = value.x; mapVerticalPosition = value.y; });
            var sidebar = Image(content, "Party Backdrop", new Vector2(.50f, .01f), new Vector2(.99f, .145f), StorybookTheme.Paper); sidebar.raycastTarget = false; StorybookTheme.Frame(sidebar);
            Text(content, "Party Title", "동료", 19, TextAnchor.MiddleLeft, new Vector2(.505f, .115f), new Vector2(.98f, .14f));
            for (int i = 0; i < run.Party.Count; i++)
            {
                var ally = run.Party[i]; float left = .51f + i * .118f;
                var card = Image(content, "Party " + i, new Vector2(left, .015f), new Vector2(left + .11f, .112f), StorybookTheme.Cream);
                StorybookTheme.Frame(card, false);
                var button = card.gameObject.AddComponent<Button>(); button.targetGraphic = card; StorybookTheme.ButtonColors(button);
                button.onClick.AddListener(() => AllyDetailsPanel.Show(root, font, run.Party, run, ally));
                var portraitMask = Rect(card.transform, "Portrait Crop", new Vector2(.10f, .38f), new Vector2(.90f, .96f));
                portraitMask.gameObject.AddComponent<RectMask2D>();
                var portrait = Image(portraitMask, "Portrait", Vector2.zero, Vector2.one, Color.white);
                var visual = ally.definition.battlePrefab != null ? ally.definition.battlePrefab.GetComponentInChildren<SpriteRenderer>(true) : null;
                portrait.sprite = ally.definition.portrait != null ? ally.definition.portrait : visual != null ? visual.sprite : null;
                portrait.raycastTarget = false; portrait.enabled = portrait.sprite != null; portrait.preserveAspect = true;
                string text = (ally == run.Captain ? "★ " : "") + ally.definition.name + "  Lv." + ally.Level + "\n체력 " + ally.Health + " / " + ally.MaxHealth + (ally.Alive ? "" : "  쓰러짐");
                Text(card.transform, "Details", text, 18, TextAnchor.MiddleCenter, new Vector2(.03f, .02f), new Vector2(.97f, .38f));
            }
            foreach (var tile in run.Tiles)
            {
                Vector2 position = TilePosition(tile);
                float x = position.x, y = position.y;
                bool available = run.CanSelect(tile), visited = run.WasVisited(tile);
                var badge = Rect(mapContent, "Tile " + tile.row + ":" + tile.column, new Vector2(x, y), new Vector2(x, y)); badge.sizeDelta = new Vector2(94, 94);
                var hitArea = badge.gameObject.AddComponent<Image>(); hitArea.color = new Color(1f, 1f, 1f, .001f);
                var button = badge.gameObject.AddComponent<Button>(); StorybookTheme.ButtonColors(button);
                button.onClick.AddListener(() => BeginTravel(tile, mapContent, mapScroll));
                var icon = Image(badge, "Stage Icon", new Vector2(.08f, .08f), new Vector2(.92f, .92f), Color.white);
                icon.sprite = Resources.Load<Sprite>("MapIcons/" + TileIcon(tile.kind)); icon.preserveAspect = true; icon.raycastTarget = false;
                button.targetGraphic = icon;
                if (available || visited)
                {
                    var outline = icon.gameObject.AddComponent<Outline>();
                    outline.effectColor = available ? new Color(1f, .8f, .22f, 1f) : new Color(.18f, .68f, .65f, 1f);
                    outline.effectDistance = new Vector2(3f, -3f);
                }
                if (icon.sprite == null) { icon.enabled = false; Text(badge, "Icon Fallback", TileName(tile.kind).Substring(0, 1), 25, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one); }
                Text(badge, "Stage Label", TileName(tile.kind), 19, TextAnchor.MiddleCenter, new Vector2(-.25f, -.32f), new Vector2(1.25f, -.05f));
                button.interactable = available;
            }
            DrawPartyMarker(mapContent);
        }
        const float RowSpacing = 300f;
        const float StartDistance = 330f;
        const float MapWidth = 2850f;
        const float MarkerOffset = 52f;
        static Vector2 StartPosition => new Vector2(100f / MapWidth, .5f);
        static Vector2 TilePosition(MapTile tile)
        {
            int xOffset = ((tile.row * 37 + tile.column * 71 + 17) % 101) - 50;
            int yOffset = ((tile.row * 53 + tile.column * 29 + 11) % 61) - 30;
            return new Vector2((StartDistance + tile.row * RowSpacing + xOffset) / MapWidth, tile.kind == TileKind.Boss ? .48f : .24f + tile.column * .20f + yOffset / 1000f);
        }
        static Vector2 MapPoint(RectTransform content, Vector2 normalized) => new Vector2(normalized.x * content.rect.width, normalized.y * content.rect.height);
        static string TileIcon(TileKind kind)
        {
            switch (kind)
            {
                case TileKind.Battle: return "CrossedSwords_Color";
                case TileKind.Elite: return "Axe_Color";
                case TileKind.Event: return "RuneScroll_Color";
                case TileKind.Rest: return "Heart_Red";
                case TileKind.Recruit: return "Portrait_Hooded";
                default: return "Medallion_Color";
            }
        }
        void DrawLandscape(RectTransform mapContent)
        {
            for (int i = 0; i < 36; i++)
            {
                bool betweenStages = i >= 20;
                int index = betweenStages ? i - 20 : i;
                float x = betweenStages ? (470f + (index / 2) * RowSpacing) / MapWidth : (115f + index * 135f) / MapWidth;
                float y = betweenStages ? (index % 2 == 0 ? .34f : .54f) : (index % 2 == 0 ? .06f : .94f);
                var tree = Rect(mapContent, "Tree " + i, new Vector2(x, y), new Vector2(x, y)); tree.sizeDelta = new Vector2(72 + (i % 3) * 14, 80 + (i % 4) * 10);
                var trunk = Image(tree, "Trunk", new Vector2(.45f, 0), new Vector2(.55f, .45f), new Color(.52f, .43f, .32f, .65f)); trunk.raycastTarget = false;
                var leaves = Rect(tree, "Canopy", new Vector2(.5f, .64f), new Vector2(.5f, .64f)); leaves.sizeDelta = new Vector2(70 + (i % 3) * 10, 68 + (i % 4) * 8);
                var canopy = leaves.gameObject.AddComponent<CircleGraphic>(); canopy.color = i % 3 == 0 ? new Color(.48f, .68f, .52f, .65f) : new Color(.58f, .75f, .58f, .75f); canopy.raycastTarget = false;
            }
        }
        void DrawMarginTrees(RectTransform mapContent, Vector2 margin)
        {
            int columns = Mathf.CeilToInt((mapContent.rect.width + margin.x * 2f) / 260f);
            int rows = Mathf.CeilToInt((mapContent.rect.height + margin.y * 2f) / 220f);
            for (int x = 0; x <= columns; x++)
                for (int y = 0; y <= rows; y++)
                {
                    float px = -margin.x + x * 260f + (y % 2) * 75f;
                    float py = -margin.y + y * 220f + (x % 3) * 25f;
                    if (px >= 0f && px <= mapContent.rect.width && py >= 0f && py <= mapContent.rect.height) continue;
                    var tree = Rect(mapContent, "Margin Tree " + x + ":" + y, Vector2.zero, Vector2.zero);
                    tree.anchoredPosition = new Vector2(px, py); tree.sizeDelta = new Vector2(80f + (x % 3) * 12f, 90f + (y % 3) * 12f);
                    var trunk = Image(tree, "Trunk", new Vector2(.45f, 0), new Vector2(.55f, .45f), new Color(.52f, .43f, .32f, .65f)); trunk.raycastTarget = false;
                    var leaves = Rect(tree, "Canopy", new Vector2(.5f, .64f), new Vector2(.5f, .64f)); leaves.sizeDelta = new Vector2(72f + (x % 3) * 10f, 70f + (y % 3) * 8f);
                    var canopy = leaves.gameObject.AddComponent<CircleGraphic>(); canopy.color = (x + y) % 3 == 0 ? new Color(.48f, .68f, .52f, .65f) : new Color(.58f, .75f, .58f, .75f); canopy.raycastTarget = false;
                }
        }
        void DrawConnections(RectTransform mapContent)
        {
            foreach (var first in run.Tiles.Where(t => t.row == 0)) DrawPath(mapContent, StartPosition, TilePosition(first), run.CanSelect(first), run.WasVisited(first));
            foreach (var from in run.Tiles)
                foreach (var to in run.Tiles)
                {
                    if (!run.HasPath(from, to)) continue;
                    DrawPath(mapContent, TilePosition(from), TilePosition(to), from == run.CurrentTile && run.CanSelect(to), run.WasVisited(from) && run.WasVisited(to));
                }
        }
        void DrawPath(RectTransform parent, Vector2 start, Vector2 end, bool available, bool visited)
        {
            Vector2 a = MapPoint(parent, start), b = MapPoint(parent, end), previous = a;
            Color color = available ? new Color(.95f, .53f, .08f, 1f) : visited ? new Color(.06f, .52f, .51f, 1f) : new Color(.48f, .43f, .33f, .6f);
            int segments = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(a, b) / 23f));
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments;
                Vector2 point = PathPoint(a, b, t);
                if (i % 2 == 1)
                {
                    var segment = Image(parent, "Path Dash", Vector2.zero, Vector2.zero, color); segment.raycastTarget = false;
                    segment.rectTransform.anchoredPosition = (previous + point) * .5f; segment.rectTransform.sizeDelta = new Vector2(Vector2.Distance(previous, point), available || visited ? 11f : 6f);
                    segment.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(point.y - previous.y, point.x - previous.x) * Mathf.Rad2Deg);
                }
                previous = point;
            }
        }
        static Vector2 PathPoint(Vector2 start, Vector2 end, float t)
        {
            float eased = t * t * (3f - 2f * t);
            return new Vector2(Mathf.Lerp(start.x, end.x, t), Mathf.Lerp(start.y, end.y, eased));
        }
        void DrawPartyMarker(RectTransform mapContent)
        {
            Vector2 pos = run.CurrentTile == null ? StartPosition : TilePosition(run.CurrentTile);
            var marker = Rect(mapContent, "Party Marker", Vector2.zero, Vector2.zero); marker.sizeDelta = new Vector2(196, 220); marker.anchoredPosition = MapPoint(mapContent, pos) + new Vector2(0, MarkerOffset);
            var frame = Rect(marker, "Portrait Frame", new Vector2(.08f, .08f), new Vector2(.92f, .92f)); frame.gameObject.AddComponent<RectMask2D>();
            var portrait = Image(frame, "Captain", Vector2.zero, Vector2.one, Color.white); portrait.raycastTarget = false; portrait.preserveAspect = true;
            var definition = run.Captain.definition;
            var prefabSprite = definition.battlePrefab != null ? definition.battlePrefab.GetComponentInChildren<SpriteRenderer>(true) : null;
            portrait.sprite = definition.portrait != null ? definition.portrait : prefabSprite != null ? prefabSprite.sprite : null;
            portrait.enabled = portrait.sprite != null;
            if (portrait.sprite == null) Text(frame, "Fallback", "파티", 17, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).color = Color.white;
        }
        void BeginTravel(MapTile tile, RectTransform mapContent, ScrollRect scroll)
        {
            if (travel != null || !run.CanSelect(tile)) return;
            var marker = mapContent.Find("Party Marker") as RectTransform;
            if (marker == null) return;
            if (travelInput == null) travelInput = content.gameObject.AddComponent<CanvasGroup>();
            travelInput.blocksRaycasts = false; scroll.StopMovement();
            travel = StartCoroutine(TravelTo(tile, mapContent, marker, scroll));
        }
        IEnumerator TravelTo(MapTile tile, RectTransform mapContent, RectTransform marker, ScrollRect scroll)
        {
            Vector2 start = marker.anchoredPosition, end = MapPoint(mapContent, TilePosition(tile)) + new Vector2(0, MarkerOffset);
            float initialX = scroll.horizontalNormalizedPosition, initialY = scroll.verticalNormalizedPosition;
            float scrollWidth = Mathf.Max(0f, scroll.content.rect.width - scroll.viewport.rect.width);
            float scrollHeight = Mathf.Max(0f, scroll.content.rect.height - scroll.viewport.rect.height);
            float elapsed = 0;
            while (elapsed < .75f)
            {
                elapsed += Time.unscaledDeltaTime; float t = Mathf.Clamp01(elapsed / .75f); float eased = t * t * (3f - 2f * t);
                Vector2 pathPosition = PathPoint(start, end, eased);
                marker.anchoredPosition = pathPosition + new Vector2(0, Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * 4f * Mathf.Sin(t * Mathf.PI));
                if (scrollWidth > 0f)
                {
                    float centeredX = Mathf.Clamp01((mapContent.anchoredPosition.x + pathPosition.x - scroll.viewport.rect.width / 3f) / scrollWidth);
                    scroll.horizontalNormalizedPosition = Mathf.Lerp(initialX, centeredX, eased);
                }
                if (scrollHeight > 0f)
                {
                    float centeredY = Mathf.Clamp01((mapContent.anchoredPosition.y + pathPosition.y - scroll.viewport.rect.height * .5f) / scrollHeight);
                    scroll.verticalNormalizedPosition = Mathf.Lerp(initialY, centeredY, eased);
                }
                mapHorizontalPosition = scroll.horizontalNormalizedPosition; mapVerticalPosition = scroll.verticalNormalizedPosition;
                yield return null;
            }
            marker.anchoredPosition = end;
            travel = null; travelInput.blocksRaycasts = true;
            if (run.Select(tile) && run.Stage == RunStage.Battle) beginBattle();
        }
        void DrawRest()
        {
            PanelTitle("휴식", "회복 또는 부활 선택");
            Choice("Heal", "생존 아군 전체 체력 30% 회복", 0, () => run.HealParty());
            var dead = run.Party.Where(a => !a.Alive).ToList();
            for (int i = 0; i < dead.Count; i++) { var ally = dead[i]; Choice("Revive " + i, ally.definition.name + " 부활 (체력 30%)", i + 1, () => run.Revive(ally)); }
            if (dead.Count == 0) Text(content, "No fallen", "쓰러진 아군이 없습니다.", 22, TextAnchor.MiddleCenter, new Vector2(.25f, .49f), new Vector2(.75f, .55f));
            LeaveButton();
        }
        void DrawEvent()
        {
            switch (run.CurrentEvent)
            {
                case EventKind.Supplies:
                    PanelTitle("버려진 보급품", "회복 물품을 발견했습니다. 살아 있는 아군의 체력을 20% 회복합니다.");
                    Choice("Supplies", "보급품 사용", 0, () => run.TakeSupplies()); break;
                case EventKind.Training:
                    PanelTitle("수련의 자리", "수련할 아군 한 명에게 경험치 2를 부여합니다.");
                    var alive = run.Party.Where(a => a.Alive).ToList();
                    for (int i = 0; i < alive.Count; i++) { var ally = alive[i]; Choice("Train " + i, ally.definition.name + "  ·  경험치 +2", i, () => run.Train(ally)); }
                    break;
                case EventKind.Encounter:
                    PanelTitle("길 위의 만남", "동료가 될 수 있는 여행자를 만났습니다.");
                    Choice("Meet", "동료를 만나기", 0, () => run.EncounterRecruit()); break;
            }
            LeaveButton();
        }
        void DrawRecruit()
        {
            var ally = run.Candidate;
            if (ally == null) { PanelTitle("동료 모집", "현재 영입할 수 있는 새로운 동료가 없습니다."); LeaveButton(); return; }
            PanelTitle("동료 모집", ally.definition.name + "  ·  레벨 " + ally.Level + "  ·  체력 " + ally.Health + " / " + ally.MaxHealth);
            Text(content, "Candidate Passives", "영입 후 패시브를 하나 선택합니다.", 21, TextAnchor.UpperLeft, new Vector2(.23f, .55f), new Vector2(.77f, .68f));
            if (run.Party.Count < RunState.MaxPartySize) Choice("Recruit", "이 동료 영입", 1, () => run.Recruit());
            else
            {
                Text(content, "Replace Guide", "교체할 동료를 선택하세요. 대장은 교체할 수 없습니다.", 20, TextAnchor.MiddleCenter, new Vector2(.23f, .45f), new Vector2(.77f, .51f));
                for (int i = 1; i < run.Party.Count; i++) { int index = i; var old = run.Party[i]; Choice("Replace " + i, old.definition.name + "  Lv." + old.Level + "  ·  체력 " + old.Health + "/" + old.MaxHealth + " 교체", i + 1, () => run.Recruit(index)); }
            }
            LeaveButton();
        }
        void DrawDraft()
        {
            bool initial = run.EventDraft.IsInitialPassiveChoice;
            PanelTitle(initial ? "패시브 선택" : "레벨 업", run.EventDraft.ChoosingAlly.definition.name + (initial ? "의 패시브를 하나 선택하세요." : "의 강화를 선택하세요."));
            int activeIndex = 0;
            for (int i = 0; i < run.EventDraft.Choices.Count; i++)
            {
                var item = run.EventDraft.Choices[i];
                float top = .64f - i * .13f;
                string label = item.DisplayName + (item.active != null && item.active.skillIndex >= 0 ? " · 카드 " + (item.active.skillIndex + 1) : "") + "\n" + item.Description;
                Button choice;
                if (item.passive != null) { var id = item.passive.id; choice = Button(content, "Passive " + id, label, new Vector2(.25f, top - .11f), new Vector2(.75f, top), () => run.ChooseEventPassive(id)); }
                else { int index = activeIndex++; choice = Button(content, "Active " + index, label, new Vector2(.25f, top - .11f), new Vector2(.75f, top), () => run.ChooseEventActiveUpgrade(index)); }
                choice.image.color = StorybookTheme.PassiveColor(item.Rarity);
            }
        }
        void DrawResult()
        {
            bool won = run.Stage == RunStage.Won;
            PanelTitle(won ? "여정 완료" : "여정 실패", won ? "챕터 1의 보스를 물리치고 여정을 마쳤습니다." : "아군이 모두 쓰러졌습니다.");
            Choice("Restart", "새 판 시작", 0, restart);
        }
        void PanelTitle(string title, string subtitle)
        {
            var panel = Image(content, "Panel", new Vector2(.18f, .08f), new Vector2(.82f, .92f), StorybookTheme.Paper); panel.raycastTarget = false; StorybookTheme.Frame(panel);
            Text(content, "Title", title, 38, TextAnchor.MiddleCenter, new Vector2(.22f, .80f), new Vector2(.78f, .89f));
            Text(content, "Description", subtitle, 23, TextAnchor.MiddleCenter, new Vector2(.23f, .69f), new Vector2(.77f, .79f));
        }
        Button Choice(string id, string label, int index, Action action)
        {
            float top = .64f - index * .095f;
            return Button(content, id, label, new Vector2(.25f, top - .075f), new Vector2(.75f, top), action);
        }
        void LeaveButton() { Button(content, "Leave", "떠나기", new Vector2(.38f, .105f), new Vector2(.62f, .17f), () => run.Leave()); }
        Button FixedButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size, Color color, Action action)
        {
            var image = Image(parent, name, anchor, anchor, color); image.rectTransform.sizeDelta = size;
            StorybookTheme.Frame(image); var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; StorybookTheme.ButtonColors(button); button.onClick.AddListener(() => action());
            Text(image.transform, "Label", label, 22, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one); return button;
        }
        Button Button(Transform parent, string name, string label, Vector2 min, Vector2 max, Action action)
        {
            var image = Image(parent, name, min, max, StorybookTheme.Sage); StorybookTheme.Frame(image);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; StorybookTheme.ButtonColors(button); button.onClick.AddListener(() => action());
            Text(image.transform, "Label", label, 23, TextAnchor.MiddleCenter, new Vector2(.03f, .03f), new Vector2(.97f, .97f)); return button;
        }
        static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rect = (RectTransform)go.transform; rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }
        static Image Image(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var image = Rect(parent, name, min, max).gameObject.AddComponent<Image>(); image.color = color; return image;
        }
        Text Text(Transform parent, string name, string value, int size, TextAnchor alignment, Vector2 min, Vector2 max)
        {
            var text = Rect(parent, name, min, max).gameObject.AddComponent<Text>(); text.font = font; text.text = value; text.fontSize = size; text.alignment = alignment; text.color = StorybookTheme.Ink; text.resizeTextForBestFit = true; text.resizeTextMinSize = 14; text.resizeTextMaxSize = size; text.raycastTarget = false; return text;
        }
    }
}
