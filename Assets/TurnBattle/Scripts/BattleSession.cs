using System;
using System.Collections.Generic;
using System.Linq;

namespace TurnBattle
{
    public enum BattlePhase { Player, Enemy, Won, Lost, PassiveChoice, Resolving }
    public sealed class ActionImpact
    {
        public EnemyAction action;
        public int damage;
        public bool broken;
    }
    public sealed class BattleImpact
    {
        public readonly List<EnemyState> enemies = new List<EnemyState>();
        public readonly List<AllyState> allies = new List<AllyState>();
        public readonly List<ActionImpact> actions = new List<ActionImpact>();
        public bool BrokeAction => actions.Any(a => a.broken);
        public bool HasDamage => enemies.Count > 0 || allies.Count > 0 || actions.Count > 0;
    }
    public sealed class AllyState
    {
        public readonly AllyDefinition definition;
        readonly List<SkillDefinition> ownedSkills;
        public IReadOnlyList<SkillDefinition> OwnedSkills => ownedSkills;
        public int Health { get; private set; }
        public int Level { get; private set; }
        public int Experience { get; private set; }
        readonly HashSet<PassiveId> passives = new HashSet<PassiveId>();
        public IEnumerable<PassiveDefinition> Passives => passives.Select(PassiveCatalog.Find);
        public EquipmentDefinition Weapon { get; private set; }
        public EquipmentDefinition Armor { get; private set; }
        public int MaxHealth => (int)Math.Min(int.MaxValue, (long)Math.Max(1, definition.maxHealth) + (long)(Level - 1) * 3 + (HasPassive(PassiveId.Toughness) ? 5 : 0) + (HasPassive(PassiveId.Captain) ? 10 : 0) + (Armor?.healthBonus ?? 0));
        internal EquipmentDefinition SetEquipment(EquipmentSlot slot, EquipmentDefinition item)
        {
            int oldMax = MaxHealth; bool alive = Alive;
            var previous = slot == EquipmentSlot.Weapon ? Weapon : Armor;
            if (slot == EquipmentSlot.Weapon) Weapon = item; else Armor = item;
            if (alive) Health = (int)Math.Max(1, Math.Min((long)MaxHealth, (long)Health + Math.Max(0, MaxHealth - oldMax)));
            return previous;
        }
        public bool HasPassive(PassiveId id) => passives.Contains(id);
        internal bool UsedSkillThisTurn { get; set; }
        internal bool EvadedEnemyAttackThisTurn { get; set; }
        public bool CanEvadeEnemyAttack => Alive && HasPassive(PassiveId.IseinEye) && !EvadedEnemyAttackThisTurn;
        internal bool TryEvadeEnemyAttack() { if (!CanEvadeEnemyAttack) return false; EvadedEnemyAttackThisTurn = true; return true; }
        public StatusCollection Statuses { get; } = new StatusCollection();
        readonly List<AllyEnchantment> enchantmentOrder = new List<AllyEnchantment>();
        static StatusKind EnchantmentStatus(AllyEnchantment value)
        {
            switch (value) { case AllyEnchantment.Fire: return StatusKind.EnchantFire; case AllyEnchantment.Water: return StatusKind.EnchantWater; case AllyEnchantment.Lightning: return StatusKind.EnchantLightning; default: throw new ArgumentOutOfRangeException(nameof(value)); }
        }
        public AllyEnchantment Enchantment => (Statuses.Get(StatusKind.EnchantFire) > 0 ? AllyEnchantment.Fire : AllyEnchantment.None) | (Statuses.Get(StatusKind.EnchantWater) > 0 ? AllyEnchantment.Water : AllyEnchantment.None) | (Statuses.Get(StatusKind.EnchantLightning) > 0 ? AllyEnchantment.Lightning : AllyEnchantment.None);
        public void SetEnchantment(AllyEnchantment value)
        {
            if (!Alive) return;
            bool hadFire = HasEnchantment(AllyEnchantment.Fire);
            var status = EnchantmentStatus(value);
            enchantmentOrder.RemoveAll(existing => Statuses.Get(EnchantmentStatus(existing)) == 0);
            enchantmentOrder.Remove(value);
            int limit = HasPassive(PassiveId.Harmony) ? 2 : 1;
            while (enchantmentOrder.Count >= limit) { var old = enchantmentOrder[0]; enchantmentOrder.RemoveAt(0); Statuses.Remove(EnchantmentStatus(old)); }
            if (Statuses.Get(status) == 0) Statuses.Add(status, 1);
            enchantmentOrder.Add(value);
            bool hasFire = HasEnchantment(AllyEnchantment.Fire);
            if (!hadFire && hasFire) Statuses.Add(StatusKind.Strength, 2);
            else if (hadFire && !hasFire) Statuses.TrySpend(StatusKind.Strength, 2);
        }
        public bool HasEnchantment(AllyEnchantment value) => (Enchantment & value) != 0;
        public bool RetainsEnchantmentAfterApplying(AllyEnchantment existing, AllyEnchantment added)
        {
            if (existing == added) return true;
            if (!HasEnchantment(existing) || !HasPassive(PassiveId.Harmony)) return false;
            var order = enchantmentOrder.Where(item => item != added && HasEnchantment(item)).ToList();
            while (order.Count >= 2) order.RemoveAt(0);
            return order.Contains(existing);
        }
        public bool Alive => Health > 0;
        public AllyState(AllyDefinition data, bool useConfiguredPassives = true)
        {
            definition = data; ownedSkills = new List<SkillDefinition>(data.skills); Level = Math.Max(1, data.level); Experience = Math.Max(0, data.experience);
            if (useConfiguredPassives && data.passives != null) foreach (var name in data.passives) { var passive = PassiveCatalog.FindByName(name); if (passive != null && PassiveCatalog.AppliesTo(passive, data.role)) passives.Add(passive.id); }
            Health = MaxHealth;
        }
        internal int GainExperience(int amount)
        {
            Experience += Math.Max(0, amount); int gained = Experience / 5; Experience %= 5; Level += gained;
            if (gained > 0) Heal((int)Math.Min(int.MaxValue, (long)gained * 3));
            return gained;
        }
        internal void Learn(PassiveId id) { if (passives.Add(id)) { if (id == PassiveId.Toughness) Heal(5); else if (id == PassiveId.Captain) Heal(10); } }
        internal bool AddSkill(SkillDefinition skill) { if (skill == null) return false; ownedSkills.Add(skill); return true; }
        internal bool ReplaceSkill(int index, SkillDefinition skill) { if (skill == null || index < 0 || index >= ownedSkills.Count) return false; ownedSkills[index] = skill; return true; }
#if UNITY_EDITOR
        internal void RemoveEditorPassive(PassiveId id) { if (passives.Remove(id)) Health = Math.Min(Health, MaxHealth); }
#endif
        internal void Heal(int amount) { if (Alive) Health = (int)Math.Min(MaxHealth, (long)Health + Math.Max(0, amount)); }
        internal void Revive(int amount) { if (!Alive) Health = Math.Min(MaxHealth, Math.Max(1, amount)); }
        internal void SetRecruitLevel(int level) { Level = Math.Max(1, level); Experience = 0; Health = MaxHealth; }
        internal void ClearBattleEffects() { Statuses.Clear(); enchantmentOrder.Clear(); }
        internal void ResetBattle() { ClearBattleEffects(); UsedSkillThisTurn = false; if (HasPassive(PassiveId.ManaHeart)) ApplyStatus(StatusKind.Mana, 2); }
        public void TakeDamage(int amount) { Health = Math.Max(0, Health - Math.Max(0, amount)); if (!Alive) { Statuses.Clear(); enchantmentOrder.Clear(); } }
        public void ApplyStatus(StatusKind kind, int amount)
        {
            if (!Alive || amount <= 0) return;
            if (kind == StatusKind.EnchantFire) SetEnchantment(AllyEnchantment.Fire);
            else if (kind == StatusKind.EnchantWater) SetEnchantment(AllyEnchantment.Water);
            else if (kind == StatusKind.EnchantLightning) SetEnchantment(AllyEnchantment.Lightning);
            else Statuses.Add(kind, amount);
        }
    }
    public sealed class EnemyState
    {
        public readonly EnemyDefinition definition;
        public readonly List<EnemyAction> actions = new List<EnemyAction>();
        public StatusCollection Statuses { get; } = new StatusCollection();
        public int Health { get; private set; }
        public bool Alive => Health > 0;
        public EnemyState(EnemyDefinition data) { definition = data; Health = Math.Max(1, data.maxHealth); }
        public void TakeDamage(int amount) { Health = Math.Max(0, Health - Math.Max(0, amount)); if (!Alive) { actions.Clear(); Statuses.Clear(); } }
        public void ApplyStatus(StatusKind kind, int amount) { if (Alive) Statuses.Add(kind, amount); }
    }
    public sealed class EnemyAction
    {
        public readonly EnemySkillDefinition definition;
        public int Health { get; private set; }
        public AllyState Target { get; private set; }
        public EnemyAction(EnemySkillDefinition data, AllyState target) { definition = data; Target = target; Health = Math.Max(1, data.health); }
        public void Retarget(AllyState target) { Target = target; }
        public bool Targets(AllyState ally) => ally != null && ally.Alive && (definition.targetMode == EnemyTargetMode.AllAllies || Target == ally);
        public void TakeDamage(int amount) { Health = Math.Max(0, Health - Math.Max(0, amount)); }
    }
    public sealed class SkillCard
    {
        public readonly AllyState owner;
        public readonly SkillDefinition skill;
        public SkillCard(AllyState owner, SkillDefinition skill) { this.owner = owner; this.skill = skill; }
        public bool IsManaFallback => skill != null && owner != null && skill.manaCost > 0 && owner.Statuses.Get(StatusKind.Mana) < skill.manaCost;
        SkillDefinition FallbackSkill => owner?.OwnedSkills?.FirstOrDefault(s => s != null && skill != null && skill.fallbackSkillTag != SkillTag.None && s.tag == skill.fallbackSkillTag);
        public bool CanResolve => !IsManaFallback || FallbackSkill != null;
        public SkillCard ForEnemyTarget()
        {
            if (skill != null && skill.name == "회복마법" && skill.kind == AllySkillKind.AllyHeal && FallbackSkill != null) return new SkillCard(owner, FallbackSkill);
            if (IsEnchantment && owner != null)
            {
                var slash = owner.OwnedSkills.FirstOrDefault(item => item != null && item.kind == AllySkillKind.SwordSlash && item.name == "배기")
                    ?? owner.OwnedSkills.FirstOrDefault(item => item != null && item.kind == AllySkillKind.SwordSlash);
                if (slash != null) return new SkillCard(owner, slash);
            }
            return this;
        }
        public SkillDefinition ActingSkill => IsManaFallback ? FallbackSkill ?? skill : skill;
        public bool IsEnchantment => ActingSkill.kind == AllySkillKind.EnchantFire || ActingSkill.kind == AllySkillKind.EnchantWater || ActingSkill.kind == AllySkillKind.EnchantLightning;
        public bool TargetsAlly => IsEnchantment || ActingSkill.kind == AllySkillKind.AllyDraw || ActingSkill.kind == AllySkillKind.AllyHeal || ActingSkill.kind == AllySkillKind.TimeAcceleration;
        int DamageMultiplier => owner.HasPassive(PassiveId.Stealth) && !owner.UsedSkillThisTurn ? 2 : 1;
        public int EffectiveDamage
        {
            get
            {
                var skill = ActingSkill;
                int damage = Math.Max(0, skill.damage);
                if (!TargetsAlly && damage > 0) damage += (owner.Weapon?.attackBonus ?? 0) + owner.Statuses.Get(StatusKind.Strength);
                if (!TargetsAlly && (damage > 0 || skill.additionalAreaDamage > 0 || skill.damageToAllTargetActions > 0) && owner.HasPassive(PassiveId.AttackTraining)) damage++;
                if (skill.tag == SkillTag.Staff && owner.HasPassive(PassiveId.SolidStaff)) damage++;
                if (skill.tag == SkillTag.KnightStrike && owner.HasPassive(PassiveId.StrongStrike)) damage += 3;
                if (skill.tag == SkillTag.Crush && owner.HasPassive(PassiveId.CrushMastery)) damage += 2;
                if (skill.tag == SkillTag.TacticShot && owner.HasPassive(PassiveId.TacticMastery)) damage++;
                if (skill.kind == AllySkillKind.SwordSlash && owner.HasPassive(PassiveId.SwordMastery)) damage++;
                if (skill.kind == AllySkillKind.SwordSlash && owner.HasEnchantment(AllyEnchantment.Fire) && owner.HasPassive(PassiveId.FireMastery)) damage += 2;
                return damage * DamageMultiplier;
            }
        }
        public AllyTargetMode EffectiveTargetMode => ActingSkill.kind == AllySkillKind.SwordSlash && owner.HasEnchantment(AllyEnchantment.Water) ? AllyTargetMode.AllEnemies : ActingSkill.targetMode;
        int PassiveActionBonus => (ActingSkill.tag == SkillTag.Fracture && owner.HasPassive(PassiveId.FractureMastery) ? 2 : 0);
        public int EffectiveActionDamage => EffectiveDamage + (Math.Max(0, ActingSkill.bonusActionDamage) + PassiveActionBonus) * DamageMultiplier;
        public int ActionDamageAgainst(EnemyAction action) => EffectiveActionDamage + (action != null && (action.Targets(owner) || (ActingSkill.tag == SkillTag.Clash && owner.HasPassive(PassiveId.Guardian) && action.Health > 0)) ? Math.Max(0, ActingSkill.bonusAgainstOwnTargetingActions) * DamageMultiplier : 0);
        public SkillDefinition ResolvedSkill()
        {
            var skill = ActingSkill;
            var applications = skill.statusApplications == null ? new List<StatusApplication>() : skill.statusApplications.Select(a => a == null ? null : new StatusApplication { kind = a.kind, target = a.target, amount = a.amount }).ToList();
            if (skill.kind == AllySkillKind.SwordSlash && owner.HasEnchantment(AllyEnchantment.Fire))
                applications.Add(new StatusApplication { kind = StatusKind.Burn, target = StatusApplicationTarget.SelectedAndDamagedEnemies, amount = 3 });
            return new SkillDefinition { name = skill.name, description = skill.description, damage = EffectiveDamage, kind = skill.kind,
                tag = skill.tag, supportValue = skill.supportValue, manaCost = skill.manaCost, manaGain = skill.manaGain, fallbackSkillTag = skill.fallbackSkillTag, targetMode = EffectiveTargetMode, bonusActionDamage = (Math.Max(0, skill.bonusActionDamage) + PassiveActionBonus) * DamageMultiplier, bonusAgainstOwnTargetingActions = skill.bonusAgainstOwnTargetingActions * DamageMultiplier, bonusDamageAgainstFullHealth = skill.bonusDamageAgainstFullHealth * DamageMultiplier, bonusDamageAgainstHalfHealth = (skill.bonusDamageAgainstHalfHealth + (skill.tag == SkillTag.Snipe && owner.HasPassive(PassiveId.Precision) ? 5 : 0)) * DamageMultiplier, bonusDamageAgainstBleeding = (skill.bonusDamageAgainstBleeding + (skill.tag == SkillTag.DaggerThrow && owner.HasPassive(PassiveId.DeepWound) ? 3 : 0)) * DamageMultiplier, gainCopyOnActionBreak = skill.gainCopyOnActionBreak, bodyDamageOnActionBreak = skill.bodyDamageOnActionBreak, gainCopyOnActionBreakOrKill = skill.gainCopyOnActionBreakOrKill, additionalRandomHits = skill.additionalRandomHits + (skill.tag == SkillTag.Burst && owner.HasPassive(PassiveId.RapidFire) ? 1 : 0), additionalSameTargetHits = skill.additionalSameTargetHits + (skill.tag == SkillTag.DaggerThrow && owner.HasPassive(PassiveId.TwinDaggers) ? 1 : 0), repeatRandomWhileMana = skill.repeatRandomWhileMana,
                damageToAllTargetActions = (skill.damageToAllTargetActions + (skill.damageToAllTargetActions > 0 ? owner.Statuses.Get(StatusKind.Strength) : 0)) * DamageMultiplier + (skill.kind == AllySkillKind.SwordSlash && owner.HasEnchantment(AllyEnchantment.Lightning) ? EffectiveDamage : 0), damageBodyOnActionHit = skill.damageBodyOnActionHit, damageToActionsOfDamagedEnemies = skill.kind == AllySkillKind.SwordSlash && owner.HasEnchantment(AllyEnchantment.Lightning) && EffectiveTargetMode == AllyTargetMode.AllEnemies, additionalAreaDamage = (skill.additionalAreaDamage + (skill.additionalAreaDamage > 0 ? owner.Statuses.Get(StatusKind.Strength) : 0)) * DamageMultiplier, statusApplications = applications, relatedSkills = skill.relatedSkills, relatedStatuses = skill.relatedStatuses, icon = skill.icon };
        }
    }
    public interface IRandomSource { int Range(int exclusiveMax); }
    public sealed class UnityRandomSource : IRandomSource { public int Range(int exclusiveMax) => UnityEngine.Random.Range(0, exclusiveMax); }
    public sealed class BattleSession
    {
        readonly IRandomSource random;
        readonly BattleConfig config;
        readonly PassiveDraft draft;
        readonly Dictionary<AllyState, List<SkillDefinition>> drawCandidates = new Dictionary<AllyState, List<SkillDefinition>>();
        readonly HashSet<AllyState> timeAccelerationUsed = new HashSet<AllyState>();
        readonly HashSet<AllyState> knightStrikeRefundedThisTurn = new HashSet<AllyState>();
        SkillCard resolvingCard;
        SkillDefinition resolvingSkill;
        EnemyState preparedPlayerEnemy;
        public EnemyState PreparedPlayerEnemy => preparedPlayerEnemy;
        EnemyAction preparedPlayerAction;
        EnemyState repeatPlayerEnemy;
        EnemyAction repeatPlayerAction;
        EnemyState preparedEnemy;
        EnemyAction preparedEnemyAction;
        int remainingPlayerHits;
        bool initialPlayerHit, playerBrokeAction, playerKilledEnemy, enemyStatusesResolved, allyStatusesResolved;
        BattlePhase afterPassiveChoice;
        public AllyState ChoosingAlly => draft.ChoosingAlly;
        public IReadOnlyList<PassiveDefinition> PassiveOptions => draft.Options;
        public IReadOnlyList<ActiveUpgradeOption> ActiveOptions => draft.ActiveOptions;
        public IReadOnlyList<DraftChoice> UpgradeChoices => draft.Choices;
        public int BattleNumber { get; private set; } = 1;
        public readonly List<AllyState> allies;
        public readonly List<EnemyState> enemies;
        public readonly List<SkillCard> hand = new List<SkillCard>();
        public BattlePhase Phase { get; private set; }
        public int Turn { get; private set; }
        public event Action Changed;
        public BattleSession(BattleConfig config, IRandomSource random) : this(config, random, null, false) { }
        public BattleSession(BattleConfig config, IRandomSource random, IEnumerable<AllyState> party, bool boss, int chapter = 0, bool elite = false)
        {
            if (config == null || config.allies == null || config.enemies == null || config.allies.Count == 0 || config.enemies.Count == 0 || config.allies.Any(a => a == null || a.skills == null || a.skills.Count == 0 || a.skills.Any(s => s == null)) || config.enemies.Any(e => e == null || e.rules == null || e.rules.Any(r => r == null || r.skill == null)))
                throw new ArgumentException("Encounter requires allies with skills and enemies with valid action rules.");
            this.random = random ?? throw new ArgumentNullException(nameof(random)); this.config = config; draft = new PassiveDraft(this.random);
            allies = party == null ? config.allies.Select(a => new AllyState(a)).ToList() : new List<AllyState>(party);
            if (allies.Count == 0 || allies.All(a => !a.Alive)) throw new ArgumentException("Battle requires at least one living ally.");
            int enemyCount = party == null ? config.enemies.Count : Math.Min(config.enemies.Count, Math.Max(1, allies.Count(a => a.Alive)));
            enemies = chapter > 0 ? CreateChapterEnemies(config, Math.Max(1, Math.Min(3, chapter)), boss, enemyCount, this.random, elite) : boss ? new List<EnemyState> { new EnemyState(CreateBoss(config.enemies[0])) } : config.enemies.Take(enemyCount).Select(e => new EnemyState(e)).ToList();
            if (party == null) foreach (var ally in allies) ally.ResetBattle();
            StartTurn();
        }
        static List<EnemyState> CreateChapterEnemies(BattleConfig config, int chapter, bool boss, int count, IRandomSource random, bool elite)
        {
            var result = new List<EnemyState>();
            if (boss)
            {
                var template = config.enemies[(chapter - 1) % config.enemies.Count];
                if (chapter == 1)
                {
                    int bossChoice = random.Range(2);
                    if (bossChoice == 0)
                    {
                        var snakeBoss = new EnemyDefinition { name = "짱큰뱀", description = "거대한 몸을 말아 방어하며 공격합니다.", maxHealth = 70, portrait = template.portrait, battlePrefab = template.battlePrefab };
                        SetEnemyPortrait(snakeBoss, "Enemies/SnakeKing");
                        snakeBoss.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "꽈리틀기", description = "방어: 기술 피해를 본체 대신 받습니다. 남은 위력만큼 공격합니다.", health = 15, isDefense = true } });
                        snakeBoss.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "휩쓸기", description = "모든 아군에게 피해를 줍니다.", health = 15, targetMode = EnemyTargetMode.AllAllies } });
                        result.Add(new EnemyState(snakeBoss)); return result;
                    }
                    {
                        var forestDemon = new EnemyDefinition { name = "숲마족", description = "연속 공격으로 깊은 상처를 입힙니다.", maxHealth = 100, portrait = template.portrait, battlePrefab = template.battlePrefab };
                        SetEnemyPortrait(forestDemon, "Enemies/ForestDemon");
                        forestDemon.rules.Add(new EnemyActionRule { count = 3, skill = new EnemySkillDefinition { name = "상처입히기", description = "한 명에게 피해를 주고 출혈 5를 부여합니다.", health = 15, bleedAmount = 5 } });
                        result.Add(new EnemyState(forestDemon)); return result;
                    }
                }
                var foe = new EnemyDefinition { name = chapter == 2 ? "잿빛 주술사" : "심연의 수호자", description = "제 " + chapter + "장의 강력한 보스입니다.", maxHealth = chapter == 2 ? 62 : 88, portrait = template.portrait, battlePrefab = template.battlePrefab };
                foe.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "강타", description = "한 명에게 피해를 줍니다.", health = 6 + chapter } });
                if (chapter >= 2) foe.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "휩쓸기", description = "모든 아군에게 피해를 줍니다.", health = 3 + chapter, targetMode = EnemyTargetMode.AllAllies } });
                if (chapter == 3) foe.rules.Add(new EnemyActionRule { firstTurn = 2, everyTurns = 2, skill = new EnemySkillDefinition { name = "연속 공격", description = "한 명에게 피해를 줍니다.", health = 7 } });
                result.Add(new EnemyState(foe)); return result;
            }
            if (chapter == 1 && elite)
            {
                int[][] formations = { new[] { 3, 3, 3 }, new[] { 1, 4, 1 } };
                foreach (int animal in formations[random.Range(formations.Length)])
                    result.Add(new EnemyState(CreateAnimalEnemy(animal, config.enemies[animal % config.enemies.Count])));
                return result;
            }
            if (chapter == 1 && !elite)
            {
                int[][] formations = {
                    new[] { 1, 1 }, new[] { 2, 2, 2 }, new[] { 2, 1 },
                    new[] { 0, 1 }, new[] { 0, 0 }
                };
                foreach (int animal in formations[random.Range(formations.Length)])
                    result.Add(new EnemyState(CreateAnimalEnemy(animal, config.enemies[animal % config.enemies.Count])));
                return result;
            }
            int variantCount = config.enemies.Count + (elite ? 0 : 3);
            int start = random.Range(variantCount);
            for (int i = 0; i < count; i++)
            {
                int variant = (start + i) % variantCount; var template = config.enemies[variant % config.enemies.Count];
                if (!elite && variant >= config.enemies.Count)
                {
                    result.Add(new EnemyState(CreateAnimalEnemy(variant - config.enemies.Count, template)));
                    continue;
                }
                var foe = new EnemyDefinition { name = (chapter == 1 ? "숲의 " : chapter == 2 ? "잿빛 " : "심연의 ") + (variant % 3 == 0 ? "습격자" : variant % 3 == 1 ? "사냥꾼" : "파수병"), description = "제 " + chapter + "장에서 만나는 적입니다.", maxHealth = 16 + chapter * 5 + (variant % 3) * 3 + (elite ? 8 + chapter * 3 : 0), portrait = template.portrait, battlePrefab = template.battlePrefab };
                foe.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = variant % 3 == 1 ? "찌르기" : "공격", description = "한 명에게 피해를 줍니다.", health = 3 + chapter + variant % 2 + (elite ? 2 : 0) } });
                if (variant % 3 == 2 && chapter >= 2) foe.rules.Add(new EnemyActionRule { firstTurn = 2, everyTurns = 2, skill = new EnemySkillDefinition { name = "파동", description = "모든 아군에게 피해를 줍니다.", health = 2 + chapter, targetMode = EnemyTargetMode.AllAllies } });
                if (elite) { foe.name = "정예 " + foe.name; foe.description = "일반 적보다 강한 정예 적입니다."; }
                result.Add(new EnemyState(foe));
            }
            return result;
        }
        static EnemyDefinition CreateAnimalEnemy(int animal, EnemyDefinition template)
        {
            if (animal == 0)
            {
                var snake = new EnemyDefinition { name = "구렁이", description = "몸을 둥글게 말아 자신을 보호합니다.", maxHealth = 25, portrait = template.portrait, battlePrefab = template.battlePrefab };
                snake.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "꽈리틀기", description = "방어: 기술 피해를 본체 대신 받습니다. 남은 위력만큼 공격합니다.", health = 10, isDefense = true } });
                return snake;
            }
            if (animal == 1)
            {
                var wolf = new EnemyDefinition { name = "이리", description = "날카로운 이빨로 사냥감을 물어뜯습니다.", maxHealth = 40, portrait = template.portrait, battlePrefab = template.battlePrefab };
                SetEnemyPortrait(wolf, "Enemies/Wolf");
                wolf.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "물기", description = "한 명에게 피해를 주고 출혈 1을 부여합니다.", health = 10, bleedAmount = 1 } });
                return wolf;
            }
            if (animal == 3)
            {
                var jackal = new EnemyDefinition { name = "승냥이", description = "물기와 갉기로 공격합니다.", maxHealth = 30, portrait = template.portrait, battlePrefab = template.battlePrefab };
                SetEnemyPortrait(jackal, "Enemies/Dhole");
                jackal.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "물기", description = "한 명에게 피해를 주고 출혈 1을 부여합니다.", health = 10, bleedAmount = 1 } });
                jackal.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "갉기", description = "한 명에게 피해를 줍니다.", health = 8 } });
                return jackal;
            }
            if (animal == 4)
            {
                var fireWolf = new EnemyDefinition { name = "화이리", description = "불꽃을 두른 이빨로 공격합니다.", maxHealth = 60, portrait = template.portrait, battlePrefab = template.battlePrefab };
                SetEnemyPortrait(fireWolf, "Enemies/FireWolf");
                fireWolf.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "불꽃 물기", description = "한 명에게 피해를 주고 피해량만큼 화상을 부여합니다.", health = 16, burnEqualToDamage = true } });
                return fireWolf;
            }
            var rat = new EnemyDefinition { name = "쥐", description = "날카로운 이빨로 연달아 갉아먹습니다.", maxHealth = 12, portrait = template.portrait, battlePrefab = template.battlePrefab };
            SetEnemyPortrait(rat, "Enemies/Rat");
            rat.rules.Add(new EnemyActionRule { count = 2, skill = new EnemySkillDefinition { name = "갉기", description = "한 명에게 피해를 줍니다.", health = 7 } });
            return rat;
        }
        static void SetEnemyPortrait(EnemyDefinition enemy, string resourcePath)
        {
            var sprite = UnityEngine.Resources.Load<UnityEngine.Sprite>(resourcePath);
            if (sprite == null) { UnityEngine.Debug.LogWarning("Missing enemy sprite: " + resourcePath); return; }
            enemy.portrait = sprite;
            enemy.battlePrefab = null;
        }
        static EnemyDefinition CreateBoss(EnemyDefinition template)
        {
            var boss = new EnemyDefinition { name = "수호자", description = "일행을 막아서는 강력한 수호자입니다.", maxHealth = 70, portrait = template.portrait, battlePrefab = template.battlePrefab };
            boss.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "강타", description = "한 명에게 피해를 줍니다.", health = 8 } });
            boss.rules.Add(new EnemyActionRule { skill = new EnemySkillDefinition { name = "휩쓸기", description = "모든 아군에게 피해를 줍니다.", health = 6, targetMode = EnemyTargetMode.AllAllies } });
            return boss;
        }
        void GrantExperience(AllyState ally, int amount)
        {
            draft.GrantExperience(ally, amount);
        }
        void FinishAction(BattlePhase next)
        {
            afterPassiveChoice = next;
            ShowNextPassiveChoice();
        }
        void ShowNextPassiveChoice()
        {
            draft.BeginNext(); Phase = draft.IsChoosing ? BattlePhase.PassiveChoice : afterPassiveChoice;
        }
        public bool ChoosePassive(PassiveId id)
        {
            if (Phase != BattlePhase.PassiveChoice || !draft.Choose(id)) return false;
            Phase = draft.IsChoosing ? BattlePhase.PassiveChoice : afterPassiveChoice; Changed?.Invoke(); return true;
        }
        public bool ChooseActiveUpgrade(int index)
        {
            if (Phase != BattlePhase.PassiveChoice || !draft.ChooseActive(index, out var ally, out var option, out var replacement)) return false;
            if (drawCandidates.TryGetValue(ally, out var remaining))
            {
                if (option.kind == ActiveUpgradeKind.Add) remaining.Add(replacement);
                else { int i = remaining.IndexOf(option.original); if (i >= 0) remaining[i] = replacement; }
            }
            if (option.kind != ActiveUpgradeKind.Add)
            {
                int i = hand.FindIndex(card => card.owner == ally && card.skill == option.original);
                if (i >= 0) hand[i] = new SkillCard(ally, replacement);
            }
            Phase = draft.IsChoosing ? BattlePhase.PassiveChoice : afterPassiveChoice; Changed?.Invoke(); return true;
        }
        void WinBattle()
        {
            hand.Clear();
            foreach (var ally in allies.Where(a => a.Alive))
            {
                if (ally.HasPassive(PassiveId.VictoryJoy)) ally.Heal(5);
                if (ally.HasPassive(PassiveId.TacticRest)) ally.Heal(2);
                GrantExperience(ally, 2 + (ally.HasPassive(PassiveId.Captain) ? 1 : 0));
            }
            FinishAction(BattlePhase.Won);
        }
        public bool NextBattle()
        {
            if (Phase != BattlePhase.Won) return false;
            foreach (var ally in allies) ally.ResetBattle();
            enemies.Clear(); enemies.AddRange(config.enemies.Select(e => new EnemyState(e)));
            drawCandidates.Clear(); timeAccelerationUsed.Clear(); Turn = 0; BattleNumber++; StartTurn(); Changed?.Invoke(); return true;
        }
        void DrawSkill(AllyState ally)
        {
            if (!drawCandidates.TryGetValue(ally, out var candidates))
                drawCandidates[ally] = candidates = new List<SkillDefinition>();
            candidates.RemoveAll(skill => skill.tag == SkillTag.TimeAcceleration && timeAccelerationUsed.Contains(ally));
            if (candidates.Count == 0) candidates.AddRange(ally.OwnedSkills.Where(skill => skill.tag != SkillTag.TimeAcceleration || !timeAccelerationUsed.Contains(ally)));
            if (candidates.Count == 0) return;
            int index = random.Range(candidates.Count);
            hand.Add(new SkillCard(ally, candidates[index]));
            candidates.RemoveAt(index);
        }
        void StartTurn()
        {
            knightStrikeRefundedThisTurn.Clear();
            foreach (var ally in allies) { ally.UsedSkillThisTurn = false; ally.EvadedEnemyAttackThisTurn = false; }
            Turn++; Phase = BattlePhase.Player; hand.Clear();
            foreach (var ally in allies.Where(a => a.Alive))
            {
                DrawSkill(ally);
                DrawSkill(ally);
                if (ally.HasPassive(PassiveId.Captain)) DrawSkill(ally);
                if (ally.HasPassive(PassiveId.Haste)) DrawSkill(ally);
            }
            foreach (var enemy in enemies.Where(e => e.Alive))
            {
                enemy.actions.Clear();
                foreach (var rule in enemy.definition.rules.Where(r => r.Matches(Turn, enemy.Health, Math.Max(1, enemy.definition.maxHealth))))
                    for (int i = 0; i < Math.Max(0, rule.count); i++) enemy.actions.Add(new EnemyAction(rule.skill, ChooseLivingAlly()));
            }
        }
        AllyState ChooseLivingAlly()
        {
            var targets = allies.Where(a => a.Alive).ToList();
            return targets.Count == 0 ? null : targets[random.Range(targets.Count)];
        }
        public bool CanPlay(SkillCard card, EnemyState enemy, EnemyAction action = null)
        {
            return Phase == BattlePhase.Player && card != null && card.ForEnemyTarget().CanResolve && !card.ForEnemyTarget().TargetsAlly && hand.Contains(card) && card.owner != null && card.owner.Alive &&
                enemy != null && enemies.Contains(enemy) && enemy.Alive && (action == null || enemy.actions.Contains(action));
        }
        public bool CanUseEnchantment(SkillCard card, AllyState target)
        {
            return Phase == BattlePhase.Player && card != null && card.IsEnchantment && hand.Contains(card) &&
                target != null && target == card.owner && target.Alive && allies.Contains(target) &&
                target.OwnedSkills.Any(item => item != null && item.kind == AllySkillKind.SwordSlash);
        }
        public bool CanUseAllySkill(SkillCard card, AllyState target)
        {
            if (card == null || !card.CanResolve || !card.TargetsAlly) return false;
            if (card.IsEnchantment) return CanUseEnchantment(card, target);
            return Phase == BattlePhase.Player && hand.Contains(card) && card.owner != null && card.owner.Alive && allies.Contains(card.owner) &&
                target != null && target.Alive && allies.Contains(target) &&
                (card.ActingSkill.kind != AllySkillKind.AllyDraw || target.OwnedSkills.Count > 0) &&
                (card.ActingSkill.kind != AllySkillKind.TimeAcceleration || (target == card.owner && !timeAccelerationUsed.Contains(card.owner)));
        }
        public bool UseAllySkill(SkillCard card, AllyState target)
        {
            if (!CanUseAllySkill(card, target)) return false;
            if (card.IsEnchantment) return UseEnchantment(card, target);
            var actingSkill = card.ActingSkill;
            if (!card.owner.Statuses.TrySpend(StatusKind.Mana, actingSkill.manaCost)) return false;
            card.owner.UsedSkillThisTurn = true;
            hand.Remove(card);
            if (actingSkill.kind == AllySkillKind.TimeAcceleration)
            {
                timeAccelerationUsed.Add(card.owner);
                hand.RemoveAll(existing => existing.owner == card.owner && existing.skill.tag == SkillTag.TimeAcceleration);
                if (drawCandidates.TryGetValue(card.owner, out var remaining)) remaining.RemoveAll(skill => skill.tag == SkillTag.TimeAcceleration);
                StartTurn();
            }
            else if (actingSkill.kind == AllySkillKind.AllyDraw)
            {
                for (int i = 0; i < Math.Max(0, actingSkill.supportValue); i++) DrawSkill(target);
                if (actingSkill.name == "가속마법" && target != card.owner && card.owner.HasPassive(PassiveId.Overdrive)) DrawSkill(card.owner);
            }
            else if (actingSkill.kind == AllySkillKind.AllyHeal)
            {
                target.Heal(actingSkill.supportValue + (actingSkill.tag == SkillTag.FieldAid && card.owner.HasPassive(PassiveId.AidMastery) ? 2 : 0));
                if (actingSkill.name == "회복마법" && card.owner.HasPassive(PassiveId.Empower)) target.ApplyStatus(StatusKind.Strength, 2);
            }
            Changed?.Invoke(); return true;
        }
        public bool Play(SkillCard card, EnemyState enemy, EnemyAction action = null)
        {
            if (!BeginPlayerPlay(card, enemy, action)) return false;
            while (PreparePlayerHit()) ResolvePreparedPlayerHit();
            CompletePlayerPlay(); return true;
        }
        public bool BeginPlayerPlay(SkillCard card, EnemyState enemy, EnemyAction action = null)
        {
            if (!CanPlay(card, enemy, action)) return false;
            var resolved = card.ForEnemyTarget().ResolvedSkill();
            if (!card.owner.Statuses.TrySpend(StatusKind.Mana, resolved.manaCost)) return false;
            card.owner.UsedSkillThisTurn = true;
            resolvingCard = card; resolvingSkill = resolved; preparedPlayerEnemy = enemy; preparedPlayerAction = action;
            repeatPlayerEnemy = enemy; repeatPlayerAction = action;
            remainingPlayerHits = 1 + Math.Max(0, resolvingSkill.additionalRandomHits) + Math.Max(0, resolvingSkill.additionalSameTargetHits); initialPlayerHit = true; playerBrokeAction = false; playerKilledEnemy = false;
            hand.Remove(card); Phase = BattlePhase.Resolving; Changed?.Invoke(); return true;
        }
        public bool PreparePlayerHit()
        {
            if (Phase != BattlePhase.Resolving || resolvingCard == null || remainingPlayerHits <= 0) return false;
            if (initialPlayerHit) { initialPlayerHit = false; return true; }
            if (preparedPlayerEnemy != null) return true;
            if (resolvingSkill.additionalSameTargetHits > 0)
            {
                if (!repeatPlayerEnemy.Alive) { remainingPlayerHits = 0; return false; }
                preparedPlayerEnemy = repeatPlayerEnemy;
                preparedPlayerAction = repeatPlayerAction != null && repeatPlayerEnemy.actions.Contains(repeatPlayerAction) ? repeatPlayerAction : null;
                return true;
            }
            var targets = new List<EnemyTarget>();
            foreach (var foe in enemies.Where(e => e.Alive))
            {
                targets.Add(new EnemyTarget(foe, null));
                foreach (var prepared in foe.actions) targets.Add(new EnemyTarget(foe, prepared));
            }
            if (targets.Count == 0) { remainingPlayerHits = 0; return false; }
            if (resolvingSkill.repeatRandomWhileMana && !resolvingCard.owner.Statuses.TrySpend(StatusKind.Mana, 1)) { remainingPlayerHits = 0; return false; }
            var chosen = targets[random.Range(targets.Count)]; preparedPlayerEnemy = chosen.enemy; preparedPlayerAction = chosen.action; return true;
        }
        public BattleImpact ResolvePreparedPlayerHit()
        {
            if (Phase != BattlePhase.Resolving || resolvingCard == null || remainingPlayerHits <= 0 || preparedPlayerEnemy == null) return new BattleImpact();
            var impact = ResolveHit(resolvingSkill, preparedPlayerEnemy, preparedPlayerAction, resolvingCard.owner);
            if (resolvingSkill.tag == SkillTag.Clash && resolvingCard.owner.HasPassive(PassiveId.Guardian) &&
                preparedPlayerAction != null && preparedPlayerAction.Health > 0 && preparedPlayerEnemy.Alive &&
                preparedPlayerEnemy.actions.Contains(preparedPlayerAction) && preparedPlayerAction.definition.targetMode == EnemyTargetMode.Single)
                preparedPlayerAction.Retarget(resolvingCard.owner);
            if (resolvingCard.owner.HasPassive(PassiveId.Momentum))
            {
                var dagger = resolvingCard.owner.OwnedSkills.FirstOrDefault(s => s != null && s.tag == SkillTag.DaggerThrow);
                if (dagger != null)
                    for (int i = 0; i < impact.actions.Count(a => a.broken) + impact.enemies.Count(foe => !foe.Alive); i++) hand.Add(new SkillCard(resolvingCard.owner, dagger));
            }
            playerBrokeAction |= impact.BrokeAction; playerKilledEnemy |= impact.enemies.Any(foe => !foe.Alive); remainingPlayerHits--;
            if (resolvingSkill.repeatRandomWhileMana && resolvingCard.owner.Statuses.Get(StatusKind.Mana) > 0 && enemies.Any(foe => foe.Alive)) remainingPlayerHits = 1;
            preparedPlayerEnemy = null; preparedPlayerAction = null; return impact;
        }
        public void CompletePlayerPlay()
        {
            if (Phase != BattlePhase.Resolving || resolvingCard == null) return;
            if (playerBrokeAction && resolvingSkill.gainCopyOnActionBreak && (resolvingSkill.tag != SkillTag.KnightStrike || knightStrikeRefundedThisTurn.Add(resolvingCard.owner))) hand.Add(new SkillCard(resolvingCard.owner, resolvingCard.skill));
            if ((playerBrokeAction || playerKilledEnemy) && resolvingSkill.gainCopyOnActionBreakOrKill) hand.Add(new SkillCard(resolvingCard.owner, resolvingCard.skill));
            if (resolvingSkill.manaGain > 0) resolvingCard.owner.ApplyStatus(StatusKind.Mana, resolvingSkill.manaGain);
            resolvingCard = null; resolvingSkill = null; remainingPlayerHits = 0;
            if (enemies.All(e => !e.Alive)) WinBattle(); else FinishAction(BattlePhase.Player);
            Changed?.Invoke();
        }
        public void PublishChanges() { Changed?.Invoke(); }
        public bool UseEnchantment(SkillCard card, AllyState target)
        {
            if (!CanUseEnchantment(card, target)) return false;
            var slash = target.OwnedSkills.FirstOrDefault(item => item != null && item.kind == AllySkillKind.SwordSlash && item.name == "배기") ?? target.OwnedSkills.FirstOrDefault(item => item != null && item.kind == AllySkillKind.SwordSlash);
            if (slash == null) return false;
            card.owner.UsedSkillThisTurn = true;
            target.SetEnchantment(card.skill.kind == AllySkillKind.EnchantFire ? AllyEnchantment.Fire : card.skill.kind == AllySkillKind.EnchantWater ? AllyEnchantment.Water : AllyEnchantment.Lightning);
            hand.Remove(card);
            Changed?.Invoke(); return true;
        }
        readonly struct EnemyTarget
        {
            public readonly EnemyState enemy;
            public readonly EnemyAction action;
            public EnemyTarget(EnemyState enemy, EnemyAction action) { this.enemy = enemy; this.action = action; }
        }
        public BattleAttackForecast PreviewHit(SkillDefinition skill, EnemyState enemy, EnemyAction action = null, AllyState owner = null, bool includeRepeatedHits = false)
        {
            int coverDamage = owner == null ? 0 : allies.Count(a => a.Alive && a.HasPassive(PassiveId.Cover)) * 5;
            return BattleAttackForecast.Calculate(enemies, skill, enemy, action, owner, includeRepeatedHits, coverDamage);
        }
        BattleImpact ResolveHit(SkillDefinition skill, EnemyState enemy, EnemyAction action, AllyState owner)
        {
            var impact = new BattleImpact();
            var forecast = PreviewHit(skill, enemy, action, owner);
            var damagedEnemies = new HashSet<EnemyState>();
            foreach (var foe in enemies)
            {
                foreach (var slot in foe.actions.ToArray())
                {
                    int damage = slot.Health - forecast.RemainingHealth(slot);
                    if (damage > 0) { slot.TakeDamage(damage); impact.actions.Add(new ActionImpact { action = slot, damage = damage, broken = slot.Health == 0 }); if (slot.Health == 0 && owner.HasPassive(PassiveId.BreakRecovery)) owner.Heal(1); }
                    if (slot.Health == 0) foe.actions.Remove(slot);
                }
                int bodyDamage = foe.Health - forecast.RemainingHealth(foe);
                if (bodyDamage > 0)
                {
                    damagedEnemies.Add(foe);
                    impact.enemies.Add(foe);
                    foe.TakeDamage(bodyDamage);
                    if (!foe.Alive) { GrantExperience(owner, 1); if (owner.HasPassive(PassiveId.Pursuit)) owner.Heal(5); }
                    else if (owner.HasPassive(PassiveId.SharpBlade)) foe.ApplyStatus(StatusKind.Bleed, 1);
                }
            }
            if (skill.statusApplications != null)
            {
                foreach (var application in skill.statusApplications)
                {
                    if (application == null) continue;
                    if (application.target == StatusApplicationTarget.AllEnemies)
                        foreach (var foe in enemies) foe.ApplyStatus(application.kind, application.amount);
                    else if (application.target == StatusApplicationTarget.SelectedAndDamagedEnemies)
                    {
                        enemy.ApplyStatus(application.kind, application.amount);
                        foreach (var foe in damagedEnemies) if (foe != enemy) foe.ApplyStatus(application.kind, application.amount);
                    }
                    else enemy.ApplyStatus(application.kind, application.amount);
                }
            }
            return impact;
        }
        public void EndTurn()
        {
            if (!BeginEnemyTurn()) return;
            ResolveEnemyStatuses();
            while (PrepareEnemyAction(out _, out _)) ResolvePreparedEnemyAction();
            ResolveAllyStatuses(); CompleteEnemyTurn();
        }
        public bool BeginEnemyTurn()
        {
            if (Phase != BattlePhase.Player) return false;
            Phase = BattlePhase.Enemy; hand.Clear(); preparedEnemy = null; preparedEnemyAction = null;
            enemyStatusesResolved = false; allyStatusesResolved = false; Changed?.Invoke(); return true;
        }
        public BattleImpact ResolveEnemyStatuses()
        {
            var impact = new BattleImpact();
            if (Phase != BattlePhase.Enemy || enemyStatusesResolved) return impact;
            enemyStatusesResolved = true;
            foreach (var enemy in enemies)
            {
                if (!enemy.Alive) continue;
                int health = enemy.Health; enemy.Statuses.ResolveEndOfTurn(enemy.TakeDamage, () => enemy.Alive);
                if (enemy.Health < health) impact.enemies.Add(enemy);
            }
            return impact;
        }
        public bool PrepareEnemyAction(out EnemyState enemy, out EnemyAction action)
        {
            enemy = null; action = null;
            if (Phase != BattlePhase.Enemy || !enemyStatusesResolved || allies.All(a => !a.Alive)) return false;
            foreach (var foe in enemies.Where(e => e.Alive))
                if (foe.actions.Count > 0)
                {
                    var next = foe.actions[0];
                    if (next.Target == null || !next.Target.Alive) next.Retarget(ChooseLivingAlly());
                    if (next.Target == null) return false;
                    enemy = preparedEnemy = foe; action = preparedEnemyAction = next; return true;
                }
            return false;
        }
        public BattleImpact ResolvePreparedEnemyAction()
        {
            var impact = new BattleImpact();
            if (Phase != BattlePhase.Enemy || preparedEnemy == null || preparedEnemyAction == null || !preparedEnemy.Alive || !preparedEnemy.actions.Contains(preparedEnemyAction)) return impact;
            var action = preparedEnemyAction;
            if (action.definition.targetMode == EnemyTargetMode.AllAllies)
                foreach (var ally in allies.Where(a => a.Alive)) { if (ally.TryEvadeEnemyAttack()) continue; int old = ally.Health; ally.TakeDamage(action.Health); if (ally.Alive) { ally.Statuses.Add(StatusKind.Bleed, action.definition.bleedAmount); if (action.definition.burnEqualToDamage) ally.Statuses.Add(StatusKind.Burn, old - ally.Health); } if (ally.Health < old) impact.allies.Add(ally); }
            else if (action.Target != null && action.Target.Alive)
            { if (action.Target.TryEvadeEnemyAttack()) { preparedEnemy.actions.Remove(action); preparedEnemy = null; preparedEnemyAction = null; return impact; } int old = action.Target.Health; action.Target.TakeDamage(action.Health); if (action.Target.Alive) { action.Target.Statuses.Add(StatusKind.Bleed, action.definition.bleedAmount); if (action.definition.burnEqualToDamage) action.Target.Statuses.Add(StatusKind.Burn, old - action.Target.Health); } if (action.Target.Health < old) impact.allies.Add(action.Target); }
            preparedEnemy.actions.Remove(action); preparedEnemy = null; preparedEnemyAction = null; return impact;
        }
        public BattleImpact ResolveAllyStatuses()
        {
            var impact = new BattleImpact();
            if (Phase != BattlePhase.Enemy || !enemyStatusesResolved || allyStatusesResolved) return impact;
            allyStatusesResolved = true;
            foreach (var ally in allies)
                if (ally.Alive) { int health = ally.Health; ally.Statuses.ResolveEndOfTurn(ally.TakeDamage, () => ally.Alive); if (ally.Health < health) impact.allies.Add(ally); }
            return impact;
        }
        public void CompleteEnemyTurn()
        {
            if (Phase != BattlePhase.Enemy || !allyStatusesResolved) return;
            if (allies.All(a => !a.Alive)) Phase = BattlePhase.Lost;
            else if (enemies.All(e => !e.Alive)) WinBattle();
            else StartTurn();
            Changed?.Invoke();
        }
    }
}





