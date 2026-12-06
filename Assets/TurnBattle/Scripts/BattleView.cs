using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TurnBattle
{
    [System.Serializable] public class StatusIconEntry
    {
        public StatusKind kind;
        public Sprite icon;
    }
    public class BattleView : MonoBehaviour
    {
        [Header("Encounter (empty uses sample data)")] public BattleConfig encounter;
        [Header("Replaceable UI artwork")] public Sprite backgroundSprite, allyFrameSprite, enemyFrameSprite, cardFrameSprite, actionFrameSprite, buttonSprite;
        public Font font;
        [Header("Status icons")] public List<StatusIconEntry> statusIcons = new List<StatusIconEntry>();
        Sprite defaultBurnIcon, defaultBleedIcon, defaultManaIcon, enchantFireIcon, enchantWaterIcon, enchantLightningIcon;
        BattleSession session;
        RunState run;
#if UNITY_EDITOR
        public RunState EditorRun => run;
#endif
        RunMapView runMap;
        IRandomSource runRandom;
        Canvas canvas;
        Camera battleCamera;
        Vector3 battleCameraBasePosition;
        float battleCameraBaseSize;
        float enemyFocusShift;
        SpriteRenderer focusShade;
        SpriteRenderer battleBackground;
        Sprite chapterOneBackground;
        RectTransform root, alliesRoot, enemiesRoot, handRoot, overlay;
        RectTransform handViewport;
        ScrollRect handScroll;
        readonly BattleDamagePreview damagePreview = new BattleDamagePreview();
        readonly Dictionary<AllyState, (Text label, Image loss)> allyHealthViews = new Dictionary<AllyState, (Text, Image)>();
        readonly List<BattleDropTarget> dropTargets = new List<BattleDropTarget>();
        readonly Dictionary<EnemyState, Text> enemyNames = new Dictionary<EnemyState, Text>();
        readonly Dictionary<EnemyAction, RectTransform> actionViews = new Dictionary<EnemyAction, RectTransform>();
        RectTransform impactLayer;
        EnemyState hoveredEnemy, selectedEnemy;
        BattleDropTarget hoveredEnemySource;
        AllyState selectedInfoAlly, hoveredInfoAlly;
        EnemyState selectedInfoEnemy, hoveredInfoEnemy;
        BattleDropTarget hoveredInfoSource;
        RectTransform characterInfo;
        Text characterInfoName, characterInfoDetails;
        RectTransform statusTooltip;
        Image statusTooltipIcon;
        Text statusTooltipValue, statusTooltipDescription;
        StatusHoverTarget hoveredStatus;
        RectTransform passiveScreen, passiveChoices, resultScreen;
        bool activeUpgradeMode;
        int activeUpgradePage;
        Text passiveTitle, resultTitle;
        Button nextBattleButton, restartBattleButton, passiveTabButton, activeTabButton;
        bool equipmentRewardShown;
        readonly List<BattleActor> allyActors = new List<BattleActor>();
        readonly List<RectTransform> allyOverlays = new List<RectTransform>();
        readonly List<RectTransform> enemyOverlays = new List<RectTransform>();
        BattleActor hoveredCardActor;
        readonly List<BattleActor> enemyActionTargetPreview = new List<BattleActor>();
        int allyPreviewVersion;
        readonly List<BattleActor> enemyActors = new List<BattleActor>();
        EnemyAction selectedAction;
        RectTransform selectedActionView;
        EnemyAction hoveredAction;
        RectTransform hoveredActionView;
        TargetArrowGraphic enemyTargetArrow;
        readonly List<TargetArrowGraphic> additionalTargetArrows = new List<TargetArrowGraphic>();
        readonly List<TargetArrowGraphic> allyAreaArrows = new List<TargetArrowGraphic>();
        SkillCard selectedAllyCard;
        BattleDropTarget keyboardTarget;
        Outline keyboardCardOutline;
        BattleCardDrag hoveredAllyCard, targetingAllyCard;
        RectTransform allySkillInfo;
        Text allySkillName, allySkillDescription;
        RectTransform cardHoverPopup;
        BattleCardDrag cardHoverSource;
        readonly Vector3[] cardHoverCorners = new Vector3[4];
        RectTransform enemySkillInfo;
        Text enemySkillName, enemySkillDescription;
        Text status;
        Button endButton, rosterButton;
        readonly Color ink = new Color(0.94f, 0.95f, 1f);
        void Start()
        {
            if (font == null) font = Resources.Load<Font>("Fonts/NanumGothic");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            defaultBurnIcon = Resources.Load<Sprite>("StatusIcons/Burn");
            defaultBleedIcon = Resources.Load<Sprite>("StatusIcons/Bleed");
            defaultManaIcon = Resources.Load<Sprite>("StatusIcons/Mana");
            enchantFireIcon = CropStatusIcon(Resources.Load<Sprite>("StatusIcons/EnchantFire"), new Rect(.26f, .25f, .50f, .50f));
            enchantWaterIcon = CropStatusIcon(Resources.Load<Sprite>("StatusIcons/EnchantWater"), new Rect(.26f, .25f, .50f, .50f));
            enchantLightningIcon = CropStatusIcon(Resources.Load<Sprite>("StatusIcons/EnchantLightning"), new Rect(.08f, .16f, .72f, .80f));
            chapterOneBackground = Resources.Load<Sprite>("Backgrounds/Chapter1");
            if (chapterOneBackground == null) Debug.LogWarning("Missing chapter 1 background: Backgrounds/Chapter1");
            if (encounter == null) encounter = CreateSample();
            encounter = CreatePlaytestConfig(encounter);
            runRandom = new UnityRandomSource();
            Build(); StartNewRun();
        }
        static Sprite CropStatusIcon(Sprite source, Rect normalized)
        {
            if (source == null) return null;
            Rect rect = source.rect;
            var crop = new Rect(rect.x + rect.width * normalized.x, rect.y + rect.height * normalized.y,
                rect.width * normalized.width, rect.height * normalized.height);
            return Sprite.Create(source.texture, crop, new Vector2(.5f, .5f), source.pixelsPerUnit);
        }
        void OnDestroy() { if (session != null) session.Changed -= Refresh; }
        static BattleConfig CreatePlaytestConfig(BattleConfig source)
        {
            var config = ScriptableObject.CreateInstance<BattleConfig>();
            foreach (var ally in source.allies)
            {
                if (ally.name != "저격수" && ally.role != AllyRole.Breaker && ally.role != AllyRole.Tactician) config.allies.Add(ally);
            }
            config.enemies.AddRange(source.enemies);
            var spellblade = config.allies.Find(existing => existing.role == AllyRole.Spellblade);
            var spellbladePortrait = SpellbladePartsAnimation.LoadOriginalSprite();
            if (spellblade != null && spellbladePortrait != null) spellblade.portrait = spellbladePortrait;
            var rogue = config.allies.Find(existing => existing.role == AllyRole.Rogue);
            if (rogue == null) { rogue = BattleConfig.CreateRogue(); config.allies.Add(rogue); }
            rogue.portrait = Resources.Load<Sprite>("Allies/Rogue");
            if (rogue.portrait == null) Debug.LogWarning("Missing ally sprite: Allies/Rogue");
            if (!config.allies.Exists(existing => existing.name == "이세인"))
            {
                var isein = BattleConfig.CreateIsein();
                isein.portrait = Resources.Load<Sprite>("Allies/Isein");
                if (isein.portrait == null) Debug.LogWarning("Missing ally sprite: Allies/Isein");
                config.allies.Add(isein);
            }
            return config;
        }
        static BattleConfig CreateSample()
        {
            var config = ScriptableObject.CreateInstance<BattleConfig>();
            for (int i = 0; i < 4; i++)
            {
                var ally = i == 0 ? BattleConfig.CreateMage() : i == 1 ? BattleConfig.CreateSpellblade() : i == 2 ? BattleConfig.CreateKnight() : BattleConfig.CreateWhiteMage();
                config.allies.Add(ally);
            }
            for (int i = 0; i < 3; i++)
            {
                var enemy = new EnemyDefinition { name = "Enemy " + (i + 1), maxHealth = 28 + i * 5 };
                enemy.rules.Add(new EnemyActionRule { count = 1, skill = new EnemySkillDefinition { name = "Attack", description = "Attacks one ally.", health = 5 + i } });
                if (i == 2) enemy.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "Sweep", description = "Attacks all allies.", health = 5, targetMode = EnemyTargetMode.AllAllies } });
                enemy.rules.Add(new EnemyActionRule { maximumHealthRatio = 0.5f, skill = new EnemySkillDefinition { name = "Fury", description = "A powerful attack used when wounded.", health = 8 } });
                config.enemies.Add(enemy);
            }
            return config;
        }
        void Build()
        {
            var cameraObject = new GameObject("Battle Camera", typeof(Camera));
            cameraObject.transform.SetParent(transform, false);
            battleCamera = cameraObject.GetComponent<Camera>();
            battleCamera.orthographic = true; battleCamera.orthographicSize = 5;
            battleCamera.clearFlags = CameraClearFlags.SolidColor; battleCamera.backgroundColor = new Color(.055f, .09f, .09f);
            cameraObject.transform.position = new Vector3(0, 0, -10);
            battleCameraBasePosition = cameraObject.transform.position;
            battleCameraBaseSize = battleCamera.orthographicSize;
            var shade = new GameObject("Skill Focus Shade", typeof(SpriteRenderer));
            shade.transform.SetParent(cameraObject.transform, false);
            shade.transform.localPosition = new Vector3(0, 0, 10);
            focusShade = shade.GetComponent<SpriteRenderer>();
            focusShade.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1);
            focusShade.color = Color.clear; focusShade.sortingOrder = -50;
            var backdrop = new GameObject("Battle Background", typeof(SpriteRenderer));
            backdrop.transform.SetParent(cameraObject.transform, false);
            backdrop.transform.localPosition = new Vector3(0, 0, 10);
            battleBackground = backdrop.GetComponent<SpriteRenderer>(); battleBackground.sprite = backgroundSprite; battleBackground.sortingOrder = -100;
            var fit = backdrop.AddComponent<BattleBackdrop>(); fit.battleCamera = battleCamera;
            var canvasObject = new GameObject("Battle Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            root = canvasObject.GetComponent<RectTransform>();
            var header = ImagePanel(root, "Header", new Vector2(0, .94f), Vector2.one, Vector2.zero, Vector2.zero, null, StorybookTheme.Paper); header.raycastTarget = false; StorybookTheme.Frame(header, false);
            status = Label(root, "Status", "", 28, TextAnchor.MiddleLeft, new Vector2(.025f, .94f), new Vector2(.8f, .995f));
            status.color = StorybookTheme.Ink;
            alliesRoot = Panel(root, "Ally overlays", Vector2.zero, Vector2.one);
            enemiesRoot = Panel(root, "Enemy overlays", Vector2.zero, Vector2.one);
            var viewportImage = ImagePanel(root, "Hand Viewport", new Vector2(.12f, .026f), new Vector2(.86f, .227f), Vector2.zero, Vector2.zero, null, new Color(1, 1, 1, .001f));
            handViewport = viewportImage.rectTransform; handViewport.gameObject.AddComponent<RectMask2D>();
            handScroll = handViewport.gameObject.AddComponent<ScrollRect>(); handScroll.horizontal = true; handScroll.vertical = false; handScroll.movementType = ScrollRect.MovementType.Clamped; handScroll.scrollSensitivity = 45f; handScroll.viewport = handViewport;
            handRoot = Panel(handViewport, "Hand", new Vector2(0, 0), new Vector2(0, 1)); handRoot.pivot = new Vector2(0, .5f); handScroll.content = handRoot;
            var button = ImagePanel(root, "End Turn", new Vector2(.87f, .055f), new Vector2(.985f, .15f), Vector2.zero, Vector2.zero, buttonSprite, StorybookTheme.Sage); StorybookTheme.Frame(button);
            endButton = button.gameObject.AddComponent<Button>(); endButton.targetGraphic = button; endButton.onClick.AddListener(BeginAnimatedEnemyTurn);
            StorybookTheme.ButtonColors(endButton); Label(button.rectTransform, "Label", "턴 종료", 27, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).color = StorybookTheme.Ink;
            overlay = Panel(root, "Drag Overlay", Vector2.zero, Vector2.one);
            // Keep action indicators visible above the targeting arrow.
            enemiesRoot.SetAsLastSibling();
            impactLayer = Panel(root, "Impact Effects", Vector2.zero, Vector2.one);
            var info = ImagePanel(root, "Enemy Skill Info", new Vector2(.765f, .76f), new Vector2(.98f, .93f), Vector2.zero, Vector2.zero, null, new Color(.055f, .075f, .11f, .94f));
            info.color = StorybookTheme.Paper; StorybookTheme.Frame(info); info.raycastTarget = false; enemySkillInfo = info.rectTransform;
            enemySkillName = Label(enemySkillInfo, "Skill Name", "", 25, TextAnchor.MiddleLeft, new Vector2(.06f, .69f), new Vector2(.94f, .96f));
            enemySkillDescription = Label(enemySkillInfo, "Skill Description", "", 20, TextAnchor.UpperLeft, new Vector2(.06f, .08f), new Vector2(.94f, .68f));
            enemySkillInfo.gameObject.SetActive(false);
            var allyInfo = ImagePanel(root, "Ally Skill Info", new Vector2(.02f, .76f), new Vector2(.235f, .93f), Vector2.zero, Vector2.zero, null, new Color(.055f, .075f, .11f, .94f));
            allyInfo.color = StorybookTheme.Paper; StorybookTheme.Frame(allyInfo); allyInfo.raycastTarget = false; allySkillInfo = allyInfo.rectTransform;
            allySkillName = Label(allySkillInfo, "Skill Name", "", 25, TextAnchor.MiddleLeft, new Vector2(.06f, .69f), new Vector2(.94f, .96f));
            allySkillDescription = Label(allySkillInfo, "Skill Description", "", 20, TextAnchor.UpperLeft, new Vector2(.06f, .08f), new Vector2(.94f, .68f));
            allySkillInfo.gameObject.SetActive(false);
            var characterPopup = ImagePanel(root, "Character Info", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, null, new Color(.055f, .075f, .11f, .96f));
            characterPopup.color = StorybookTheme.Paper; StorybookTheme.Frame(characterPopup); characterPopup.raycastTarget = false; characterInfo = characterPopup.rectTransform;
            characterInfo.pivot = new Vector2(.5f, .5f); characterInfo.sizeDelta = new Vector2(360, 200);
            characterInfoName = Label(characterInfo, "Character Name", "", 25, TextAnchor.MiddleLeft, new Vector2(.06f, .73f), new Vector2(.94f, .96f));
            characterInfoDetails = Label(characterInfo, "Character Details", "", 21, TextAnchor.UpperLeft, new Vector2(.06f, .07f), new Vector2(.94f, .72f));
            characterInfo.gameObject.SetActive(false);
            var statusInfo = ImagePanel(root, "Status Tooltip", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, null, new Color(.055f, .075f, .11f, .97f));
            statusInfo.color = StorybookTheme.Paper; StorybookTheme.Frame(statusInfo); statusInfo.raycastTarget = false; statusTooltip = statusInfo.rectTransform; statusTooltip.sizeDelta = new Vector2(360, 170);
            statusTooltipIcon = ImagePanel(statusTooltip, "Status Tooltip Icon", new Vector2(.06f, .73f), new Vector2(.20f, .97f), Vector2.zero, Vector2.zero, null, Color.white);
            statusTooltipIcon.type = Image.Type.Simple; statusTooltipIcon.preserveAspect = true; statusTooltipIcon.raycastTarget = false;
            statusTooltipValue = Label(statusTooltip, "Status Value", "", 24, TextAnchor.MiddleLeft, new Vector2(.22f, .73f), new Vector2(.94f, .97f));
            statusTooltipDescription = Label(statusTooltip, "Status Description", "", 19, TextAnchor.UpperLeft, new Vector2(.06f, .07f), new Vector2(.94f, .72f));
            statusTooltip.gameObject.SetActive(false);
            var cardInfo = ImagePanel(root, "Card Hover Popup", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, null, new Color(.055f, .075f, .11f, .97f));
            cardInfo.color = StorybookTheme.Paper; StorybookTheme.Frame(cardInfo); cardInfo.raycastTarget = false; cardHoverPopup = cardInfo.rectTransform; cardHoverPopup.sizeDelta = new Vector2(400, 146);
            cardHoverPopup.gameObject.SetActive(false);
            rosterButton = MakeButton(root, "Ally Details Button", "동료 정보", new Vector2(.825f, .945f), new Vector2(.975f, .995f), () => { if (session == null || session.Phase != BattlePhase.Player) return; HideStatusTooltip(null); AllyDetailsPanel.Show(root, font, session.allies, run, onEquipmentChanged: () => session?.PublishChanges()); });
            var resultBackdrop = ImagePanel(root, "Battle Result", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, new Color(.02f, .025f, .04f, .76f));
            resultScreen = resultBackdrop.rectTransform;
            var resultBox = ImagePanel(resultScreen, "Result Panel", new Vector2(.34f, .30f), new Vector2(.66f, .70f), Vector2.zero, Vector2.zero, null, new Color(.08f, .12f, .17f, .98f));
            resultBox.color = StorybookTheme.Paper; StorybookTheme.Frame(resultBox); resultBox.raycastTarget = false;
            resultTitle = Label(resultBox.transform, "Result Title", "", 38, TextAnchor.MiddleCenter, new Vector2(.06f, .68f), new Vector2(.94f, .95f));
            nextBattleButton = MakeButton(resultBox.transform, "Next Battle", "승리", new Vector2(.16f, .34f), new Vector2(.84f, .56f), ReturnFromBattle);
            restartBattleButton = MakeButton(resultBox.transform, "New Run", "새 판 시작", new Vector2(.16f, .08f), new Vector2(.84f, .30f), StartNewRun);
            resultScreen.gameObject.SetActive(false);
            var passiveBackdrop = ImagePanel(root, "Passive Selection", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, new Color(.02f, .025f, .04f, .84f));
            passiveScreen = passiveBackdrop.rectTransform;
            var passiveBox = ImagePanel(passiveScreen, "Selection Panel", new Vector2(.22f, .24f), new Vector2(.78f, .76f), Vector2.zero, Vector2.zero, null, new Color(.08f, .12f, .17f, .99f));
            passiveBox.color = StorybookTheme.Paper; StorybookTheme.Frame(passiveBox); passiveBox.raycastTarget = false;
            passiveTitle = Label(passiveBox.transform, "Selection Title", "", 30, TextAnchor.MiddleCenter, new Vector2(.04f, .82f), new Vector2(.96f, .98f));
            passiveTabButton = MakeButton(passiveBox.transform, "Passive Tab", "패시브", new Vector2(.18f, .69f), new Vector2(.48f, .79f), () => { activeUpgradeMode = false; activeUpgradePage = 0; UpdateProgressionUI(); });
            activeTabButton = MakeButton(passiveBox.transform, "Active Tab", "액티브 강화", new Vector2(.52f, .69f), new Vector2(.82f, .79f), () => { activeUpgradeMode = true; activeUpgradePage = 0; UpdateProgressionUI(); });
            passiveChoices = Panel(passiveBox.transform, "Passive Choices", new Vector2(.06f, .05f), new Vector2(.94f, .67f));
            passiveScreen.gameObject.SetActive(false);
            if (EventSystem.current == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
        Button MakeButton(Transform parent, string name, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction onClick)
        {
            var image = ImagePanel(parent, name, min, max, Vector2.zero, Vector2.zero, buttonSprite, StorybookTheme.Sage); StorybookTheme.Frame(image);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; StorybookTheme.ButtonColors(button); button.onClick.AddListener(onClick);
            Label(image.transform, "Label", label, 24, TextAnchor.MiddleCenter, new Vector2(.04f, .05f), new Vector2(.96f, .95f));
            return button;
        }
        void StartNewRun()
        {
            ResetBattleCamera();
            if (session != null) session.Changed -= Refresh;
            root.gameObject.SetActive(false); session = null; DestroyActors();
            if (runMap != null) { runMap.Hide(); Destroy(runMap.gameObject); }
            try { run = new RunState(encounter, runRandom); }
            catch (System.Exception e) { Debug.LogError("Invalid run setup: " + e.Message); enabled = false; return; }
            selectedInfoAlly = null; selectedInfoEnemy = null; selectedEnemy = null; selectedAction = null; selectedAllyCard = null;
            var mapObject = new GameObject("Run Map"); mapObject.transform.SetParent(transform, false);
            runMap = mapObject.AddComponent<RunMapView>(); runMap.Initialize(run, font, BeginRunBattle, StartNewRun);
        }
        void DestroyActors()
        {
            foreach (var actor in allyActors) if (actor != null) Destroy(actor.gameObject);
            foreach (var actor in enemyActors) if (actor != null) Destroy(actor.gameObject);
            allyActors.Clear(); enemyActors.Clear();
        }
        void BeginRunBattle()
        {
            if (run == null || run.Stage != RunStage.Battle) return;
            ResetBattleCamera();
            bool chapterOne = run.Chapter == 1 && chapterOneBackground != null;
            battleBackground.sprite = chapterOne ? chapterOneBackground : backgroundSprite;
            battleCamera.backgroundColor = chapterOne ? new Color(.58f, .80f, .96f) : new Color(.055f, .09f, .09f);
            equipmentRewardShown = false;
            run.PrepareBattle();
            if (session != null) session.Changed -= Refresh;
            session = new BattleSession(encounter, runRandom, run.Party, run.CurrentTile.kind == TileKind.Boss, run.Chapter, run.CurrentTile.kind == TileKind.Elite);
            selectedInfoAlly = null; selectedInfoEnemy = null; selectedEnemy = null; selectedAction = null; selectedAllyCard = null;
            DestroyActors(); root.gameObject.SetActive(true); CreateActors(); session.Changed += Refresh; Refresh(); runMap.Hide();
        }
        void ReturnFromBattle()
        {
            if (session == null || (session.Phase != BattlePhase.Won && session.Phase != BattlePhase.Lost)) return;
            bool victory = session.Phase == BattlePhase.Won;
            session.Changed -= Refresh; run.FinishBattle(victory);
            root.gameObject.SetActive(false); session = null; DestroyActors(); runMap.Show();
        }
        void UpdateProgressionUI()
        {
            bool choosing = session.Phase == BattlePhase.PassiveChoice;
            passiveScreen.gameObject.SetActive(choosing);
            if (choosing)
            {
                passiveTabButton.gameObject.SetActive(false); activeTabButton.gameObject.SetActive(false);
                passiveChoices.anchorMax = new Vector2(.94f, .78f);
                passiveTitle.text = session.ChoosingAlly.definition.name + "  LEVEL " + session.ChoosingAlly.Level + "  ·  강화 선택";
                Clear(passiveChoices);
                int activeIndex = 0;
                for (int i = 0; i < session.UpgradeChoices.Count; i++)
                {
                    var choice = session.UpgradeChoices[i];
                    var row = Slot(passiveChoices, i, session.UpgradeChoices.Count, .012f);
                    var image = ImagePanel(row, "Upgrade choice " + i, new Vector2(.02f, .03f), new Vector2(.98f, .97f), Vector2.zero, Vector2.zero, null, StorybookTheme.PassiveColor(choice.Rarity)); StorybookTheme.Frame(image);
                    var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; StorybookTheme.ButtonColors(button);
                    if (choice.passive != null) { var id = choice.passive.id; button.onClick.AddListener(() => session.ChoosePassive(id)); }
                    else { int index = activeIndex++; button.onClick.AddListener(() => session.ChooseActiveUpgrade(index)); }
                    string title = choice.DisplayName + (choice.active != null && choice.active.skillIndex >= 0 ? "\n카드 " + (choice.active.skillIndex + 1) : "");
                    Label(image.transform, "Name", title, 24, TextAnchor.MiddleCenter, new Vector2(.06f, .70f), new Vector2(.94f, .97f));
                    Label(image.transform, "Description", choice.Description, 20, TextAnchor.UpperLeft, new Vector2(.10f, .10f), new Vector2(.90f, .68f));
                }
            }
            bool result = session.Phase == BattlePhase.Won || session.Phase == BattlePhase.Lost;
            resultScreen.gameObject.SetActive(result);
            if (result)
            {
                bool won = session.Phase == BattlePhase.Won;
                if (won) run.RecordBattleVictory();
                resultTitle.text = won ? "전투 승리" + (run.BattleDrop != null ? "\n장비 획득: " + run.BattleDrop.name : "") : "전투 패배";
                var buttonLabel = nextBattleButton.GetComponentInChildren<Text>();
                if (buttonLabel != null) buttonLabel.text = "승리";
                nextBattleButton.gameObject.SetActive(won); restartBattleButton.gameObject.SetActive(!won);
                if (won && run.BattleDrop != null && !equipmentRewardShown) { equipmentRewardShown = true; ShowEquipmentReward(); }
            }
        }
        void ShowEquipmentReward()
        {
            var item = run.BattleDrop;
            var shade = ImagePanel(resultScreen, "Equipment Reward", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, new Color(.02f, .025f, .04f, .85f));
            var box = ImagePanel(shade.transform, "Equipment Reward Panel", new Vector2(.28f, .23f), new Vector2(.72f, .77f), Vector2.zero, Vector2.zero, null, StorybookTheme.Paper);
            StorybookTheme.Frame(box); box.raycastTarget = false;
            Label(box.transform, "Title", "장비 획득", 34, TextAnchor.MiddleCenter, new Vector2(.06f, .82f), new Vector2(.94f, .96f)).color = StorybookTheme.Ink;
            Label(box.transform, "Item", "장착할 장비: " + item.name + "  ·  " + item.Effect + "\n장착할 동료를 선택하세요.", 24, TextAnchor.MiddleCenter, new Vector2(.06f, .66f), new Vector2(.94f, .82f)).color = StorybookTheme.Ink;
            for (int i = 0; i < run.Party.Count; i++)
            {
                var ally = run.Party[i];
                var equipped = item.slot == EquipmentSlot.Weapon ? ally.Weapon : ally.Armor;
                float top = .64f - i * .15f;
                string current = equipped == null ? "없음" : equipped.name;
                MakeButton(box.transform, "Equip " + i, ally.definition.name + "  ·  " + current + " → " + item.name, new Vector2(.12f, top - .12f), new Vector2(.88f, top), () => { if (run.EquipBattleDrop(ally)) Destroy(shade.gameObject); });
            }
            MakeButton(box.transform, "Store", "보관함에 넣기", new Vector2(.25f, .04f), new Vector2(.75f, .16f), () => Destroy(shade.gameObject));
        }
        static Color CardColor(AllyRole role)
        {
            switch (role)
            {
                case AllyRole.Sharpshooter: return new Color(.74f, .88f, .67f);
                case AllyRole.Mage: return new Color(.83f, .74f, .92f);
                case AllyRole.Spellblade: return new Color(.73f, .83f, .96f);
                case AllyRole.Knight: return new Color(.97f, .78f, .65f);
                case AllyRole.WhiteMage: return new Color(.99f, .95f, .78f);
                case AllyRole.Rogue: return new Color(.87f, .69f, .76f);
                case AllyRole.Breaker: return new Color(.92f, .83f, .59f);
                case AllyRole.Tactician: return new Color(.62f, .85f, .82f);
                default: return StorybookTheme.Paper;
            }
        }
        Vector2 Position(int index, int count, bool enemy)
        {
            return new Vector2(BattleFormation.X(index, count, enemy), BattleFormation.Y(index, count, enemy));
        }
        void CreateActors()
        {
            for (int i = 0; i < session.allies.Count; i++)
            {
                var data = session.allies[i].definition;
                // Isein's skinned PSB has a taller canvas than its composite portrait.
                float height = data.useIseinParts && data.battlePrefab == null ? 1.6632f : 1.8414f;
                var actor = BattleActor.Create(transform, battleCamera, Position(i, session.allies.Count, false), data.role == AllyRole.Spellblade ? null : data.battlePrefab, data.portrait, new Color(.34f, .66f, .83f), data.name, height, session.allies.Count > 1 ? BattleFormation.HalfWidth(session.allies.Count, false) * 2.5f : 0f);
                actor.EnableSkillEmphasis();
                if (data.role != AllyRole.Spellblade) actor.ConfigurePoses(data.prepareSprite, data.attackSprite);
                if (data.useIseinParts && data.battlePrefab == null) actor.ConfigureIseinParts();
                allyActors.Add(actor);
            }
            for (int i = 0; i < session.enemies.Count; i++)
            {
                var data = session.enemies[i].definition;
                var actor = BattleActor.Create(transform, battleCamera, Position(i, session.enemies.Count, true), data.battlePrefab, data.portrait, new Color(.85f, .40f, .30f), data.name, 3f, session.enemies.Count > 1 ? BattleFormation.HalfWidth(session.enemies.Count, true) * 2f : 0f);
                enemyActors.Add(actor);
            }
        }
        RectTransform ActorOverlay(RectTransform parent, Vector2 pos, float halfWidth)
        {
            return Panel(parent, "Actor overlay", new Vector2(pos.x - halfWidth, pos.y - .105f), new Vector2(pos.x + halfWidth, pos.y + .16f));
        }
        void Health(RectTransform slot, string name, int hp, int maxHp, Color color, EnemyState enemy = null, AllyState ally = null)
        {
            var bar = ImagePanel(slot, "Health background", new Vector2(.04f, .01f), new Vector2(.96f, .095f), Vector2.zero, Vector2.zero, null, new Color(.10f, .08f, .08f)); bar.raycastTarget = false;
            var fill = ImagePanel(bar.transform, "Health fill", Vector2.zero, new Vector2(Mathf.Clamp01(hp / (float)Mathf.Max(1, maxHp)), 1), Vector2.zero, Vector2.zero, null, color); fill.raycastTarget = false;
            if (enemy != null)
            {
                var loss = ImagePanel(bar.transform, "Predicted health loss", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, new Color(1f, .75f, .25f, .95f));
                loss.raycastTarget = false; loss.gameObject.SetActive(false);
                var label = Label(bar.transform, "Enemy health", hp + "/" + maxHp, 17, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
                var outline = label.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(0, 0, 0, .95f); outline.effectDistance = new Vector2(1, -1);
                damagePreview.RegisterEnemy(enemy, label, loss);
            }
            else
            {
                bar.color = new Color(.035f, .07f, .10f, .95f);
                var border = bar.gameObject.AddComponent<Outline>(); border.effectColor = new Color(.55f, .78f, .80f, .85f); border.effectDistance = new Vector2(1, -1);
                fill.rectTransform.offsetMin = new Vector2(3f, 3f);
                fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
                var loss = ImagePanel(bar.transform, "Predicted ally health loss", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, null, new Color(1f, .55f, .20f, .9f));
                loss.raycastTarget = false; loss.gameObject.SetActive(false);
                var label = Label(bar.transform, "Ally health", hp + " / " + maxHp, 20, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
                if (ally != null) allyHealthViews[ally] = (label, loss);
                var outline = label.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(0, 0, 0, .95f); outline.effectDistance = new Vector2(1, -1);
            }
        }
        Sprite GetStatusIcon(StatusKind kind)
        {
            if (statusIcons != null)
                foreach (var item in statusIcons)
                    if (item != null && item.kind == kind && item.icon != null) return item.icon;
            if (kind == StatusKind.Burn) return defaultBurnIcon;
            if (kind == StatusKind.Bleed) return defaultBleedIcon;
            if (kind == StatusKind.Mana) return defaultManaIcon;
            if (kind == StatusKind.EnchantFire) return enchantFireIcon;
            if (kind == StatusKind.EnchantWater) return enchantWaterIcon;
            if (kind == StatusKind.EnchantLightning) return enchantLightningIcon;
            return null;
        }
        void DrawStatuses(RectTransform slot, StatusCollection statuses, float halfWidth, bool isAlly = false)
        {
            var entries = new List<KeyValuePair<StatusKind, int>>(statuses.DisplayEntries);
            if (entries.Count == 0) return;
            entries.Sort((a, b) => a.Key.CompareTo(b.Key));
            float canvasWidth = root.rect.width > 1f ? root.rect.width : 1920f;
            float cellWidth = isAlly ? Mathf.Min(58f, halfWidth * 2f * canvasWidth / 4f) : 58f;
            float cellHeight = cellWidth * (67f / 58f);
            int columns = isAlly ? 4 : Mathf.Clamp(Mathf.FloorToInt(halfWidth * 2f * canvasWidth / cellWidth), 1, 4);
            var health = slot.Find("Health background") as RectTransform;
            if (health == null) return;
            var row = Panel(health, "Statuses", new Vector2(.5f, 0f), new Vector2(.5f, 0f));
            row.anchoredPosition = new Vector2(0f, -5f);
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                int rowIndex = i / columns, columnIndex = i % columns;
                int rowCount = Mathf.Min(columns, entries.Count - rowIndex * columns);
                var item = Panel(row, "Status " + entry.Key, Vector2.zero, Vector2.zero);
                item.pivot = new Vector2(.5f, 1f);
                item.sizeDelta = new Vector2(cellWidth, cellHeight);
                item.anchoredPosition = new Vector2((columnIndex - (rowCount - 1) * .5f) * cellWidth, -rowIndex * cellHeight);
                var hitArea = item.gameObject.AddComponent<Image>(); hitArea.color = new Color(1, 1, 1, 0);
                var hover = item.gameObject.AddComponent<StatusHoverTarget>(); hover.view = this; hover.kind = entry.Key; hover.value = entry.Value;
                var icon = ImagePanel(item, "Status icon", new Vector2(0, .06f), Vector2.one, Vector2.zero, Vector2.zero, GetStatusIcon(entry.Key), new Color(.9f, .35f, .12f));
                if (entry.Key == StatusKind.Strength) { icon.color = new Color(.65f, .24f, .12f); Label(item, "Strength symbol", "힘", 25, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one); }
                if (StatusDescriptions.IsEnchantment(entry.Key)) icon.color = Color.white;
                icon.type = Image.Type.Simple; icon.preserveAspect = true; icon.raycastTarget = false;
                var value = Label(item, "Status value", StatusDescriptions.IsEnchantment(entry.Key) ? "" : entry.Value.ToString(), 20, TextAnchor.LowerRight, new Vector2(.5f, 0), new Vector2(1, .4f));
                var outline = value.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(0, 0, 0, .95f); outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
        }
        void Refresh()
        {
            ClearKeyboardTarget();
            ClearKeyboardCardOutline();
            HideStatusTooltip(null);
            HideCardHoverPopup();
            damagePreview.Reset();
            allyHealthViews.Clear();
            EndTargetFeedback(); dropTargets.Clear();
            enemyNames.Clear(); actionViews.Clear(); hoveredEnemy = null; hoveredEnemySource = null;
            hoveredInfoAlly = null; hoveredInfoEnemy = null; hoveredInfoSource = null;
            if (selectedInfoAlly != null && !session.allies.Contains(selectedInfoAlly)) selectedInfoAlly = null;
            if (selectedInfoEnemy != null && !session.enemies.Contains(selectedInfoEnemy)) selectedInfoEnemy = null;
            if (selectedEnemy != null && (!selectedEnemy.Alive || !session.enemies.Contains(selectedEnemy))) selectedEnemy = null;
            selectedActionView = null;
            hoveredAction = null; hoveredActionView = null;
            if (targetingAllyCard != null) EndAllySkillTargeting(targetingAllyCard);
            hoveredAllyCard = null; targetingAllyCard = null;
            if (selectedAllyCard != null && !session.hand.Contains(selectedAllyCard)) selectedAllyCard = null;
            UpdateCardFocus();
            UpdateAllySkillInfo();
            HideEnemyTargetArrows();
            Clear(alliesRoot); Clear(enemiesRoot); Clear(handRoot);
            allyOverlays.Clear(); enemyOverlays.Clear();
            status.text = "CHAPTER " + run.Chapter + " / " + RunState.ChapterCount + "    |    " + (session.Phase == BattlePhase.Won ? "VICTORY" : session.Phase == BattlePhase.Lost ? "DEFEAT" : session.Phase == BattlePhase.Enemy ? "적 행동 중" : session.Phase == BattlePhase.Resolving ? "스킬 사용 중" : "TURN " + session.Turn);
            endButton.interactable = session.Phase == BattlePhase.Player;
            rosterButton.interactable = session.Phase == BattlePhase.Player;
            for (int i = 0; i < session.allies.Count; i++)
            {
                var ally = session.allies[i]; allyActors[i].SetAlive(ally.Alive);
                float halfWidth = BattleFormation.HalfWidth(session.allies.Count, false);
                var slot = ActorOverlay(alliesRoot, Position(i, session.allies.Count, false), halfWidth);
                slot.gameObject.AddComponent<CanvasGroup>();
                allyOverlays.Add(slot);
                if (ally.Alive) Health(slot, ally.definition.name, ally.Health, ally.MaxHealth, new Color(.24f, .65f, .75f), ally: ally);
                if (ally.Alive) DrawStatuses(slot, ally.Statuses, halfWidth, isAlly: true);
                if (ally.Alive)
                {
                    var allyBody = ImagePanel(slot, "Ally drop target", new Vector2(.05f, .12f), new Vector2(.95f, .70f), Vector2.zero, Vector2.zero, null, new Color(1, 1, 1, 0));
                    var allyTarget = allyBody.gameObject.AddComponent<BattleDropTarget>(); allyTarget.view = this; allyTarget.ally = ally; dropTargets.Add(allyTarget);
                    var health = slot.Find("Health background"); if (health != null) health.SetAsLastSibling();
                }
            }
            for (int i = 0; i < session.enemies.Count; i++)
            {
                var enemy = session.enemies[i]; enemyActors[i].SetAlive(enemy.Alive);
                float halfWidth = BattleFormation.HalfWidth(session.enemies.Count, true);
                var slot = ActorOverlay(enemiesRoot, Position(i, session.enemies.Count, true), halfWidth);
                enemyOverlays.Add(slot);
                if (enemy.Alive) Health(slot, enemy.definition.name, enemy.Health, enemy.definition.maxHealth, new Color(.78f, .22f, .20f), enemy);
                if (enemy.Alive) DrawStatuses(slot, enemy.Statuses, halfWidth);
                if (!enemy.Alive) continue;
                var body = ImagePanel(slot, "Enemy drop target", new Vector2(.05f, .12f), new Vector2(.95f, .70f), Vector2.zero, Vector2.zero, null, new Color(1, 1, 1, 0));
                var target = body.gameObject.AddComponent<BattleDropTarget>(); target.view = this; target.enemy = enemy; dropTargets.Add(target);
                var actions = Panel(slot, "Actions", new Vector2(0, .72f), new Vector2(1, 1.18f));
                var enemyName = Label(slot, "Enemy name", enemy.definition.name, 19, TextAnchor.MiddleCenter, new Vector2(-.1f, 1.18f), new Vector2(1.1f, 1.31f));
                enemyName.gameObject.SetActive(enemy == selectedEnemy); enemyNames[enemy] = enemyName;
                var scroll = actions.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = true; scroll.vertical = false; scroll.movementType = ScrollRect.MovementType.Clamped;
                actions.gameObject.AddComponent<RectMask2D>();
                var content = Panel(actions, "Content", new Vector2(.5f, 0), new Vector2(.5f, 1));
                content.pivot = new Vector2(.5f, .5f); content.sizeDelta = new Vector2(Mathf.Max(1, enemy.actions.Count) * 82, 0);
                scroll.content = content; scroll.viewport = actions;
                for (int j = 0; j < enemy.actions.Count; j++)
                {
                    var action = enemy.actions[j];
                    var cell = Panel(content, "Action cell", new Vector2(.5f, .5f), new Vector2(.5f, .5f));
                    cell.sizeDelta = new Vector2(82, 100); cell.anchoredPosition = new Vector2((j - (enemy.actions.Count - 1) * .5f) * 82, 0);
                    var actionHealth = Label(cell, "Action health", action.Health.ToString(), 20, TextAnchor.MiddleCenter, new Vector2(0, .78f), Vector2.one);
                    var circleRect = Panel(cell, "Action circle", new Vector2(.5f, .5f), new Vector2(.5f, .5f));
                    circleRect.sizeDelta = new Vector2(62, 62); circleRect.anchoredPosition = new Vector2(0, -10);
                    var circle = circleRect.gameObject.AddComponent<CircleGraphic>(); circle.hexagon = action.definition.isDefense; circle.color = action.definition.isDefense ? new Color(.30f, .43f, .55f) : new Color(.54f, .27f, .16f);
                    actionViews[action] = circleRect;
                    damagePreview.RegisterAction(action, actionHealth, circle);
                    if (action == selectedAction) selectedActionView = circleRect;
                    var actionTarget = circle.gameObject.AddComponent<BattleDropTarget>(); actionTarget.view = this; actionTarget.enemy = enemy; actionTarget.action = action; dropTargets.Add(actionTarget);
                    Label(circleRect, "Action target", action.definition.isDefense ? "방어" : action.definition.targetMode == EnemyTargetMode.AllAllies ? "전체" : "단일", 17, TextAnchor.MiddleCenter, new Vector2(.08f, .08f), new Vector2(.92f, .92f));
                }
            }
            if (selectedAction != null && selectedActionView == null) ClearEnemyTarget();
            UpdateCharacterInfo();
            Canvas.ForceUpdateCanvases();
            handRoot.sizeDelta = new Vector2(Mathf.Max(handViewport.rect.width, session.hand.Count * 158f), 0);
            handRoot.anchoredPosition = Vector2.zero;
            for (int i = 0; i < session.hand.Count; i++)
            {
                int slots = Mathf.Max(4, session.hand.Count);
                var card = session.hand[i]; var slot = Slot(handRoot, i, slots, Mathf.Min(.008f, .1f / slots));
                var image = ImagePanel(slot, "Card", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, cardFrameSprite, CardColor(card.owner.definition.role)); image.color = CardColor(card.owner.definition.role); StorybookTheme.Frame(image);
                var activeSkill = card.ActingSkill;
                int slotDamage = card.ResolvedSkill().damageToAllTargetActions;
                var band = ImagePanel(image.rectTransform, "Card Band", new Vector2(.04f, .77f), new Vector2(.96f, .96f), Vector2.zero, Vector2.zero, null, Color.Lerp(CardColor(card.owner.definition.role), StorybookTheme.Brown, .2f)); band.raycastTarget = false;
                var artBackdrop = ImagePanel(image.rectTransform, "Art Backdrop", new Vector2(.06f, .37f), new Vector2(.94f, .76f), Vector2.zero, Vector2.zero, null, new Color(.88f, .91f, .81f, 1)); artBackdrop.raycastTarget = false;
                Portrait(image.rectTransform, activeSkill.icon != null ? activeSkill.icon : card.owner.definition.portrait, new Vector2(.06f, .37f), new Vector2(.94f, .76f));
                Label(image.rectTransform, "Skill", activeSkill.name + (card.IsManaFallback ? "\n마나 부족" : ""), 24, TextAnchor.MiddleCenter, new Vector2(.04f, .78f), new Vector2(.96f, .98f));
                string cardEffect = card.IsEnchantment ? "자기 부여" : activeSkill.kind == AllySkillKind.TimeAcceleration ? "아군 턴 재시작 · 전투당 1회" : activeSkill.kind == AllySkillKind.AllyDraw ? "카드 +" + activeSkill.supportValue : activeSkill.kind == AllySkillKind.AllyHeal ? "회복 " + (activeSkill.supportValue + (activeSkill.tag == SkillTag.FieldAid && card.owner.HasPassive(PassiveId.AidMastery) ? 2 : 0)) : activeSkill.additionalAreaDamage > 0 ? "피해 " + card.EffectiveDamage + " + 전체 " + card.ResolvedSkill().additionalAreaDamage : slotDamage > 0 ? (card.EffectiveTargetMode == AllyTargetMode.AllEnemies ? "전체 " : "") + "피해 " + card.EffectiveDamage + " + 행동 " + slotDamage : (card.EffectiveTargetMode == AllyTargetMode.AllEnemies ? "전체 피해 " : "피해 ") + card.EffectiveDamage + (card.ResolvedSkill().additionalSameTargetHits > 0 ? " × " + (1 + card.ResolvedSkill().additionalSameTargetHits) : "");
                if (activeSkill.manaCost > 0) cardEffect += "  ·  마나 -" + activeSkill.manaCost;
                if (activeSkill.manaGain > 0) cardEffect += "  ·  마나 +" + activeSkill.manaGain;
                if (activeSkill.repeatRandomWhileMana) cardEffect += "  ·  마나 반복 " + card.owner.Statuses.Get(StatusKind.Mana);
                Label(image.rectTransform, "Damage", cardEffect, 22, TextAnchor.MiddleCenter, new Vector2(.05f, .15f), new Vector2(.95f, .36f));
                Label(image.rectTransform, "Owner", card.owner.definition.name, 17, TextAnchor.MiddleCenter, new Vector2(.05f, .01f), new Vector2(.95f, .15f));
                var drag = image.gameObject.AddComponent<BattleCardDrag>(); drag.view = this; drag.card = card;
            }
            UpdateProgressionUI();
        }
        public void BeginTargetFeedback(SkillCard card)
        {
            if (card == null) return;
            foreach (var target in dropTargets)
            {
                if (target == null) continue;
                bool owner = target.ally != null && target.ally == card.owner;
                bool valid = target.ally != null ? session.CanUseAllySkill(card, target.ally) : session.CanPlay(card, target.enemy, target.action);
                target.ShowTargetFeedback(owner, valid);
                if (target.ally != null)
                {
                    int index = session.allies.IndexOf(target.ally);
                    if (index >= 0) allyActors[index].SetTargetingDim(!valid && !owner);
                }
                else if (target.enemy != null && target.action == null)
                {
                    int index = session.enemies.IndexOf(target.enemy);
                    if (index >= 0) enemyActors[index].SetTargetingDim(!valid);
                }
            }
            if (card.TargetsAlly)
            {
                var eligible = new List<BattleActor>();
                int ownerIndex = session.allies.IndexOf(card.owner);
                BattleActor owner = ownerIndex >= 0 && ownerIndex < allyActors.Count ? allyActors[ownerIndex] : null;
                for (int i = 0; i < session.allies.Count && i < allyActors.Count; i++)
                    if (session.allies[i] != card.owner && session.CanUseAllySkill(card, session.allies[i])) eligible.Add(allyActors[i]);
                ApplyAllyTargetPreview(owner, eligible);
            }
        }
        public void UpdateSelectedAllyTarget(SkillCard card, BattleDropTarget hovered)
        {
            var selected = hovered != null && hovered.view == this && hovered.ally != null && session.CanUseAllySkill(card, hovered.ally) ? hovered.ally : null;
            for (int i = 0; i < session.allies.Count && i < allyActors.Count; i++)
            {
                var ally = session.allies[i];
                bool enemyActionTarget = hovered != null && hovered.view == this && hovered.action != null && session.CanPlay(card, hovered.enemy, hovered.action) && hovered.action.Targets(ally);
                bool dim = selected != null ? ally != selected : !enemyActionTarget && !session.CanUseAllySkill(card, ally) && ally != card.owner;
                if (allyActors[i] != null) allyActors[i].SetTargetingDim(dim);
            }
        }
        public void EndTargetFeedback()
        {
            foreach (var target in dropTargets) if (target != null) target.HideTargetFeedback();
            foreach (var actor in allyActors) if (actor != null) actor.SetTargetingDim(false);
            foreach (var actor in enemyActors) if (actor != null) actor.SetTargetingDim(false);
        }
        public void UpdateEnemyActionAllyPreview(SkillCard card, BattleDropTarget target)
        {
            if (card != null && card.TargetsAlly && (target == null || target.enemy == null)) return;
            var desired = new List<BattleActor>();
            BattleActor owner = null;
            if (session != null && card != null && target != null && target.view == this && target.action != null && session.CanPlay(card, target.enemy, target.action))
            {
                int ownerIndex = session.allies.IndexOf(card.owner);
                if (ownerIndex >= 0 && ownerIndex < allyActors.Count) owner = allyActors[ownerIndex];
                for (int i = 0; i < session.allies.Count && i < allyActors.Count; i++)
                    if (session.allies[i] != card.owner && target.action.Targets(session.allies[i])) desired.Add(allyActors[i]);
            }
            ApplyAllyTargetPreview(owner, desired);
        }
        void ApplyAllyTargetPreview(BattleActor owner, List<BattleActor> desired)
        {
            allyPreviewVersion++;
            foreach (var actor in enemyActionTargetPreview)
                if (actor != null && (owner == null || !desired.Contains(actor))) actor.SetTargetPreview(null);
            enemyActionTargetPreview.Clear();
            if (owner == null) return;
            for (int i = 0; i < desired.Count; i++) { desired[i].SetTargetPreview(owner, i); enemyActionTargetPreview.Add(desired[i]); }
        }
        public void ClearEnemyActionAllyPreview()
        {
            allyPreviewVersion++;
            foreach (var actor in enemyActionTargetPreview) if (actor != null) actor.SetTargetPreview(null);
            enemyActionTargetPreview.Clear();
        }
        public void DelayAllyPreviewReturn(bool dimDuringCast)
        {
            if (enemyActionTargetPreview.Count == 0) return;
            foreach (var actor in enemyActionTargetPreview) if (actor != null) actor.FreezeTargetPreviewPosition(dimDuringCast);
            allyPreviewVersion++;
        }
        IEnumerator ReturnAllyPreviewAfterDelay(int version, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (version == allyPreviewVersion) ClearEnemyActionAllyPreview();
        }
        public void ShowHoveredAllySkill(BattleCardDrag cardView)
        {
            if (session.Phase != BattlePhase.Player || cardView == null || !session.hand.Contains(cardView.card)) return;
            if (!BattleCardDrag.IsDragging && targetingAllyCard == null)
            {
                if (selectedAllyCard != null && selectedAllyCard != cardView.card) { selectedAllyCard = null; ClearKeyboardTarget(); ClearKeyboardCardOutline(); }
            }
            hoveredAllyCard = cardView; UpdateCardFocus(); UpdateAllySkillInfo();
            if (!BattleCardDrag.IsDragging && targetingAllyCard == null) ShowCardHoverPopup(cardView);
        }
        public void HideHoveredAllySkill(BattleCardDrag cardView)
        {
            if (hoveredAllyCard != cardView) return;
            hoveredAllyCard = null; UpdateCardFocus(); HideCardHoverPopup(); UpdateAllySkillInfo();
        }
        public void ToggleAllySkill(SkillCard card)
        {
            if (session.Phase != BattlePhase.Player || card == null || !session.hand.Contains(card)) return;
            ClearKeyboardTarget();
            ClearKeyboardCardOutline();
            selectedAllyCard = card;
            UpdateCardFocus(); UpdateAllySkillInfo();
        }
        void UpdateCardFocus()
        {
            SkillCard card = session != null && session.Phase == BattlePhase.Player
                ? (targetingAllyCard != null ? targetingAllyCard.card : hoveredAllyCard != null ? hoveredAllyCard.card : selectedAllyCard)
                : null;
            int index = card != null ? session.allies.IndexOf(card.owner) : -1;
            BattleActor actor = index >= 0 && index < allyActors.Count ? allyActors[index] : null;
            if (hoveredCardActor != null && hoveredCardActor != actor) hoveredCardActor.SetHoverFocus(false);
            hoveredCardActor = actor;
            if (actor != null) actor.SetHoverFocus(true);
        }
        public void BeginAllySkillTargeting(BattleCardDrag cardView)
        {
            if (session.Phase != BattlePhase.Player || cardView == null || !session.hand.Contains(cardView.card)) return;
            HideStatusTooltip(null);
            HideCardHoverPopup();
            targetingAllyCard = cardView;
            UpdateCardFocus();
            UpdateCharacterInfo();
            int index = session.allies.IndexOf(cardView.card.owner);
            if (index >= 0) allyActors[index].SetPreparing(true);
            UpdateAllySkillInfo();
        }
        public void EndAllySkillTargeting(BattleCardDrag cardView)
        {
            if (targetingAllyCard != cardView) return;
            int index = session.allies.IndexOf(cardView.card.owner);
            if (index >= 0) allyActors[index].SetPreparing(false);
            targetingAllyCard = null; UpdateCardFocus(); UpdateAllySkillInfo(); UpdateCharacterInfo();
        }
        void UpdateAllySkillInfo()
        {
            if (allySkillInfo == null) return;
            SkillCard card = targetingAllyCard != null ? targetingAllyCard.card : hoveredAllyCard != null ? hoveredAllyCard.card : selectedAllyCard;
            if (session.Phase != BattlePhase.Player || card == null || !session.hand.Contains(card))
            {
                allySkillInfo.gameObject.SetActive(false); return;
            }
            allySkillInfo.gameObject.SetActive(true);
            string description = SkillTooltipContent.Description(card);
            allySkillName.text = card.ActingSkill.name + (card.IsManaFallback ? " (" + card.skill.name + " · 마나 부족)" : "");
            allySkillDescription.text = card.TargetsAlly ? description : description + "\n피해: " + card.EffectiveDamage + (card.EffectiveTargetMode == AllyTargetMode.AllEnemies ? " (전체)" : "");
        }
        void ShowCardHoverPopup(BattleCardDrag source)
        {
            if (source == null || source.card == null || cardHoverPopup == null) return;
            var statuses = SkillTooltipContent.RelatedStatuses(source.card);
            if (statuses.Count == 0) { HideCardHoverPopup(); return; }
            cardHoverSource = source; Clear(cardHoverPopup);
            float availableHeight = root.rect.height > 32f ? root.rect.height - 32f : 1048f;
            float rowHeight = Mathf.Min(130f, Mathf.Max(1f, (availableHeight - 16f) / statuses.Count));
            cardHoverPopup.sizeDelta = new Vector2(400, rowHeight * statuses.Count + 16f);
            for (int i = 0; i < statuses.Count; i++)
            {
                var kind = statuses[i];
                var row = Panel(cardHoverPopup, "Related Status " + kind, new Vector2(.04f, 1), new Vector2(.96f, 1));
                row.pivot = new Vector2(.5f, 1); row.sizeDelta = new Vector2(0, rowHeight); row.anchoredPosition = new Vector2(0, -8f - i * rowHeight);
                var icon = ImagePanel(row, "Status icon", new Vector2(.02f, .52f), new Vector2(.18f, .96f), Vector2.zero, Vector2.zero, GetStatusIcon(kind), new Color(.9f, .35f, .12f));
                if (StatusDescriptions.IsEnchantment(kind)) icon.color = Color.white;
                icon.type = Image.Type.Simple; icon.preserveAspect = true; icon.raycastTarget = false;
                var description = Label(row, "Status description", StatusDescriptions.Description(kind), 19, TextAnchor.UpperLeft, new Vector2(.22f, .08f), new Vector2(.98f, .96f));
                description.resizeTextMinSize = 14;
            }
            cardHoverPopup.gameObject.SetActive(true); PositionCardHoverPopup();
        }
        void HideCardHoverPopup()
        {
            cardHoverSource = null; if (cardHoverPopup != null) cardHoverPopup.gameObject.SetActive(false);
        }
        void PositionCardHoverPopup()
        {
            if (cardHoverSource == null || cardHoverPopup == null || root == null) return;
            ((RectTransform)cardHoverSource.transform).GetWorldCorners(cardHoverCorners);
            var lowScreen = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, cardHoverCorners[0]);
            var highScreen = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, cardHoverCorners[2]);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, lowScreen, canvas.worldCamera, out var low) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, highScreen, canvas.worldCamera, out var high)) return;
            float halfW = cardHoverPopup.rect.width * .5f, halfH = cardHoverPopup.rect.height * .5f;
            float x = high.x + halfW + 12f;
            if (x + halfW > root.rect.xMax - 8f) x = low.x - halfW - 12f;
            x = Mathf.Clamp(x, root.rect.xMin + halfW + 8f, Mathf.Max(root.rect.xMin + halfW + 8f, root.rect.xMax - halfW - 8f));
            float y = Mathf.Clamp(high.y + halfH * .5f, root.rect.yMin + halfH + 8f, Mathf.Max(root.rect.yMin + halfH + 8f, root.rect.yMax - halfH - 8f));
            cardHoverPopup.anchoredPosition = new Vector2(x, y);
        }
        public void ShowHoveredEnemyTarget(EnemyAction action, RectTransform source)
        {
            if (session.Phase != BattlePhase.Player || action == null || action.Target == null || !action.Target.Alive) return;
            hoveredAction = action; hoveredActionView = source;
            UpdateAllyHealthForecast(action);
            if (!BattleCardDrag.IsDragging && selectedAllyCard != null)
                UpdateEnemyActionAllyPreview(selectedAllyCard, source.GetComponent<BattleDropTarget>());
            EnsureEnemyTargetArrow(); UpdateEnemyTargetArrow();
        }
        void UpdateAllyHealthForecast(EnemyAction action)
        {
            foreach (var entry in allyHealthViews)
            {
                var ally = entry.Key; var view = entry.Value;
                bool affected = action != null && action.Targets(ally);
                bool mayEvade = affected && ally.CanEvadeEnemyAttack;
                int remaining = affected && !mayEvade ? Mathf.Max(0, ally.Health - action.Health) : ally.Health;
                view.label.text = mayEvade ? "회피 가능" : affected ? ally.Health + " > " + remaining : ally.Health + " / " + ally.MaxHealth;
                view.label.color = affected ? new Color(1f, .55f, .35f) : new Color(.94f, .95f, 1f);
                view.loss.gameObject.SetActive(affected && remaining < ally.Health);
                if (affected)
                {
                    var rect = view.loss.rectTransform;
                    float maximum = Mathf.Max(1, ally.MaxHealth);
                    rect.anchorMin = new Vector2(remaining / maximum, 0);
                    rect.anchorMax = new Vector2(ally.Health / maximum, 1);
                    rect.offsetMin = new Vector2(0, 3f);
                    rect.offsetMax = new Vector2(0, -3f);
                }
            }
        }
        public void ShowHoveredCharacter(BattleDropTarget source)
        {
            if (source == null || source.action != null || (source.ally == null && source.enemy == null)) return;
            hoveredInfoSource = source; hoveredInfoAlly = source.ally; hoveredInfoEnemy = source.enemy; UpdateCharacterInfo();
        }
        public void ShowStatusTooltip(StatusHoverTarget source)
        {
            if (source == null || BattleCardDrag.IsDragging || statusTooltip == null) return;
            hoveredStatus = source;
            statusTooltipIcon.sprite = GetStatusIcon(source.kind);
            statusTooltipValue.text = StatusDescriptions.Name(source.kind) + (StatusDescriptions.IsEnchantment(source.kind) ? "" : " " + source.value);
            statusTooltipDescription.text = StatusDescriptions.Description(source.kind);
            statusTooltip.gameObject.SetActive(true); statusTooltip.SetAsLastSibling(); PositionStatusTooltip();
        }
        public void HideStatusTooltip(StatusHoverTarget source)
        {
            if (source != null && hoveredStatus != source) return;
            hoveredStatus = null; if (statusTooltip != null) statusTooltip.gameObject.SetActive(false);
        }
        void PositionStatusTooltip()
        {
            if (hoveredStatus == null || statusTooltip == null || root == null) return;
            var source = hoveredStatus.transform as RectTransform;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, source.position);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, canvas.worldCamera, out var point)) return;
            float halfW = statusTooltip.rect.width * .5f, halfH = statusTooltip.rect.height * .5f;
            float x = point.x + halfW + 38f;
            if (x + halfW > root.rect.xMax - 8f) x = point.x - halfW - 38f;
            x = Mathf.Clamp(x, root.rect.xMin + halfW + 8f, Mathf.Max(root.rect.xMin + halfW + 8f, root.rect.xMax - halfW - 8f));
            float y = Mathf.Clamp(point.y + halfH, root.rect.yMin + halfH + 8f, Mathf.Max(root.rect.yMin + halfH + 8f, root.rect.yMax - halfH - 8f));
            statusTooltip.anchoredPosition = new Vector2(x, y);
        }
        public void HideHoveredCharacter(BattleDropTarget source)
        {
            if (hoveredInfoSource != source) return;
            hoveredInfoSource = null; hoveredInfoAlly = null; hoveredInfoEnemy = null; UpdateCharacterInfo();
        }
        public void ToggleCharacterInfo(BattleDropTarget source)
        {
            if (source == null || source.action != null) return;
            bool same = (source.ally != null && source.ally == selectedInfoAlly) || (source.enemy != null && source.enemy == selectedInfoEnemy);
            selectedInfoAlly = same ? null : source.ally; selectedInfoEnemy = same ? null : source.enemy;
            UpdateCharacterInfo();
        }
        void UpdateCharacterInfo()
        {
            if (characterInfo == null) return;
            AllyState ally = hoveredInfoSource != null ? hoveredInfoAlly : selectedInfoAlly;
            EnemyState enemy = hoveredInfoSource != null ? hoveredInfoEnemy : selectedInfoEnemy;
            if (targetingAllyCard != null || (ally == null && enemy == null)) { characterInfo.gameObject.SetActive(false); return; }
            characterInfo.gameObject.SetActive(true);
            PositionCharacterInfo(ally, enemy);
            if (ally != null)
            {
                characterInfoName.text = ally.definition.name;
                var passiveNames = new List<string>();
                foreach (var passive in ally.Passives) passiveNames.Add(passive.DisplayName);
                characterInfoDetails.text = "체력  " + ally.Health + " / " + ally.MaxHealth + "\n레벨  " + ally.Level + "    경험치  " + ally.Experience + " / 5\n보유 패시브  " + (passiveNames.Count == 0 ? "없음" : string.Join(", ", passiveNames));
            }
            else
            {
                characterInfoName.text = enemy.definition.name;
                string description = string.IsNullOrWhiteSpace(enemy.definition.description) ? "설명이 없습니다." : enemy.definition.description;
                characterInfoDetails.text = "체력  " + enemy.Health + " / " + enemy.definition.maxHealth + "\n\n" + description;
            }
        }
        void PositionCharacterInfo(AllyState ally, EnemyState enemy)
        {
            if (characterInfo == null || root == null) return;
            bool isEnemy = enemy != null;
            int index = isEnemy ? session.enemies.IndexOf(enemy) : session.allies.IndexOf(ally);
            if (index < 0) return;
            Vector2 actorPosition = Position(index, isEnemy ? session.enemies.Count : session.allies.Count, isEnemy);
            float width = root.rect.width, height = root.rect.height;
            float halfWidth = characterInfo.rect.width * .5f, halfHeight = characterInfo.rect.height * .5f;
            float actorHalfWidth = width * BattleFormation.HalfWidth(isEnemy ? session.enemies.Count : session.allies.Count, isEnemy);
            float x = actorPosition.x * width + (isEnemy ? -1 : 1) * (actorHalfWidth + halfWidth + 12f);
            float y = actorPosition.y * height;
            x = Mathf.Clamp(x, halfWidth + 8f, Mathf.Max(halfWidth + 8f, width - halfWidth - 8f));
            y = Mathf.Clamp(y, halfHeight + 8f, Mathf.Max(halfHeight + 8f, height - halfHeight - 8f));
            characterInfo.anchoredPosition = new Vector2(x, y);
        }
        void UpdateEnemyNames()
        {
            var shown = hoveredEnemy ?? selectedEnemy;
            foreach (var pair in enemyNames) if (pair.Value != null) pair.Value.gameObject.SetActive(pair.Key == shown);
        }
        public void ShowHoveredEnemy(EnemyState enemy, BattleDropTarget source)
        {
            if (enemy == null || !enemy.Alive) return;
            hoveredEnemy = enemy; hoveredEnemySource = source; UpdateEnemyNames();
        }
        public void HideHoveredEnemy(BattleDropTarget source)
        {
            if (hoveredEnemySource != source) return;
            hoveredEnemy = null; hoveredEnemySource = null; UpdateEnemyNames();
        }
        public void ToggleEnemyName(EnemyState enemy)
        {
            if (enemy == null || !enemy.Alive) return;
            selectedEnemy = selectedEnemy == enemy ? null : enemy; UpdateEnemyNames();
        }
        public void HideHoveredEnemyTarget(EnemyAction action, RectTransform source)
        {
            if (hoveredAction != action || hoveredActionView != source) return;
            hoveredAction = null; hoveredActionView = null;
            UpdateAllyHealthForecast(null);
            if (!BattleCardDrag.IsDragging) ClearEnemyActionAllyPreview();
            UpdateEnemyTargetArrow();
        }
        public void ToggleEnemyTarget(EnemyAction action, RectTransform source)
        {
            if (session.Phase != BattlePhase.Player || action == null || action.Target == null || !action.Target.Alive) return;
            if (selectedAction == action) { ClearEnemyTarget(); return; }
            selectedAction = action; selectedActionView = source;
            EnsureEnemyTargetArrow(); UpdateEnemyTargetArrow();
        }
        TargetArrowGraphic CreateEnemyTargetArrow(string arrowName, bool dashed)
        {
            var go = new GameObject(arrowName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TargetArrowGraphic));
            var rect = (RectTransform)go.transform; rect.SetParent(overlay, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var arrow = go.GetComponent<TargetArrowGraphic>();
            arrow.color = new Color(1f, .35f, .28f, .95f); arrow.raycastTarget = false; arrow.Dashed = dashed;
            go.transform.SetAsFirstSibling();
            return arrow;
        }
        void EnsureEnemyTargetArrow()
        {
            if (enemyTargetArrow == null) enemyTargetArrow = CreateEnemyTargetArrow("Enemy Target Arrow", false);
        }
        void HideEnemyTargetArrows()
        {
            if (enemyTargetArrow != null) enemyTargetArrow.gameObject.SetActive(false);
            if (enemySkillInfo != null) enemySkillInfo.gameObject.SetActive(false);
            foreach (var arrow in additionalTargetArrows) if (arrow != null) arrow.gameObject.SetActive(false);
        }
        void ClearEnemyTarget()
        {
            selectedAction = null; selectedActionView = null;
            UpdateEnemyTargetArrow();
        }
        void Update()
        {
            UpdateKeyboardControls();
            if (selectedAllyCard == null || session == null || session.Phase != BattlePhase.Player || BattleCardDrag.IsDragging || !Input.GetMouseButtonDown(0) || EventSystem.current == null) return;
            var pointer = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count > 0 && hits[0].gameObject.GetComponentInParent<BattleCardDrag>() != null) return;
            ClearKeyboardTarget(); ClearKeyboardCardOutline();
            selectedAllyCard = null; hoveredAllyCard = null; ClearEnemyActionAllyPreview();
            HideCardHoverPopup(); UpdateCardFocus(); UpdateAllySkillInfo();
        }
        void ClearKeyboardTarget()
        {
            if (keyboardTarget != null) keyboardTarget.HideTargetFeedback();
            keyboardTarget = null;
            ClearDamagePreview();
            ClearEnemyActionAllyPreview();
        }
        void ClearKeyboardCardOutline()
        {
            if (keyboardCardOutline != null) Destroy(keyboardCardOutline);
            keyboardCardOutline = null;
        }
        void UpdateKeyboardControls()
        {
            if (session == null || session.Phase != BattlePhase.Player || BattleCardDrag.IsDragging ||
                (passiveScreen != null && passiveScreen.gameObject.activeInHierarchy) ||
                (resultScreen != null && resultScreen.gameObject.activeInHierarchy)) return;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() != null) return;
            int number = -1;
            for (int i = 0; i < 10; i++)
                if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i)) { number = i == 0 ? 9 : i - 1; break; }
            if (number >= 0)
            {
                if (selectedAllyCard == null)
                {
                    if (number >= session.hand.Count) return;
                    var card = session.hand[number];
                    if (!CanDrag(card)) return;
                    hoveredAllyCard = null;
                    HideCardHoverPopup();
                    ToggleAllySkill(card);
                    foreach (var view in handRoot.GetComponentsInChildren<BattleCardDrag>())
                        if (view.card == card)
                        {
                            keyboardCardOutline = view.gameObject.AddComponent<Outline>();
                            keyboardCardOutline.effectColor = new Color(1f, .83f, .2f, 1f);
                            keyboardCardOutline.effectDistance = new Vector2(3f, -3f);
                            break;
                        }
                }
                else if (number < session.enemies.Count)
                {
                    var enemy = session.enemies[number];
                    if (!enemy.Alive) return;
                    int next = keyboardTarget != null && keyboardTarget.enemy == enemy
                        ? (keyboardTarget.action == null ? 0 : enemy.actions.IndexOf(keyboardTarget.action) + 1) : -1;
                    if (next >= enemy.actions.Count) next = -1;
                    EnemyAction action = next < 0 ? null : enemy.actions[next];
                    ClearKeyboardTarget();
                    keyboardTarget = dropTargets.Find(t => t != null && t.enemy == enemy && t.action == action);
                    if (keyboardTarget != null)
                    {
                        keyboardTarget.ShowTargetFeedback(false, CanPlayOnTarget(selectedAllyCard, keyboardTarget));
                        UpdateDamagePreview(selectedAllyCard, keyboardTarget);
                        UpdateEnemyActionAllyPreview(selectedAllyCard, keyboardTarget);
                    }
                }
            }
            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) &&
                selectedAllyCard != null && CanPlayOnTarget(selectedAllyCard, keyboardTarget))
            {
                var card = selectedAllyCard;
                var target = keyboardTarget;
                ClearKeyboardTarget(); ClearKeyboardCardOutline();
                selectedAllyCard = null;
                UpdateCardFocus(); UpdateAllySkillInfo();
                PlayOnTarget(card, target);
            }
            if (Input.GetKeyDown(KeyCode.Escape) && selectedAllyCard != null)
            {
                ClearKeyboardTarget(); ClearKeyboardCardOutline();
                selectedAllyCard = null; UpdateCardFocus(); UpdateAllySkillInfo();
            }
        }
        void LateUpdate()
        {
            if (session == null) return;
            UpdateBattleCamera();
            UpdateAllyPresentationVisibility();
            if (focusShade != null)
            {
                bool focused = allyActors.Exists(actor => actor != null && actor.IsPresenting);
                var color = focusShade.color;
                color.a = Mathf.MoveTowards(color.a, focused ? .52f : 0f, Time.unscaledDeltaTime * 3f);
                color.r = .015f; color.g = .025f; color.b = .04f; focusShade.color = color;
                focusShade.transform.localScale = new Vector3(battleCamera.orthographicSize * 2f * battleCamera.aspect, battleCamera.orthographicSize * 2f, 1f);
            }
            if (cardHoverSource != null && cardHoverPopup != null && cardHoverPopup.gameObject.activeSelf) PositionCardHoverPopup();
            if (hoveredStatus != null && statusTooltip != null && statusTooltip.gameObject.activeSelf) PositionStatusTooltip();
            UpdateAllyOverlayPositions();
            UpdateEnemyOverlayPositions();
            UpdateEnemyTargetArrow(); damagePreview.Tick();
            if (characterInfo != null && characterInfo.gameObject.activeSelf)
                PositionCharacterInfo(hoveredInfoSource != null ? hoveredInfoAlly : selectedInfoAlly, hoveredInfoSource != null ? hoveredInfoEnemy : selectedInfoEnemy);
        }
        void UpdateAllyPresentationVisibility()
        {
            var focused = allyActors.Find(actor => actor != null && actor.IsPresenting);
            for (int i = 0; i < allyActors.Count; i++)
            {
                var actor = allyActors[i];
                if (actor == null) continue;
                bool hidden = focused != null && actor != focused && !actor.IsTargetPreviewVisible;
                actor.SetPresentationHidden(hidden);
                if (i < allyOverlays.Count && allyOverlays[i] != null)
                {
                    var group = allyOverlays[i].GetComponent<CanvasGroup>();
                    if (group != null) { group.alpha = hidden ? 0f : 1f; group.blocksRaycasts = !hidden; }
                }
            }
        }
        void ResetBattleCamera()
        {
            if (battleCamera == null) return;
            battleCamera.transform.position = battleCameraBasePosition;
            battleCamera.orthographicSize = battleCameraBaseSize;
            enemyFocusShift = 0f;
            foreach (var actor in enemyActors) if (actor != null) actor.SetFormationOffset(Vector3.zero);
        }
        void UpdateBattleCamera()
        {
            if (battleCamera == null) return;
            BattleActor focused = allyActors.Find(actor => actor != null && actor.IsPresenting);
            enemyFocusShift = Mathf.MoveTowards(enemyFocusShift, focused != null ? .035f : 0f, Time.unscaledDeltaTime * .14f);
            float worldShift = -enemyFocusShift * battleCameraBaseSize * 2f * battleCamera.aspect;
            foreach (var actor in enemyActors) if (actor != null) actor.SetFormationOffset(new Vector3(worldShift, 0f, 0f));
            float size = focused != null ? battleCameraBaseSize * .94f : battleCameraBaseSize;
            Vector3 destination = battleCameraBasePosition;
            if (focused != null)
            {
                var point = focused.transform.position;
                destination.x = Mathf.Lerp(battleCameraBasePosition.x, point.x, .14f);
                destination.y = Mathf.Lerp(battleCameraBasePosition.y, point.y, .14f);
            }
            float blend = 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime);
            battleCamera.orthographicSize = Mathf.Lerp(battleCamera.orthographicSize, size, blend);
            battleCamera.transform.position = Vector3.Lerp(battleCamera.transform.position, destination, blend);
        }
        void UpdateAllyOverlayPositions()
        {
            int count = Mathf.Min(allyActors.Count, allyOverlays.Count);
            float baseHalfWidth = BattleFormation.HalfWidth(count, false);
            for (int i = 0; i < count; i++)
            {
                if (allyActors[i] == null || allyOverlays[i] == null) continue;
                Vector3 point = battleCamera.WorldToViewportPoint(allyActors[i].VisualWorldPosition);
                float focus = Mathf.Clamp01((allyActors[i].PresentationScale - 1f) / 2f);
                float halfWidth = Mathf.Lerp(baseHalfWidth, .052f, focus);
                float y = Mathf.Max(.39f, point.y - Mathf.Max(0f, allyActors[i].PresentationScale - 1f) * .025f);
                allyOverlays[i].anchorMin = new Vector2(point.x - halfWidth, y - .105f);
                allyOverlays[i].anchorMax = new Vector2(point.x + halfWidth, y + .16f);
                var healthBar = allyOverlays[i].Find("Health background") as RectTransform;
                if (healthBar != null)
                {
                    healthBar.anchorMin = healthBar.anchorMax = new Vector2(.5f, 0f);
                    healthBar.pivot = new Vector2(.5f, .5f);
                    healthBar.anchoredPosition = new Vector2(0f, 8f);
                    healthBar.sizeDelta = new Vector2(Mathf.Lerp(120f, 230f, focus), Mathf.Lerp(26f, 34f, focus));
                }
                var target = allyOverlays[i].Find("Ally drop target") as RectTransform;
                if (target != null)
                {
                    // Enlarge the target around its center while limiting overlap between adjacent slots.
                    float targetHalfWidthViewport = .9f * baseHalfWidth * 1.4f;
                    if (count > 1) targetHalfWidthViewport = Mathf.Min(targetHalfWidthViewport, BattleFormation.Spacing(count, false) * .54f);
                    float targetHalfWidth = targetHalfWidthViewport / (2f * halfWidth);
                    target.anchorMin = new Vector2(.5f - targetHalfWidth, -.465f);
                    target.anchorMax = new Vector2(.5f + targetHalfWidth, 1.435f);
                    target.offsetMin = target.offsetMax = Vector2.zero;
                }
            }
        }
        void UpdateEnemyOverlayPositions()
        {
            int count = Mathf.Min(enemyActors.Count, enemyOverlays.Count);
            float halfWidth = BattleFormation.HalfWidth(count, true);
            for (int i = 0; i < count; i++)
            {
                if (enemyActors[i] == null || enemyOverlays[i] == null) continue;
                Vector3 point = battleCamera.WorldToViewportPoint(enemyActors[i].VisualWorldPosition);
                enemyOverlays[i].anchorMin = new Vector2(point.x - halfWidth, point.y - .105f);
                enemyOverlays[i].anchorMax = new Vector2(point.x + halfWidth, point.y + .16f);
                if (i < session.enemies.Count && session.enemies[i].definition.name == "숲마족" && enemyActors[i].TryGetVisualBounds(out var bounds))
                {
                    var health = enemyOverlays[i].Find("Health background") as RectTransform;
                    if (health != null)
                    {
                        float bottom = battleCamera.WorldToViewportPoint(bounds.min).y;
                        float topAnchor = (bottom - .01f - (point.y - .105f)) / .265f;
                        health.anchorMin = new Vector2(.04f, topAnchor - .085f);
                        health.anchorMax = new Vector2(.96f, topAnchor);
                    }
                }
            }
        }
        void UpdateEnemyTargetArrow()
        {
            if (enemyTargetArrow == null) return;
            var action = hoveredAction ?? selectedAction;
            var source = hoveredAction != null ? hoveredActionView : selectedActionView;
            if (action == null || source == null || action.Target == null || !action.Target.Alive)
            {
                HideEnemyTargetArrows(); return;
            }
            int primaryIndex = session.allies.IndexOf(action.Target);
            if (primaryIndex < 0) { HideEnemyTargetArrows(); return; }
            Vector2 startScreen = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, source.position);
            var viewport = source.parent.parent.parent as RectTransform;
            bool visible = viewport != null && RectTransformUtility.RectangleContainsScreenPoint(viewport, startScreen, canvas.worldCamera);
            if (!visible || !RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, startScreen, canvas.worldCamera, out var start))
            {
                HideEnemyTargetArrows(); return;
            }
            ShowEnemySkillInfo(action);
            DrawEnemyTargetArrow(enemyTargetArrow, start, primaryIndex);
            int used = 0;
            if (action.definition.targetMode == EnemyTargetMode.AllAllies)
            {
                for (int i = 0; i < session.allies.Count; i++)
                {
                    if (i == primaryIndex || !session.allies[i].Alive) continue;
                    if (used == additionalTargetArrows.Count) additionalTargetArrows.Add(CreateEnemyTargetArrow("Enemy Area Target Arrow", true));
                    DrawEnemyTargetArrow(additionalTargetArrows[used++], start, i);
                }
            }
            for (int i = used; i < additionalTargetArrows.Count; i++) additionalTargetArrows[i].gameObject.SetActive(false);
        }
        void ShowEnemySkillInfo(EnemyAction action)
        {
            enemySkillInfo.gameObject.SetActive(true);
            string title = action.definition.name;
            string description = string.IsNullOrWhiteSpace(action.definition.description)
                ? (action.definition.targetMode == EnemyTargetMode.AllAllies ? "아군 전체를 공격합니다." : "아군 하나를 공격합니다.")
                : action.definition.description;
            string body = description + (action.definition.isDefense ? "\n방어 / 피해: " : "\n피해: ") + action.Health;
            if (enemySkillName.text != title) enemySkillName.text = title;
            if (enemySkillDescription.text != body) enemySkillDescription.text = body;
        }
        void DrawEnemyTargetArrow(TargetArrowGraphic arrow, Vector2 start, int allyIndex)
        {
            if (allyActors[allyIndex].PresentationHidden) { arrow.gameObject.SetActive(false); return; }
            Vector2 screen = battleCamera.WorldToScreenPoint(allyActors[allyIndex].VisualWorldPosition);
            bool valid = RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, screen, canvas.worldCamera, out var end);
            arrow.gameObject.SetActive(valid);
            if (valid) arrow.SetPoints(start, end);
        }
        public void UpdateDamagePreview(SkillCard card, BattleDropTarget target)
        {
            damagePreview.SetTarget(session, card, target != null && target.view == this ? target : null);
        }
        public void ClearDamagePreview() { damagePreview.Clear(); }
        public void UpdateAllyAreaPreview(SkillCard card, BattleDropTarget target, Vector2 start)
        {
            var previewCard = card != null ? card.ForEnemyTarget() : null;
            if (previewCard == null || previewCard.TargetsAlly || (previewCard.EffectiveTargetMode != AllyTargetMode.AllEnemies && previewCard.ActingSkill.additionalAreaDamage <= 0) || target == null || target.view != this ||
                target.enemy == null || !session.CanPlay(card, target.enemy, target.action) ||
                (target.action != null && (!target.enemy.actions.Contains(target.action) || target.action.Health > previewCard.ActionDamageAgainst(target.action) && previewCard.ActingSkill.additionalAreaDamage <= 0)))
            {
                HideAllyAreaPreview(); return;
            }
            int used = 0;
            for (int i = 0; i < session.enemies.Count; i++)
            {
                var enemy = session.enemies[i];
                if (!enemy.Alive || enemy == target.enemy) continue;
                if (used == allyAreaArrows.Count)
                {
                    var arrow = CreateEnemyTargetArrow("Ally Area Target Arrow", true);
                    arrow.color = new Color(.96f, .82f, .40f, .85f);
                    allyAreaArrows.Add(arrow);
                }
                var preview = allyAreaArrows[used++];
                Vector2 screen = battleCamera.WorldToScreenPoint(enemyActors[i].transform.position);
                bool valid = RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, screen, canvas.worldCamera, out var end);
                preview.gameObject.SetActive(valid);
                if (valid) preview.SetPoints(start, end);
            }
            for (int i = used; i < allyAreaArrows.Count; i++) allyAreaArrows[i].gameObject.SetActive(false);
        }
        public void HideAllyAreaPreview()
        {
            foreach (var arrow in allyAreaArrows) if (arrow != null) arrow.gameObject.SetActive(false);
        }
        public bool CanPlayOnTarget(SkillCard card, BattleDropTarget target)
        {
            if (session == null || card == null || target == null || target.view != this) return false;
            return target.ally != null ? session.CanUseAllySkill(card, target.ally) : session.CanPlay(card, target.enemy, target.action);
        }
        public void PlayOnTarget(SkillCard card, BattleDropTarget target)
        {
            if (card == null || target == null || target.view != this) return;
            if (target.ally != null)
            {
                int index = session.allies.IndexOf(card.owner);
                bool enchantment = card.IsEnchantment;
                if (session.UseAllySkill(card, target.ally) && index >= 0)
                {
                    float duration = enchantment ? allyActors[index].PlayEnchantment() : .38f;
                    if (!enchantment) allyActors[index].PlayAttack();
                    StartCoroutine(ReturnAllyPreviewAfterDelay(allyPreviewVersion, duration));
                }
                else ClearEnemyActionAllyPreview();
                return;
            }
            Play(card, target.enemy, target.action);
        }
        public void Play(SkillCard card, EnemyState enemy, EnemyAction action)
        {
            var skill = card != null ? card.ForEnemyTarget().ResolvedSkill() : null;
            if (session == null || card == null) return;
            int actorIndex = session.allies.IndexOf(card.owner);
            var actor = actorIndex >= 0 && actorIndex < allyActors.Count ? allyActors[actorIndex] : null;
            if (actor != null) actor.SetSkillPresentation(true);
            if (!session.BeginPlayerPlay(card, enemy, action)) { if (actor != null) actor.SetSkillPresentation(false); ClearEnemyActionAllyPreview(); return; }
            StartCoroutine(AnimatePlayerPlay(card.owner, skill, allyPreviewVersion));
        }
        public bool CanDrag(SkillCard card) => session != null && session.Phase == BattlePhase.Player && card != null && session.hand.Contains(card);
        IEnumerator AnimatePlayerPlay(AllyState owner, SkillDefinition skill, int previewVersion)
        {
            int hitNumber = 0;
            while (session != null && session.PreparePlayerHit())
            {
                int index = session.allies.IndexOf(owner);
                int targetIndex = session.enemies.IndexOf(session.PreparedPlayerEnemy);
                var target = targetIndex >= 0 && targetIndex < enemyActors.Count ? enemyActors[targetIndex] : null;
                float delay = .16f;
                if (index >= 0 && index < allyActors.Count)
                    delay = allyActors[index].PlaySkillAttack(skill.tag, hitNumber, target);
                hitNumber++;
                yield return new WaitForSecondsRealtime(delay);
                if (session == null) yield break;
                var positions = CaptureActionPositions();
                var impact = session.ResolvePreparedPlayerHit();
                ShowImpact(impact, positions);
                yield return new WaitForSecondsRealtime(.30f);
                if (session == null) yield break;
                session.PublishChanges();
                yield return new WaitForSecondsRealtime(.10f);
            }
            if (session != null)
            {
                int index = session.allies.IndexOf(owner);
                if (previewVersion == allyPreviewVersion) ClearEnemyActionAllyPreview();
                if (index >= 0 && index < allyActors.Count) allyActors[index].SetSkillPresentation(false);
                session.CompletePlayerPlay();
            }
        }
        void BeginAnimatedEnemyTurn()
        {
            if (session != null && session.BeginEnemyTurn()) StartCoroutine(AnimateEnemyTurn());
        }
        IEnumerator AnimateEnemyTurn()
        {
            var statusImpact = session.ResolveEnemyStatuses();
            ShowImpact(statusImpact, null);
            if (statusImpact.HasDamage) yield return new WaitForSecondsRealtime(.30f);
            if (session == null) yield break;
            session.PublishChanges();
            while (session.PrepareEnemyAction(out var enemy, out var action))
            {
                int index = session.enemies.IndexOf(enemy);
                if (index >= 0 && index < enemyActors.Count) enemyActors[index].PlayAttack(-1f);
                if (actionViews.TryGetValue(action, out var actionView) && actionView != null) actionView.localScale = Vector3.one * 1.15f;
                yield return new WaitForSecondsRealtime(.20f);
                if (session == null) yield break;
                var impact = session.ResolvePreparedEnemyAction(); ShowImpact(impact, null);
                yield return new WaitForSecondsRealtime(.30f);
                if (session == null) yield break;
                session.PublishChanges();
                yield return new WaitForSecondsRealtime(.10f);
            }
            var allyStatusImpact = session.ResolveAllyStatuses(); ShowImpact(allyStatusImpact, null);
            if (allyStatusImpact.HasDamage) yield return new WaitForSecondsRealtime(.30f);
            if (session != null) session.CompleteEnemyTurn();
        }
        Dictionary<EnemyAction, Vector2> CaptureActionPositions()
        {
            var positions = new Dictionary<EnemyAction, Vector2>();
            foreach (var pair in actionViews)
            {
                if (pair.Value == null) continue;
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, pair.Value.position);
                var viewport = pair.Value.parent.parent.parent as RectTransform;
                if (viewport != null && RectTransformUtility.RectangleContainsScreenPoint(viewport, screen, canvas.worldCamera)) positions[pair.Key] = screen;
            }
            return positions;
        }
        void ShowImpact(BattleImpact impact, Dictionary<EnemyAction, Vector2> positions)
        {
            foreach (var enemy in impact.enemies) { int i = session.enemies.IndexOf(enemy); if (i >= 0 && i < enemyActors.Count) enemyActors[i].PlayHit(1f); }
            foreach (var ally in impact.allies) { int i = session.allies.IndexOf(ally); if (i >= 0 && i < allyActors.Count) allyActors[i].PlayHit(-1f); }
            if (positions == null) return;
            foreach (var hit in impact.actions)
                if (positions.TryGetValue(hit.action, out var screen)) StartCoroutine(AnimateActionImpact(screen, hit));
        }
        IEnumerator AnimateActionImpact(Vector2 screen, ActionImpact hit)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(impactLayer, screen, canvas.worldCamera, out var point)) yield break;
            var rect = Panel(impactLayer, "Action impact", new Vector2(.5f, .5f), new Vector2(.5f, .5f));
            rect.sizeDelta = new Vector2(74, 74); rect.anchoredPosition = point;
            var graphic = rect.gameObject.AddComponent<CircleGraphic>(); graphic.raycastTarget = false;
            var label = Label(rect, "Impact text", hit.broken ? "파괴" : "-" + hit.damage, 22, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            float elapsed = 0f, duration = hit.broken ? .42f : .30f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime; float t = Mathf.Clamp01(elapsed / duration);
                rect.localScale = Vector3.one * Mathf.Lerp(.7f, hit.broken ? 1.5f : 1.05f, t);
                graphic.color = new Color(1f, hit.broken ? .40f : .72f, .22f, (1f - t) * .8f);
                label.color = new Color(1f, 1f, 1f, 1f - t); yield return null;
            }
            Destroy(rect.gameObject);
        }
        public RectTransform DragLayer => overlay;
        public Canvas Canvas => canvas;
        static void Clear(RectTransform parent) { for (int i = parent.childCount - 1; i >= 0; i--) { var child = parent.GetChild(i); child.SetParent(null); Destroy(child.gameObject); } }
        static RectTransform Slot(RectTransform parent, int index, int count, float gap)
        {
            float width = 1f / Mathf.Max(1, count); return Panel(parent, "Slot", new Vector2(index * width + gap, 0), new Vector2((index + 1) * width - gap, 1));
        }
        static RectTransform Panel(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rect = (RectTransform)go.transform; rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }
        static Image ImagePanel(Transform parent, string name, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax, Sprite sprite, Color color)
        {
            var rect = Panel(parent, name, min, max); rect.offsetMin = offsetMin; rect.offsetMax = offsetMax; var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple; image.color = sprite != null ? Color.white : color; return image;
        }
        Text Label(Transform parent, string name, string value, int size, TextAnchor alignment, Vector2 min, Vector2 max)
        {
            var rect = Panel(parent, name, min, max); var text = rect.gameObject.AddComponent<Text>(); text.font = font; text.text = value; text.fontSize = size; text.color = ink;
            for (var node = parent; node != null && node != root; node = node.parent)
                if (node.name == "Card" || node.name == "Enemy Skill Info" || node.name == "Ally Skill Info" || node.name == "Character Info" || node.name == "Status Tooltip" || node.name == "Card Hover Popup" || node.name == "Result Panel" || node.name == "Selection Panel" || node.name == "End Turn" || node.GetComponent<Button>() != null) { text.color = StorybookTheme.Ink; break; }
            text.alignment = alignment; text.resizeTextForBestFit = true; text.resizeTextMinSize = 12; text.resizeTextMaxSize = size; text.raycastTarget = false; return text;
        }
        static void Portrait(Transform parent, Sprite sprite, Vector2 min, Vector2 max)
        {
            if (sprite == null) return; var image = ImagePanel(parent, "Art", min, max, Vector2.zero, Vector2.zero, sprite, Color.white); image.type = Image.Type.Simple; image.preserveAspect = true; image.raycastTarget = false;
        }
    }
}









